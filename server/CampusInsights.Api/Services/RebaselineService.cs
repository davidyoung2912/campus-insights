using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Services;

public interface IRebaselineService
{
    Task<MycroftRebaselineResult> RebaselineAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct);
}

/// <summary>
/// Re-baseline (docs/mycroft-plan.md 6.6, M6): the administrator asks every active rule to take a fresh baseline. Each rule's next full scan is then a baseline run: a condition that already exists and has
/// no live finding is stored as Baselined and nobody is told; a finding that is already live carries on as it was. Moving the demonstration date never does this by itself. It needs the typed word, is audited
/// and queues one full scan per active rule, so the result shows within a scan interval.
/// </summary>
public sealed class RebaselineService(IMycroftRuleStore rules, EvaluatorRegistry evaluators, IMycroftAdminStore adminStore, IClock clock, IAuditLog audit) : IRebaselineService
{
    public const string Confirmation = "REBASELINE";

    public async Task<MycroftRebaselineResult> RebaselineAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct)
    {
        if (!string.Equals(confirm?.Trim(), Confirmation, StringComparison.Ordinal))
            throw ApiException.Invalid("The confirmation is not right.", new Dictionary<string, string[]> { ["confirm"] = [$"Type {Confirmation} to confirm."] });
        var now = clock.UtcNow;
        await rules.SetRebaselineAtAsync(now, ct);
        var planned = new List<PlannedEvaluation>();
        foreach (var v in await rules.ActiveVersionsAsync(ct))
        {
            var evaluator = evaluators.Find(v.EvaluatorCode);
            if (evaluator is null) continue;
            planned.Add(new PlannedEvaluation(v.VersionKey, evaluator.EntityType, null, null, PlannerRules.GrainRule, PlannerRules.Signature(v.VersionKey, evaluator.EntityType, null), now));
        }
        await rules.EnqueueAsync(planned, now, ct);
        await adminStore.AuditAsync(user.PublicId, "MYCROFT_REBASELINED", "MYCROFT", null, planned.Count + " rule(s)", now, correlationId, ct);
        await audit.WriteAsync(user.ExternalSubject, "MYCROFT_REBASELINED", "MYCROFT", null, AuditOutcome.Success, new { rules = planned.Count }, ct);
        return new MycroftRebaselineResult(planned.Count);
    }
}
