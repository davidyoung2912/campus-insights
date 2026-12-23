using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The watch on an action, read only.</summary>
public interface IOutcomeReader
{
    Task<ActionOutcomeResult> GetAsync(UserRecord user, Guid actionId, CancellationToken ct);
}

public interface IOutcomeService : IOutcomeReader
{
    /// <summary>Starts watching the measure behind an action. The baseline is read now, by the server, for the action's property.</summary>
    Task<ActionOutcomeResult> WatchAsync(UserRecord user, IReadOnlySet<string> permissions, Guid actionId, OutcomeWatchRequest request, CancellationToken ct);
    Task<ActionOutcomeResult> FeedbackAsync(UserRecord user, Guid actionId, OutcomeFeedbackRequest request, CancellationToken ct);
    /// <summary>Re-measures every due watch under its creator's own scope and records the verdicts. Returns how many verdicts were recorded.</summary>
    Task<int> RunDueAsync(CancellationToken ct);
}

/// <summary>
/// Phase 27 C6. The baseline is stored when the watch starts; the verdict is recorded once, when the observation date has passed, from the same scoped leasing read the recommendation used. It is kept apart
/// from the action's status: completing an action does not recover the measure and a recovery does not close the action. Only the leasing pace gap (LEA-010..012) has a measure today.
/// </summary>
public sealed class OutcomeService(IOutcomeStore store, IActionStore actions, ILeasingService leasing, IPlaybookStore playbooks, IAuditLog audit, IChartLoopCounter loop, IClock clock, ILogger<OutcomeService> log) : IOutcomeService
{
    public const string Unit = "POINTS";

    public async Task<ActionOutcomeResult> GetAsync(UserRecord user, Guid actionId, CancellationToken ct)
    {
        if (await actions.ActionAsync(user.Id, clock.UtcNow, actionId, ct) is null) throw ApiException.NotFound();
        return new ActionOutcomeResult(await store.GetAsync(user.Id, clock.UtcNow, actionId, ct));
    }

    public async Task<ActionOutcomeResult> WatchAsync(UserRecord user, IReadOnlySet<string> permissions, Guid actionId, OutcomeWatchRequest r, CancellationToken ct)
    {
        var kind = ConditionKinds.ForMetric(r.MetricCode?.Trim());
        if (!ConditionKinds.CanWatch(kind)) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["metricCode"] = ["No outcome check exists for that measure yet."] });
        if (!permissions.Contains(PermissionCodes.LeasingRead)) throw ApiException.Forbidden();
        var action = await actions.ActionAsync(user.Id, clock.UtcNow, actionId, ct) ?? throw ApiException.NotFound();
        if (Lifecycle.ActionClosed(action.StatusCode)) throw ApiException.Conflict("A closed action cannot start a watch.");
        if (action.PropertyId is not { } propertyId) throw ApiException.Invalid("The action has no property to measure.");

        var days = OutcomeParameters.WindowDays;
        string? playbookCode = null;
        if (r.PlaybookCode?.Trim() is { Length: > 0 } code)
        {
            var book = (await playbooks.ActiveAsync(kind, ct)).FirstOrDefault(p => p.PlaybookCode == code)
                ?? throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["playbookCode"] = ["That playbook does not apply to this measure."] });
            (playbookCode, days) = (book.PlaybookCode, book.ReviewDays);
        }

        var today = clock.Today;
        var baseline = await MeasureAsync(user.Id, propertyId, today, ct)
            ?? throw ApiException.Conflict("The measure cannot be read for this property today, so there is no baseline to compare with.");
        if (!OutcomeRules.NeedsWatch(baseline)) throw ApiException.Conflict("There is no gap to close at this property today, so nothing is watched.");

        var result = await store.CreateAsync(user.Id, clock.UtcNow, actionId, new NewOutcomeTarget(r.MetricCode!.Trim(), playbookCode, baseline, Unit, today, days, OutcomeRules.ObserveOn(today, days)), ct);
        if (result == OutcomeWrite.NotFound) throw ApiException.NotFound();
        if (result == OutcomeWrite.Exists) throw ApiException.Conflict("This action is already being watched.");
        await loop.CountAsync(ChartLoopEvents.Watched, "", ct);
        await audit.WriteAsync(user.ExternalSubject, "ACTION_OUTCOME_WATCH_STARTED", "ACTION", actionId, AuditOutcome.Success, new { metricCode = r.MetricCode!.Trim(), playbookCode, windowDays = days }, ct);
        return new ActionOutcomeResult(await store.GetAsync(user.Id, clock.UtcNow, actionId, ct));
    }

    public async Task<ActionOutcomeResult> FeedbackAsync(UserRecord user, Guid actionId, OutcomeFeedbackRequest r, CancellationToken ct)
    {
        var reason = r.ReasonCode?.Trim().ToUpperInvariant();
        if (!OutcomeFeedback.IsReason(reason)) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["reasonCode"] = [$"Use one of {string.Join(", ", OutcomeFeedback.Reasons)}."] });
        var result = await store.SetFeedbackAsync(user.Id, clock.UtcNow, actionId, reason!, ct);
        switch (result)
        {
            case OutcomeWrite.NotFound: throw ApiException.NotFound();
            case OutcomeWrite.NoVerdict: throw ApiException.Conflict("There is no verdict to give feedback on yet.");
            case OutcomeWrite.AlreadyAnswered: throw ApiException.Conflict("Feedback was already given for this action.");
        }
        await loop.CountAsync(ChartLoopEvents.Feedback, reason!, ct);
        await audit.WriteAsync(user.ExternalSubject, "ACTION_OUTCOME_FEEDBACK", "ACTION", actionId, AuditOutcome.Success, new { reasonCode = reason }, ct);
        return new ActionOutcomeResult(await store.GetAsync(user.Id, clock.UtcNow, actionId, ct));
    }

    public async Task<int> RunDueAsync(CancellationToken ct)
    {
        var today = clock.Today;
        var recorded = 0;
        foreach (var due in await store.DueAsync(today, OutcomeParameters.DueBatch, ct))
        {
            try
            {
                var now = await MeasureAsync(due.CreatorKey, due.PropertyId, today, ct);
                string verdict;
                if (now is { } value) verdict = OutcomeRules.Verdict(due.BaselineValue, value);
                else if (OutcomeRules.GraceOver(due.ObserveOnDate, today)) verdict = OutcomeVerdicts.Unknown;
                else continue; // not readable yet: try again on the next run
                if (!await store.RecordVerdictAsync(due.TargetKey, verdict, now, today, clock.UtcNow, ct)) continue;
                recorded++;
                await loop.CountAsync(ChartLoopEvents.Verdict, verdict, ct);
                await audit.WriteAsync(due.CreatorSubject, "ACTION_OUTCOME_VERDICT", "ACTION", due.ActionId, AuditOutcome.Success, new { metricCode = due.MetricCode, verdict, system = true }, ct);
            }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Outcome check failed for one action"); }
        }
        return recorded;
    }

    /// <summary>The leasing pace gap to last year's at the same days before term start, in percentage points, for one property under one person's scope. Null when it cannot be compared (never zero).</summary>
    private async Task<decimal?> MeasureAsync(long userKey, Guid propertyId, DateOnly asOf, CancellationToken ct)
    {
        var year = await leasing.ResolveYearAsync(null, "FALL", asOf, ct);
        if (year is null) return null;
        var s = await leasing.SummaryAsync(userKey, asOf, year, "FALL", new OccupancyFilter(PropertyId: propertyId), ct);
        if (s.PropertiesInScope == 0) return null;
        var g = PaceGapCalculator.Calculate(s.Properties.Select(p => p.Row));
        return g.Gap is { } gap ? Math.Round(gap * 100m, 4) : null;
    }
}
