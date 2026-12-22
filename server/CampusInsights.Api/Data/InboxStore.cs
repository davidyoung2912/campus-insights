using System.Data.Common;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record InboxFacts(IReadOnlyList<InboxSource> Sources, IReadOnlyList<InboxNotice> Notices, IReadOnlyList<InboxSnooze> Snoozes, IReadOnlySet<string> RemindedToday);
public enum CoverResult { Ok, InvalidPerson, Overlap }

/// <summary>The inbox, choices, cover, delivery activity and measures (collaboration C1c). Scope is applied in SQL; internal keys stay on the server.</summary>
public interface IInboxStore
{
    Task<InboxFacts> FactsAsync(long userKey, DateTime now, DateOnly today, CancellationToken ct);
    /// <summary>The rows of a Campus Living or Leasing team member (MYW-09): their own work in that app and what they passed on. Nothing from Campus Insights.</summary>
    Task<IReadOnlyList<InboxSource>> TeamSourcesAsync(long userKey, DateTime now, DateOnly today, string app, bool desk, CancellationToken ct);
    Task SnoozeAsync(long userKey, DateTime now, string subjectType, Guid subjectId, DateTime untilUtc, CancellationToken ct);
    Task UnsnoozeAsync(long userKey, string subjectType, Guid subjectId, CancellationToken ct);
    /// <summary>Publishes the reminder. False when this item was already reminded today.</summary>
    Task<bool> RemindAsync(long userKey, DateTime now, DateOnly today, InboxSource source, CancellationToken ct);
    Task<int> ReadManyAsync(long userKey, DateTime now, IReadOnlyCollection<Guid> notificationIds, CancellationToken ct);

    Task<(IReadOnlyList<CommPreferenceData> Preferences, int? QuietStart, int? QuietEnd, IReadOnlyList<CommMuteData> Mutes)> SettingsAsync(long userKey, DateTime now, CancellationToken ct);
    Task SaveSettingsAsync(long userKey, IReadOnlyList<CommPreferenceData> preferences, int? quietStart, int? quietEnd, CancellationToken ct);
    Task SetMuteAsync(long userKey, DateTime now, string subjectType, Guid subjectId, bool muted, CancellationToken ct);

    Task<CoverData> CoverAsync(long userKey, DateTime now, DateOnly today, CancellationToken ct);
    Task<CoverResult> AddCoverAsync(long userKey, DateTime now, Guid coverUserId, DateOnly start, DateOnly end, CancellationToken ct);
    Task<bool> CancelCoverAsync(long userKey, DateTime now, Guid absenceId, CancellationToken ct);
    /// <summary>What went to the cover person during one absence; null when it is not the caller's.</summary>
    Task<IReadOnlyList<CoveredItemData>?> CoveredAsync(long userKey, DateTime now, Guid absenceId, CancellationToken ct);

    /// <summary>Null when there is nothing about this record that the caller may see. Without <paramref name="isManager"/> only events the caller raised are listed.</summary>
    Task<IReadOnlyList<DeliveryActivityData>> ActivityAsync(long userKey, DateTime now, string subjectType, Guid subjectId, bool isManager, CancellationToken ct);
    Task<(CommMeasureFacts Facts, IReadOnlyList<AssignmentFact> Assignments)> MeasuresAsync(long userKey, DateTime now, DateTime fromUtc, CancellationToken ct);
}

public sealed class DapperInboxStore(IDbConnectionFactory db, ICommHub hub) : IInboxStore
{
    private const string Allowed = "(SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now))";
    private const string OpenAction = "a.StatusCode IN(N'OPEN', N'IN_PROGRESS', N'BLOCKED')";
    private const string ActionRoute = "N'/work/actions/' + LOWER(CONVERT(NVARCHAR(36), a.PublicId))";
    private const string ExceptionRoute = "N'/work/exceptions/' + LOWER(CONVERT(NVARCHAR(36), e.PublicId))";
    private const string ActionFrom = "app.ActionItem a LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey";
    private const string SeesAction = "(a.PropertyKey IS NULL OR a.PropertyKey IN " + Allowed + ")";
    private const string AssignmentFrom = "app.ExceptionAssignment x JOIN app.Exception e ON e.ExceptionKey = x.ExceptionKey JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey";
    private const string OpenAssignment = "x.EndedAtUtc IS NULL AND e.StatusCode IN(N'OPEN', N'IN_PROGRESS') AND e.PropertyKey IN " + Allowed;

    private const string SourceSql = $"""
        SELECT N'MY_EXCEPTION' AS SourceCode, N'EXCEPTION' AS SubjectType, e.PublicId AS SubjectId, e.PublicId AS RowId, e.Title, p.PropertyName AS Place, e.SeverityCode AS Severity,
               CAST(NULL AS DATE) AS DueDate, x.AssignedAtUtc, x.AssignedAtUtc AS SinceUtc, CAST(CASE WHEN x.AcknowledgedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Acknowledged,
               0 AS WaitingCount, CAST(NULL AS NVARCHAR(200)) AS WithName, CAST(NULL AS BIGINT) AS OtherUserKey, {ExceptionRoute} AS Route
        FROM {AssignmentFrom} WHERE x.OwnerUserKey = @userKey AND {OpenAssignment}
        UNION ALL
        SELECT N'ASSIGNED_EXCEPTION', N'EXCEPTION', e.PublicId, e.PublicId, e.Title, p.PropertyName, e.SeverityCode, NULL, x.AssignedAtUtc, x.AssignedAtUtc, 0, 0, o.DisplayName, x.OwnerUserKey, {ExceptionRoute}
        FROM {AssignmentFrom} JOIN app.AppUser o ON o.AppUserKey = x.OwnerUserKey
        WHERE x.AssignedByUserKey = @userKey AND x.OwnerUserKey <> @userKey AND x.AcknowledgedAtUtc IS NULL AND {OpenAssignment}
        UNION ALL
        SELECT N'MY_ACTION', N'ACTION', a.PublicId, a.PublicId, a.Title, p.PropertyName, a.PriorityCode, a.DueDate, NULL, a.CreatedAtUtc, 0,
               (SELECT COUNT(*) FROM (SELECT a.CreatedByUserKey AS UserKey WHERE a.CreatedByUserKey <> @userKey
                                      UNION SELECT q.AskedByUserKey FROM app.ActionRequest q WHERE q.ActionItemKey = a.ActionItemKey AND q.AskedOfUserKey = @userKey AND q.AnsweredAtUtc IS NULL) w),
               NULL, NULL, {ActionRoute}
        FROM {ActionFrom} WHERE a.AssignedToUserKey = @userKey AND {OpenAction} AND {SeesAction}
        UNION ALL
        SELECT N'HELPING_ACTION', N'ACTION', a.PublicId, a.PublicId, a.Title, p.PropertyName, a.PriorityCode, a.DueDate, NULL, m.AddedAtUtc, 0, 0, NULL, NULL, {ActionRoute}
        FROM app.ActionParticipant m JOIN app.ActionItem a ON a.ActionItemKey = m.ActionItemKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        WHERE m.AppUserKey = @userKey AND m.ParticipantRoleCode = N'HELPER' AND ISNULL(a.AssignedToUserKey, 0) <> @userKey AND a.DueDate IS NOT NULL AND {OpenAction} AND {SeesAction}
        UNION ALL
        SELECT N'GIVEN_ACTION', N'ACTION', a.PublicId, a.PublicId, a.Title, p.PropertyName, a.PriorityCode, a.DueDate, NULL, a.CreatedAtUtc, 0, 0, o.DisplayName, a.AssignedToUserKey, {ActionRoute}
        FROM {ActionFrom} JOIN app.AppUser o ON o.AppUserKey = a.AssignedToUserKey
        WHERE a.CreatedByUserKey = @userKey AND a.AssignedToUserKey <> @userKey AND {OpenAction} AND {SeesAction}
        UNION ALL
        SELECT CASE WHEN q.AskedOfUserKey = @userKey THEN N'QUESTION_FOR_ME' ELSE N'ASKED_QUESTION' END, N'ACTION', a.PublicId, q.PublicId, q.Question, p.PropertyName, NULL, NULL, NULL, q.CreatedAtUtc, 0,
               CASE WHEN q.AskedOfUserKey = @userKey THEN 1 ELSE 0 END, o.DisplayName, o.AppUserKey, {ActionRoute}
        FROM app.ActionRequest q JOIN app.ActionItem a ON a.ActionItemKey = q.ActionItemKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        JOIN app.AppUser o ON o.AppUserKey = CASE WHEN q.AskedOfUserKey = @userKey THEN q.AskedByUserKey ELSE q.AskedOfUserKey END
        WHERE q.AnsweredAtUtc IS NULL AND (q.AskedOfUserKey = @userKey OR q.AskedByUserKey = @userKey) AND {SeesAction}
        UNION ALL
        SELECT CASE WHEN h.ToUserKey = @userKey THEN N'HANDOFF_FOR_ME' ELSE N'OFFERED_HANDOFF' END, N'ACTION', a.PublicId, h.PublicId, a.Title, p.PropertyName, a.PriorityCode, a.DueDate, NULL, h.CreatedAtUtc, 0,
               CASE WHEN h.ToUserKey = @userKey THEN 1 ELSE 0 END, o.DisplayName, o.AppUserKey, {ActionRoute}
        FROM app.ActionHandoff h JOIN app.ActionItem a ON a.ActionItemKey = h.ActionItemKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        JOIN app.AppUser o ON o.AppUserKey = CASE WHEN h.ToUserKey = @userKey THEN h.FromUserKey ELSE h.ToUserKey END
        WHERE h.StatusCode = N'PENDING' AND (h.ToUserKey = @userKey OR h.FromUserKey = @userKey) AND {SeesAction}
        UNION ALL
        SELECT N'FINDING_FOR_ME', N'FINDING', f.PublicId, f.PublicId, f.TitleText, p.PropertyName, f.SeverityCode, NULL, NULL, f.OpenedAtUtc, 0, 0, NULL, NULL,
               N'/findings/' + LOWER(CONVERT(NVARCHAR(36), f.PublicId))
        FROM mycroft.FindingAudience u JOIN mycroft.Finding f ON f.FindingKey = u.FindingKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey
        WHERE u.AppUserKey = @userKey AND u.AudienceClassCode IN(N'OWNER', N'ACTION') AND f.StateCode IN(N'ACTIVE', N'ESCALATED', N'REOPENED')
          AND (f.PropertyKey IS NULL OR f.PropertyKey IN {Allowed})
          AND NOT EXISTS(SELECT 1 FROM mycroft.FindingInteraction i WHERE i.FindingKey = f.FindingKey AND i.AppUserKey = @userKey
                         AND (i.InteractionCode IN(N'ACKNOWLEDGED', N'DISMISSED') OR (i.InteractionCode = N'SNOOZED' AND i.SnoozeUntilUtc > @now)))
        UNION ALL
        SELECT CASE WHEN k.OfferedUserKey = @userKey THEN N'CASE_OFFER' ELSE N'MY_CASE' END, N'CASE', k.PublicId, k.PublicId, k.Title, p.PropertyName, NULL, k.NextDate, NULL, k.UpdatedAtUtc, 0, 0,
               l.DisplayName, NULL, N'/work/cases/' + LOWER(CONVERT(NVARCHAR(36), k.PublicId))
        FROM app.CaseFile k JOIN dw.DimProperty p ON p.PropertyKey = k.PropertyKey JOIN app.AppUser l ON l.AppUserKey = k.LeadUserKey
        WHERE k.StageCode <> N'CLOSED' AND k.PropertyKey IN {Allowed} AND (k.OfferedUserKey = @userKey OR k.LeadUserKey = @userKey OR k.TurnUserKey = @userKey)
        UNION ALL
        SELECT CASE WHEN b.OnUserKey = @userKey THEN N'BLOCKING' ELSE N'BLOCKED_ON' END, b.ItemTypeCode, b.ItemPublicId, b.PublicId, COALESCE(a.Title, k.Title), p.PropertyName, NULL, a.DueDate, NULL, b.CreatedAtUtc, 0,
               CASE WHEN b.OnUserKey = @userKey THEN 1 ELSE 0 END, o.DisplayName, o.AppUserKey,
               CASE WHEN b.ItemTypeCode = N'ACTION' THEN N'/work/actions/' ELSE N'/work/cases/' END + LOWER(CONVERT(NVARCHAR(36), b.ItemPublicId))
        FROM app.Blocker b JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
        LEFT JOIN app.ActionItem a ON b.ItemTypeCode = N'ACTION' AND a.PublicId = b.ItemPublicId
        LEFT JOIN app.CaseFile k ON b.ItemTypeCode = N'CASE' AND k.PublicId = b.ItemPublicId
        JOIN app.AppUser o ON o.AppUserKey = CASE WHEN b.OnUserKey = @userKey THEN b.CreatedByUserKey ELSE b.OnUserKey END
        WHERE b.ClearedAtUtc IS NULL AND b.PropertyKey IN {Allowed} AND ISNULL(a.StatusCode, N'') NOT IN(N'COMPLETED', N'CANCELLED') AND ISNULL(k.StageCode, N'') <> N'CLOSED'
          AND (b.OnUserKey = @userKey OR (b.OnUserKey <> @userKey AND COALESCE(a.AssignedToUserKey, k.LeadUserKey) = @userKey))
        UNION ALL
        SELECT CASE WHEN q.AskedByUserKey = @userKey THEN N'ASKED_FIGURE' ELSE N'FIGURE_FOR_ME' END, N'QUESTION', q.PublicId, q.PublicId, q.QuestionText, p.PropertyName, NULL, q.RespondByDate, NULL, q.AskedAtUtc, 0,
               CASE WHEN q.AskedByUserKey = @userKey THEN 0 ELSE 1 END, o.DisplayName, o.AppUserKey,
               CASE WHEN q.AnchorKindCode = N'REVIEW' THEN N'/reviews/' + q.AnchorCode ELSE N'/performance/properties/' + LOWER(CONVERT(NVARCHAR(36), p.PublicId)) END
        FROM app.FigureQuestion q JOIN dw.DimProperty p ON p.PropertyKey = q.PropertyKey
        CROSS APPLY(SELECT TOP (1) u.DisplayName, u.AppUserKey FROM app.FigureQuestionTarget t JOIN app.AppUser u ON u.AppUserKey = CASE WHEN q.AskedByUserKey = @userKey THEN t.AppUserKey ELSE q.AskedByUserKey END
                    WHERE t.FigureQuestionKey = q.FigureQuestionKey AND (q.AskedByUserKey = @userKey OR t.AppUserKey = @userKey) ORDER BY u.DisplayName) o
        WHERE q.AnsweredAtUtc IS NULL AND q.PropertyKey IN {Allowed}
        UNION ALL
        SELECT N'MY_APPROVAL_REQUEST', N'APPROVAL', NULL, NULL, v.Title, v.Place, NULL, NULL, NULL, v.RequestedAtUtc, 0, 0, NULL, NULL, v.Route
        FROM (
            SELECT N'Rate change, ' + fp.FloorPlanName AS Title, p.PropertyName AS Place, r.RequestedAtUtc, N'/pricing' AS Route
            FROM app.RateChange r JOIN dw.DimProperty p ON p.PropertyKey = r.PropertyKey JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = r.FloorPlanKey
            WHERE r.RequestedByUserKey = @userKey AND r.StatusCode = N'PENDING' AND r.PropertyKey IN {Allowed}
            UNION ALL
            SELECT N'Write-off, ' + c.AccountCode, p.PropertyName, w.RequestedAtUtc, N'/collections'
            FROM app.WriteOffRequest w JOIN dw.DimResidentAccount c ON c.ResidentAccountKey = w.ResidentAccountKey JOIN dw.DimProperty p ON p.PropertyKey = c.PropertyKey
            WHERE w.RequestedByUserKey = @userKey AND w.StatusCode = N'PENDING' AND c.PropertyKey IN {Allowed}
            UNION ALL
            SELECT d.ReportName, NULL, d.CreatedAtUtc, N'/me/reports' FROM app.ReportDefinition d WHERE d.AppUserKey = @userKey AND d.ApprovalStatusCode = N'PENDING_APPROVAL'
        ) v
        """;

    // What the caller passed to a duty, and where it has got to (RSP-08). Both staff sides read this.
    private const string DutySentSql = $"""
        SELECT CASE WHEN h.StatusCode IN(N'SENT', N'ACCEPTED') THEN N'DUTY_SENT' ELSE N'DUTY_RESULT' END AS SourceCode, N'HANDOFF' AS SubjectType, h.PublicId AS SubjectId, h.PublicId AS RowId,
               h.BodyText AS Title, p.PropertyName AS Place, CAST(NULL AS NVARCHAR(20)) AS Severity, CAST(NULL AS DATE) AS DueDate, CASE WHEN h.StatusCode IN(N'SENT', N'ACCEPTED') THEN h.CreatedAtUtc ELSE h.UpdatedAtUtc END AS SinceUtc,
               o.DisplayName AS WithName, h.DutyCode, h.StatusCode, h.ReplyText AS Note, @route AS Route
        FROM app.DutyHandoff h JOIN dw.DimProperty p ON p.PropertyKey = h.PropertyKey JOIN app.AppUser o ON o.AppUserKey = h.ToUserKey
        WHERE h.FromUserKey = @userKey AND h.PropertyKey IN {Allowed} AND (h.StatusCode IN(N'SENT', N'ACCEPTED') OR h.UpdatedAtUtc > @resultsFrom)
        """;

    private const string DutyForMeSql = $"""
        SELECT N'DUTY_FOR_ME' AS SourceCode, N'HANDOFF' AS SubjectType, h.PublicId AS SubjectId, h.PublicId AS RowId, h.BodyText AS Title, p.PropertyName AS Place, h.CreatedAtUtc AS SinceUtc,
               1 AS WaitingCount, o.DisplayName AS WithName, h.DutyCode, h.StatusCode, N'/work' AS Route
        FROM app.DutyHandoff h JOIN dw.DimProperty p ON p.PropertyKey = h.PropertyKey JOIN app.AppUser o ON o.AppUserKey = h.FromUserKey
        WHERE h.ToUserKey = @userKey AND h.StatusCode IN(N'SENT', N'ACCEPTED') AND h.PropertyKey IN {Allowed}
        """;

    private const string LivingSql = $"""
        SELECT N'TEAM_DUTY' AS SourceCode, N'DUTY' AS SubjectType, d.PublicId AS SubjectId, d.PublicId AS RowId, d.Title, p.PropertyName AS Place,
               COALESCE(d.DueDate, DATEADD(DAY, d.OffsetDays, @today)) AS DueDate, CAST(COALESCE(d.DueDate, DATEADD(DAY, d.OffsetDays, @today)) AS DATETIME2(3)) AS SinceUtc, N'/living/team/shift' AS Route
        FROM app.StaffDuty d JOIN dw.DimProperty p ON p.PropertyKey = d.PropertyKey
        WHERE d.AssigneeUserKey = @userKey AND d.StateCode = N'OPEN' AND d.PropertyKey IN {Allowed}
        """;

    private const string DeskSql = $"""
        SELECT N'DESK_HANDOFF' AS SourceCode, N'DESK_HANDOFF' AS SubjectType, h.PublicId AS SubjectId, h.PublicId AS RowId, h.BodyText AS Title, p.PropertyName AS Place,
               CASE h.PriorityCode WHEN N'HIGH' THEN N'HIGH' END AS Severity, h.CreatedAtUtc AS SinceUtc, o.DisplayName AS WithName, N'/living/team/log' AS Route
        FROM app.DeskHandoff h JOIN dw.DimProperty p ON p.PropertyKey = h.PropertyKey JOIN app.AppUser o ON o.AppUserKey = h.FromUserKey
        WHERE h.AcknowledgedAtUtc IS NULL AND h.FromUserKey <> @userKey AND h.PropertyKey IN {Allowed}
        """;

    private const string LeasingSql = $"""
        SELECT N'LEAD_NEXT' AS SourceCode, N'LEAD' AS SubjectType, l.PublicId AS SubjectId, l.PublicId AS RowId,
               CASE w.NextCode WHEN N'TOUR_FOLLOWUP' THEN N'Follow up a tour' WHEN N'PRICING_QUESTION' THEN N'Answer a pricing question' WHEN N'GUARANTOR_INVITE' THEN N'Invite a guarantor'
                    WHEN N'APPLICATION_REMINDER' THEN N'Remind about an application' ELSE N'Call back' END + N': ' + l.GivenName AS Title,
               p.PropertyName AS Place, w.NextDueOn AS DueDate, w.UpdatedAtUtc AS SinceUtc, N'/leasing/followup' AS Route
        FROM app.LeasingLeadWork w JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
        CROSS APPLY(SELECT TOP (1) x.PublicId, x.GivenName FROM app.LeasingLead x WHERE x.PropertyKey = w.PropertyKey AND x.Email = w.Email ORDER BY x.LeasingLeadKey DESC) l
        WHERE w.OwnerUserKey = @userKey AND w.NextCode IS NOT NULL AND w.PropertyKey IN {Allowed}
        """;

    private const string TourSql = $"""
        SELECT N'TOUR_EXCEPTION' AS SourceCode, N'TOUR' AS SubjectType, x.PublicId AS SubjectId, x.PublicId AS RowId,
               N'Tour problem: ' + LOWER(REPLACE(x.ReasonCode, N'_', N' ')) AS Title, p.PropertyName AS Place, x.CreatedAtUtc AS SinceUtc, N'/leasing/today' AS Route
        FROM app.LeasingTourException x JOIN app.LeasingTourBooking b ON b.LeasingTourBookingKey = x.LeasingTourBookingKey JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
        WHERE x.OwnerUserKey = @userKey AND x.ClosedAtUtc IS NULL AND b.PropertyKey IN {Allowed}
        """;

    public async Task<IReadOnlyList<InboxSource>> TeamSourcesAsync(long userKey, DateTime now, DateOnly today, string app, bool desk, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, today, route = DutyHandoffRules.SenderRoute(app), resultsFrom = now.AddDays(-DutyHandoffRules.ResultDays) };
        var queries = new List<string> { DutySentSql };
        if (app == DutyHandoffRules.LivingTeam)
        {
            queries.Add(LivingSql);
            if (desk) queries.Add(DeskSql);
        }
        else queries.AddRange([LeasingSql, TourSql]);
        var sources = new List<InboxSource>();
        foreach (var sql in queries) sources.AddRange(await c.QueryAsync<InboxSource>(new CommandDefinition(sql, args, cancellationToken: ct)));
        foreach (var s in sources) s.SinceUtc = Utc(s.SinceUtc);
        return sources;
    }

    public async Task<InboxFacts> FactsAsync(long userKey, DateTime now, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, remind = $"REMIND:{userKey}:{today:yyyyMMdd}:%", route = DutyHandoffRules.SenderRoute(DutyHandoffRules.Insights), resultsFrom = now.AddDays(-DutyHandoffRules.ResultDays) };
        var sources = (await c.QueryAsync<InboxSource>(new CommandDefinition(SourceSql, args, cancellationToken: ct))).ToList();
        sources.AddRange(await c.QueryAsync<InboxSource>(new CommandDefinition(DutyForMeSql, args, cancellationToken: ct)));
        sources.AddRange(await c.QueryAsync<InboxSource>(new CommandDefinition(DutySentSql, args, cancellationToken: ct)));
        foreach (var s in sources)
        {
            s.SinceUtc = Utc(s.SinceUtc);
            if (s.AssignedAtUtc is { } at) s.AssignedAtUtc = Utc(at);
        }
        // A notice about a place the reader no longer sees is left out (HUB-05).
        var notices = (await c.QueryAsync<InboxNotice>(new CommandDefinition($"""
            SELECT TOP (200) n.PublicId AS NotificationId, n.NotificationTypeCode AS TypeCode, n.Title, n.Summary, n.TargetRoute AS Route, n.RelatedEntityPublicId AS SubjectId, n.CreatedAtUtc
            FROM app.AppNotification n
            WHERE n.AppUserKey = @userKey AND n.IsRead = 0 AND NOT EXISTS(SELECT 1 FROM comm.Delivery d JOIN comm.Event v ON v.EventKey = d.EventKey
                  WHERE d.AppNotificationKey = n.AppNotificationKey AND v.PropertyKey IS NOT NULL AND v.PropertyKey NOT IN {Allowed})
            ORDER BY n.CreatedAtUtc DESC, n.AppNotificationKey DESC
            """, args, cancellationToken: ct))).ToList();
        foreach (var n in notices) n.CreatedAtUtc = Utc(n.CreatedAtUtc);
        var snoozes = (await c.QueryAsync<(string SubjectType, Guid SubjectId, DateTime UntilUtc)>(new CommandDefinition(
            "SELECT SubjectTypeCode, SubjectPublicId, UntilUtc FROM app.Mute WHERE AppUserKey = @userKey AND KindCode = N'SNOOZE' AND UntilUtc > @now", args, cancellationToken: ct)))
            .Select(s => new InboxSnooze(s.SubjectType, s.SubjectId, Utc(s.UntilUtc))).ToList();
        var reminded = (await c.QueryAsync<string>(new CommandDefinition("SELECT RIGHT(DedupText, 36) FROM comm.Event WHERE DedupText LIKE @remind", args, cancellationToken: ct)))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        return new InboxFacts(sources, notices, snoozes, reminded);
    }

    public Task SnoozeAsync(long userKey, DateTime now, string subjectType, Guid subjectId, DateTime untilUtc, CancellationToken ct) =>
        UpsertMuteAsync(userKey, now, "SNOOZE", subjectType, subjectId, untilUtc, ct);

    public Task UnsnoozeAsync(long userKey, string subjectType, Guid subjectId, CancellationToken ct) => DeleteMuteAsync(userKey, "SNOOZE", subjectType, subjectId, ct);

    public Task SetMuteAsync(long userKey, DateTime now, string subjectType, Guid subjectId, bool muted, CancellationToken ct) =>
        muted ? UpsertMuteAsync(userKey, now, "MUTE", subjectType, subjectId, null, ct) : DeleteMuteAsync(userKey, "MUTE", subjectType, subjectId, ct);

    private async Task UpsertMuteAsync(long userKey, DateTime now, string kind, string subjectType, Guid subjectId, DateTime? untilUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.Mute WITH (UPDLOCK, HOLDLOCK) SET UntilUtc = @untilUtc, CreatedAtUtc = @now WHERE AppUserKey = @userKey AND KindCode = @kind AND SubjectTypeCode = @subjectType AND SubjectPublicId = @subjectId;
            IF @@ROWCOUNT = 0 INSERT app.Mute(AppUserKey, KindCode, SubjectTypeCode, SubjectPublicId, UntilUtc, CreatedAtUtc) VALUES(@userKey, @kind, @subjectType, @subjectId, @untilUtc, @now);
            """, new { userKey, now, kind, subjectType, subjectId, untilUtc }, cancellationToken: ct));
    }

    private async Task DeleteMuteAsync(long userKey, string kind, string subjectType, Guid subjectId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("DELETE app.Mute WHERE AppUserKey = @userKey AND KindCode = @kind AND SubjectTypeCode = @subjectType AND SubjectPublicId = @subjectId",
            new { userKey, kind, subjectType, subjectId }, cancellationToken: ct));
    }

    public async Task<bool> RemindAsync(long userKey, DateTime now, DateOnly today, InboxSource source, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var dedup = InboxRules.RemindDedup(userKey, source.RowId!.Value, today);
        if (await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM comm.Event WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup", new { dedup }, tx, cancellationToken: ct)) > 0)
            return false;
        var isException = source.SubjectType == "EXCEPTION";
        var propertyKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            isException ? "SELECT PropertyKey FROM app.Exception WHERE PublicId = @id" : "SELECT PropertyKey FROM app.ActionItem WHERE PublicId = @id", new { id = source.SubjectId }, tx, cancellationToken: ct));
        var from = await c.ExecuteScalarAsync<string>(new CommandDefinition("SELECT DisplayName FROM app.AppUser WHERE AppUserKey = @userKey", new { userKey }, tx, cancellationToken: ct));
        await hub.PublishAsync(c, tx, new CommMessage(isException ? "REMINDER_EXCEPTION" : "REMINDER_ACTION", [source.OtherUserKey!.Value], $"{from} sent a reminder", source.Title, now)
        {
            SubjectId = source.SubjectId, PropertyKey = propertyKey, Route = source.Route, ActorUserKey = userKey, DedupText = dedup,
        }, ct);
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<int> ReadManyAsync(long userKey, DateTime now, IReadOnlyCollection<Guid> notificationIds, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.AppNotification SET IsRead = 1, ReadAtUtc = @now WHERE AppUserKey = @userKey AND IsRead = 0 AND PublicId IN @notificationIds",
            new { userKey, now, notificationIds }, cancellationToken: ct));
    }

    public async Task<(IReadOnlyList<CommPreferenceData> Preferences, int? QuietStart, int? QuietEnd, IReadOnlyList<CommMuteData> Mutes)> SettingsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var preferences = (await c.QueryAsync<(string KindCode, string ChannelCode, string ModeCode)>(new CommandDefinition(
            "SELECT KindCode, ChannelCode, ModeCode FROM comm.Preference WHERE AppUserKey = @userKey ORDER BY KindCode, ChannelCode", new { userKey }, cancellationToken: ct)))
            .Select(p => new CommPreferenceData(p.KindCode, p.ChannelCode, p.ModeCode)).ToList();
        var quiet = await c.QuerySingleOrDefaultAsync<(short Start, short End)?>(new CommandDefinition(
            "SELECT QuietStartMinute, QuietEndMinute FROM comm.StaffSetting WHERE AppUserKey = @userKey", new { userKey }, cancellationToken: ct));
        var mutes = (await c.QueryAsync<(string SubjectType, Guid SubjectId)>(new CommandDefinition(
            "SELECT SubjectTypeCode, SubjectPublicId FROM app.Mute WHERE AppUserKey = @userKey AND KindCode = N'MUTE' AND (UntilUtc IS NULL OR UntilUtc > @now) ORDER BY CreatedAtUtc DESC",
            new { userKey, now }, cancellationToken: ct))).Select(m => new CommMuteData(m.SubjectType, m.SubjectId)).ToList();
        return (preferences, quiet?.Start, quiet?.End, mutes);
    }

    public async Task SaveSettingsAsync(long userKey, IReadOnlyList<CommPreferenceData> preferences, int? quietStart, int? quietEnd, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            DELETE comm.Preference WHERE AppUserKey = @userKey;
            DELETE comm.StaffSetting WHERE AppUserKey = @userKey;
            IF @quietStart IS NOT NULL INSERT comm.StaffSetting(AppUserKey, QuietStartMinute, QuietEndMinute) VALUES(@userKey, @quietStart, @quietEnd);
            """, new { userKey, quietStart, quietEnd }, tx, cancellationToken: ct));
        if (preferences.Count > 0)
            await c.ExecuteAsync(new CommandDefinition("INSERT comm.Preference(AppUserKey, KindCode, ChannelCode, ModeCode) VALUES(@userKey, @KindCode, @ChannelCode, @ModeCode)",
                preferences.Select(p => new { userKey, p.KindCode, p.ChannelCode, p.ModeCode }), tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }

    // Someone who may cover: an active person in the same access domain who already sees at least one of the caller's properties.
    private const string CanCover = """
        w.UserStatusCode = N'ACTIVE' AND w.AppUserKey <> @userKey AND w.AccessDomainCode = (SELECT AccessDomainCode FROM app.AppUser WHERE AppUserKey = @userKey)
        AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(w.AppUserKey, @now) t WHERE t.PropertyKey IN (SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @now)))
        """;

    public async Task<CoverData> CoverAsync(long userKey, DateTime now, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, today };
        var absences = (await c.QueryAsync<(Guid Id, string Name, DateOnly Start, DateOnly End, bool Cancelled)>(new CommandDefinition("""
            SELECT TOP (20) a.PublicId, w.DisplayName, a.StartDate, a.EndDate, CAST(CASE WHEN a.CancelledAtUtc IS NULL THEN 0 ELSE 1 END AS BIT)
            FROM app.Absence a JOIN app.AppUser w ON w.AppUserKey = a.CoverUserKey WHERE a.AppUserKey = @userKey ORDER BY a.StartDate DESC
            """, args, cancellationToken: ct))).Select(a => new AbsenceData(a.Id, a.Name, a.Start, a.End, a.Cancelled)).ToList();
        var covering = (await c.QueryAsync<(string Name, DateOnly End)>(new CommandDefinition("""
            SELECT u.DisplayName, a.EndDate FROM app.Absence a JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey
            WHERE a.CoverUserKey = @userKey AND a.CancelledAtUtc IS NULL AND a.StartDate <= @today AND a.EndDate >= @today ORDER BY u.DisplayName
            """, args, cancellationToken: ct))).Select(a => new CoverForData(a.Name, a.End)).ToList();
        var people = (await c.QueryAsync<(Guid Id, string Name)>(new CommandDefinition(
            $"SELECT TOP (200) w.PublicId, w.DisplayName FROM app.AppUser w WHERE {CanCover} ORDER BY w.DisplayName", args, cancellationToken: ct)))
            .Select(p => new CoverPersonData(p.Id, p.Name)).ToList();
        return new CoverData(absences, covering, people);
    }

    public async Task<CoverResult> AddCoverAsync(long userKey, DateTime now, Guid coverUserId, DateOnly start, DateOnly end, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var args = new { userKey, now, coverUserId, start, end };
        var cover = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(
            $"SELECT w.AppUserKey FROM app.AppUser w WHERE w.PublicId = @coverUserId AND {CanCover}", args, tx, cancellationToken: ct));
        if (cover is null) return CoverResult.InvalidPerson;
        if (await c.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT COUNT(*) FROM app.Absence WITH (UPDLOCK, HOLDLOCK) WHERE AppUserKey = @userKey AND CancelledAtUtc IS NULL AND StartDate <= @end AND EndDate >= @start",
                args, tx, cancellationToken: ct)) > 0) return CoverResult.Overlap;
        await c.ExecuteAsync(new CommandDefinition("INSERT app.Absence(AppUserKey, CoverUserKey, StartDate, EndDate, CreatedAtUtc) VALUES(@userKey, @cover, @start, @end, @now)",
            new { userKey, cover, start, end, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return CoverResult.Ok;
    }

    public async Task<bool> CancelCoverAsync(long userKey, DateTime now, Guid absenceId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.Absence SET CancelledAtUtc = @now WHERE PublicId = @absenceId AND AppUserKey = @userKey AND CancelledAtUtc IS NULL",
            new { userKey, now, absenceId }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<CoveredItemData>?> CoveredAsync(long userKey, DateTime now, Guid absenceId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var absence = await c.QuerySingleOrDefaultAsync<(DateOnly Start, DateOnly End)?>(new CommandDefinition(
            "SELECT StartDate, EndDate FROM app.Absence WHERE PublicId = @absenceId AND AppUserKey = @userKey", new { userKey, absenceId }, cancellationToken: ct));
        if (absence is not { } a) return null;
        var from = a.Start.ToDateTime(TimeOnly.MinValue);
        var to = a.End.AddDays(1).ToDateTime(TimeOnly.MinValue);
        return (await c.QueryAsync<(string Title, string CoverName, DateTime At, string? Route)>(new CommandDefinition($"""
            SELECT TOP (100) v.Title + N': ' + v.Summary, w.DisplayName, v.OccurredAtUtc, v.TargetRoute
            FROM comm.Delivery d JOIN comm.Event v ON v.EventKey = d.EventKey JOIN app.AppUser w ON w.AppUserKey = d.AppUserKey
            WHERE d.CoveringForUserKey = @userKey AND d.ChannelCode = N'IN_APP' AND d.CreatedAtUtc >= @from AND d.CreatedAtUtc < @to
              AND (v.PropertyKey IS NULL OR v.PropertyKey IN {Allowed})
            ORDER BY v.OccurredAtUtc DESC
            """, new { userKey, now, from, to }, cancellationToken: ct))).Select(r => new CoveredItemData(r.Title, r.CoverName, Utc(r.At), r.Route)).ToList();
    }

    public async Task<IReadOnlyList<DeliveryActivityData>> ActivityAsync(long userKey, DateTime now, string subjectType, Guid subjectId, bool isManager, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<(string Name, string Code, DateTime At, string Channel, string Outcome, bool Simulated, string Reason)>(new CommandDefinition($"""
            SELECT TOP (100) u.DisplayName, v.EventCode, d.CreatedAtUtc, d.ChannelCode, d.OutcomeCode, d.IsSimulated, d.ReasonCode
            FROM comm.Event v JOIN comm.Delivery d ON d.EventKey = v.EventKey JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey
            WHERE v.SubjectTypeCode = @subjectType AND v.SubjectPublicId = @subjectId
              AND (v.PropertyKey IN {Allowed} AND @isManager = 1 OR v.ActorUserKey = @userKey AND (v.PropertyKey IS NULL OR v.PropertyKey IN {Allowed}))
            ORDER BY d.CreatedAtUtc DESC, d.DeliveryKey DESC
            """, new { userKey, now, subjectType, subjectId, isManager }, cancellationToken: ct)))
            .Select(r => new DeliveryActivityData(r.Name, CommCatalog.Find(r.Code)?.Label ?? r.Code, Utc(r.At), r.Channel, r.Outcome, r.Simulated, r.Reason)).ToList();
    }

    public async Task<(CommMeasureFacts Facts, IReadOnlyList<AssignmentFact> Assignments)> MeasuresAsync(long userKey, DateTime now, DateTime fromUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, fromUtc };
        var facts = await c.QuerySingleAsync<CommMeasureFacts>(new CommandDefinition($"""
            WITH open_exceptions AS (
              SELECT CASE WHEN EXISTS(SELECT 1 FROM app.ExceptionAssignment x WHERE x.ExceptionKey = e.ExceptionKey AND x.EndedAtUtc IS NULL) THEN 1 ELSE 0 END AS Owned
              FROM app.Exception e WHERE e.StatusCode IN(N'OPEN', N'IN_PROGRESS') AND e.PropertyKey IN {Allowed}),
            notices AS (
              SELECT d.AppUserKey, CASE WHEN v.AttentionCode = N'INFO' THEN 0 ELSE 1 END AS Asks
              FROM comm.Delivery d JOIN comm.Event v ON v.EventKey = d.EventKey
              WHERE d.ChannelCode = N'IN_APP' AND d.OutcomeCode = N'SENT' AND d.CreatedAtUtc >= @fromUtc AND d.CreatedAtUtc <= @now AND v.PropertyKey IN {Allowed}),
            questions AS (
              SELECT CASE WHEN q.AnsweredAtUtc IS NULL THEN 0 ELSE 1 END AS Answered
              FROM app.ActionRequest q JOIN app.ActionItem a ON a.ActionItemKey = q.ActionItemKey
              WHERE q.CreatedAtUtc >= @fromUtc AND q.CreatedAtUtc <= @now AND a.PropertyKey IN {Allowed})
            SELECT (SELECT COUNT(*) FROM open_exceptions) AS OpenExceptions, (SELECT COUNT(*) FROM open_exceptions WHERE Owned = 1) AS OwnedExceptions,
              (SELECT COUNT(*) FROM notices) AS NoticesSent, (SELECT COUNT(*) FROM notices WHERE Asks = 1) AS ActionNoticesSent, (SELECT COUNT(DISTINCT AppUserKey) FROM notices) AS PeopleTold,
              (SELECT COUNT(*) FROM questions) AS QuestionsAsked, (SELECT COUNT(*) FROM questions WHERE Answered = 1) AS QuestionsAnswered
            """, args, cancellationToken: ct));
        var assignments = (await c.QueryAsync<AssignmentFact>(new CommandDefinition($"""
            SELECT e.SeverityCode, x.AssignedAtUtc, x.AcknowledgedAtUtc FROM app.ExceptionAssignment x JOIN app.Exception e ON e.ExceptionKey = x.ExceptionKey
            WHERE x.AssignedAtUtc >= @fromUtc AND x.AssignedAtUtc <= @now AND e.PropertyKey IN {Allowed}
            """, args, cancellationToken: ct))).ToList();
        foreach (var a in assignments)
        {
            a.AssignedAtUtc = Utc(a.AssignedAtUtc);
            if (a.AcknowledgedAtUtc is { } at) a.AcknowledgedAtUtc = Utc(at);
        }
        return (facts, assignments);
    }

    private static DateTime Utc(DateTime at) => DateTime.SpecifyKind(at, DateTimeKind.Utc);
}
