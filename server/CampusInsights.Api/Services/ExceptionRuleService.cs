using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IExceptionRuleService
{
    Task<ExceptionRuleListData> ListAsync(CancellationToken ct);
    Task<ExceptionRuleData> UpdateAsync(UserRecord user, string ruleCode, ExceptionRuleUpdateRequest request, CancellationToken ct);
    Task<ExceptionRuleRunData> RunAsync(UserRecord user, DateOnly? asOfDate, CancellationToken ct);
    /// <summary>The same run as of today, started by the timer and audited as the system.</summary>
    Task<ExceptionRuleRunData> RunScheduledAsync(CancellationToken ct);
}

/// <summary>
/// Raises exceptions from the configured rules (ACT-001) without duplicating them (ACT-005): one exception per rule, property and month, enforced by a unique index. A person who
/// dismisses one has acknowledged it for that month. Every run and every rule change is audited. A run is started by an administrator (<c>ADMIN.DATA</c>) or by the timer
/// (<see cref="ExceptionRuleRunner"/>); either way a newly raised CRITICAL or HIGH exception is notified in the app to the people <see cref="ExceptionNotices"/> picks.
/// </summary>
public sealed class ExceptionRuleService(IExceptionRuleStore store, IAuditLog audit, IClock clock, IResponsibilityStore? responsibility = null) : IExceptionRuleService
{
    public async Task<ExceptionRuleListData> ListAsync(CancellationToken ct) =>
        new((await store.RulesAsync(ct)).Select(Map).ToList());

    public async Task<ExceptionRuleData> UpdateAsync(UserRecord user, string ruleCode, ExceptionRuleUpdateRequest r, CancellationToken ct)
    {
        var rules = await store.RulesAsync(ct);
        var rule = rules.FirstOrDefault(x => string.Equals(x.RuleCode, ruleCode?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? throw ApiException.NotFound();
        var errors = new Dictionary<string, string[]>();
        var severity = r.SeverityCode?.Trim().ToUpperInvariant();
        if (severity is not null && !Lifecycle.Levels.Contains(severity)) errors["severityCode"] = [$"Use one of {string.Join(", ", Lifecycle.Levels)}."];
        if (r.ThresholdValue is { } t && ExceptionRules.ThresholdProblem(rule.RuleKindCode, t) is { } problem) errors["thresholdValue"] = [problem];
        if (r.IsEnabled is null && r.ThresholdValue is null && severity is null) errors["body"] = ["Give at least one field to change."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        if (!await store.UpdateRuleAsync(rule.RuleCode, r.IsEnabled, r.ThresholdValue, severity, clock.UtcNow, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "EXCEPTION_RULE_CHANGED", "EXCEPTION_RULE", null, AuditOutcome.Success,
            new { ruleCode = rule.RuleCode, isEnabled = r.IsEnabled, thresholdValue = r.ThresholdValue, severity }, ct);
        return Map((await store.RulesAsync(ct)).First(x => x.RuleCode == rule.RuleCode));
    }

    public const string TimerSubject = "system.exception-rules";

    public Task<ExceptionRuleRunData> RunAsync(UserRecord user, DateOnly? asOfDate, CancellationToken ct) => RunAsAsync(user.ExternalSubject, "PERSON", asOfDate, ct);

    public Task<ExceptionRuleRunData> RunScheduledAsync(CancellationToken ct) => RunAsAsync(TimerSubject, "TIMER", null, ct);

    private async Task<ExceptionRuleRunData> RunAsAsync(string actorSubject, string trigger, DateOnly? asOfDate, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var asOf = asOfDate ?? clock.Today;
        if (asOf > clock.Today) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["asOfDate"] = ["The as-of date cannot be in the future."] });
        var period = ExceptionRules.PeriodOf(asOf);

        var items = new List<ExceptionRuleRunItem>();
        var added = new List<FreshException>();
        foreach (var row in (await store.RulesAsync(ct)).Where(x => x.IsEnabled))
        {
            var config = new ExceptionRuleConfig(row.RuleCode, row.RuleName, row.RuleKindCode, row.ExceptionTypeCode, row.MetricCode, row.DatasetCode, row.SeverityCode, row.ThresholdValue, row.IsEnabled);
            var observed = await store.ObserveAsync(row.RuleKindCode, row.DatasetCode, asOf, ct);
            var breaching = ExceptionRules.Evaluate(config, observed);
            int raised = 0, existing = 0;
            foreach (var e in breaching)
            {
                var code = $"EXC-R-{Guid.NewGuid():N}"[..20].ToUpperInvariant();
                if (await store.RaiseAsync(row.RuleCode, code, e, period, now, ct) is not { } id) { existing++; continue; }
                raised++;
                added.Add(new FreshException(id, row.RuleKindCode, row.DatasetCode, row.SeverityCode, e.PropertyId, e.Title));
            }
            items.Add(new ExceptionRuleRunItem(row.RuleCode, observed.Count, breaching.Count, raised, existing));
        }

        var result = new ExceptionRuleRunData(asOf, period, items.Count, items.Sum(i => i.Raised), items.Sum(i => i.AlreadyRaised), items);
        var urgent = added.Where(ExceptionNotices.IsUrgent).ToList();
        var recipients = await store.RecipientsAsync(urgent.SelectMany(x => ExceptionNotices.RolesFor(x.RuleKindCode)).Distinct().ToList(), urgent.Select(x => x.PropertyId).Distinct().ToList(), now, ct);
        // Owners are named and told first (RSP-03, RSP-06); everyone else hears about it for information.
        var owners = responsibility is null ? null : await responsibility.RouteUnownedAsync(now, ct);
        var notices = ExceptionNotices.Plan(urgent, recipients, owners);
        await store.NotifyAsync(notices, now, ct);
        await audit.WriteAsync(actorSubject, "EXCEPTION_RULES_RUN", "EXCEPTION_RULE", null, AuditOutcome.Success,
            new { trigger, asOfDate = asOf, rules = result.RulesEvaluated, raised = result.Raised, alreadyRaised = result.AlreadyRaised, notified = notices.Count }, ct);
        return result;
    }

    private static ExceptionRuleData Map(ExceptionRuleRow r) => new(r.RuleCode, r.RuleName, r.RuleKindCode, r.ExceptionTypeCode, r.MetricCode, r.DatasetCode, r.SeverityCode, r.ThresholdValue,
        ExceptionRules.Unit(r.RuleKindCode), r.IsEnabled, r.OpenExceptions, r.RaisedExceptions, r.LastRaisedAtUtc);
}
