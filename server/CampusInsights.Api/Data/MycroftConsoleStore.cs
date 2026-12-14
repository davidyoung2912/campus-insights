using CampusInsights.Api.Contracts;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>The data administrator's console reads and the one replay write (M8). Everything here is for ADMIN.DATA: it ignores a person's scope, names people by display name and never returns an internal key.</summary>
public interface IMycroftConsoleStore
{
    Task<IReadOnlyList<MycroftDeliveryCount>> DeliveryCountsAsync(DateTime sinceUtc, CancellationToken ct);
    Task<DateTime?> OldestPendingAsync(CancellationToken ct);
    Task<IReadOnlyList<MycroftDeliveryFailure>> DeliveryFailuresAsync(DateTime sinceUtc, int limit, CancellationToken ct);
    Task<IReadOnlyList<MycroftDeliveryPerson>> DeliveryPeopleAsync(DateTime sinceUtc, int limit, CancellationToken ct);
    Task<MycroftChangeFeedDepth> FeedDepthAsync(DateTime sinceUtc, CancellationToken ct);
    Task<string?> ProcessingStatusAsync(Guid eventId, CancellationToken ct);
    /// <summary>Puts the event back to PENDING when it is in one of the allowed states. False when it is not (or no longer) in one.</summary>
    Task<bool> ReplayAsync(Guid eventId, IReadOnlyCollection<string> allowedStatuses, CancellationToken ct);
    Task<MycroftFindingSummary?> FindingAsync(Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftAudienceMember>> AudienceAsync(Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftDeliveryRow>> DeliveriesAsync(Guid findingId, CancellationToken ct);
    Task<IReadOnlyList<MycroftRuleVersionInfo>> RuleVersionsAsync(string ruleCode, CancellationToken ct);
    Task<IReadOnlyList<MycroftRuleDependencyInfo>> RuleDependenciesAsync(string ruleCode, CancellationToken ct);
    Task<IReadOnlyList<MycroftRuleRunInfo>> RuleRunsAsync(string ruleCode, int limit, CancellationToken ct);
    Task<IReadOnlyList<MycroftRuleStateCount>> RuleFindingStatesAsync(string ruleCode, CancellationToken ct);
    Task<IReadOnlyList<(string KindCode, string OutcomeCode, int Total)>> WinstonOutcomesAsync(DateOnly from, CancellationToken ct);
}

public sealed class DapperMycroftConsoleStore(IDbConnectionFactory db) : IMycroftConsoleStore
{
    public async Task<IReadOnlyList<MycroftDeliveryCount>> DeliveryCountsAsync(DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftDeliveryCount>(new CommandDefinition("""
            SELECT ChannelCode, StatusCode, COUNT(*) AS Total FROM mycroft.NotificationDelivery WHERE CreatedAtUtc >= @sinceUtc GROUP BY ChannelCode, StatusCode ORDER BY ChannelCode, StatusCode
            """, new { sinceUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<DateTime?> OldestPendingAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<DateTime?>(new CommandDefinition("SELECT MIN(CreatedAtUtc) FROM mycroft.NotificationDelivery WHERE StatusCode = N'PENDING'", cancellationToken: ct));
    }

    public async Task<IReadOnlyList<MycroftDeliveryFailure>> DeliveryFailuresAsync(DateTime sinceUtc, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftDeliveryFailure>(new CommandDefinition("""
            SELECT TOP (@limit) f.PublicId AS FindingId, r.RuleCode, d.ChannelCode, u.DisplayName AS PersonName, d.FailureText, d.CreatedAtUtc
            FROM mycroft.NotificationDelivery d
            JOIN mycroft.Finding f ON f.FindingKey = d.FindingKey
            JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey = f.MonitorRuleVersionKey
            JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey
            JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey
            WHERE d.StatusCode = N'FAILED' AND d.CreatedAtUtc >= @sinceUtc
            ORDER BY d.CreatedAtUtc DESC
            """, new { sinceUtc, limit }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftDeliveryPerson>> DeliveryPeopleAsync(DateTime sinceUtc, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftDeliveryPerson>(new CommandDefinition("""
            SELECT TOP (@limit) u.DisplayName AS PersonName,
                   (SELECT TOP (1) a.RoleCode FROM mycroft.FindingAudience a WHERE a.AppUserKey = u.AppUserKey ORDER BY a.ResolvedAtUtc DESC) AS RoleCode,
                   SUM(CASE WHEN d.ChannelCode = N'BELL' THEN 1 ELSE 0 END) AS Bell,
                   SUM(CASE WHEN d.ChannelCode = N'BRIEFING' THEN 1 ELSE 0 END) AS Briefing,
                   SUM(CASE WHEN d.StatusCode = N'FAILED' THEN 1 ELSE 0 END) AS Failed,
                   SUM(CASE WHEN d.StatusCode = N'DELIVERED' AND d.ReadAtUtc IS NULL THEN 1 ELSE 0 END) AS Unread
            FROM mycroft.NotificationDelivery d JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey
            WHERE d.CreatedAtUtc >= @sinceUtc
            GROUP BY u.AppUserKey, u.DisplayName
            ORDER BY COUNT(*) DESC, u.DisplayName
            """, new { sinceUtc, limit }, cancellationToken: ct))).ToList();
    }

    public async Task<MycroftChangeFeedDepth> FeedDepthAsync(DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<MycroftChangeFeedDepth>(new CommandDefinition("""
            SELECT COUNT(*) AS Total, COALESCE(SUM(CASE WHEN CreatedAtUtc >= @sinceUtc THEN 1 ELSE 0 END), 0) AS LastDay, MIN(CreatedAtUtc) AS OldestAtUtc FROM mycroft.ChangeFeed
            """, new { sinceUtc }, cancellationToken: ct));
    }

    public async Task<string?> ProcessingStatusAsync(Guid eventId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<string?>(new CommandDefinition("""
            SELECT p.StatusCode FROM mycroft.EventInbox e JOIN mycroft.EventProcessing p ON p.EventInboxKey = e.EventInboxKey WHERE e.PublicId = @eventId
            """, new { eventId }, cancellationToken: ct));
    }

    public async Task<bool> ReplayAsync(Guid eventId, IReadOnlyCollection<string> allowedStatuses, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE p SET StatusCode = N'PENDING', AttemptCount = 0, ClaimedBy = NULL, ClaimedAtUtc = NULL, ProcessedAtUtc = NULL, LastErrorText = NULL
            FROM mycroft.EventProcessing p JOIN mycroft.EventInbox e ON e.EventInboxKey = p.EventInboxKey
            WHERE e.PublicId = @eventId AND p.StatusCode IN @allowed
            """, new { eventId, allowed = allowedStatuses.ToArray() }, cancellationToken: ct)) > 0;
    }

    public async Task<MycroftFindingSummary?> FindingAsync(Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<MycroftFindingSummary>(new CommandDefinition("""
            SELECT f.PublicId AS Id, r.RuleCode, r.RuleName, f.TitleText AS Title, f.SummaryText AS Summary, f.SeverityCode AS Severity, f.StateCode AS State, f.QualifiedReason,
                   p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, f.EntityType, f.EntityCode, f.OpenedAtUtc, f.LastEvaluatedAtUtc, f.OccurrenceCount, CAST(NULL AS NVARCHAR(10)) AS AudienceClass
            FROM mycroft.Finding f
            JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey = f.MonitorRuleVersionKey
            JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
            WHERE f.PublicId = @findingId
            """, new { findingId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<MycroftAudienceMember>> AudienceAsync(Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftAudienceMember>(new CommandDefinition("""
            SELECT u.DisplayName AS PersonName, a.RoleCode, a.AudienceClassCode AS AudienceClass, a.ResolvedAtUtc, a.FirstSeenAtUtc,
                   CAST(CASE WHEN EXISTS(SELECT 1 FROM mycroft.FindingInteraction i WHERE i.FindingKey = a.FindingKey AND i.AppUserKey = a.AppUserKey AND i.InteractionCode = N'ACKNOWLEDGED') THEN 1 ELSE 0 END AS BIT) AS Acknowledged
            FROM mycroft.FindingAudience a JOIN mycroft.Finding f ON f.FindingKey = a.FindingKey JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey
            WHERE f.PublicId = @findingId
            ORDER BY CASE a.AudienceClassCode WHEN N'OWNER' THEN 0 WHEN N'ACTION' THEN 1 WHEN N'ESCALATE' THEN 2 ELSE 3 END, u.DisplayName
            """, new { findingId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftDeliveryRow>> DeliveriesAsync(Guid findingId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftDeliveryRow>(new CommandDefinition("""
            SELECT u.DisplayName AS PersonName, d.ChannelCode, d.StatusCode, d.CreatedAtUtc, d.DeliveredAtUtc, d.ReadAtUtc, d.FailureText
            FROM mycroft.NotificationDelivery d JOIN mycroft.Finding f ON f.FindingKey = d.FindingKey JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey
            WHERE f.PublicId = @findingId
            ORDER BY d.CreatedAtUtc DESC, u.DisplayName
            """, new { findingId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftRuleVersionInfo>> RuleVersionsAsync(string ruleCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftRuleVersionInfo>(new CommandDefinition("""
            SELECT v.VersionNumber, v.StateCode, v.EvaluatorCode, v.EvaluationModeCode AS ModeCode, v.TrustPolicyCode AS TrustPolicy, v.ParametersJson, v.AudiencePolicyJson, v.CreatedAtUtc, v.ApprovedAtUtc
            FROM mycroft.MonitorRuleVersion v JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey WHERE r.RuleCode = @ruleCode ORDER BY v.VersionNumber DESC
            """, new { ruleCode }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftRuleDependencyInfo>> RuleDependenciesAsync(string ruleCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftRuleDependencyInfo>(new CommandDefinition("""
            SELECT s.SourceCode, d.ColumnName, d.ModeCode
            FROM mycroft.MonitorRuleDependency d JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = d.MonitorRuleKey JOIN mycroft.Source s ON s.SourceKey = d.SourceKey
            WHERE r.RuleCode = @ruleCode ORDER BY s.SourceCode, d.ColumnName
            """, new { ruleCode }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftRuleRunInfo>> RuleRunsAsync(string ruleCode, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftRuleRunInfo>(new CommandDefinition("""
            SELECT TOP (@limit) er.CompletedAtUtc, er.OutcomeCode
            FROM mycroft.EvaluationRun er JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey = er.MonitorRuleVersionKey JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey
            WHERE r.RuleCode = @ruleCode AND er.CompletedAtUtc IS NOT NULL ORDER BY er.CompletedAtUtc DESC
            """, new { ruleCode, limit }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftRuleStateCount>> RuleFindingStatesAsync(string ruleCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftRuleStateCount>(new CommandDefinition("""
            SELECT f.StateCode, COUNT(*) AS Total
            FROM mycroft.Finding f JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey = f.MonitorRuleVersionKey JOIN mycroft.MonitorRule r ON r.MonitorRuleKey = v.MonitorRuleKey
            WHERE r.RuleCode = @ruleCode GROUP BY f.StateCode ORDER BY f.StateCode
            """, new { ruleCode }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<(string KindCode, string OutcomeCode, int Total)>> WinstonOutcomesAsync(DateOnly from, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<(string KindCode, string OutcomeCode, int Total)>(new CommandDefinition("""
            SELECT KindCode, OutcomeCode, COUNT(*) AS Total FROM app.WinstonOutcome WHERE OutcomeDate >= @from GROUP BY KindCode, OutcomeCode ORDER BY KindCode, OutcomeCode
            """, new { from = from.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
        return rows.ToList();
    }
}
