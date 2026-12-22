using Dapper;

namespace CampusInsights.Api.Data;

// Rows of the community assistant (LVP5). Keys never leave the API. A dated row carries either a date or a day offset from today (seeded rows).
public sealed class AssistantSelfRow
{
    public long UserKey { get; set; } public long PropertyKey { get; set; } public string PropertyName { get; set; } = ""; public string StaffName { get; set; } = "";
    public DateOnly StartDate { get; set; } public DateOnly EndDate { get; set; }
}
public sealed class AssistantShiftRow { public Guid Id { get; set; } public bool Mine { get; set; } public string StaffName { get; set; } = ""; public DateOnly ShiftDate { get; set; } public int StartMinute { get; set; } public int EndMinute { get; set; } public string RoleText { get; set; } = ""; public bool Acknowledged { get; set; } public string? RequestKind { get; set; } public string? DecisionCode { get; set; } }
public sealed class AssistantDutyRow
{
    public long Key { get; set; } public Guid Id { get; set; } public string Title { get; set; } = ""; public string PurposeText { get; set; } = ""; public string PlaceText { get; set; } = "";
    public DateOnly DueDate { get; set; } public int DueMinute { get; set; } public string SafetyText { get; set; } = ""; public string EscalationText { get; set; } = "";
    public bool EvidenceRequired { get; set; } public string? CourseCode { get; set; } public string StateCode { get; set; } = "";
}
public sealed class AssistantStepRow { public long DutyKey { get; set; } public Guid Id { get; set; } public string StepText { get; set; } = ""; public bool Done { get; set; } }
public sealed class AssistantEventRow { public long Key { get; set; } public Guid Id { get; set; } public string Title { get; set; } = ""; public string PlaceText { get; set; } = ""; public DateOnly EventDate { get; set; } public int StartMinute { get; set; } public int DurationMinutes { get; set; } public int Going { get; set; } public int? Capacity { get; set; } public int Attended { get; set; } public string? CodeText { get; set; } public DateTime? ExpiresAtUtc { get; set; } }
public sealed class AssistantEventStepRow { public long EventKey { get; set; } public string StepCode { get; set; } = ""; public string? ExceptionText { get; set; } }
public sealed class AssistantInspectionRow { public Guid Id { get; set; } public string AreaCode { get; set; } = ""; public string FailedCodes { get; set; } = ""; public string? NoteText { get; set; } public string? PhotoCode { get; set; } public string? FiledRef { get; set; } public DateTime AtUtc { get; set; } }
public sealed class AssistantAnnouncementRow { public Guid Id { get; set; } public string Title { get; set; } = ""; public string BodyText { get; set; } = ""; public string AudienceCode { get; set; } = ""; public string StateCode { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class AssistantConcernRow { public Guid Id { get; set; } public string CategoryCode { get; set; } = ""; public string PlaceCode { get; set; } = ""; public string UrgencyCode { get; set; } = ""; public bool Danger { get; set; } public DateTime AtUtc { get; set; } }
public sealed class AssistantTrainingRow { public string CourseCode { get; set; } = ""; public string CourseVersion { get; set; } = ""; public DateOnly? CompletedDate { get; set; } public DateOnly? ExpiresDate { get; set; } public string? ValidatedByText { get; set; } }

public sealed record AssistantRead(IReadOnlyList<AssistantShiftRow> Shifts, IReadOnlyList<AssistantDutyRow> Duties, IReadOnlyList<AssistantStepRow> Steps, IReadOnlyList<AssistantEventRow> Events,
    IReadOnlyList<AssistantEventStepRow> EventSteps, IReadOnlyList<AssistantInspectionRow> Inspections, IReadOnlyList<AssistantAnnouncementRow> Announcements, IReadOnlyList<AssistantConcernRow> Concerns,
    IReadOnlyList<DeskHandoffRow> Handoffs, IReadOnlyList<AssistantTrainingRow> Training);

/// <summary>What a resident's check-in found.</summary>
public enum CheckInResult { Recorded, AlreadyIn, NoMatch }

/// <summary>
/// The community assistant's data (LVP5). <see cref="SelfAsync"/> needs a current appointment at an allowed property; every other staff call takes that row and reads or writes only within it,
/// and only the caller's own shifts and duties. A false result means the item is not there, or is not in a state that allows the step.
/// </summary>
public interface IAssistantStore
{
    Task<AssistantSelfRow?> SelfAsync(long userKey, DateOnly today, DateTime nowUtc, CancellationToken ct);
    Task<AssistantRead> ReadAsync(AssistantSelfRow me, DateOnly today, int daysAhead, CancellationToken ct);
    Task<bool> AcknowledgeShiftAsync(AssistantSelfRow me, Guid shiftId, DateTime nowUtc, CancellationToken ct);
    Task<bool> RequestShiftAsync(AssistantSelfRow me, Guid shiftId, string kind, string note, DateTime nowUtc, CancellationToken ct);
    Task<bool> DoneStepAsync(AssistantSelfRow me, Guid dutyId, Guid stepId, DateTime nowUtc, CancellationToken ct);
    Task<bool> CompleteDutyAsync(AssistantSelfRow me, Guid dutyId, string? evidence, DateTime nowUtc, CancellationToken ct);
    Task<bool> EscalateDutyAsync(AssistantSelfRow me, Guid dutyId, string note, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetEventStepAsync(AssistantSelfRow me, Guid eventId, string stepCode, bool done, string? exception, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetCodeAsync(AssistantSelfRow me, Guid eventId, string code, DateOnly today, DateTime expiresUtc, CancellationToken ct);
    Task AddInspectionAsync(AssistantSelfRow me, string area, int listVersion, string passed, string failed, string? note, string? photo, string? filedRef, DateTime nowUtc, CancellationToken ct);
    Task AddAnnouncementAsync(AssistantSelfRow me, string template, string audience, string title, string body, DateTime nowUtc, CancellationToken ct);
    Task AddConcernAsync(AssistantSelfRow me, string category, string place, string urgency, bool danger, DateTime nowUtc, CancellationToken ct);
    Task AddHandoffAsync(AssistantSelfRow me, string priority, string text, DateTime nowUtc, CancellationToken ct);
    Task<bool> AcknowledgeHandoffAsync(AssistantSelfRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct);
    /// <summary>A resident's own check-in: the account's own profile, an event at its property today, and the current code.</summary>
    Task<CheckInResult> CheckInAsync(long userKey, Guid eventId, string code, DateOnly today, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperAssistantStore(IDbConnectionFactory db) : IAssistantStore
{
    private const string SelfSql = """
        SELECT TOP 1 u.AppUserKey AS UserKey, p.PropertyKey, p.PropertyName, u.DisplayName AS StaffName, a.StartDate, COALESCE(a.EndDate, DATEADD(DAY, a.EndOffsetDays, @today)) AS EndDate
        FROM app.AppUser u
        JOIN app.Relationship r ON r.AppUserKey = u.AppUserKey AND r.ProductCode = N'living' AND r.RelationshipCode = N'COMMUNITY_ASSISTANT'
        JOIN app.StaffAppointment a ON a.AppUserKey = u.AppUserKey
        CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @nowUtc) al
        JOIN dw.DimProperty p ON p.PropertyKey = al.PropertyKey AND p.PropertyKey = a.PropertyKey
        WHERE u.AppUserKey = @userKey AND a.StartDate <= @today AND COALESCE(a.EndDate, DATEADD(DAY, a.EndOffsetDays, @today)) >= @today
        """;

    private const string EventDay = "COALESCE(e.EventDate, DATEADD(DAY, e.OffsetDays, @today))";

    private const string ReadSql = $"""
        SELECT s.PublicId AS Id, CAST(CASE WHEN s.AppUserKey = @UserKey THEN 1 ELSE 0 END AS BIT) AS Mine, s.StaffName, COALESCE(s.ShiftDate, DATEADD(DAY, s.OffsetDays, @today)) AS ShiftDate,
               s.StartMinute, s.EndMinute, s.RoleText, CAST(CASE WHEN s.AcknowledgedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Acknowledged, q.KindCode AS RequestKind, q.DecisionCode
        FROM app.StaffShift s LEFT JOIN app.StaffShiftRequest q ON q.StaffShiftKey = s.StaffShiftKey
        WHERE s.PropertyKey = @PropertyKey AND COALESCE(s.ShiftDate, DATEADD(DAY, s.OffsetDays, @today)) >= @today
        ORDER BY ShiftDate, s.StartMinute, s.StaffShiftKey;
        SELECT d.StaffDutyKey AS [Key], d.PublicId AS Id, d.Title, d.PurposeText, d.PlaceText, COALESCE(d.DueDate, DATEADD(DAY, d.OffsetDays, @today)) AS DueDate, d.DueMinute, d.SafetyText, d.EscalationText,
               d.EvidenceRequired, d.CourseCode, d.StateCode
        FROM app.StaffDuty d WHERE d.PropertyKey = @PropertyKey AND d.AssigneeUserKey = @UserKey ORDER BY DueDate, d.DueMinute, d.StaffDutyKey;
        SELECT s.StaffDutyKey AS DutyKey, s.PublicId AS Id, s.StepText, CAST(CASE WHEN s.DoneAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Done
        FROM app.StaffDutyStep s JOIN app.StaffDuty d ON d.StaffDutyKey = s.StaffDutyKey WHERE d.PropertyKey = @PropertyKey AND d.AssigneeUserKey = @UserKey ORDER BY s.StaffDutyKey, s.StepNo;
        SELECT e.CommunityEventKey AS [Key], e.PublicId AS Id, e.Title, e.PlaceText, {EventDay} AS EventDate, e.StartMinute, e.DurationMinutes,
               e.SeedGoing + (SELECT COUNT(*) FROM app.CommunityRsvp r WHERE r.CommunityEventKey = e.CommunityEventKey) AS Going, e.Capacity,
               (SELECT COUNT(*) FROM app.EventAttendance x WHERE x.CommunityEventKey = e.CommunityEventKey) AS Attended, c.CodeText, c.ExpiresAtUtc
        FROM app.CommunityEvent e LEFT JOIN app.EventCheckInCode c ON c.CommunityEventKey = e.CommunityEventKey
        WHERE e.PropertyKey = @PropertyKey AND e.CancelledAtUtc IS NULL AND {EventDay} BETWEEN @today AND DATEADD(DAY, @daysAhead, @today)
        ORDER BY EventDate, e.StartMinute, e.CommunityEventKey;
        SELECT s.CommunityEventKey AS EventKey, s.StepCode, s.ExceptionText FROM app.StaffEventStep s JOIN app.CommunityEvent e ON e.CommunityEventKey = s.CommunityEventKey WHERE e.PropertyKey = @PropertyKey;
        SELECT TOP 20 PublicId AS Id, AreaCode, FailedCodes, NoteText, PhotoCode, FiledRef, CreatedAtUtc AS AtUtc FROM app.CommonAreaInspection WHERE PropertyKey = @PropertyKey AND ByUserKey = @UserKey ORDER BY CommonAreaInspectionKey DESC;
        SELECT PublicId AS Id, Title, BodyText, AudienceCode, StateCode, CreatedAtUtc AS AtUtc FROM app.StaffAnnouncement WHERE PropertyKey = @PropertyKey AND ByUserKey = @UserKey ORDER BY StaffAnnouncementKey DESC;
        SELECT TOP 20 PublicId AS Id, CategoryCode, PlaceCode, UrgencyCode, Danger, CreatedAtUtc AS AtUtc FROM app.ConcernRoute WHERE PropertyKey = @PropertyKey AND ByUserKey = @UserKey ORDER BY ConcernRouteKey DESC;
        SELECT h.PublicId AS Id, h.PriorityCode, h.BodyText, h.FromUserKey, f.DisplayName AS FromName, a.DisplayName AS AcknowledgedName, h.CreatedAtUtc AS AtUtc
        FROM app.DeskHandoff h JOIN app.AppUser f ON f.AppUserKey = h.FromUserKey LEFT JOIN app.AppUser a ON a.AppUserKey = h.AcknowledgedByUserKey
        WHERE h.PropertyKey = @PropertyKey ORDER BY h.DeskHandoffKey DESC;
        SELECT CourseCode, CourseVersion, COALESCE(CompletedDate, DATEADD(DAY, CompletedOffsetDays, @today)) AS CompletedDate, COALESCE(ExpiresDate, DATEADD(DAY, ExpiresOffsetDays, @today)) AS ExpiresDate, ValidatedByText
        FROM app.StaffTraining WHERE AppUserKey = @UserKey ORDER BY StaffTrainingKey;
        """;

    private async Task<int> ExecAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<AssistantSelfRow?> SelfAsync(long userKey, DateOnly today, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<AssistantSelfRow>(new CommandDefinition(SelfSql, new { userKey, today, nowUtc }, cancellationToken: ct));
    }

    public async Task<AssistantRead> ReadAsync(AssistantSelfRow me, DateOnly today, int daysAhead, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var g = await c.QueryMultipleAsync(new CommandDefinition(ReadSql, new { me.PropertyKey, me.UserKey, today, daysAhead }, cancellationToken: ct));
        return new AssistantRead(
            (await g.ReadAsync<AssistantShiftRow>()).ToList(), (await g.ReadAsync<AssistantDutyRow>()).ToList(), (await g.ReadAsync<AssistantStepRow>()).ToList(), (await g.ReadAsync<AssistantEventRow>()).ToList(),
            (await g.ReadAsync<AssistantEventStepRow>()).ToList(), (await g.ReadAsync<AssistantInspectionRow>()).ToList(), (await g.ReadAsync<AssistantAnnouncementRow>()).ToList(),
            (await g.ReadAsync<AssistantConcernRow>()).ToList(), (await g.ReadAsync<DeskHandoffRow>()).ToList(), (await g.ReadAsync<AssistantTrainingRow>()).ToList());
    }

    public async Task<bool> AcknowledgeShiftAsync(AssistantSelfRow me, Guid shiftId, DateTime nowUtc, CancellationToken ct) => await ExecAsync(
        "UPDATE app.StaffShift SET AcknowledgedAtUtc = @nowUtc WHERE PublicId = @shiftId AND AppUserKey = @UserKey AND PropertyKey = @PropertyKey AND AcknowledgedAtUtc IS NULL",
        new { me.UserKey, me.PropertyKey, shiftId, nowUtc }, ct) == 1;

    public async Task<bool> RequestShiftAsync(AssistantSelfRow me, Guid shiftId, string kind, string note, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        INSERT INTO app.StaffShiftRequest(StaffShiftKey, KindCode, NoteText, CreatedAtUtc)
        SELECT s.StaffShiftKey, @kind, @note, @nowUtc FROM app.StaffShift s
        WHERE s.PublicId = @shiftId AND s.AppUserKey = @UserKey AND s.PropertyKey = @PropertyKey AND NOT EXISTS(SELECT 1 FROM app.StaffShiftRequest q WHERE q.StaffShiftKey = s.StaffShiftKey)
        """, new { me.UserKey, me.PropertyKey, shiftId, kind, note, nowUtc }, ct) == 1;

    public async Task<bool> DoneStepAsync(AssistantSelfRow me, Guid dutyId, Guid stepId, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE s SET s.DoneAtUtc = @nowUtc FROM app.StaffDutyStep s JOIN app.StaffDuty d ON d.StaffDutyKey = s.StaffDutyKey
        WHERE s.PublicId = @stepId AND d.PublicId = @dutyId AND d.AssigneeUserKey = @UserKey AND d.PropertyKey = @PropertyKey AND d.StateCode = N'OPEN' AND s.DoneAtUtc IS NULL
        """, new { me.UserKey, me.PropertyKey, dutyId, stepId, nowUtc }, ct) == 1;

    public async Task<bool> CompleteDutyAsync(AssistantSelfRow me, Guid dutyId, string? evidence, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE d SET d.StateCode = N'DONE', d.EvidenceRef = @evidence, d.ClosedAtUtc = @nowUtc FROM app.StaffDuty d
        WHERE d.PublicId = @dutyId AND d.AssigneeUserKey = @UserKey AND d.PropertyKey = @PropertyKey AND d.StateCode = N'OPEN'
          AND NOT EXISTS(SELECT 1 FROM app.StaffDutyStep s WHERE s.StaffDutyKey = d.StaffDutyKey AND s.DoneAtUtc IS NULL)
        """, new { me.UserKey, me.PropertyKey, dutyId, evidence, nowUtc }, ct) == 1;

    public async Task<bool> EscalateDutyAsync(AssistantSelfRow me, Guid dutyId, string note, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE app.StaffDuty SET StateCode = N'ESCALATED', EscalationNote = @note, ClosedAtUtc = @nowUtc
        WHERE PublicId = @dutyId AND AssigneeUserKey = @UserKey AND PropertyKey = @PropertyKey AND StateCode = N'OPEN'
        """, new { me.UserKey, me.PropertyKey, dutyId, note, nowUtc }, ct) == 1;

    public async Task<bool> SetEventStepAsync(AssistantSelfRow me, Guid eventId, string stepCode, bool done, string? exception, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SET XACT_ABORT ON;
            DECLARE @key BIGINT = (SELECT CommunityEventKey FROM app.CommunityEvent WHERE PublicId = @eventId AND PropertyKey = @PropertyKey AND CancelledAtUtc IS NULL);
            IF @key IS NULL SELECT 0;
            ELSE
            BEGIN
                BEGIN TRANSACTION;
                DELETE FROM app.StaffEventStep WHERE CommunityEventKey = @key AND StepCode = @stepCode;
                IF @done = 1 INSERT INTO app.StaffEventStep(CommunityEventKey, StepCode, ByUserKey, DoneAtUtc, ExceptionText) VALUES(@key, @stepCode, @UserKey, @nowUtc, @exception);
                COMMIT TRANSACTION;
                SELECT 1;
            END
            """, new { me.UserKey, me.PropertyKey, eventId, stepCode, done, exception, nowUtc }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> SetCodeAsync(AssistantSelfRow me, Guid eventId, string code, DateOnly today, DateTime expiresUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition($"""
            SET XACT_ABORT ON;
            DECLARE @key BIGINT = (SELECT e.CommunityEventKey FROM app.CommunityEvent e WHERE e.PublicId = @eventId AND e.PropertyKey = @PropertyKey AND e.CancelledAtUtc IS NULL AND {EventDay} = @today);
            IF @key IS NULL SELECT 0;
            ELSE
            BEGIN
                BEGIN TRANSACTION;
                DELETE FROM app.EventCheckInCode WHERE CommunityEventKey = @key;
                INSERT INTO app.EventCheckInCode(CommunityEventKey, CodeText, ExpiresAtUtc, ByUserKey) VALUES(@key, @code, @expiresUtc, @UserKey);
                COMMIT TRANSACTION;
                SELECT 1;
            END
            """, new { me.UserKey, me.PropertyKey, eventId, code, today, expiresUtc }, cancellationToken: ct)) == 1;
    }

    public Task AddInspectionAsync(AssistantSelfRow me, string area, int listVersion, string passed, string failed, string? note, string? photo, string? filedRef, DateTime nowUtc, CancellationToken ct) => ExecAsync("""
        INSERT INTO app.CommonAreaInspection(PropertyKey, ByUserKey, AreaCode, ListVersion, PassedCodes, FailedCodes, NoteText, PhotoCode, FiledRef, CreatedAtUtc)
        VALUES(@PropertyKey, @UserKey, @area, @listVersion, @passed, @failed, @note, @photo, @filedRef, @nowUtc)
        """, new { me.PropertyKey, me.UserKey, area, listVersion, passed, failed, note, photo, filedRef, nowUtc }, ct);

    public Task AddAnnouncementAsync(AssistantSelfRow me, string template, string audience, string title, string body, DateTime nowUtc, CancellationToken ct) => ExecAsync("""
        INSERT INTO app.StaffAnnouncement(PropertyKey, ByUserKey, TemplateCode, AudienceCode, Title, BodyText, StateCode, CreatedAtUtc)
        VALUES(@PropertyKey, @UserKey, @template, @audience, @title, @body, N'PENDING', @nowUtc)
        """, new { me.PropertyKey, me.UserKey, template, audience, title, body, nowUtc }, ct);

    public Task AddConcernAsync(AssistantSelfRow me, string category, string place, string urgency, bool danger, DateTime nowUtc, CancellationToken ct) => ExecAsync(
        "INSERT INTO app.ConcernRoute(PropertyKey, ByUserKey, CategoryCode, PlaceCode, UrgencyCode, Danger, CreatedAtUtc) VALUES(@PropertyKey, @UserKey, @category, @place, @urgency, @danger, @nowUtc)",
        new { me.PropertyKey, me.UserKey, category, place, urgency, danger, nowUtc }, ct);

    public Task AddHandoffAsync(AssistantSelfRow me, string priority, string text, DateTime nowUtc, CancellationToken ct) => ExecAsync(
        "INSERT INTO app.DeskHandoff(PropertyKey, PriorityCode, BodyText, FromUserKey, CreatedAtUtc) VALUES(@PropertyKey, @priority, @text, @UserKey, @nowUtc)",
        new { me.PropertyKey, me.UserKey, priority, text, nowUtc }, ct);

    public async Task<bool> AcknowledgeHandoffAsync(AssistantSelfRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE app.DeskHandoff SET AcknowledgedByUserKey = @UserKey, AcknowledgedAtUtc = @nowUtc
        WHERE PublicId = @handoffId AND PropertyKey = @PropertyKey AND AcknowledgedByUserKey IS NULL AND FromUserKey <> @UserKey
        """, new { me.PropertyKey, me.UserKey, handoffId, nowUtc }, ct) == 1;

    public async Task<CheckInResult> CheckInAsync(long userKey, Guid eventId, string code, DateOnly today, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (CheckInResult)await c.ExecuteScalarAsync<int>(new CommandDefinition($"""
            DECLARE @event BIGINT, @profile BIGINT;
            SELECT @event = e.CommunityEventKey, @profile = s.ResidentProfileKey
            FROM app.fnResidentSelf(@userKey) s
            JOIN app.CommunityEvent e ON e.PropertyKey = s.PropertyKey AND e.PublicId = @eventId AND e.CancelledAtUtc IS NULL AND {EventDay} = @today
            JOIN app.EventCheckInCode k ON k.CommunityEventKey = e.CommunityEventKey AND k.CodeText = @code AND k.ExpiresAtUtc > @nowUtc;
            IF @event IS NULL SELECT 2;
            ELSE IF EXISTS(SELECT 1 FROM app.EventAttendance WHERE CommunityEventKey = @event AND ResidentProfileKey = @profile) SELECT 1;
            ELSE
            BEGIN
                INSERT INTO app.EventAttendance(CommunityEventKey, ResidentProfileKey, CheckedInAtUtc) VALUES(@event, @profile, @nowUtc);
                SELECT 0;
            END
            """, new { userKey, eventId, code, today, nowUtc }, cancellationToken: ct));
    }
}
