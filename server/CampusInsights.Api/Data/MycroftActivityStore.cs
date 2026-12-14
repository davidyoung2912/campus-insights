using CampusInsights.Api.Contracts;
using CampusInsights.Api.Mycroft;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>The timeline behind "what Mycroft has done" (M4): one small read for each kind of thing it does. Times, codes, titles and finding public ids only.</summary>
public interface IMycroftActivityStore
{
    Task<IReadOnlyList<MycroftActivityItem>> BranchAsync(string kind, DateTime sinceUtc, int limit, CancellationToken ct);
    Task<IReadOnlyList<MycroftFindingCount>> FindingCountsAsync(CancellationToken ct);
    Task<IReadOnlyList<DateTime>> CaptureTimesAsync(DateTime sinceUtc, CancellationToken ct);
    Task<IReadOnlyList<DateTime>> FindingChangeTimesAsync(DateTime sinceUtc, CancellationToken ct);
    Task<int> FailedDeliveriesAsync(CancellationToken ct);
}

public sealed class DapperMycroftActivityStore(IDbConnectionFactory db) : IMycroftActivityStore
{
    public async Task<IReadOnlyList<MycroftActivityItem>> BranchAsync(string kind, DateTime sinceUtc, int limit, CancellationToken ct)
    {
        var sql = kind switch
        {
            MycroftActivityRules.Capture => """
                SELECT TOP (@limit) N'CAPTURE' AS Kind, e.IngestedAtUtc AS AtUtc, N'Change captured' AS Title,
                       CONCAT(COALESCE(e.EntityType, N'Row'), N' ', COALESCE(e.EntityCode, N''), N' (', COALESCE(e.OperationCode, N''), N')') AS Detail,
                       CAST(NULL AS NVARCHAR(14)) AS SeverityCode, CAST(NULL AS UNIQUEIDENTIFIER) AS FindingId, p.PropertyCode
                FROM mycroft.EventInbox e LEFT JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey
                WHERE e.IngestedAtUtc >= @sinceUtc AND e.EventCategoryCode = N'SourceRowChanged' ORDER BY e.IngestedAtUtc DESC
                """,
            MycroftActivityRules.Evaluation => """
                SELECT TOP (@limit) N'EVALUATION' AS Kind, r.StartedAtUtc AS AtUtc,
                       CONCAT(mr.RuleCode, N' ', CASE r.OutcomeCode WHEN N'BASELINED' THEN N'baselined' WHEN N'OPENED' THEN N'opened a finding' WHEN N'WORSENED' THEN N'worsened a finding'
                              WHEN N'RECOVERING' THEN N'is recovering a finding' WHEN N'RECOVERED' THEN N'recovered a finding' WHEN N'SUPPRESSED' THEN N'suppressed a finding' WHEN N'QUALIFIED' THEN N'qualified a finding'
                              WHEN N'INSUFFICIENT_DATA' THEN N'had too little data' WHEN N'ERROR' THEN N'failed' ELSE r.OutcomeCode END) AS Title,
                       CASE WHEN r.IsBaselineRun = 1 THEN N'First run for this monitor: what already exists is kept and nobody is told.' ELSE r.ErrorText END AS Detail,
                       CAST(NULL AS NVARCHAR(14)) AS SeverityCode, f.PublicId AS FindingId, p.PropertyCode
                FROM mycroft.EvaluationRun r
                JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleVersionKey = r.MonitorRuleVersionKey
                JOIN mycroft.MonitorRule mr ON mr.MonitorRuleKey = v.MonitorRuleKey
                LEFT JOIN mycroft.Finding f ON f.FindingKey = r.FindingKey
                LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
                WHERE r.StartedAtUtc >= @sinceUtc AND r.OutcomeCode <> N'NO_CHANGE' ORDER BY r.StartedAtUtc DESC
                """,
            MycroftActivityRules.Finding => """
                SELECT TOP (@limit) N'FINDING' AS Kind, h.OccurredAtUtc AS AtUtc, f.TitleText AS Title,
                       CONCAT(COALESCE(h.FromStateCode, N'New'), N' to ', h.ToStateCode, N' (', h.ReasonCode, N')') AS Detail,
                       h.SeverityCode, f.PublicId AS FindingId, p.PropertyCode
                FROM mycroft.FindingHistory h JOIN mycroft.Finding f ON f.FindingKey = h.FindingKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
                WHERE h.OccurredAtUtc >= @sinceUtc ORDER BY h.OccurredAtUtc DESC
                """,
            MycroftActivityRules.Delivery => """
                SELECT TOP (@limit) N'DELIVERY' AS Kind, COALESCE(d.DeliveredAtUtc, d.CreatedAtUtc) AS AtUtc,
                       CONCAT(N'Bell item ', LOWER(d.StatusCode), N' for ', u.DisplayName) AS Title, COALESCE(d.FailureText, f.TitleText) AS Detail,
                       f.SeverityCode, f.PublicId AS FindingId, p.PropertyCode
                FROM mycroft.NotificationDelivery d JOIN mycroft.Finding f ON f.FindingKey = d.FindingKey JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
                WHERE COALESCE(d.DeliveredAtUtc, d.CreatedAtUtc) >= @sinceUtc ORDER BY COALESCE(d.DeliveredAtUtc, d.CreatedAtUtc) DESC
                """,
            MycroftActivityRules.Simulator => """
                SELECT TOP (@limit) N'SIMULATOR' AS Kind, COALESCE(s.CompletedAtUtc, s.StartedAtUtc) AS AtUtc,
                       CONCAT(N'Simulator: ', s.ScenarioCode, N' ', LOWER(s.StatusCode)) AS Title, s.EffectText AS Detail,
                       CAST(NULL AS NVARCHAR(14)) AS SeverityCode, CAST(NULL AS UNIQUEIDENTIFIER) AS FindingId, CAST(NULL AS NVARCHAR(30)) AS PropertyCode
                FROM mycroft.SimRun s WHERE COALESCE(s.CompletedAtUtc, s.StartedAtUtc) >= @sinceUtc ORDER BY COALESCE(s.CompletedAtUtc, s.StartedAtUtc) DESC
                """,
            MycroftActivityRules.Admin => """
                SELECT TOP (@limit) N'ADMIN' AS Kind, a.OccurredAtUtc AS AtUtc, a.ActionCode AS Title,
                       CONCAT(a.TargetType, COALESCE(N' ' + a.TargetCode, N''), COALESCE(N' - ' + a.DetailText, N'')) AS Detail,
                       CAST(NULL AS NVARCHAR(14)) AS SeverityCode, CAST(NULL AS UNIQUEIDENTIFIER) AS FindingId, CAST(NULL AS NVARCHAR(30)) AS PropertyCode
                FROM mycroft.AdminAudit a WHERE a.OccurredAtUtc >= @sinceUtc ORDER BY a.OccurredAtUtc DESC
                """,
            _ => throw new ArgumentOutOfRangeException(nameof(kind)),
        };
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftActivityItem>(new CommandDefinition(sql, new { limit, sinceUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftFindingCount>> FindingCountsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftFindingCount>(new CommandDefinition(
            "SELECT StateCode, SeverityCode, COUNT(*) AS [Count] FROM mycroft.Finding GROUP BY StateCode, SeverityCode ORDER BY StateCode, SeverityCode", cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<DateTime>> CaptureTimesAsync(DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DateTime>(new CommandDefinition("SELECT TOP (50000) IngestedAtUtc FROM mycroft.EventInbox WHERE IngestedAtUtc >= @sinceUtc ORDER BY IngestedAtUtc DESC", new { sinceUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<DateTime>> FindingChangeTimesAsync(DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DateTime>(new CommandDefinition("SELECT OccurredAtUtc FROM mycroft.FindingHistory WHERE OccurredAtUtc >= @sinceUtc", new { sinceUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<int> FailedDeliveriesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM mycroft.NotificationDelivery WHERE StatusCode = N'FAILED'", cancellationToken: ct));
    }
}
