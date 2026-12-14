using CampusInsights.Api.Data;
using CampusInsights.Api.Mycroft.Rules;
using Dapper;

namespace CampusInsights.Api.Mycroft.Findings;

/// <summary>
/// Findings in the database (plan 6.3, 6.4, 6.7). Every write of a finding is one transaction: the finding, its evidence, its history, the audience and the bell items, so a person is never
/// told about a finding that is not there, and a finding never exists without the history that says why. Hand-written, parameterized SQL.
/// </summary>
public sealed class DapperMycroftFindingStore(IDbConnectionFactory db) : IMycroftFindingStore
{
    public const string NotificationType = "MYCROFT_FINDING";

    public async Task<IReadOnlyList<LiveFinding>> LiveInScopeAsync(string signaturePrefix, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LiveFinding>(new CommandDefinition("""
            SELECT FindingKey, DedupeSignature AS Signature, StateCode, SeverityCode, ClearObservations, OccurrenceCount
            FROM mycroft.Finding WHERE LEFT(DedupeSignature, LEN(@signaturePrefix)) = @signaturePrefix AND StateCode IN @live
            """, new { signaturePrefix, live = FindingStates.Live }, cancellationToken: ct))).ToList();
    }

    private sealed class RecoveryRow { public long Key { get; set; } public int OccurrenceCount { get; set; } }

    public async Task<(long Key, int OccurrenceCount)?> RecentRecoveryAsync(string signature, DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QueryFirstOrDefaultAsync<RecoveryRow>(new CommandDefinition("""
            SELECT TOP (1) f.FindingKey AS [Key], f.OccurrenceCount
            FROM mycroft.Finding f
            WHERE f.DedupeSignature = @signature AND f.StateCode = N'RECOVERED' AND f.RecoveredAtUtc >= @sinceUtc
              AND NOT EXISTS(SELECT 1 FROM mycroft.Finding child WHERE child.ParentFindingKey = f.FindingKey)
            ORDER BY f.RecoveredAtUtc DESC
            """, new { signature, sinceUtc }, cancellationToken: ct));
        return row is null ? null : (row.Key, row.OccurrenceCount);
    }

    public async Task<IReadOnlyList<string>> MetricDatasetsAsync(string metricCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<string>(new CommandDefinition("""
            SELECT md.DatasetCode FROM mycroft.Metric m JOIN mycroft.MetricDataset md ON md.MetricKey = m.MetricKey WHERE m.MetricCode = @metricCode ORDER BY md.DatasetCode
            """, new { metricCode }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<DatasetState>> DatasetStatesAsync(string metricCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DatasetState>(new CommandDefinition("""
            SELECT md.DatasetCode, COALESCE(r.DataStatusCode, N'UNAVAILABLE') AS StatusCode
            FROM mycroft.Metric m JOIN mycroft.MetricDataset md ON md.MetricKey = m.MetricKey LEFT JOIN ops.DatasetRefresh r ON r.DatasetCode = md.DatasetCode
            WHERE m.MetricCode = @metricCode
            """, new { metricCode }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> IsBaselinedAsync(long versionKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT CASE WHEN EXISTS(SELECT 1 FROM mycroft.EvaluationRun WHERE MonitorRuleVersionKey = @versionKey AND IsBaselineRun = 1 AND CompletedAtUtc IS NOT NULL AND OutcomeCode = N'BASELINED'
                              AND CompletedAtUtc > COALESCE((SELECT TRY_CONVERT(DATETIME2(3), ValueText) FROM mycroft.Setting WHERE SettingCode = N'Baseline.ResetAtUtc'), CONVERT(DATETIME2(3), '0001-01-01'))) THEN 1 ELSE 0 END
            """, new { versionKey }, cancellationToken: ct)) == 1;
    }

    public async Task<long> BeginRunAsync(long versionKey, long? queueKey, DateTime startedUtc, bool isBaselineRun, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT mycroft.EvaluationRun(EvaluationQueueKey, MonitorRuleVersionKey, StartedAtUtc, OutcomeCode, IsBaselineRun)
            OUTPUT inserted.EvaluationRunKey
            VALUES(@queueKey, @versionKey, @startedUtc, N'NO_CHANGE', @isBaselineRun)
            """, new { queueKey, versionKey, startedUtc, isBaselineRun }, cancellationToken: ct));
    }

    public async Task CompleteRunAsync(long runKey, string outcome, string? dataStatus, long? findingKey, DateTime completedUtc, int durationMs, string? error, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE mycroft.EvaluationRun SET OutcomeCode = @outcome, DataStatusCode = @dataStatus, FindingKey = @findingKey, CompletedAtUtc = @completedUtc, DurationMs = @durationMs, ErrorText = @error
            WHERE EvaluationRunKey = @runKey
            """, new { runKey, outcome, dataStatus, findingKey, completedUtc, durationMs, error }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<AudienceCandidate>> AudienceCandidatesAsync(long? propertyKey, IReadOnlyList<string> roles, IReadOnlyList<string> permissions, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // Role, then scope through the one scope function, then every permission the evidence needs. A person who fails any of the three is not in the audience (plan 6.4).
        return (await c.QueryAsync<AudienceCandidate>(new CommandDefinition("""
            SELECT DISTINCT u.AppUserKey AS UserKey, r.RoleCode
            FROM app.AppUser u
            JOIN app.UserRole ur ON ur.AppUserKey = u.AppUserKey AND ur.EffectiveStartUtc <= @nowUtc AND (ur.EffectiveEndUtc IS NULL OR ur.EffectiveEndUtc > @nowUtc)
            JOIN app.Role r ON r.RoleKey = ur.RoleKey
            WHERE u.UserStatusCode = N'ACTIVE' AND u.AccessDomainCode = N'EMPLOYEE' AND r.RoleCode IN @roles
              AND (@propertyKey IS NULL OR EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @nowUtc) a WHERE a.PropertyKey = @propertyKey))
              AND (SELECT COUNT(DISTINCT p.PermissionCode)
                   FROM app.UserRole ur2 JOIN app.RolePermission rp ON rp.RoleKey = ur2.RoleKey JOIN app.Permission p ON p.PermissionKey = rp.PermissionKey
                   WHERE ur2.AppUserKey = u.AppUserKey AND ur2.EffectiveStartUtc <= @nowUtc AND (ur2.EffectiveEndUtc IS NULL OR ur2.EffectiveEndUtc > @nowUtc) AND p.PermissionCode IN @permissions) = @permissionCount
            """, new { propertyKey, roles, permissions, permissionCount = permissions.Distinct().Count(), nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<FindingApplied> ApplyAsync(FindingChange ch, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        try
        {
            long key; Guid publicId;
            if (ch.Step is FindingStep.Open or FindingStep.Reopen)
            {
                var row = await c.QuerySingleAsync<(long FindingKey, Guid PublicId)>(new CommandDefinition("""
                    INSERT mycroft.Finding(MonitorRuleVersionKey, DedupeSignature, StateCode, SeverityCode, PropertyKey, EntityType, EntityCode, EntityPublicId, TitleText, SummaryText, QualifiedReason,
                                           OpenedAtUtc, LastEvaluatedAtUtc, ClearObservations, OccurrenceCount, ParentFindingKey)
                    OUTPUT inserted.FindingKey, inserted.PublicId
                    VALUES(@VersionKey, @Signature, @StateCode, @SeverityCode, @PropertyKey, @EntityType, @EntityCode, @EntityPublicId, LEFT(@Title, 200), LEFT(@Summary, 600), LEFT(@QualifiedReason, 200),
                           @NowUtc, @NowUtc, 0, @OccurrenceCount, @ParentFindingKey)
                    """, ch, tx, cancellationToken: ct));
                key = row.FindingKey; publicId = row.PublicId;
            }
            else
            {
                key = ch.FindingKey ?? throw new InvalidOperationException("A change to a finding needs the finding.");
                if (ch.Step is FindingStep.Touch)
                    await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.Finding SET LastEvaluatedAtUtc = @NowUtc WHERE FindingKey = @key", new { ch.NowUtc, key }, tx, cancellationToken: ct));
                else
                    await c.ExecuteAsync(new CommandDefinition("""
                        UPDATE mycroft.Finding SET StateCode = @StateCode, SeverityCode = @SeverityCode, ClearObservations = @ClearObservations, LastEvaluatedAtUtc = @NowUtc,
                            LastWorsenedAtUtc = CASE WHEN @Worsened = 1 THEN @NowUtc ELSE LastWorsenedAtUtc END,
                            RecoveredAtUtc = CASE WHEN @StateCode = N'RECOVERED' THEN @NowUtc ELSE RecoveredAtUtc END,
                            TitleText = CASE WHEN @Title <> N'' THEN LEFT(@Title, 200) ELSE TitleText END, SummaryText = CASE WHEN @Summary <> N'' THEN LEFT(@Summary, 600) ELSE SummaryText END,
                            QualifiedReason = CASE WHEN @StateCode = N'QUALIFIED' THEN COALESCE(LEFT(@QualifiedReason, 200), QualifiedReason) ELSE NULL END
                        WHERE FindingKey = @key
                        """, new { ch.StateCode, ch.SeverityCode, ch.ClearObservations, ch.NowUtc, ch.Worsened, ch.Title, ch.Summary, ch.QualifiedReason, key }, tx, cancellationToken: ct));
                publicId = await c.ExecuteScalarAsync<Guid>(new CommandDefinition("SELECT PublicId FROM mycroft.Finding WHERE FindingKey = @key", new { key }, tx, cancellationToken: ct));
            }

            var freshness = ch.DataStatus;
            var completeness = ch.DataStatus is null or "CURRENT" ? "COMPLETE" : "QUALIFIED";
            foreach (var e in ch.Evidence)
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.FindingEvidence(FindingKey, EvidenceSequence, MetricCode, MetricVersionNumber, LabelText, ActualValue, ThresholdValue, BaselineValue, NumeratorValue, DenominatorValue,
                                                   UnitCode, PeriodText, AsOfUtc, FreshnessStatusCode, CompletenessCode, LimitationText)
                    SELECT @key, COALESCE((SELECT MAX(EvidenceSequence) FROM mycroft.FindingEvidence WHERE FindingKey = @key), 0) + 1, @MetricCode, @MetricVersion, LEFT(@Label, 160), @Actual, @Threshold, @Baseline,
                           @Numerator, @Denominator, @Unit, @Period, @asOf, @freshness, @completeness, LEFT(@Limitation, 300)
                    """, new { key, e.MetricCode, e.MetricVersion, e.Label, e.Actual, e.Threshold, e.Baseline, e.Numerator, e.Denominator, e.Unit, e.Period, asOf = ch.NowUtc, freshness, completeness, e.Limitation }, tx, cancellationToken: ct));

            if (ch.Step is not FindingStep.Touch)
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.FindingHistory(FindingKey, FromStateCode, ToStateCode, SeverityCode, ReasonCode, EvaluationRunKey, OccurredAtUtc)
                    VALUES(@key, @FromStateCode, @StateCode, @SeverityCode, @ReasonCode, @EvaluationRunKey, @NowUtc)
                    """, new { key, ch.FromStateCode, ch.StateCode, ch.SeverityCode, ch.ReasonCode, ch.EvaluationRunKey, ch.NowUtc }, tx, cancellationToken: ct));

            // Audience: add the people not yet in it, tell only them (a second delivery of the same finding adds nobody and tells nobody).
            var added = new List<long>();
            foreach (var m in ch.Audience)
            {
                var rows = await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.FindingAudience(FindingKey, AppUserKey, AudienceClassCode, RoleCode, ViewTemplateCode, ResolvedAtUtc)
                    SELECT @key, @UserKey, @ClassCode, @RoleCode, @ViewTemplate, @NowUtc
                    WHERE NOT EXISTS(SELECT 1 FROM mycroft.FindingAudience WHERE FindingKey = @key AND AppUserKey = @UserKey)
                    """, new { key, m.UserKey, m.ClassCode, m.RoleCode, m.ViewTemplate, ch.NowUtc }, tx, cancellationToken: ct));
                if (rows == 1) added.Add(m.UserKey);
            }

            var notified = 0;
            if (ch.Notify)
                foreach (var userKey in added)
                {
                    var notificationKey = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
                        INSERT app.AppNotification(AppUserKey, NotificationTypeCode, Title, Summary, RelatedEntityPublicId, CreatedAtUtc)
                        OUTPUT inserted.AppNotificationKey
                        VALUES(@userKey, @type, LEFT(@Title, 160), LEFT(@Summary, 500), @publicId, @NowUtc)
                        """, new { userKey, type = NotificationType, ch.Title, ch.Summary, publicId, ch.NowUtc }, tx, cancellationToken: ct));
                    await c.ExecuteAsync(new CommandDefinition("""
                        INSERT mycroft.NotificationDelivery(FindingKey, AppUserKey, ChannelCode, AppNotificationKey, StatusCode, CreatedAtUtc, DeliveredAtUtc)
                        VALUES(@key, @userKey, N'BELL', @notificationKey, N'DELIVERED', @NowUtc, @NowUtc)
                        """, new { key, userKey, notificationKey, ch.NowUtc }, tx, cancellationToken: ct));
                    notified++;
                }

            // The change cursor (plan 5.4): each person in the audience learns that this finding changed, by public id and kind only.
            foreach (var userKey in added)
                await c.ExecuteAsync(new CommandDefinition("INSERT mycroft.ChangeFeed(AppUserKey, KindCode, EntityPublicId, CreatedAtUtc) VALUES(@userKey, N'FINDING_OPENED', @publicId, @NowUtc)", new { userKey, publicId, ch.NowUtc }, tx, cancellationToken: ct));
            if (ch.Step is FindingStep.Change)
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.ChangeFeed(AppUserKey, KindCode, EntityPublicId, CreatedAtUtc)
                    SELECT a.AppUserKey, CASE WHEN @StateCode = N'RECOVERED' THEN N'FINDING_RECOVERED' WHEN @Worsened = 1 THEN N'FINDING_WORSENED' ELSE N'FINDING_UPDATED' END, @publicId, @NowUtc
                    FROM mycroft.FindingAudience a WHERE a.FindingKey = @key AND a.AppUserKey NOT IN @added
                    """, new { ch.StateCode, ch.Worsened, publicId, ch.NowUtc, key, added = added.Count == 0 ? [-1L] : added }, tx, cancellationToken: ct));

            await tx.CommitAsync(ct);
            return new FindingApplied(publicId, key, notified);
        }
        catch
        {
            await tx.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
