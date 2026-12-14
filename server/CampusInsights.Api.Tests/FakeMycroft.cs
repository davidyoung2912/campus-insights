using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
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

/// <summary>Stands in for the simulator's data access: records what was asked and answers with fixed codes, so the service and endpoints are tested without a database or the procedures.</summary>
public sealed class FakeSimulatorStore : ISimulatorStore
{
    public const string LeasingPolicy = """{"policies":[{"roles":["PROPERTY_MANAGER","LEASING_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}""";
    public const string WorkOrderPolicy = """{"policies":[{"roles":["PROPERTY_MANAGER","FACILITIES"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}""";

    public List<SimulatorRunRow> Runs { get; } = [];
    public List<string> Calls { get; } = [];
    public bool Refuse { get; set; }

    public Task<IReadOnlyList<SimulatorPropertyRow>> PropertiesAsync(string scenarioCode, DateTime nowUtc, DateOnly today, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SimulatorPropertyRow>>(scenarioCode is "STALE_FEED" or "CAPTURE_STALL" ? [] : [new SimulatorPropertyRow("P-001", "Maple Court", 6), new SimulatorPropertyRow("P-002", "Oak Hall", 0)]);
    public Task<string?> AudiencePolicyAsync(string ruleCode, CancellationToken ct) => Task.FromResult<string?>(ruleCode switch { "OPS-001" => WorkOrderPolicy, "DATA-001" or "DATA-003" => DataPolicy, _ => LeasingPolicy });
    public const string DataPolicy = """{"policies":[{"roles":["DATA_ADMIN"],"class":"OWNER","minimumSeverity":"LOW","view":"DATA_OWNER"},{"roles":["ANALYST","FINANCE"],"class":"INFORM","minimumSeverity":"MODERATE","view":"DATA_TRUST"}]}""";
    public List<(Guid Run, string Type, string Code)> Items { get; } = [];
    public Task<IReadOnlyList<SimulatorRunRow>> RunsAsync(int limit, CancellationToken ct) => Task.FromResult<IReadOnlyList<SimulatorRunRow>>(Runs.OrderByDescending(r => r.StartedAtUtc).Take(limit).ToList());
    public Task<SimulatorRunRow?> FindRunAsync(Guid runId, CancellationToken ct) => Task.FromResult(Runs.FirstOrDefault(r => r.Id == runId));
    public Task<Guid> BeginAsync(string scenarioCode, Guid actorPublicId, string parametersJson, DateTime nowUtc, CancellationToken ct)
    {
        var run = new SimulatorRunRow { Id = Guid.NewGuid(), ScenarioCode = scenarioCode, StatusCode = "RUNNING", ParametersJson = parametersJson, StartedAtUtc = nowUtc };
        Runs.Add(run);
        return Task.FromResult(run.Id);
    }
    public Task<IReadOnlyList<string>> ApplyAsync(Guid runId, string scenarioCode, string propertyCode, int count, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        Calls.Add($"apply {scenarioCode} {propertyCode} {count}");
        if (Refuse) throw ApiException.Conflict("No open application at that property can be used for this scenario.");
        Runs.Single(r => r.Id == runId).Remaining = count;
        return Task.FromResult<IReadOnlyList<string>>(Enumerable.Range(1, count).Select(i => $"APP-{i:000}").ToList());
    }
    public Task<IReadOnlyList<string>> RecoverAsync(Guid runId, string scenarioCode, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        Calls.Add($"recover {scenarioCode}");
        var run = Runs.Single(r => r.Id == runId);
        var n = run.Remaining;
        run.Remaining = 0;
        return Task.FromResult<IReadOnlyList<string>>(Enumerable.Range(1, n).Select(i => $"APP-{i:000}").ToList());
    }
    public Task AddItemAsync(Guid runId, string entityType, string entityCode, CancellationToken ct)
    {
        Calls.Add($"item {entityType} {entityCode}");
        Items.Add((runId, entityType, entityCode));
        Runs.Single(r => r.Id == runId).Remaining++;
        return Task.CompletedTask;
    }
    public Task MarkRecoveredAsync(Guid runId, DateTime nowUtc, CancellationToken ct)
    {
        Calls.Add("marked recovered");
        Runs.Single(r => r.Id == runId).Remaining = 0;
        return Task.CompletedTask;
    }
    public Task FinishAsync(Guid runId, string statusCode, string? effectText, DateTime nowUtc, CancellationToken ct)
    {
        var run = Runs.Single(r => r.Id == runId);
        run.StatusCode = statusCode; run.EffectText = effectText; run.CompletedAtUtc = nowUtc;
        return Task.CompletedTask;
    }
}

/// <summary>A fixed timeline: one row of each kind that matters to the tests.</summary>
public sealed class FakeActivityStore : IMycroftActivityStore
{
    public static readonly Guid FindingId = Guid.Parse("aaaaaaaa-1111-2222-3333-444444444444");
    public Task<IReadOnlyList<MycroftActivityItem>> BranchAsync(string kind, DateTime sinceUtc, int limit, CancellationToken ct)
    {
        var now = DateTime.UtcNow;
        IReadOnlyList<MycroftActivityItem> rows = kind switch
        {
            "FINDING" => [new MycroftActivityItem("FINDING", now.AddMinutes(-2), "Critical work order SIM-WO-000001 has been open 4 days", "New to OPENED (OPENED)", "CRITICAL", FindingId, "P-001")],
            "CAPTURE" => [new MycroftActivityItem("CAPTURE", now.AddMinutes(-3), "Change captured", "WorkOrder SIM-WO-000001 (INSERT)", null, null, "P-001")],
            _ => [],
        };
        return Task.FromResult(rows);
    }
    public Task<IReadOnlyList<MycroftFindingCount>> FindingCountsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MycroftFindingCount>>([new MycroftFindingCount("OPEN", "CRITICAL", 1)]);
    public Task<IReadOnlyList<DateTime>> CaptureTimesAsync(DateTime sinceUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<DateTime>>([DateTime.UtcNow.AddMinutes(-3), DateTime.UtcNow.AddMinutes(-4)]);
    public Task<IReadOnlyList<DateTime>> FindingChangeTimesAsync(DateTime sinceUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<DateTime>>([DateTime.UtcNow.AddMinutes(-2)]);
    public Task<int> FailedDeliveriesAsync(CancellationToken ct) => Task.FromResult(0);
}
