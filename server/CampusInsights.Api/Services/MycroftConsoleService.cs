using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Live;
using CampusInsights.Api.Services.Ai;

namespace CampusInsights.Api.Services;

public interface IMycroftConsoleReader
{
    Task<MycroftDeliveryData> DeliveryAsync(int? windowHours, CancellationToken ct);
    Task<MycroftAdminFindingDetail> FindingAsync(Guid findingId, CancellationToken ct);
    Task<WinstonBriefingAdmin> WinstonBriefingAsync(CancellationToken ct);
}

public interface IMycroftConsoleService : IMycroftConsoleReader
{
    Task<MycroftReplayResult> ReplayAsync(UserRecord user, Guid eventId, Guid correlationId, CancellationToken ct);
    Task<MycroftRuleDetail> RuleAsync(string ruleCode, CancellationToken ct);
    WinstonEvaluationData WinstonEvaluation();
}

/// <summary>
/// What the data administrator reviews beyond capture (M8): delivery, event replay, a finding's audience and delivery rows, a monitor's versions and thresholds, and Winston's briefing outcomes and
/// evaluation set. Reads ignore a person's scope (this is the administrator's view); a replay is audited and re-plans checks only.
/// </summary>
public sealed class MycroftConsoleService(IMycroftConsoleStore store, IMycroftFindingReader findings, IMycroftFindingService ruleService, IMycroftConnections connections, IMycroftAdminStore adminStore,
    IAuditLog audit, IClock clock) : IMycroftConsoleService
{
    public const int DefaultWindowHours = 24;
    public const int MaxWindowHours = 168;
    public const int FailureLimit = 25;
    public const int PeopleLimit = 20;
    public const int RunLimit = 10;

    private static DateTime Utc(DateTime d) => DateTime.SpecifyKind(d, DateTimeKind.Utc);
    private static DateTime? Utc(DateTime? d) => d is { } v ? Utc(v) : null;

    public static int ClampWindow(int? hours) => hours is null or <= 0 ? DefaultWindowHours : Math.Min(hours.Value, MaxWindowHours);

    public async Task<MycroftDeliveryData> DeliveryAsync(int? windowHours, CancellationToken ct)
    {
        var hours = ClampWindow(windowHours);
        var now = clock.UtcNow;
        var since = now.AddHours(-hours);
        var counts = await store.DeliveryCountsAsync(since, ct);
        var pending = await store.OldestPendingAsync(ct);
        var failures = (await store.DeliveryFailuresAsync(since, FailureLimit, ct)).Select(f => f with { CreatedAtUtc = Utc(f.CreatedAtUtc) }).ToList();
        var people = await store.DeliveryPeopleAsync(since, PeopleLimit, ct);
        var feed = await store.FeedDepthAsync(now.AddHours(-24), ct);
        return new MycroftDeliveryData(hours, counts, Utc(pending), failures, people, connections.Count, feed with { OldestAtUtc = Utc(feed.OldestAtUtc) });
    }

    public async Task<MycroftReplayResult> ReplayAsync(UserRecord user, Guid eventId, Guid correlationId, CancellationToken ct)
    {
        var status = await store.ProcessingStatusAsync(eventId, ct);
        if (status is null) throw ApiException.NotFound("That event was not found.");
        if (!EventReplayRules.CanReplay(status)) throw ApiException.Conflict(EventReplayRules.WhyNot(status));
        if (!await store.ReplayAsync(eventId, EventReplayRules.Replayable, ct)) throw ApiException.Conflict("That event changed while you were looking at it. Reload and try again.");
        await adminStore.AuditAsync(user.PublicId, "EVENT_REPLAYED", "EVENT", eventId.ToString(), "was " + status, clock.UtcNow, correlationId, ct);
        await audit.WriteAsync(user.ExternalSubject, "EVENT_REPLAYED", "MYCROFT_EVENT", null, AuditOutcome.Success, new { previous = status }, ct);
        return new MycroftReplayResult(eventId, status, "PENDING");
    }

    public async Task<MycroftAdminFindingDetail> FindingAsync(Guid findingId, CancellationToken ct)
    {
        var f = await store.FindingAsync(findingId, ct) ?? throw ApiException.NotFound("That finding was not found.");
        var summary = f with { OpenedAtUtc = Utc(f.OpenedAtUtc), LastEvaluatedAtUtc = Utc(f.LastEvaluatedAtUtc) };
        var evidence = await findings.EvidenceAsync(findingId, ct);
        var history = await findings.HistoryAsync(findingId, ct);
        var audience = (await store.AudienceAsync(findingId, ct)).Select(a => a with { ResolvedAtUtc = Utc(a.ResolvedAtUtc), FirstSeenAtUtc = Utc(a.FirstSeenAtUtc) }).ToList();
        var deliveries = (await store.DeliveriesAsync(findingId, ct)).Select(d => d with { CreatedAtUtc = Utc(d.CreatedAtUtc), DeliveredAtUtc = Utc(d.DeliveredAtUtc), ReadAtUtc = Utc(d.ReadAtUtc) }).ToList();
        return new MycroftAdminFindingDetail(summary, evidence, history, audience, deliveries);
    }

    public async Task<MycroftRuleDetail> RuleAsync(string ruleCode, CancellationToken ct)
    {
        var rule = (await ruleService.RulesAsync(ct)).Items.FirstOrDefault(r => string.Equals(r.RuleCode, ruleCode, StringComparison.OrdinalIgnoreCase)) ?? throw ApiException.NotFound("That monitor was not found.");
        var versions = (await store.RuleVersionsAsync(rule.RuleCode, ct)).Select(v => v with { CreatedAtUtc = Utc(v.CreatedAtUtc), ApprovedAtUtc = Utc(v.ApprovedAtUtc) }).ToList();
        var runs = (await store.RuleRunsAsync(rule.RuleCode, RunLimit, ct)).Select(r => r with { CompletedAtUtc = Utc(r.CompletedAtUtc) }).ToList();
        return new MycroftRuleDetail(rule, versions, await store.RuleDependenciesAsync(rule.RuleCode, ct), runs, await store.RuleFindingStatesAsync(rule.RuleCode, ct));
    }

    public async Task<WinstonBriefingAdmin> WinstonBriefingAsync(CancellationToken ct)
    {
        var from = DateOnly.FromDateTime(clock.UtcNow).AddDays(-WinstonOutcomeParameters.WindowDays);
        var rows = (await store.WinstonOutcomesAsync(from, ct)).Select(r =>
            new WinstonOutcomeRow(r.KindCode, WinstonProposalCatalogue.TryGet(r.KindCode, out var k) ? k!.Title : r.KindCode, r.OutcomeCode, r.Total)).ToList();
        IReadOnlyList<WinstonBriefingTuning> tuning =
        [
            new("Items returned", "The most briefing items the server returns.", WinstonBriefingParameters.MaxItems.ToString()),
            new("Due soon (days)", "Actions due within this many days after today are \"due soon\".", WinstonBriefingParameters.DueSoonDays.ToString()),
            new("Exceptions per severity", "Open exceptions of each of the two top severities that get their own item.", WinstonBriefingParameters.ExceptionItemsPerSeverity.ToString()),
            new("Pace behind (points)", "Leasing pace this far behind last year is worth saying; five points is rated high.", WinstonBriefingParameters.PaceBehindPoints.ToString("0.0")),
            new("NOI under budget", "NOI under budget by this share is worth saying; five per cent is rated high.", WinstonBriefingParameters.NoiShortfallRatio.ToString("P0")),
            new("Findings with their own item", "The most serious open findings addressed to the person, at high or above and not yet picked up.", WinstonBriefingParameters.FindingItems.ToString()),
            new("Declined in a row", "A kind declined this many times in a row moves after the other items.", WinstonOutcomeParameters.DismissedInARow.ToString()),
            new("Outcome window (days)", "Outcomes older than this are neither kept nor read.", WinstonOutcomeParameters.WindowDays.ToString()),
        ];
        return new WinstonBriefingAdmin(WinstonOutcomeParameters.WindowDays, rows, tuning);
    }

    public WinstonEvaluationData WinstonEvaluation() =>
        new(WinstonEvaluationInfo.Checks.Select(c => new WinstonEvaluationCheck(c.Name, c.Proves, c.TestClass)).ToList(), AiToolbox.All.Count(), AiUseCases.All.Count(), WinstonEvaluationInfo.HowToRun, WinstonEvaluationInfo.DocPath,
            "A run is not recorded by the application. The set runs under dotnet test and needs no key; the result is the test result.");
}
