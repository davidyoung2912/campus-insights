using CampusInsights.Api.Data;
using CampusInsights.Api.Mycroft.Capture;
using CampusInsights.Api.Mycroft.Hosting;

namespace CampusInsights.Api.Tests;

/// <summary>A capture provider over a list of rows, as the simulation or CDC would return them: ordered by LSN, bounded by the window, limited by the batch.</summary>
public sealed class FakeCaptureProvider(string instance, IReadOnlyList<string> columns) : IChangeCaptureProvider
{
    public List<RawChange> Rows { get; } = [];
    public Lsn Min { get; set; } = Lsn.FromBytes(Bytes(1));
    public Lsn Max { get; set; } = Lsn.FromBytes(Bytes(1));
    public IReadOnlyList<string> Columns { get; set; } = columns;
    public int Reads { get; private set; }
    public string ProviderCode => CaptureProviders.Simulated;

    public static byte[] Bytes(long n) { var b = new byte[10]; for (var i = 9; n > 0; i--, n >>= 8) b[i] = (byte)(n & 0xFF); return b; }
    public static Lsn L(long n) => Lsn.FromBytes(Bytes(n));

    public Task<IReadOnlyList<CaptureInstanceInfo>> ListInstancesAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<CaptureInstanceInfo>>([new CaptureInstanceInfo(instance, "dw", "FactWorkOrder", Columns)]);
    public Task<CaptureWindow?> GetWindowAsync(string i, CancellationToken ct) => Task.FromResult<CaptureWindow?>(new CaptureWindow(Min, Max, null));
    public Task<Lsn?> NextAsync(Lsn after, CancellationToken ct) => Task.FromResult<Lsn?>(after.Next());
    public Task<IReadOnlyList<RawChange>> ReadAsync(string i, Lsn fromLsn, Lsn toLsn, int max, CancellationToken ct)
    {
        Reads++;
        return Task.FromResult<IReadOnlyList<RawChange>>(Rows.Where(r => r.StartLsn >= fromLsn && r.StartLsn <= toLsn).OrderBy(r => r.StartLsn).Take(max).ToList());
    }
    public Task<DateTime?> LsnToUtcAsync(Lsn lsn, CancellationToken ct) => Task.FromResult<DateTime?>(null);
    public Task<CaptureHealth> HealthAsync(CancellationToken ct) => Task.FromResult(new CaptureHealth(ProviderCode, "RUNNING", DateTime.UtcNow, 0, null, true));
}

public sealed class FakeCaptureStore(SourceDefinition source) : IMycroftCaptureStore
{
    public SourceDefinition Source { get; set; } = source;
    public Dictionary<string, NormalizedEvent> Inbox { get; } = [];
    public List<QuarantineItem> Quarantined { get; } = [];
    public CheckpointState? Checkpoint { get; set; }
    public string State { get; set; } = source.StateCode;
    public int Gaps { get; private set; }
    public int Commits { get; private set; }

    public Task<IReadOnlyList<SourceDefinition>> ListSourcesAsync(string providerCode, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SourceDefinition>>([Source with { StateCode = State }]);
    public Task<CheckpointState?> GetCheckpointAsync(long sourceKey, CancellationToken ct) => Task.FromResult(Checkpoint);
    public Task<int> CommitAsync(CaptureCommit commit, CancellationToken ct)
    {
        Commits++;
        var added = 0;
        foreach (var e in commit.Events) if (Inbox.TryAdd(Convert.ToHexString(e.IdempotencyHash), e)) added++;
        Quarantined.AddRange(commit.Quarantine);
        Checkpoint = new CheckpointState(commit.NewCheckpoint, Checkpoint?.StatusCode ?? "OK", commit.NewCheckpointTimeUtc, (Checkpoint?.EventsCaptured ?? 0) + added, commit.NowUtc, Checkpoint?.GapDetectedAtUtc);
        return Task.FromResult(added);
    }
    public Task MarkGapAsync(SourceDefinition s, Lsn resumeAt, string reason, DateTime nowUtc, CancellationToken ct)
    {
        Gaps++; State = "HISTORY_INCOMPLETE";
        Checkpoint = new CheckpointState(resumeAt.Previous(), "GAP", null, Checkpoint?.EventsCaptured ?? 0, nowUtc, nowUtc);
        return Task.CompletedTask;
    }
    public Task SetSourceStateAsync(long sourceKey, string stateCode, CancellationToken ct) { State = stateCode; return Task.CompletedTask; }
    public Task QuarantineAsync(QuarantineItem item, DateTime nowUtc, CancellationToken ct) { Quarantined.Add(item); return Task.CompletedTask; }
}

public sealed class FakeHostStore : IMycroftHostStore
{
    public bool GrantLease { get; set; } = true;
    public List<HeartbeatRow> Beats { get; } = [];
    public Task<bool> TryLeaseAsync(string leaseCode, string holderCode, TimeSpan ttl, DateTime nowUtc, CancellationToken ct) => Task.FromResult(GrantLease);
    public Task HeartbeatAsync(string workerCode, string stageCode, string hostCode, string? buildCode, DateTime startedAtUtc, DateTime nowUtc, bool succeeded, string? errorText, CancellationToken ct) => Task.CompletedTask;
    public Task<IReadOnlyList<HeartbeatRow>> HeartbeatsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<HeartbeatRow>>(Beats);
}

/// <summary>Registered in the API factory in place of the SQL store: a fixed overview with no internal keys.</summary>
public sealed class FakeMycroftAdminStore : IMycroftAdminStore
{
    public static readonly Guid EventId = Guid.Parse("0f4c5a6e-1b2d-4c3e-8f90-a1b2c3d4e5f6");
    public List<string> Audited { get; } = [];
    public Task<MycroftCounts> CountsAsync(DateTime nowUtc, CancellationToken ct) => Task.FromResult(new MycroftCounts(9, 9, 0, 12, 3, 1, 0, 0));
    public Task<IReadOnlyList<MycroftSourceRow>> SourcesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MycroftSourceRow>>([new MycroftSourceRow
    {
        SourceKey = 4, SourceCode = "WorkOrder", SchemaName = "dw", TableName = "FactWorkOrder", CaptureInstance = "mycroft_FactWorkOrder", EntityType = "WorkOrder", StateCode = "ACTIVE", Purpose = "Critical work orders.",
        EventCount = 12, LastEventAtUtc = DateTime.UtcNow, LastLsn = FakeCaptureProvider.Bytes(77), LastLsnTimeUtc = DateTime.UtcNow, EventsCaptured = 12, CheckpointStatus = "OK", CommittedAtUtc = DateTime.UtcNow,
    }]);
    public Task<IReadOnlyList<MycroftSourceColumnRow>> SourceColumnsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MycroftSourceColumnRow>>([new MycroftSourceColumnRow
    {
        SourceKey = 4, ColumnName = "StatusCode", SensitivityCode = "OPERATIONAL", PurposeText = "Open, in progress, on hold, completed or cancelled.", DependentRules = "OPS-001",
    }]);
    public Task<IReadOnlyList<MycroftEventRow>> EventsAsync(string? sourceCode, string? categoryCode, int limit, CancellationToken ct) => Task.FromResult<IReadOnlyList<MycroftEventRow>>([new MycroftEventRow
    {
        Id = EventId, CategoryCode = "SourceRowChanged", TypeCode = "WorkOrder.Updated", SourceCode = "WorkOrder", OperationCode = "UPDATE", ChangedColumns = "StatusCode,PriorityCode", EntityType = "WorkOrder",
        EntityId = Guid.Parse("11111111-2222-3333-4444-555555555555"), PropertyCode = "P-001", OccurredAtUtc = DateTime.UtcNow, IngestedAtUtc = DateTime.UtcNow,
    }]);
    public Task<IReadOnlyList<MycroftQuarantineRow>> QuarantineAsync(int limit, CancellationToken ct) => Task.FromResult<IReadOnlyList<MycroftQuarantineRow>>([]);
    public Task AuditAsync(Guid actorPublicId, string actionCode, string targetType, string? targetCode, string? detail, DateTime nowUtc, Guid correlationId, CancellationToken ct)
    { Audited.Add(actionCode); return Task.CompletedTask; }
}

/// <summary>Stands in for the simulated agent's controls and records what was asked.</summary>
public sealed class FakeCaptureControl : ISimulatedCaptureControl
{
    public List<bool> Pauses { get; } = [];
    public Task SetAgentPausedAsync(bool paused, CancellationToken ct) { Pauses.Add(paused); return Task.CompletedTask; }
    public Task AdvanceAsync(CancellationToken ct) => Task.CompletedTask;
}
