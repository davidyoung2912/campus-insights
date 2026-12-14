using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>An in-memory stand-in for the settings table.</summary>
public sealed class FakeRuntimeSettingStore : IRuntimeSettingStore
{
    private readonly Dictionary<string, SettingRow> rows = new(StringComparer.Ordinal);
    public Task<IReadOnlyList<SettingRow>> ListAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<SettingRow>>(rows.Values.ToList());
    public Task UpsertAsync(string code, string value, string typeCode, string description, Guid actorPublicId, DateTime nowUtc, CancellationToken ct)
    { rows[code] = new SettingRow(code, value, typeCode, nowUtc); return Task.CompletedTask; }
    public Task<bool> RemoveAsync(string code, CancellationToken ct) => Task.FromResult(rows.Remove(code));
}

/// <summary>Fixed console answers: one replayable event, one finding with an audience and a failed delivery, one monitor.</summary>
public sealed class FakeMycroftConsoleStore : IMycroftConsoleStore
{
    public static readonly Guid ReplayableEvent = Guid.Parse("1a2b3c4d-0000-4000-8000-00000000a001");
    public static readonly Guid WaitingEvent = Guid.Parse("1a2b3c4d-0000-4000-8000-00000000a002");
    public static readonly Guid FindingId = Guid.Parse("1a2b3c4d-0000-4000-8000-00000000b001");
    public List<Guid> Replayed { get; } = [];

    public Task<IReadOnlyList<MycroftDeliveryCount>> DeliveryCountsAsync(DateTime sinceUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftDeliveryCount>>([new("BELL", "DELIVERED", 4), new("BELL", "FAILED", 1)]);
    public Task<DateTime?> OldestPendingAsync(CancellationToken ct) => Task.FromResult<DateTime?>(null);
    public Task<IReadOnlyList<MycroftDeliveryFailure>> DeliveryFailuresAsync(DateTime sinceUtc, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftDeliveryFailure>>([new(FindingId, "OPS-001", "BELL", "Demo Person", "The person's account is inactive.", DateTime.UtcNow)]);
    public Task<IReadOnlyList<MycroftDeliveryPerson>> DeliveryPeopleAsync(DateTime sinceUtc, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftDeliveryPerson>>([new("Demo Person", "FACILITIES_DIRECTOR", 4, 0, 1, 2)]);
    public Task<MycroftChangeFeedDepth> FeedDepthAsync(DateTime sinceUtc, CancellationToken ct) => Task.FromResult(new MycroftChangeFeedDepth(10, 6, DateTime.UtcNow.AddHours(-3)));
    public Task<string?> ProcessingStatusAsync(Guid eventId, CancellationToken ct) =>
        Task.FromResult<string?>(eventId == ReplayableEvent ? "SKIPPED" : eventId == WaitingEvent ? "PENDING" : null);
    public Task<bool> ReplayAsync(Guid eventId, IReadOnlyCollection<string> allowedStatuses, CancellationToken ct) { Replayed.Add(eventId); return Task.FromResult(true); }
    public Task<MycroftFindingSummary?> FindingAsync(Guid findingId, CancellationToken ct) => Task.FromResult<MycroftFindingSummary?>(findingId != FindingId ? null :
        new MycroftFindingSummary(FindingId, "OPS-001", "Critical work order aging", "A critical work order is open", "Open for 3 days.", "HIGH", "ACTIVE", null, null, "P-001", "Demo property", "WorkOrder", "WO-1",
            DateTime.UtcNow, DateTime.UtcNow, 1, null));
    public Task<IReadOnlyList<MycroftAudienceMember>> AudienceAsync(Guid findingId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftAudienceMember>>([new("Demo Person", "FACILITIES_DIRECTOR", "OWNER", DateTime.UtcNow, null, false)]);
    public Task<IReadOnlyList<MycroftDeliveryRow>> DeliveriesAsync(Guid findingId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftDeliveryRow>>([new("Demo Person", "BELL", "FAILED", DateTime.UtcNow, null, null, "The person's account is inactive.")]);
    public Task<IReadOnlyList<MycroftRuleVersionInfo>> RuleVersionsAsync(string ruleCode, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftRuleVersionInfo>>([new(1, "ACTIVE", "WorkOrderAging", "MICRO_BATCH", "QUALIFY", "{\"thresholdDays\":2}", "{\"roles\":[\"FACILITIES_DIRECTOR\"]}", DateTime.UtcNow, DateTime.UtcNow)]);
    public Task<IReadOnlyList<MycroftRuleDependencyInfo>> RuleDependenciesAsync(string ruleCode, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftRuleDependencyInfo>>([new("WorkOrder", "StatusCode", "MICRO_BATCH")]);
    public Task<IReadOnlyList<MycroftRuleRunInfo>> RuleRunsAsync(string ruleCode, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftRuleRunInfo>>([new(DateTime.UtcNow, "NO_CHANGE")]);
    public Task<IReadOnlyList<MycroftRuleStateCount>> RuleFindingStatesAsync(string ruleCode, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftRuleStateCount>>([new("ACTIVE", 1)]);
    public Task<IReadOnlyList<(string KindCode, string OutcomeCode, int Total)>> WinstonOutcomesAsync(DateOnly from, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<(string KindCode, string OutcomeCode, int Total)>>([("CREATE_ACTION", "CONFIRMED", 2), ("CREATE_ACTION", "DISMISSED", 1)]);
}
