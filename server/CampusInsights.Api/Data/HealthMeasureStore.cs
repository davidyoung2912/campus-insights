using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public interface IHealthMeasureStore
{
    /// <summary>Counts and lengths for the period, limited to properties the person sees. Records with no property, and Slack delivery, are the company's.</summary>
    Task<HealthFacts> ReadAsync(long userKey, DateTime now, DateTime fromUtc, DateOnly today, CancellationToken ct);
}

public sealed class DapperHealthMeasureStore(IDbConnectionFactory db) : IHealthMeasureStore
{
    private const string Allowed = "(SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now))";

    public async Task<HealthFacts> ReadAsync(long userKey, DateTime now, DateTime fromUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var grid = await c.QueryMultipleAsync(new CommandDefinition($"""
            SELECT b.KindCode AS Label, CAST(DATEDIFF(MINUTE, b.CreatedAtUtc, ISNULL(b.ClearedAtUtc, @now)) / 1440.0 AS DECIMAL(19,4)) AS [Length]
            FROM app.Blocker b WHERE b.PropertyKey IN {Allowed} AND b.CreatedAtUtc <= @now AND (b.ClearedAtUtc IS NULL OR b.ClearedAtUtc >= @fromUtc);

            SELECT p.PropertyName AS Label, CASE WHEN q.AnsweredAtUtc IS NOT NULL AND CAST(q.AnsweredAtUtc AS DATE) <= q.RespondByDate THEN 1 ELSE 0 END AS Met, 1 AS Total
            FROM app.FigureQuestion q JOIN dw.DimProperty p ON p.PropertyKey = q.PropertyKey
            WHERE q.PropertyKey IN {Allowed} AND q.AskedAtUtc >= @fromUtc AND q.AskedAtUtc <= @now AND (q.AnsweredAtUtc IS NOT NULL OR q.RespondByDate < @today);

            SELECT N'' AS Label, CAST(DATEDIFF(MINUTE, d.RequestedAtUtc, ISNULL(d.DecidedAtUtc, @now)) / 1440.0 AS DECIMAL(19,4)) AS [Length]
            FROM app.DecisionRequest d
            WHERE (d.PropertyKey IS NULL OR d.PropertyKey IN {Allowed}) AND d.StatusCode <> N'WITHDRAWN' AND d.RequestedAtUtc <= @now AND (d.DecidedAtUtc IS NULL OR d.DecidedAtUtc >= @fromUtc);

            SELECT ISNULL(p.PropertyName, N'') AS Label, CASE WHEN s.CompletedAtUtc IS NOT NULL AND CAST(s.CompletedAtUtc AS DATE) <= s.DueDate THEN 1 ELSE 0 END AS Met, 1 AS Total
            FROM app.CycleStep s LEFT JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            WHERE (s.PropertyKey IS NULL OR s.PropertyKey IN {Allowed})
              AND (s.CompletedAtUtc BETWEEN @fromUtc AND @now OR (s.CompletedAtUtc IS NULL AND s.DueDate < @today AND s.DueDate >= CAST(@fromUtc AS DATE)));

            SELECT p.PropertyName AS Label, CASE WHEN k.SourceTypeCode = N'FINDING' THEN 1 ELSE 0 END AS Met, 1 AS Total
            FROM app.CaseFile k JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey
            WHERE k.PropertyKey IN {Allowed} AND k.SourceTypeCode IN(N'FINDING', N'EXCEPTION') AND k.OpenedAtUtc >= @fromUtc AND k.OpenedAtUtc <= @now;

            SELECT N'' AS Label, CASE WHEN a.ResponseCode = N'NOT_RELEVANT' THEN 1 ELSE 0 END AS Met, 1 AS Total
            FROM app.KnockOnAlert a
            WHERE (a.PropertyKey IS NULL OR a.PropertyKey IN {Allowed}) AND a.ResponseCode IS NOT NULL AND a.RespondedAtUtc BETWEEN @fromUtc AND @now;

            SELECT p.PropertyName AS Label, CASE WHEN k.ConfirmedAtUtc IS NOT NULL THEN 1 ELSE 0 END AS Met, 1 AS Total
            FROM app.Acknowledgement k JOIN app.Announcement n ON n.AnnouncementKey = k.AnnouncementKey JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey
            WHERE k.PropertyKey IN {Allowed} AND n.NeedsConfirm = 1 AND n.StateCode = N'PUBLISHED' AND n.ExpiryDate >= CAST(@fromUtc AS DATE) AND n.EffectiveDate <= @today;

            SELECT N'' AS Label, CAST(DATEDIFF(MINUTE, i.DeclaredAtUtc, r.AtUtc) / 60.0 AS DECIMAL(19,4)) AS [Length]
            FROM app.Incident i JOIN app.SituationReport r ON r.IncidentKey = i.IncidentKey AND r.ReportNumber = 1
            WHERE i.DeclaredAtUtc BETWEEN @fromUtc AND @now
              AND EXISTS(SELECT 1 FROM app.IncidentProperty ip WHERE ip.IncidentKey = i.IncidentKey AND ip.PropertyKey IN {Allowed});

            SELECT N'Partners' AS Label, CAST(DATEDIFF(MINUTE, q.CreatedAtUtc, r.CreatedAtUtc) / 60.0 AS DECIMAL(19,4)) AS [Length]
            FROM app.ConnectComment q JOIN app.ConnectComment r ON r.ReplyToCommentKey = q.ConnectCommentKey
            WHERE q.SideCode = N'PARTNER' AND r.CreatedAtUtc BETWEEN @fromUtc AND @now
            UNION ALL
            SELECT N'Vendors', CAST(DATEDIFF(MINUTE, q.CreatedAtUtc, r.CreatedAtUtc) / 60.0 AS DECIMAL(19,4))
            FROM app.CrewJobMessage q
            JOIN app.CrewJob j ON j.CrewJobKey = q.CrewJobKey
            JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
            CROSS APPLY(SELECT TOP(1) m.CreatedAtUtc FROM app.CrewJobMessage m WHERE m.CrewJobKey = q.CrewJobKey AND m.SideCode = N'PROPERTY' AND m.CreatedAtUtc > q.CreatedAtUtc ORDER BY m.CreatedAtUtc) r
            WHERE q.SideCode = N'VENDOR' AND w.PropertyKey IN {Allowed} AND r.CreatedAtUtc BETWEEN @fromUtc AND @now;

            SELECT N'' AS Label, CAST(DATEDIFF(MINUTE, p.PublishedAtUtc, p.AcknowledgedAtUtc) / 60.0 AS DECIMAL(19,4)) AS [Length]
            FROM app.Publication p WHERE p.WithdrawnAtUtc IS NULL AND p.AcknowledgedAtUtc BETWEEN @fromUtc AND @now;

            SELECT
              (SELECT COUNT(*) FROM comm.SlackOutbox o WHERE o.CreatedAtUtc BETWEEN @fromUtc AND @now) AS Cards,
              (SELECT COUNT(*) FROM comm.SlackOutbox o WHERE o.CreatedAtUtc BETWEEN @fromUtc AND @now AND o.StatusCode IN(N'FAILED', N'UNCONFIRMED')) AS FailedCards,
              (SELECT COUNT(*) FROM comm.SlackOutbox o WHERE o.CreatedAtUtc BETWEEN @fromUtc AND @now AND o.AttemptCount > 1) AS RetriedCards,
              (SELECT COUNT(*) FROM comm.SlackInteractionReceipt r WHERE r.CompletedAtUtc BETWEEN @fromUtc AND @now) AS Presses,
              (SELECT COUNT(*) FROM comm.SlackInteractionReceipt r WHERE r.CompletedAtUtc BETWEEN @fromUtc AND @now AND r.ResultCode IN(N'ACKNOWLEDGED', N'ASSIGNED')) AS ActedPresses,
              (SELECT COUNT(*) FROM comm.SlackInteractionReceipt r WHERE r.CompletedAtUtc BETWEEN @fromUtc AND @now AND r.ResultCode NOT IN(N'ACKNOWLEDGED', N'ASSIGNED', N'ALREADY')) AS RefusedPresses,
              (SELECT COUNT(*) FROM comm.SlackUserLink k WHERE k.StatusCode = N'ACTIVE') AS LinkedPeople,
              (SELECT COUNT(*) FROM comm.SlackUserLink k WHERE k.StatusCode = N'ACTIVE'
                 AND EXISTS(SELECT 1 FROM comm.Preference f WHERE f.AppUserKey = k.AppUserKey AND f.ChannelCode = N'SLACK' AND f.ModeCode = N'OFF')) AS OptedOut;
            """, new { userKey, now, fromUtc, today }, cancellationToken: ct));
        // Read in the order the statements were written.
        var facts = new HealthFacts();
        facts.BlockedDays = (await grid.ReadAsync<Span>()).ToList();
        facts.QuestionsByDate = (await grid.ReadAsync<Tally>()).ToList();
        facts.DecisionDays = (await grid.ReadAsync<Span>()).ToList();
        facts.CycleSteps = (await grid.ReadAsync<Tally>()).ToList();
        facts.CasesFromWarning = (await grid.ReadAsync<Tally>()).ToList();
        facts.KnockOnsNotRelevant = (await grid.ReadAsync<Tally>()).ToList();
        facts.Announcements = (await grid.ReadAsync<Tally>()).ToList();
        facts.IncidentHours = (await grid.ReadAsync<Span>()).ToList();
        facts.ReplyHours = (await grid.ReadAsync<Span>()).ToList();
        facts.PublicationHours = (await grid.ReadAsync<Span>()).ToList();
        facts.Slack = await grid.ReadSingleAsync<SlackTallies>();
        return facts;
    }
}
