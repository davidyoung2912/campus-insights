using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Live;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Tests;

public sealed class TestClock(DateTime now) : IClock
{
    public DateTime Now { get; set; } = now;
    public DateTime UtcNow => Now;
}

/// <summary>An evaluator that returns what the test says is breaching, and remembers what it was asked.</summary>
public sealed class FakeEvaluator(string entityType = "Application", string metric = "APPLICATION_STAGE_AGE_HOURS", string permission = "LEASING.READ") : IRuleEvaluator
{
    public string EvaluatorCode => "FAKE";
    public string EntityType => entityType;
    public string MetricCode => metric;
    public string RequiredPermission => permission;
    public bool ScansOnSchedule => true;
    public List<Observation> Breaches { get; } = [];
    public List<string?> Requests { get; } = [];

    public Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct)
    {
        Requests.Add(request.EntityKey);
        return Task.FromResult<IReadOnlyList<Observation>>(Breaches.Where(b => request.EntityKey is null || b.EntityKey == request.EntityKey).ToList());
    }
}

public sealed class FakeFinding
{
    public long Key { get; set; }
    public Guid Id { get; } = Guid.NewGuid();
    public string Signature { get; set; } = "";
    public string State { get; set; } = "";
    public string Severity { get; set; } = "";
    public string Title { get; set; } = "";
    public string? QualifiedReason { get; set; }
    public int Clear { get; set; }
    public int Occurrence { get; set; } = 1;
    public long? Parent { get; set; }
    public DateTime? RecoveredAt { get; set; }
    public List<EvidenceItem> Evidence { get; } = [];
    public List<string> History { get; } = [];
    public HashSet<long> Audience { get; } = [];
}

/// <summary>The findings store in memory, doing what the SQL does: one live finding per signature, evidence and history appended, audience added once, only the newly added told.</summary>
public sealed class FakeFindingStore : IMycroftFindingStore
{
    public List<FakeFinding> Findings { get; } = [];
    public bool Baselined { get; set; }
    public Dictionary<string, string> Datasets { get; } = new() { ["LEASING_FUNNEL"] = "CURRENT", ["FACILITIES"] = "CURRENT" };
    public Dictionary<string, string[]> MetricDatasets { get; } = new() { ["APPLICATION_STAGE_AGE_HOURS"] = ["LEASING_FUNNEL"], ["WORK_ORDER_OPEN_AGE_DAYS"] = ["FACILITIES"] };
    public List<AudienceCandidate> Candidates { get; } = [];
    public List<string> LastPermissions { get; private set; } = [];
    public long? LastProperty { get; private set; }
    public int CandidateLookups { get; private set; }
    public int Notifications { get; private set; }
    public sealed record FakeRun(long Key, string Outcome, bool Baseline);
    public List<FakeRun> Runs { get; } = [];
    private long _next = 1;
    private long _run = 100;

    public Task<IReadOnlyList<LiveFinding>> LiveInScopeAsync(string prefix, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<LiveFinding>>(Findings.Where(f => f.Signature.StartsWith(prefix, StringComparison.Ordinal) && FindingStates.Live.Contains(f.State))
            .Select(f => new LiveFinding(f.Key, f.Signature, f.State, f.Severity, f.Clear, f.Occurrence)).ToList());

    public Task<(long Key, int OccurrenceCount)?> RecentRecoveryAsync(string signature, DateTime sinceUtc, CancellationToken ct)
    {
        var f = Findings.Where(x => x.Signature == signature && x.State == FindingStates.Recovered && x.RecoveredAt >= sinceUtc && Findings.All(c => c.Parent != x.Key)).OrderByDescending(x => x.RecoveredAt).FirstOrDefault();
        return Task.FromResult<(long, int)?>(f is null ? null : (f.Key, f.Occurrence));
    }

    public Task<IReadOnlyList<string>> MetricDatasetsAsync(string metricCode, CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>(MetricDatasets.GetValueOrDefault(metricCode) ?? []);
    public Task<IReadOnlyList<DatasetState>> DatasetStatesAsync(string metricCode, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<DatasetState>>((MetricDatasets.GetValueOrDefault(metricCode) ?? []).Where(Datasets.ContainsKey).Select(d => new DatasetState(d, Datasets[d])).ToList());

    public Task<bool> IsBaselinedAsync(long versionKey, CancellationToken ct) => Task.FromResult(Baselined);
    public Task<long> BeginRunAsync(long versionKey, long? queueKey, DateTime startedUtc, bool isBaselineRun, CancellationToken ct) { Runs.Add(new FakeRun(++_run, "", isBaselineRun)); return Task.FromResult(_run); }
    public Task CompleteRunAsync(long runKey, string outcome, string? dataStatus, long? findingKey, DateTime completedUtc, int durationMs, string? error, CancellationToken ct)
    {
        var i = Runs.FindIndex(r => r.Key == runKey);
        Runs[i] = Runs[i] with { Outcome = outcome };
        if (outcome == "BASELINED") Baselined = true;
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<AudienceCandidate>> AudienceCandidatesAsync(long? propertyKey, IReadOnlyList<string> roles, IReadOnlyList<string> permissions, DateTime nowUtc, CancellationToken ct)
    {
        CandidateLookups++; LastProperty = propertyKey; LastPermissions = permissions.ToList();
        return Task.FromResult<IReadOnlyList<AudienceCandidate>>(Candidates.Where(c => roles.Contains(c.RoleCode)).ToList());
    }

    public Task<FindingApplied> ApplyAsync(FindingChange ch, CancellationToken ct)
    {
        FakeFinding f;
        if (ch.Step is FindingStep.Open or FindingStep.Reopen)
        {
            if (Findings.Any(x => x.Signature == ch.Signature && FindingStates.Live.Contains(x.State))) throw new InvalidOperationException("A live finding already has this signature.");
            f = new FakeFinding { Key = _next++, Signature = ch.Signature, Parent = ch.ParentFindingKey, Occurrence = ch.OccurrenceCount };
            Findings.Add(f);
        }
        else f = Findings.Single(x => x.Key == ch.FindingKey);
        if (ch.Step is not FindingStep.Touch)
        {
            f.State = ch.StateCode; f.Severity = ch.SeverityCode; f.Clear = ch.ClearObservations; f.QualifiedReason = ch.StateCode == FindingStates.Qualified ? ch.QualifiedReason ?? f.QualifiedReason : null;
            if (ch.Title != "") f.Title = ch.Title;
            if (ch.StateCode == FindingStates.Recovered) f.RecoveredAt = ch.NowUtc;
            f.History.Add($"{ch.FromStateCode ?? "-"}>{ch.StateCode}:{ch.ReasonCode}");
        }
        f.Evidence.AddRange(ch.Evidence);
        var notified = 0;
        foreach (var m in ch.Audience)
            if (f.Audience.Add(m.UserKey) && ch.Notify) { notified++; Notifications++; }
        return Task.FromResult(new FindingApplied(f.Id, f.Key, notified));
    }
}

/// <summary>The findings reader for the API tests: rows by person, as the audience table and the scope function would return them.</summary>
/// <summary>The change feed for the API tests: rows by person key, with the person's public id as the real store joins it.</summary>
public sealed class FakeChangeStore : IMycroftChangeStore
{
    public List<(long UserKey, ChangeRow Row)> Rows { get; } = [];
    private long next;

    public void Add(long userKey, Guid userId, string kind, Guid? findingId) =>
        Rows.Add((userKey, new ChangeRow { Key = ++next, UserId = userId, Kind = kind, FindingId = findingId, CreatedAtUtc = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc) }));

    public Task<long> HeadAsync(CancellationToken ct) => Task.FromResult(Rows.Count == 0 ? 0L : Rows.Max(r => r.Row.Key));

    public Task<IReadOnlyList<ChangeRow>> AfterAsync(long afterKey, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChangeRow>>(Rows.Where(r => r.Row.Key > afterKey).OrderBy(r => r.Row.Key).Take(limit).Select(r => r.Row).ToList());

    public Task<IReadOnlyList<ChangeRow>> ForUserAsync(long userKey, long afterKey, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ChangeRow>>(Rows.Where(r => r.UserKey == userKey && r.Row.Key > afterKey).OrderBy(r => r.Row.Key).Take(limit).Select(r => r.Row).ToList());
}

public sealed class FakeFindingReader : IMycroftFindingReader
{
    public static readonly Guid LeasingId = Guid.Parse("f0000000-0000-0000-0000-000000000001");
    public static readonly Guid WorkOrderId = Guid.Parse("f0000000-0000-0000-0000-000000000002");
    public static readonly Guid PropertyId = Guid.Parse("a0000000-0000-0000-0000-0000000000a1");

    public Dictionary<long, List<MycroftFindingRow>> ByUser { get; } = [];
    public List<(long User, Guid Id)> Acknowledged { get; } = [];

    public static MycroftFindingRow Row(Guid id, string rule, string evaluator, string severity = "HIGH", string state = "ACTIVE", string cls = "OWNER") => new()
    {
        Id = id, RuleCode = rule, RuleName = rule == "OPS-001" ? "Critical work order aging" : "Application stage aging", EvaluatorCode = evaluator, Title = "A finding", Summary = "A reading.",
        Severity = severity, State = state, PropertyId = PropertyId, PropertyCode = "P-001", PropertyName = "Test Hall", EntityType = rule == "OPS-001" ? "WorkOrder" : "Application",
        EntityCode = rule == "OPS-001" ? "WO-1" : "APP-1", OpenedAtUtc = new DateTime(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc), LastEvaluatedAtUtc = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc),
        OccurrenceCount = 1, AudienceClass = cls, AudienceCount = 2, DeliveredCount = 2, AcknowledgedCount = 0,
    };

    public Task<IReadOnlyList<MycroftFindingRow>> ListForUserAsync(long userKey, DateTime nowUtc, string scope, string? severity, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftFindingRow>>((ByUser.GetValueOrDefault(userKey) ?? []).Where(r => severity is null || r.Severity == severity).Take(limit).ToList());

    public List<ChartMarkerRow> ChartRows { get; } = [];
    public (string Metric, Guid? Property)? LastChartQuery { get; private set; }

    public Task<IReadOnlyList<ChartMarkerRow>> ChartMarkersAsync(long userKey, DateTime nowUtc, string metricCode, Guid? propertyId, int limit, CancellationToken ct)
    {
        LastChartQuery = (metricCode, propertyId);
        return Task.FromResult<IReadOnlyList<ChartMarkerRow>>(ChartRows.Take(limit).ToList());
    }

    public Task<MycroftFindingRow?> FindForUserAsync(long userKey, DateTime nowUtc, Guid findingId, CancellationToken ct) =>
        Task.FromResult((ByUser.GetValueOrDefault(userKey) ?? []).FirstOrDefault(r => r.Id == findingId));

    public Task<IReadOnlyList<MycroftEvidence>> EvidenceAsync(Guid findingId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftEvidence>>([new MycroftEvidence(1, "WORK_ORDER_OPEN_AGE_DAYS", 1, "Days open", 5m, 4m, null, null, null, "DAYS", null, new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc), "CURRENT", "COMPLETE", null)]);

    public Task<IReadOnlyList<MycroftFindingHistoryItem>> HistoryAsync(Guid findingId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftFindingHistoryItem>>([new MycroftFindingHistoryItem(null, "ACTIVE", "HIGH", "BREACH_DETECTED", new DateTime(2026, 12, 14, 8, 0, 0, DateTimeKind.Utc))]);

    public Task<AcknowledgeResult?> AcknowledgeAsync(long userKey, Guid findingId, DateTime nowUtc, CancellationToken ct)
    {
        var row = (ByUser.GetValueOrDefault(userKey) ?? []).FirstOrDefault(r => r.Id == findingId);
        if (row is null) return Task.FromResult<AcknowledgeResult?>(null);
        var already = Acknowledged.Contains((userKey, findingId));
        if (!already) { Acknowledged.Add((userKey, findingId)); if (row.AudienceClass is "OWNER" or "ACTION") row.State = "ACKNOWLEDGED"; }
        return Task.FromResult<AcknowledgeResult?>(new AcknowledgeResult(row.State, nowUtc, already));
    }

    // ---- M5: notes, assignment, who may be handed a finding ----
    public List<(long Author, Guid Id, string Text)> Comments { get; } = [];
    public List<(long Author, Guid Id, Guid Assignee, string? Note)> Assigned { get; } = [];
    /// <summary>The colleagues who can already see the finding (the audience apart from the reader).</summary>
    public List<MycroftPerson> Colleagues { get; } = [];

    public Task<MycroftViewer?> ViewerAsync(long userKey, Guid findingId, CancellationToken ct)
    {
        var row = (ByUser.GetValueOrDefault(userKey) ?? []).FirstOrDefault(r => r.Id == findingId);
        var cls = row?.AudienceClass ?? "INFORM";
        return Task.FromResult(row is null ? null : new MycroftViewer(cls, Acknowledged.Contains((userKey, findingId)), FindingWorkflow.CanAssign(cls)));
    }

    public Task<IReadOnlyList<MycroftFindingNote>> NotesAsync(Guid findingId, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftFindingNote>>(Comments.Where(c => c.Id == findingId).Select(c => new MycroftFindingNote("COMMENT", "A colleague", null, c.Text, new DateTime(2026, 12, 14, 10, 0, 0, DateTimeKind.Utc))).ToList());

    public Task<IReadOnlyList<MycroftPerson>> PeopleAsync(long userKey, Guid findingId, CancellationToken ct) => Task.FromResult<IReadOnlyList<MycroftPerson>>(Colleagues.ToList());

    public Task<string?> AddCommentAsync(long userKey, Guid findingId, string text, DateTime nowUtc, CancellationToken ct)
    {
        var row = (ByUser.GetValueOrDefault(userKey) ?? []).FirstOrDefault(r => r.Id == findingId);
        if (row is null) return Task.FromResult<string?>(null);
        Comments.Add((userKey, findingId, text));
        return Task.FromResult<string?>(row.State);
    }

    public Task<AssignOutcome?> AssignAsync(long userKey, Guid findingId, Guid assigneeId, string? note, DateTime nowUtc, CancellationToken ct)
    {
        var row = (ByUser.GetValueOrDefault(userKey) ?? []).FirstOrDefault(r => r.Id == findingId);
        if (row is null) return Task.FromResult<AssignOutcome?>(null);
        if (!FindingWorkflow.CanAssign(row.AudienceClass)) return Task.FromResult<AssignOutcome?>(new AssignOutcome("FORBIDDEN", row.State));
        var who = Colleagues.FirstOrDefault(p => p.UserId == assigneeId);
        if (who is null) return Task.FromResult<AssignOutcome?>(new AssignOutcome("NOT_IN_AUDIENCE", row.State));
        Assigned.Add((userKey, findingId, assigneeId, note));
        row.State = FindingWorkflow.StateAfterAssignment(row.State);
        return Task.FromResult<AssignOutcome?>(new AssignOutcome("OK", row.State, who.DisplayName));
    }

    public Task<IReadOnlyList<MycroftFindingRow>> AdminListAsync(string scope, string? severity, string? ruleCode, int limit, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<MycroftFindingRow>>(ByUser.Values.SelectMany(x => x).DistinctBy(r => r.Id).Where(r => ruleCode is null || r.RuleCode == ruleCode).Take(limit).ToList());

    public Task<IReadOnlyList<MycroftRuleRow>> RulesAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<MycroftRuleRow>>(
    [
        new MycroftRuleRow { RuleCode = "LEAS-001", RuleName = "Application stage aging", FamilyCode = "LEASING", SupportCode = "SUPPORTED", StateCode = "ACTIVE", OwnerRoleCode = "LEASING_MANAGER", BuildPart = "M3",
            VersionNumber = 1, VersionState = "ACTIVE", EvaluatorCode = StageAgingEvaluator.Code, ModeCode = "MICRO_BATCH", TrustPolicy = "QUALIFY", FindingsOpen = 2, FindingsTotal = 3 },
        new MycroftRuleRow { RuleCode = "LEAS-004", RuleName = "Leasing pace shortfall", FamilyCode = "LEASING", SupportCode = "SUPPORTED", StateCode = "DRAFT", BuildPart = "M6", VersionNumber = 1, VersionState = "DRAFT",
            EvaluatorCode = "LEAS004_PACE_SHORTFALL", ModeCode = "MICRO_BATCH", TrustPolicy = "QUALIFY" },
    ]);
}
