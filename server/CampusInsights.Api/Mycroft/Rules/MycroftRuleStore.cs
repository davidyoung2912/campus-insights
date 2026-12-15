using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Findings;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>The planner's and evaluator's view of the database (plan 5.1): the registry of active rules, the events waiting to be planned, the evaluation queue and the runtime settings.</summary>
public interface IMycroftRuleStore
{
    Task<IReadOnlyList<RuleVersionInfo>> ActiveVersionsAsync(CancellationToken ct);
    Task<IReadOnlyList<RuleDependency>> DependenciesAsync(CancellationToken ct);
    Task<IReadOnlyDictionary<string, string>> SettingsAsync(CancellationToken ct);
    /// <summary>Claims events that are pending (or were claimed by a stage that stopped), counting the attempt; an event claimed too many times is set aside as POISON.</summary>
    Task<IReadOnlyList<PendingEvent>> ClaimPendingEventsAsync(string holder, DateTime nowUtc, int max, CancellationToken ct);
    Task CompleteEventsAsync(IReadOnlyList<long> processingKeys, string statusCode, DateTime nowUtc, CancellationToken ct);
    Task ReleaseEventsAsync(IReadOnlyList<long> processingKeys, string error, CancellationToken ct);
    /// <summary>Queues the evaluations; one already queued with the same signature is kept and counts the extra event. Returns how many new ones were queued.</summary>
    Task<int> EnqueueAsync(IReadOnlyList<PlannedEvaluation> evaluations, DateTime nowUtc, CancellationToken ct);
    /// <summary>When each rule version last had a full scan queued.</summary>
    Task<IReadOnlyDictionary<long, DateTime>> LastScanTimesAsync(CancellationToken ct);
    Task<IReadOnlyList<QueueItem>> ClaimDueAsync(string holder, DateTime nowUtc, int max, CancellationToken ct);
    Task CompleteQueueAsync(long queueKey, DateTime nowUtc, CancellationToken ct);
    Task FailQueueAsync(long queueKey, string error, int maxAttempts, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records that every rule is to be baselined afresh: a baseline run counts only if it completed after this time (plan 6.6, the Re-baseline button).</summary>
    Task SetRebaselineAtAsync(DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperMycroftRuleStore(IDbConnectionFactory db) : IMycroftRuleStore, IRuleSourceReader
{
    public const int MaxEventAttempts = 5;
    public static readonly TimeSpan StaleClaim = TimeSpan.FromMinutes(5);

    public async Task<IReadOnlyList<RuleVersionInfo>> ActiveVersionsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<RuleVersionInfo>(new CommandDefinition("""
            SELECT v.MonitorRuleVersionKey AS VersionKey, r.RuleCode, r.RuleName, r.FamilyCode, v.VersionNumber, v.EvaluatorCode, v.EvaluationModeCode AS ModeCode, v.TrustPolicyCode,
                   v.ParametersJson, v.AudiencePolicyJson
            FROM mycroft.MonitorRuleVersion v JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey
            WHERE r.StateCode = N'ACTIVE' AND v.StateCode = N'ACTIVE' AND v.VersionNumber = r.CurrentVersionNumber
            ORDER BY r.RuleCode
            """, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<RuleDependency>> DependenciesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<RuleDependency>(new CommandDefinition("""
            SELECT v.MonitorRuleVersionKey AS VersionKey, s.SourceCode, d.ColumnName
            FROM mycroft.MonitorRuleDependency d
            JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = d.MonitorRuleKey
            JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleKey = r.MonitorRuleKey AND v.VersionNumber = r.CurrentVersionNumber
            JOIN mycroft.Source s ON s.SourceKey = d.SourceKey
            """, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyDictionary<string, string>> SettingsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(string SettingCode, string ValueText)>(new CommandDefinition("SELECT SettingCode, ValueText FROM mycroft.Setting", cancellationToken: ct));
        return rows.ToDictionary(r => r.SettingCode, r => r.ValueText, StringComparer.Ordinal);
    }

    public async Task<IReadOnlyList<PendingEvent>> ClaimPendingEventsAsync(string holder, DateTime nowUtc, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { holder, now = nowUtc, stale = nowUtc - StaleClaim, max, maxAttempts = MaxEventAttempts };
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE mycroft.EventProcessing SET StatusCode = N'POISON', LastErrorText = N'Claimed too many times without being planned.'
            WHERE StatusCode = N'CLAIMED' AND ClaimedAtUtc < @stale AND AttemptCount >= @maxAttempts
            """, args, cancellationToken: ct));
        var keys = (await c.QueryAsync<long>(new CommandDefinition("""
            ;WITH c AS (
                SELECT TOP (@max) ep.EventProcessingKey, ep.StatusCode, ep.ClaimedBy, ep.ClaimedAtUtc, ep.AttemptCount
                FROM mycroft.EventProcessing ep WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE ep.StatusCode = N'PENDING' OR (ep.StatusCode = N'CLAIMED' AND ep.ClaimedAtUtc < @stale AND ep.AttemptCount < @maxAttempts)
                ORDER BY ep.EventInboxKey)
            UPDATE c SET StatusCode = N'CLAIMED', ClaimedBy = @holder, ClaimedAtUtc = @now, AttemptCount = AttemptCount + 1
            OUTPUT inserted.EventProcessingKey
            """, args, cancellationToken: ct))).ToList();
        if (keys.Count == 0) return [];
        return (await c.QueryAsync<PendingEvent>(new CommandDefinition("""
            SELECT p.EventProcessingKey, e.EventInboxKey, COALESCE(s.SourceCode, N'') AS SourceCode, e.EventCategoryCode AS CategoryCode, e.OperationCode, e.ChangedColumns, e.EntityType, e.EntityCode,
                   e.EntityPublicId, e.PropertyKey
            FROM mycroft.EventProcessing p JOIN mycroft.EventInbox e ON e.EventInboxKey = p.EventInboxKey LEFT JOIN mycroft.Source s ON s.SourceKey = e.SourceKey
            WHERE p.EventProcessingKey IN @keys ORDER BY e.EventInboxKey
            """, new { keys }, cancellationToken: ct))).ToList();
    }

    public async Task CompleteEventsAsync(IReadOnlyList<long> processingKeys, string statusCode, DateTime nowUtc, CancellationToken ct)
    {
        if (processingKeys.Count == 0) return;
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.EventProcessing SET StatusCode = @statusCode, ProcessedAtUtc = @nowUtc, LastErrorText = NULL WHERE EventProcessingKey IN @processingKeys",
            new { statusCode, nowUtc, processingKeys }, cancellationToken: ct));
    }

    public async Task ReleaseEventsAsync(IReadOnlyList<long> processingKeys, string error, CancellationToken ct)
    {
        if (processingKeys.Count == 0) return;
        await using var c = await db.OpenAsync(ct);
        var text = error.Length <= 300 ? error : error[..300];
        await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.EventProcessing SET StatusCode = N'PENDING', ClaimedBy = NULL, LastErrorText = @text WHERE EventProcessingKey IN @processingKeys AND StatusCode = N'CLAIMED'",
            new { text, processingKeys }, cancellationToken: ct));
    }

    public async Task<int> EnqueueAsync(IReadOnlyList<PlannedEvaluation> evaluations, DateTime nowUtc, CancellationToken ct)
    {
        if (evaluations.Count == 0) return 0;
        await using var c = await db.OpenAsync(ct);
        var added = 0;
        foreach (var e in evaluations)
        {
            var args = new { e.VersionKey, e.EntityType, e.EntityKey, e.PropertyKey, e.GrainCode, e.DedupeSignature, e.NotBeforeUtc, now = nowUtc };
            var bumped = await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.EvaluationQueue SET SourceEventCount = SourceEventCount + 1 WHERE DedupeSignature = @DedupeSignature AND StatusCode = N'QUEUED'", args, cancellationToken: ct));
            if (bumped > 0) continue;
            try
            {
                added += await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.EvaluationQueue(MonitorRuleVersionKey, EntityType, EntityCode, PropertyKey, GrainCode, DedupeSignature, NotBeforeUtc, EnqueuedAtUtc)
                    VALUES(@VersionKey, @EntityType, @EntityKey, @PropertyKey, @GrainCode, @DedupeSignature, @NotBeforeUtc, @now)
                    """, args, cancellationToken: ct));
            }
            catch (SqlException ex) when (ex.Number is 2601 or 2627) { /* another instance queued it first: the same evaluation */ }
        }
        return added;
    }

    private sealed class ScanRow { public long VersionKey { get; set; } public DateTime LastUtc { get; set; } }

    public async Task<IReadOnlyDictionary<long, DateTime>> LastScanTimesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<ScanRow>(new CommandDefinition(
            "SELECT MonitorRuleVersionKey AS VersionKey, MAX(EnqueuedAtUtc) AS LastUtc FROM mycroft.EvaluationQueue WHERE GrainCode = N'RULE' GROUP BY MonitorRuleVersionKey", cancellationToken: ct));
        return rows.ToDictionary(r => r.VersionKey, r => DateTime.SpecifyKind(r.LastUtc, DateTimeKind.Utc));
    }

    public async Task<IReadOnlyList<QueueItem>> ClaimDueAsync(string holder, DateTime nowUtc, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { holder, now = nowUtc, stale = nowUtc - StaleClaim, max };
        // A stage that stopped mid-evaluation leaves a claimed item: put it back, unless the same evaluation has been queued again since.
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE q SET StatusCode = CASE WHEN EXISTS(SELECT 1 FROM mycroft.EvaluationQueue o WHERE o.DedupeSignature = q.DedupeSignature AND o.StatusCode = N'QUEUED') THEN N'DONE' ELSE N'QUEUED' END,
                         ClaimedBy = NULL, LastErrorText = N'Abandoned by a stopped worker.'
            FROM mycroft.EvaluationQueue q WHERE q.StatusCode = N'CLAIMED' AND q.ClaimedAtUtc < @stale
            """, args, cancellationToken: ct));
        return (await c.QueryAsync<QueueItem>(new CommandDefinition("""
            ;WITH c AS (
                SELECT TOP (@max) q.EvaluationQueueKey, q.MonitorRuleVersionKey, q.EntityType, q.EntityCode, q.PropertyKey, q.StatusCode, q.ClaimedBy, q.ClaimedAtUtc, q.AttemptCount
                FROM mycroft.EvaluationQueue q WITH (UPDLOCK, READPAST, ROWLOCK)
                WHERE q.StatusCode = N'QUEUED' AND q.NotBeforeUtc <= @now
                ORDER BY q.NotBeforeUtc, q.EvaluationQueueKey)
            UPDATE c SET StatusCode = N'CLAIMED', ClaimedBy = @holder, ClaimedAtUtc = @now, AttemptCount = AttemptCount + 1
            OUTPUT inserted.EvaluationQueueKey AS QueueKey, inserted.MonitorRuleVersionKey AS VersionKey, inserted.EntityType, inserted.EntityCode AS EntityKey, inserted.PropertyKey, inserted.AttemptCount
            """, args, cancellationToken: ct))).ToList();
    }

    public async Task CompleteQueueAsync(long queueKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.EvaluationQueue SET StatusCode = N'DONE', CompletedAtUtc = @nowUtc, LastErrorText = NULL WHERE EvaluationQueueKey = @queueKey", new { queueKey, nowUtc }, cancellationToken: ct));
    }

    public const string RebaselineSetting = "Baseline.ResetAtUtc";

    public async Task SetRebaselineAtAsync(DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            MERGE mycroft.Setting AS t USING (SELECT @code AS SettingCode) s ON t.SettingCode = s.SettingCode
            WHEN MATCHED THEN UPDATE SET ValueText = @value, UpdatedAtUtc = @nowUtc
            WHEN NOT MATCHED THEN INSERT(SettingCode, ValueText, ValueTypeCode, DescriptionText, UpdatedAtUtc)
                VALUES(@code, @value, N'TEXT', N'When the administrator last asked for a fresh baseline: a baseline run counts only if it finished after this time.', @nowUtc);
            """, new { code = RebaselineSetting, value = nowUtc.ToString("yyyy-MM-dd HH:mm:ss.fff", System.Globalization.CultureInfo.InvariantCulture), nowUtc }, cancellationToken: ct));
    }

    public async Task FailQueueAsync(long queueKey, string error, int maxAttempts, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var text = error.Length <= 300 ? error : error[..300];
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE q SET LastErrorText = @text, CompletedAtUtc = @nowUtc, ClaimedBy = NULL, NotBeforeUtc = DATEADD(SECOND, 5 * q.AttemptCount, @nowUtc),
                StatusCode = CASE WHEN q.AttemptCount >= @maxAttempts THEN N'POISON'
                                  WHEN EXISTS(SELECT 1 FROM mycroft.EvaluationQueue o WHERE o.DedupeSignature = q.DedupeSignature AND o.StatusCode = N'QUEUED') THEN N'DONE'
                                  ELSE N'QUEUED' END
            FROM mycroft.EvaluationQueue q WHERE q.EvaluationQueueKey = @queueKey
            """, new { queueKey, text, nowUtc, maxAttempts }, cancellationToken: ct));
    }

    // --- Reads for the evaluators -------------------------------------------------------------------------------------------------------------------------------------------

    public async Task<IReadOnlyList<ApplicationStageRow>> OpenApplicationsAsync(string? applicationCode, IReadOnlyList<string> stages, IReadOnlyList<string> excludedStatuses, CancellationToken ct)
    {
        if (stages.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ApplicationStageRow>(new CommandDefinition("""
            SELECT a.ApplicationCode, a.PropertyKey, a.CurrentStageCode AS StageCode, a.ApplicationStatusCode AS StatusCode, x.StageEnteredUtc
            FROM dw.FactApplication a
            OUTER APPLY (SELECT MAX(se.EventAtUtc) AS StageEnteredUtc
                         FROM dw.FactApplicationStageEvent se JOIN dw.DimLeaseStage st ON st.LeaseStageKey = se.LeaseStageKey
                         WHERE se.ApplicationKey = a.ApplicationKey AND st.StageCode = a.CurrentStageCode) x
            WHERE a.CurrentStageCode IN @stages AND a.ApplicationStatusCode NOT IN @excludedStatuses AND (@applicationCode IS NULL OR a.ApplicationCode = @applicationCode)
            """, new { applicationCode, stages, excludedStatuses }, cancellationToken: ct)))
            .Select(r => r with { StageEnteredUtc = r.StageEnteredUtc is { } t ? DateTime.SpecifyKind(t, DateTimeKind.Utc) : null }).ToList();
    }

    private sealed class PaceRow
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public string TermCode { get; set; } = "";
        public DateTime SnapshotDate { get; set; }
        public int DaysBeforeTermStart { get; set; }
        public int TargetBeds { get; set; }
        public int NetLeasedBeds { get; set; }
        public int? PriorNetLeasedBeds { get; set; }
        public int? PriorTargetBeds { get; set; }
        public int Rank { get; set; }
    }

    public async Task<IReadOnlyList<PaceSnapshotRow>> PaceSnapshotsAsync(DateOnly today, int maxRank, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<PaceRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, r.PropertyKey, r.TermCode, r.SnapshotDate, r.DaysBeforeTermStart, r.TargetBeds, r.NetLeasedBeds,
                   r.PriorNetLeasedBeds, r.PriorTargetBeds, CAST(r.SnapshotRank AS INT) AS Rank
            FROM sem.fnPaceRecent(@asOf) r JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey
            WHERE p.IsActive = 1 AND r.SnapshotRank <= @maxRank
            ORDER BY p.PropertyCode, r.SnapshotRank
            """, new { asOf = today.ToDateTime(TimeOnly.MinValue), maxRank }, cancellationToken: ct));
        return rows.Select(r => new PaceSnapshotRow(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.PropertyKey, r.TermCode, DateOnly.FromDateTime(r.SnapshotDate), r.DaysBeforeTermStart, r.TargetBeds,
            r.NetLeasedBeds, r.PriorNetLeasedBeds, r.PriorTargetBeds, r.Rank)).ToList();
    }

    private sealed class StageRow
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public int EligibleProspects { get; set; }
        public int ProspectsWithApplication { get; set; }
        public int EligibleApplications { get; set; }
        public int ApplicationsWithLease { get; set; }
    }

    public async Task<IReadOnlyList<StageFunnelRow>> StageFunnelAsync(DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var asOf = today.ToDateTime(TimeOnly.MinValue);
        var rows = await c.QueryAsync<StageRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, x.PropertyKey, x.EligibleProspects, x.ProspectsWithApplication, x.EligibleApplications, x.ApplicationsWithLease
            FROM sem.fnLeasingFunnel(@fromDate, @asOf, @asOf, @leadWindow, @appWindow) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
            WHERE p.IsActive = 1 ORDER BY p.PropertyCode
            """, new { fromDate = asOf.AddDays(-LeasingParameters.DefaultCohortDays), asOf, leadWindow = LeasingParameters.LeadToApplicationWindowDays, appWindow = LeasingParameters.ApplicationToLeaseWindowDays },
            cancellationToken: ct));
        return rows.Select(r => new StageFunnelRow(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.PropertyKey, r.EligibleProspects, r.ProspectsWithApplication, r.EligibleApplications, r.ApplicationsWithLease)).ToList();
    }

    private sealed class TurnRow
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public string StageCode { get; set; } = "";
        public DateOnly MoveInDate { get; set; }
        public int FailedInspections { get; set; }
        public bool HasVendor { get; set; }
    }

    public async Task<IReadOnlyList<TurnSourceRow>> TurnBoardAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<TurnRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, p.PropertyKey, i.StageCode, i.MoveInDate, i.FailedInspections, CAST(CASE WHEN i.VendorKey IS NULL THEN 0 ELSE 1 END AS BIT) AS HasVendor
            FROM app.TurnBoardItem i JOIN dw.DimProperty p ON p.PropertyKey = i.PropertyKey
            WHERE p.IsActive = 1 ORDER BY p.PropertyCode
            """, cancellationToken: ct));
        return rows.Select(r => new TurnSourceRow(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.PropertyKey, r.StageCode, r.MoveInDate, r.FailedInspections, r.HasVendor)).ToList();
    }

    private sealed class BacklogRowDto
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public string PriorityCode { get; set; } = "";
        public int OpenCount { get; set; }
        public int Age31Plus { get; set; }
        public int OnHoldCount { get; set; }
    }

    private sealed class PeerRowDto
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public Guid RegionPublicId { get; set; }
        public string RegionName { get; set; } = "";
        public int? RentableBeds { get; set; }
        public int? LeasedBeds { get; set; }
    }

    public async Task<IReadOnlyList<PeerSourceRow>> PeerOccupancyAsync(DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<PeerRowDto>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, p.PropertyKey, r.PublicId AS RegionPublicId, r.RegionName,
                   CAST(i.RentableBeds AS INT) AS RentableBeds, CAST(i.LeasedBeds AS INT) AS LeasedBeds
            FROM dw.DimProperty p JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
            LEFT JOIN sem.fnOccupancyInventoryAsOf(@today) i ON i.PropertyKey = p.PropertyKey
            WHERE p.IsActive = 1 ORDER BY p.PropertyCode
            """, new { today }, cancellationToken: ct));
        return rows.Select(r => new PeerSourceRow(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.PropertyKey, r.RegionPublicId, r.RegionName, r.RentableBeds, r.LeasedBeds)).ToList();
    }

    public async Task<IReadOnlyList<BacklogSourceRow>> BacklogAsync(DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<BacklogRowDto>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, p.PropertyKey, b.PriorityCode, CAST(b.OpenCount AS INT) AS OpenCount, CAST(b.Age31Plus AS INT) AS Age31Plus, CAST(b.OnHoldCount AS INT) AS OnHoldCount
            FROM dw.DimProperty p JOIN sem.fnWorkOrderBacklog(@today, @critical, @high, @medium, @low) b ON b.PropertyKey = p.PropertyKey
            WHERE p.IsActive = 1 ORDER BY p.PropertyCode, b.PriorityCode
            """, new { today, critical = FacilitiesParameters.CriticalSlaDays, high = FacilitiesParameters.HighSlaDays, medium = FacilitiesParameters.MediumSlaDays, low = FacilitiesParameters.LowSlaDays }, cancellationToken: ct));
        return rows.Select(r => new BacklogSourceRow(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.PropertyKey, r.PriorityCode, r.OpenCount, r.Age31Plus, r.OnHoldCount)).ToList();
    }

    private sealed class CrewReworkRowDto
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public int Reviewed { get; set; }
        public int Reworked { get; set; }
    }

    public async Task<IReadOnlyList<CrewReworkSourceRow>> CrewReworkAsync(DateOnly today, CancellationToken ct)
    {
        // A job is reviewed once it has any decision; it counts as sent back when any of its decisions is REWORK. Window: decisions up to the end of the as-of day, 90 days back.
        await using var c = await db.OpenAsync(ct);
        var until = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var since = until.AddDays(-CrewPerformanceParameters.WindowDays);
        var rows = await c.QueryAsync<CrewReworkRowDto>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, p.PropertyKey,
                   COUNT(*) AS Reviewed, SUM(CASE WHEN x.Reworks > 0 THEN 1 ELSE 0 END) AS Reworked
            FROM (SELECT j.CrewJobKey, j.WorkOrderKey,
                         (SELECT COUNT(*) FROM app.CrewJobReview r2 WHERE r2.CrewJobKey = j.CrewJobKey AND r2.DecisionCode = N'REWORK') AS Reworks
                  FROM app.CrewJob j
                  WHERE EXISTS (SELECT 1 FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey AND r.ReviewedAtUtc >= @since AND r.ReviewedAtUtc < @until)) x
            JOIN dw.FactWorkOrder w ON w.WorkOrderKey = x.WorkOrderKey
            JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
            WHERE p.IsActive = 1
            GROUP BY p.PublicId, p.PropertyCode, p.PropertyName, p.PropertyKey ORDER BY p.PropertyCode
            """, new { since, until }, cancellationToken: ct));
        return rows.Select(r => new CrewReworkSourceRow(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.PropertyKey, r.Reviewed, r.Reworked)).ToList();
    }

    private sealed class CrewJobDto
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public string StatusCode { get; set; } = "";
        public DateTime OfferedAtUtc { get; set; }
        public DateTime? DecidedAtUtc { get; set; }
        public DateTime WindowDate { get; set; }
        public string? VisitStatusCode { get; set; }
        public DateTime? CompletedAtUtc { get; set; }
        public int ChecklistDone { get; set; }
        public int BeforePictures { get; set; }
        public int AfterPictures { get; set; }
        public int ReworkRounds { get; set; }
        public string? LastDecision { get; set; }
    }

    private sealed class CrewDocDto { public Guid PropertyPublicId { get; set; } public DateTime ExpiryDate { get; set; } }

    public async Task<IReadOnlyList<CrewMeasureSourceRow>> CrewMeasuresAsync(DateOnly today, CancellationToken ct)
    {
        // Jobs offered in the 90 days up to the end of the as-of day, by the property of the work order; documents of the companies approved for each property. No company or worker is selected.
        await using var c = await db.OpenAsync(ct);
        var until = today.AddDays(1).ToDateTime(TimeOnly.MinValue);
        var since = until.AddDays(-CrewPerformanceParameters.WindowDays);
        var jobs = (await c.QueryAsync<CrewJobDto>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, p.PropertyKey, j.StatusCode, j.OfferedAtUtc, j.DecidedAtUtc, j.WindowDate,
                   v.StatusCode AS VisitStatusCode, v.CompletedAtUtc,
                   (SELECT COUNT(*) FROM app.CrewJobCheck k WHERE k.CrewJobKey = j.CrewJobKey) AS ChecklistDone,
                   (SELECT COUNT(*) FROM app.CrewJobEvidence e WHERE e.CrewJobKey = j.CrewJobKey AND e.SampleCode IN (N'BEFORE_WIDE', N'BEFORE_CLOSE')) AS BeforePictures,
                   (SELECT COUNT(*) FROM app.CrewJobEvidence e WHERE e.CrewJobKey = j.CrewJobKey AND e.SampleCode IN (N'AFTER_WIDE', N'AFTER_CLOSE')) AS AfterPictures,
                   (SELECT COUNT(*) FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey AND r.DecisionCode = N'REWORK') AS ReworkRounds,
                   (SELECT TOP (1) r.DecisionCode FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey ORDER BY r.ReviewedAtUtc DESC, r.CrewJobReviewKey DESC) AS LastDecision
            FROM app.CrewJob j
            JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
            JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey AND p.IsActive = 1
            LEFT JOIN app.CrewJobVisit v ON v.CrewJobKey = j.CrewJobKey
            WHERE j.OfferedAtUtc >= @since AND j.OfferedAtUtc < @until
            """, new { since, until }, cancellationToken: ct))).ToList();
        var docs = (await c.QueryAsync<CrewDocDto>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, d.ExpiryDate
            FROM app.VendorCoverage cv
            JOIN dw.DimProperty p ON p.PropertyKey = cv.PropertyKey AND p.IsActive = 1
            JOIN app.VendorDocument d ON d.OrganizationKey = cv.OrganizationKey
            WHERE cv.ApprovedUntil IS NULL OR cv.ApprovedUntil >= @day
            """, new { day = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
        var byProperty = jobs.GroupBy(j => j.PropertyPublicId).ToDictionary(g => g.Key);
        var docsBy = docs.GroupBy(d => d.PropertyPublicId).ToDictionary(g => g.Key, g => (IReadOnlyList<CrewDocumentFact>)g.Select(d => new CrewDocumentFact(Guid.Empty, "", d.ExpiryDate)).ToList());
        var props = byProperty.Keys.Concat(docsBy.Keys).Distinct().ToList();
        var identity = jobs.GroupBy(j => j.PropertyPublicId).ToDictionary(g => g.Key, g => g.First());
        var list = new List<(Guid, string, string, long, IReadOnlyList<CrewJobFact>, IReadOnlyList<CrewDocumentFact>)>();
        foreach (var id in props)
        {
            if (!identity.TryGetValue(id, out var who)) continue; // a property with documents but no job has no measure to compare except compliance; it is read only when it has jobs
            var js = byProperty[id].Select(j => new CrewJobFact(Guid.Empty, "", j.StatusCode, j.OfferedAtUtc, j.DecidedAtUtc, j.WindowDate, j.VisitStatusCode, j.CompletedAtUtc, j.ChecklistDone, j.BeforePictures, j.AfterPictures, j.ReworkRounds, j.LastDecision)).ToList();
            list.Add((id, who.PropertyCode, who.PropertyName, who.PropertyKey, js, docsBy.TryGetValue(id, out var d) ? d : []));
        }
        return CrewMeasureRule.Build(list, today, CrewFieldRules.ChecklistItems.Count);
    }

    private sealed class ExpenseRow
    {
        public Guid PropertyPublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
        public string CurrencyCode { get; set; } = "";
        public decimal BudgetAmount { get; set; }
        public decimal ActualToDate { get; set; }
        public int UnmappedLines { get; set; }
        public string? PeriodStatus { get; set; }
    }

    public async Task<IReadOnlyList<ExpenseMonthRow>> ExpenseMonthAsync(DateOnly monthStart, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<ExpenseRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyPublicId, p.PropertyCode, p.PropertyName, x.PropertyKey, x.CurrencyCode, x.BudgetAmount, x.ActualToDate, x.UnmappedLines,
                   (SELECT TOP (1) s.PeriodStatusCode FROM dw.FinancialPeriodStatus s WHERE s.PeriodMonthStartDate = @monthStart) AS PeriodStatus
            FROM sem.fnExpenseMonthToDate(@monthStart, @asOf) x JOIN dw.DimProperty p ON p.PropertyKey = x.PropertyKey
            WHERE p.IsActive = 1 ORDER BY p.PropertyCode
            """, new { monthStart = monthStart.ToDateTime(TimeOnly.MinValue), asOf = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return rows.Select(r => new ExpenseMonthRow(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.PropertyKey, r.CurrencyCode, r.BudgetAmount, r.ActualToDate, r.UnmappedLines, r.PeriodStatus)).ToList();
    }

    private sealed class PropertyKeyRow
    {
        public Guid PublicId { get; set; }
        public string PropertyCode { get; set; } = "";
        public string PropertyName { get; set; } = "";
        public long PropertyKey { get; set; }
    }

    public async Task<IReadOnlyList<NoiMonthSource>> NoiMonthAsync(DateOnly monthStart, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { monthStart = monthStart.ToDateTime(TimeOnly.MinValue) };
        var properties = (await c.QueryAsync<PropertyKeyRow>(new CommandDefinition("SELECT p.PublicId, p.PropertyCode, p.PropertyName, p.PropertyKey FROM dw.DimProperty p WHERE p.IsActive = 1 ORDER BY p.PropertyCode", cancellationToken: ct))).ToList();
        const string columns = """
            p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, f.MonthStartDate AS MonthStart, f.AccountCode, f.AccountName, f.NoiClassCode, f.CategoryCode, f.IsControllable, f.CurrencyCode, f.Amount
            """;
        var actuals = (await c.QueryAsync<FinanceLine>(new CommandDefinition($"""
            SELECT {columns}, CAST(NULL AS NVARCHAR(40)) AS VersionCode FROM dw.DimProperty p JOIN sem.fnFinanceActuals(@monthStart, @monthStart) f ON f.PropertyKey = p.PropertyKey WHERE p.IsActive = 1
            """, args, cancellationToken: ct))).ToList();
        var budget = (await c.QueryAsync<FinanceLine>(new CommandDefinition($"""
            SELECT {columns}, f.VersionCode FROM dw.DimProperty p JOIN sem.fnFinanceBudget(@monthStart, @monthStart) f ON f.PropertyKey = p.PropertyKey WHERE p.IsActive = 1
            """, args, cancellationToken: ct))).ToList();
        var status = await c.QueryFirstOrDefaultAsync<string?>(new CommandDefinition("SELECT TOP (1) s.PeriodStatusCode FROM dw.FinancialPeriodStatus s WHERE s.PeriodMonthStartDate = @monthStart", args, cancellationToken: ct));
        return properties.Select(p => new NoiMonthSource(p.PublicId, p.PropertyCode, p.PropertyName, p.PropertyKey, status,
                actuals.Where(l => l.PropertyId == p.PublicId).ToList(), budget.Where(l => l.PropertyId == p.PublicId).ToList()))
            .Where(r => r.Actuals.Count > 0 && r.Budget.Count > 0).ToList();
    }

    public async Task<IReadOnlyList<DatasetFreshnessRow>> DatasetStatesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(string DatasetCode, string StatusCode, DateTime LastRefreshAtUtc, DateTime? NextExpectedAtUtc)>(new CommandDefinition(
            "SELECT DatasetCode, DataStatusCode AS StatusCode, LastRefreshAtUtc, NextExpectedAtUtc FROM ops.DatasetRefresh ORDER BY DatasetCode", cancellationToken: ct));
        return rows.Select(r => new DatasetFreshnessRow(r.DatasetCode, r.StatusCode, DateTime.SpecifyKind(r.LastRefreshAtUtc, DateTimeKind.Utc),
            r.NextExpectedAtUtc is { } n ? DateTime.SpecifyKind(n, DateTimeKind.Utc) : null)).ToList();
    }

    private sealed class WorkOrderRow
    {
        public Guid PublicId { get; set; }
        public string WorkOrderCode { get; set; } = "";
        public long PropertyKey { get; set; }
        public string PriorityCode { get; set; } = "";
        public string StatusCode { get; set; } = "";
        public DateTime OpenedDate { get; set; }
    }

    public async Task<IReadOnlyList<OpenWorkOrderRow>> OpenWorkOrdersAsync(Guid? publicId, IReadOnlyList<string> priorities, IReadOnlyList<string> statuses, CancellationToken ct)
    {
        if (priorities.Count == 0 || statuses.Count == 0) return [];
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<WorkOrderRow>(new CommandDefinition("""
            SELECT w.PublicId, w.WorkOrderCode, w.PropertyKey, w.PriorityCode, w.StatusCode, d.DateValue AS OpenedDate
            FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey
            WHERE w.PriorityCode IN @priorities AND w.StatusCode IN @statuses AND (@publicId IS NULL OR w.PublicId = @publicId)
            """, new { publicId, priorities, statuses }, cancellationToken: ct));
        return rows.Select(r => new OpenWorkOrderRow(r.PublicId, r.WorkOrderCode, r.PropertyKey, r.PriorityCode, r.StatusCode, DateOnly.FromDateTime(r.OpenedDate))).ToList();
    }
}
