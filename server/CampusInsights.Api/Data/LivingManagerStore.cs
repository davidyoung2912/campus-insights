using Dapper;

namespace CampusInsights.Api.Data;

// Rows of the community manager (LVP6). Keys never leave the API. A dated row carries either a date or a day offset from today (seeded rows).
public sealed class LivingManagerPropertyRow { public long UserKey { get; set; } public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string PropertyName { get; set; } = ""; public string StaffName { get; set; } = ""; }
public sealed class LivingManagerEntryRow { public Guid Id { get; set; } public string Title { get; set; } = ""; public string DetailText { get; set; } = ""; public string OwnerText { get; set; } = ""; public DateOnly EffectiveDate { get; set; } public DateOnly ReviewDate { get; set; } public string StateCode { get; set; } = ""; }
public sealed class LivingManagerEventRow { public Guid Id { get; set; } public string KindCode { get; set; } = ""; public string Title { get; set; } = ""; public string PlaceText { get; set; } = ""; public DateOnly EventDate { get; set; } public int StartMinute { get; set; } public int DurationMinutes { get; set; } public int Going { get; set; } public int? Capacity { get; set; } public bool Cancelled { get; set; } }
public sealed class LivingManagerAmenityRow { public Guid Id { get; set; } public string Label { get; set; } = ""; public int Capacity { get; set; } public int BookingsAhead { get; set; } public int Waiting { get; set; } public int Released { get; set; } }
public sealed class LivingManagerClosureRow { public Guid AmenityId { get; set; } public Guid Id { get; set; } public DateOnly FromDate { get; set; } public DateOnly ToDate { get; set; } public string ReasonCode { get; set; } = ""; }
public sealed class LivingManagerRecoveryRow { public Guid Id { get; set; } public string CategoryCode { get; set; } = ""; public string ReasonText { get; set; } = ""; public DateOnly OpenedDate { get; set; } public string StatusCode { get; set; } = ""; public string? ReplyText { get; set; } }
public sealed class LivingManagerRequestRow { public string CategoryCode { get; set; } = ""; public string StatusCode { get; set; } = ""; public DateOnly Reported { get; set; } public int? Rating { get; set; } public string? RatingNote { get; set; } }
public sealed class LivingManagerCallbackRow { public Guid Id { get; set; } public string TopicCode { get; set; } = ""; public string Unit { get; set; } = ""; public string UrgencyCode { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class LivingManagerPulseRow { public Guid Id { get; set; } public string QuestionText { get; set; } = ""; public DateTime AtUtc { get; set; } public int Sent { get; set; } public int Answered { get; set; } public int RatingSum { get; set; } }
public sealed class LivingManagerDutyRow { public Guid Id { get; set; } public string Title { get; set; } = ""; public string PlaceText { get; set; } = ""; public DateOnly DueDate { get; set; } public int DueMinute { get; set; } public string StateCode { get; set; } = ""; public string? EscalationNote { get; set; } public string? EvidenceRef { get; set; } }
public sealed class LivingManagerShiftRequestRow { public Guid ShiftId { get; set; } public string StaffName { get; set; } = ""; public DateOnly ShiftDate { get; set; } public int StartMinute { get; set; } public int EndMinute { get; set; } public string KindCode { get; set; } = ""; public string NoteText { get; set; } = ""; public string? DecisionCode { get; set; } }
public sealed class LivingManagerNoticeFlagRow { public string KindCode { get; set; } = ""; public string? Title { get; set; } public string NoteText { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class LivingManagerBroadcastRow { public string TemplateCode { get; set; } = ""; public string StatusCode { get; set; } = ""; public int AudienceSize { get; set; } public DateTime AtUtc { get; set; } }
public sealed class LivingManagerLeaseRow { public DateOnly StartDate { get; set; } public DateOnly EndDate { get; set; } public bool Answered { get; set; } }
public sealed class LivingManagerCountRow { public string Source { get; set; } = ""; public string Code { get; set; } = ""; public int Count { get; set; } }
public sealed class LivingManagerHandedRow { public string FindingCode { get; set; } = ""; public string OwnerCode { get; set; } = ""; }
public sealed class LivingManagerActionRow { public Guid Id { get; set; } public string Kind { get; set; } = ""; public string Label { get; set; } = ""; }
public sealed class LivingManagerUpdateRow { public Guid Id { get; set; } public string YouSaidText { get; set; } = ""; public string WeDidText { get; set; } = ""; public string ActionKind { get; set; } = ""; public string StateCode { get; set; } = ""; }

public sealed record LivingManagerRead(IReadOnlyList<LivingManagerEntryRow> Directory, IReadOnlyList<LivingManagerEventRow> Events, IReadOnlyList<LivingManagerAmenityRow> Amenities, IReadOnlyList<LivingManagerClosureRow> Closures,
    IReadOnlyList<LivingManagerRecoveryRow> Recovery, IReadOnlyList<LivingManagerRequestRow> Requests, IReadOnlyList<LivingManagerCallbackRow> Callbacks, IReadOnlyList<LivingManagerPulseRow> Pulses, string? AssistantName,
    IReadOnlyList<LivingManagerDutyRow> Duties, IReadOnlyList<LivingManagerShiftRequestRow> ShiftRequests, IReadOnlyList<DeskHandoffRow> Handoffs, IReadOnlyList<AssistantConcernRow> Concerns,
    IReadOnlyList<AssistantAnnouncementRow> Announcements, IReadOnlyList<LivingManagerNoticeFlagRow> NoticeFlags, IReadOnlyList<LivingManagerBroadcastRow> Broadcasts, IReadOnlyList<LivingManagerLeaseRow> Leases,
    IReadOnlyList<string> PausedRules, IReadOnlyList<LivingManagerCountRow> Counts, IReadOnlyList<LivingManagerHandedRow> Handed, IReadOnlyList<LivingManagerActionRow> Actions, IReadOnlyList<LivingManagerUpdateRow> Updates);

/// <summary>
/// The community manager's data (LVP6). <see cref="PropertiesAsync"/> returns the manager's allowed properties; every other call takes one of those rows and reads or writes only within it.
/// A false result means the item is not there, or is not in a state that allows the step.
/// </summary>
public interface ILivingManagerStore
{
    Task<IReadOnlyList<LivingManagerPropertyRow>> PropertiesAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<LivingManagerRead> ReadAsync(LivingManagerPropertyRow me, DateOnly today, int eventDaysAhead, int patternDays, CancellationToken ct);
    Task AddEntryAsync(LivingManagerPropertyRow me, string title, string detail, string owner, DateOnly effective, DateOnly review, CancellationToken ct);
    Task<bool> ApproveEntryAsync(LivingManagerPropertyRow me, Guid entryId, DateTime nowUtc, CancellationToken ct);
    Task AddEventAsync(LivingManagerPropertyRow me, string kind, string title, string detail, string place, DateOnly date, int start, int duration, int? capacity, CancellationToken ct);
    Task<bool> CancelEventAsync(LivingManagerPropertyRow me, Guid eventId, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddClosureAsync(LivingManagerPropertyRow me, Guid amenityId, DateOnly from, DateOnly to, string reason, CancellationToken ct);
    Task<bool> EndClosureAsync(LivingManagerPropertyRow me, Guid closureId, DateTime nowUtc, CancellationToken ct);
    Task<bool> ReplyRecoveryAsync(LivingManagerPropertyRow me, Guid caseId, string reply, bool close, DateOnly today, CancellationToken ct);
    Task<bool> CompleteCallbackAsync(LivingManagerPropertyRow me, Guid callbackId, CancellationToken ct);
    /// <summary>Publishes a question to every current resident of the property as an in-app pulse.</summary>
    Task<int> AddPulseAsync(LivingManagerPropertyRow me, string question, DateOnly today, DateTime nowUtc, CancellationToken ct);
    /// <summary>Assigns a duty to the property's appointed community assistant; false when there is none.</summary>
    Task<bool> AddDutyAsync(LivingManagerPropertyRow me, string title, string purpose, string place, DateOnly due, int dueMinute, bool evidence, DateOnly today, CancellationToken ct);
    Task<bool> DecideShiftAsync(LivingManagerPropertyRow me, Guid shiftId, string decision, DateTime nowUtc, CancellationToken ct);
    Task<bool> AcknowledgeHandoffAsync(LivingManagerPropertyRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Approves or returns a waiting announcement. An approved whole-building one is posted to the property's notices.</summary>
    Task<bool> DecideAnnouncementAsync(LivingManagerPropertyRow me, Guid announcementId, bool approve, DateOnly today, CancellationToken ct);
    Task SetRuleAsync(LivingManagerPropertyRow me, string ruleCode, bool paused, CancellationToken ct);
    Task<bool> HandFindingAsync(LivingManagerPropertyRow me, string findingCode, string owner, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddUpdateAsync(LivingManagerPropertyRow me, string youSaid, string weDid, Guid actionId, DateTime nowUtc, CancellationToken ct);
    Task<bool> PublishUpdateAsync(LivingManagerPropertyRow me, Guid updateId, DateOnly today, CancellationToken ct);
}

public sealed class DapperLivingManagerStore(IDbConnectionFactory db) : ILivingManagerStore
{
    private const string PropertiesSql = """
        SELECT u.AppUserKey AS UserKey, p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName, u.DisplayName AS StaffName
        FROM app.AppUser u
        JOIN app.Relationship r ON r.AppUserKey = u.AppUserKey AND r.ProductCode = N'living' AND r.RelationshipCode = N'COMMUNITY_MANAGER'
        CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @nowUtc) al
        JOIN dw.DimProperty p ON p.PropertyKey = al.PropertyKey
        WHERE u.AppUserKey = @userKey
        ORDER BY p.PropertyCode
        """;

    /// <summary>The residents of the property with their lease dates; names are never read here.</summary>
    private const string Leases = """
        (SELECT rp.ResidentProfileKey, rp.IsDemo, a.PropertyKey, n.UnitCode,
                COALESCE(rp.LeaseStartDate, DATEADD(DAY, rp.LeaseStartOffsetDays, @today)) AS StartDate, COALESCE(rp.LeaseEndDate, DATEADD(DAY, rp.LeaseEndOffsetDays, @today)) AS EndDate
         FROM app.ResidentProfile rp
         JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
         JOIN dw.DimUnit n ON n.UnitKey = a.UnitKey)
        """;

    private const string EventDay = "COALESCE(e.EventDate, DATEADD(DAY, e.OffsetDays, @today))";
    private const string RequestDay = "COALESCE(q.CreatedDate, DATEADD(DAY, q.OffsetDays, @today))";

    private const string ReadSql = $"""
        SELECT PublicId AS Id, Title, DetailText, OwnerText, EffectiveDate, ReviewDate, StateCode FROM app.ServiceDirectoryEntry WHERE PropertyKey = @PropertyKey ORDER BY Title, ServiceDirectoryEntryKey;
        SELECT e.PublicId AS Id, e.KindCode, e.Title, e.PlaceText, {EventDay} AS EventDate, e.StartMinute, e.DurationMinutes,
               e.SeedGoing + (SELECT COUNT(*) FROM app.CommunityRsvp r WHERE r.CommunityEventKey = e.CommunityEventKey) AS Going, e.Capacity,
               CAST(CASE WHEN e.CancelledAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Cancelled
        FROM app.CommunityEvent e WHERE e.PropertyKey = @PropertyKey AND {EventDay} BETWEEN @today AND DATEADD(DAY, @eventDaysAhead, @today) ORDER BY EventDate, e.StartMinute, e.CommunityEventKey;
        SELECT a.PublicId AS Id, a.Label, a.Capacity,
               (SELECT COUNT(*) FROM app.AmenityBooking b WHERE b.AmenityKey = a.AmenityKey AND b.CancelledAtUtc IS NULL AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) BETWEEN @today AND DATEADD(DAY, 6, @today)) AS BookingsAhead,
               (SELECT COUNT(*) FROM app.AmenityWaitlist w WHERE w.AmenityKey = a.AmenityKey AND w.BookDate >= @today) AS Waiting,
               (SELECT COUNT(*) FROM app.AmenityBooking b WHERE b.AmenityKey = a.AmenityKey AND b.ReleasedAtUtc IS NOT NULL AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) >= DATEADD(DAY, -30, @today)) AS Released
        FROM app.Amenity a WHERE a.PropertyKey = @PropertyKey ORDER BY a.Label;
        SELECT a.PublicId AS AmenityId, c.PublicId AS Id, c.FromDate, c.ToDate, c.ReasonCode FROM app.AmenityClosure c JOIN app.Amenity a ON a.AmenityKey = c.AmenityKey
        WHERE a.PropertyKey = @PropertyKey AND c.EndedAtUtc IS NULL AND c.ToDate >= @today ORDER BY c.FromDate, c.AmenityClosureKey;
        SELECT k.PublicId AS Id, q.CategoryCode, k.ReasonText, k.OpenedDate, k.StatusCode, k.ReplyText
        FROM app.ResidentRecoveryCase k JOIN app.ResidentRequest q ON q.ResidentRequestKey = k.ResidentRequestKey JOIN {Leases} l ON l.ResidentProfileKey = q.ResidentProfileKey
        WHERE l.PropertyKey = @PropertyKey AND k.OpenedDate <= @today ORDER BY CASE k.StatusCode WHEN N'OPEN' THEN 0 ELSE 1 END, k.OpenedDate;
        SELECT q.CategoryCode, q.StatusCode, {RequestDay} AS Reported, CAST(q.Rating AS INT) AS Rating, q.RatingNote
        FROM app.ResidentRequest q JOIN {Leases} l ON l.ResidentProfileKey = q.ResidentProfileKey
        WHERE l.PropertyKey = @PropertyKey AND {RequestDay} BETWEEN DATEADD(DAY, -@patternDays, @today) AND @today ORDER BY Reported DESC;
        SELECT c.PublicId AS Id, c.TopicCode, l.UnitCode AS Unit, c.UrgencyCode, c.CreatedAtUtc AS AtUtc
        FROM app.DeskCallback c JOIN {Leases} l ON l.ResidentProfileKey = c.ResidentProfileKey WHERE c.PropertyKey = @PropertyKey AND c.StateCode = N'ESCALATED' ORDER BY c.DeskCallbackKey;
        SELECT p.PublicId AS Id, p.QuestionText, p.CreatedAtUtc AS AtUtc, COUNT(t.ResidentTouchpointKey) AS Sent,
               COALESCE(SUM(CASE WHEN t.ResponseRating IS NOT NULL THEN 1 ELSE 0 END), 0) AS Answered, COALESCE(SUM(CAST(t.ResponseRating AS INT)), 0) AS RatingSum
        FROM app.ManagerPulse p LEFT JOIN app.ResidentTouchpoint t ON t.TemplateCode = p.TemplateCode
        WHERE p.PropertyKey = @PropertyKey GROUP BY p.PublicId, p.QuestionText, p.CreatedAtUtc, p.ManagerPulseKey ORDER BY p.ManagerPulseKey DESC;
        SELECT TOP 1 u.DisplayName FROM app.StaffAppointment a JOIN app.AppUser u ON u.AppUserKey = a.AppUserKey
        WHERE a.PropertyKey = @PropertyKey AND a.StartDate <= @today AND COALESCE(a.EndDate, DATEADD(DAY, a.EndOffsetDays, @today)) >= @today ORDER BY a.StaffAppointmentKey;
        SELECT TOP 30 PublicId AS Id, Title, PlaceText, COALESCE(DueDate, DATEADD(DAY, OffsetDays, @today)) AS DueDate, DueMinute, StateCode, EscalationNote, EvidenceRef
        FROM app.StaffDuty WHERE PropertyKey = @PropertyKey ORDER BY CASE StateCode WHEN N'ESCALATED' THEN 0 WHEN N'OPEN' THEN 1 ELSE 2 END, DueDate DESC, StaffDutyKey DESC;
        SELECT s.PublicId AS ShiftId, s.StaffName, COALESCE(s.ShiftDate, DATEADD(DAY, s.OffsetDays, @today)) AS ShiftDate, s.StartMinute, s.EndMinute, q.KindCode, q.NoteText, q.DecisionCode
        FROM app.StaffShiftRequest q JOIN app.StaffShift s ON s.StaffShiftKey = q.StaffShiftKey
        WHERE s.PropertyKey = @PropertyKey AND COALESCE(s.ShiftDate, DATEADD(DAY, s.OffsetDays, @today)) >= @today ORDER BY ShiftDate, s.StartMinute;
        SELECT TOP 20 h.PublicId AS Id, h.PriorityCode, h.BodyText, h.FromUserKey, f.DisplayName AS FromName, a.DisplayName AS AcknowledgedName, h.CreatedAtUtc AS AtUtc
        FROM app.DeskHandoff h JOIN app.AppUser f ON f.AppUserKey = h.FromUserKey LEFT JOIN app.AppUser a ON a.AppUserKey = h.AcknowledgedByUserKey
        WHERE h.PropertyKey = @PropertyKey ORDER BY h.DeskHandoffKey DESC;
        SELECT TOP 20 PublicId AS Id, CategoryCode, PlaceCode, UrgencyCode, Danger, CreatedAtUtc AS AtUtc FROM app.ConcernRoute WHERE PropertyKey = @PropertyKey ORDER BY ConcernRouteKey DESC;
        SELECT TOP 20 PublicId AS Id, Title, BodyText, AudienceCode, StateCode, CreatedAtUtc AS AtUtc FROM app.StaffAnnouncement WHERE PropertyKey = @PropertyKey
        ORDER BY CASE StateCode WHEN N'PENDING' THEN 0 ELSE 1 END, StaffAnnouncementKey DESC;
        SELECT TOP 20 f.KindCode, a.Title, f.NoteText, f.CreatedAtUtc AS AtUtc FROM app.DeskNoticeFlag f LEFT JOIN app.PropertyAnnouncement a ON a.PropertyAnnouncementKey = f.PropertyAnnouncementKey
        WHERE f.PropertyKey = @PropertyKey ORDER BY f.DeskNoticeFlagKey DESC;
        SELECT TOP 10 TemplateCode, StatusCode, AudienceSize, RequestedAtUtc AS AtUtc FROM app.ResidentBroadcast WHERE PropertyKey = @PropertyKey ORDER BY ResidentBroadcastKey DESC;
        SELECT l.StartDate, l.EndDate, CAST(CASE WHEN EXISTS(SELECT 1 FROM app.ResidentRenewalDecision d WHERE d.ResidentProfileKey = l.ResidentProfileKey) THEN 1 ELSE 0 END AS BIT) AS Answered
        FROM {Leases} l WHERE l.PropertyKey = @PropertyKey AND l.EndDate >= @today;
        SELECT RuleCode FROM app.LifecycleRulePause WHERE PropertyKey = @PropertyKey;
        SELECT N'PARCEL' AS Source, i.IssueCode AS Code, COUNT(*) AS [Count]
        FROM app.ResidentPackageIssue i JOIN app.ResidentPackage p ON p.ResidentPackageKey = i.ResidentPackageKey JOIN {Leases} l ON l.ResidentProfileKey = p.ResidentProfileKey
        WHERE l.PropertyKey = @PropertyKey AND i.ReportedDate >= DATEADD(DAY, -@patternDays, @today) GROUP BY i.IssueCode
        UNION ALL
        SELECT N'CONCERN', CategoryCode, COUNT(*) FROM app.ConcernRoute WHERE PropertyKey = @PropertyKey AND CreatedAtUtc >= DATEADD(DAY, -@patternDays, @today) GROUP BY CategoryCode
        UNION ALL
        SELECT N'QUESTION', CategoryCode, COUNT(*) FROM app.DeskQuestion WHERE PropertyKey = @PropertyKey AND CreatedAtUtc >= DATEADD(DAY, -@patternDays, @today) GROUP BY CategoryCode
        UNION ALL
        SELECT N'INSPECTION', AreaCode, COUNT(*) FROM app.CommonAreaInspection WHERE PropertyKey = @PropertyKey AND FailedCodes <> N'' AND CreatedAtUtc >= DATEADD(DAY, -@patternDays, @today) GROUP BY AreaCode;
        SELECT FindingCode, OwnerCode FROM app.FindingHandoff WHERE PropertyKey = @PropertyKey;
        SELECT k.PublicId AS Id, N'RECOVERY' AS Kind, q.CategoryCode AS Label FROM app.ResidentRecoveryCase k JOIN app.ResidentRequest q ON q.ResidentRequestKey = k.ResidentRequestKey
        JOIN {Leases} l ON l.ResidentProfileKey = q.ResidentProfileKey WHERE l.PropertyKey = @PropertyKey AND k.StatusCode = N'CLOSED'
        UNION ALL
        SELECT PublicId, N'DUTY', Title FROM app.StaffDuty WHERE PropertyKey = @PropertyKey AND StateCode = N'DONE';
        SELECT PublicId AS Id, YouSaidText, WeDidText, ActionKind, StateCode FROM app.YouSaidUpdate WHERE PropertyKey = @PropertyKey ORDER BY YouSaidUpdateKey DESC;
        """;

    private async Task<int> ExecAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    private async Task<int> ScalarAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<LivingManagerPropertyRow>> PropertiesAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LivingManagerPropertyRow>(new CommandDefinition(PropertiesSql, new { userKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<LivingManagerRead> ReadAsync(LivingManagerPropertyRow me, DateOnly today, int eventDaysAhead, int patternDays, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var g = await c.QueryMultipleAsync(new CommandDefinition(ReadSql, new { me.PropertyKey, today, eventDaysAhead, patternDays }, cancellationToken: ct));
        async Task<List<T>> Next<T>() => (await g.ReadAsync<T>()).ToList();
        var directory = await Next<LivingManagerEntryRow>();
        var events = await Next<LivingManagerEventRow>();
        var amenities = await Next<LivingManagerAmenityRow>();
        var closures = await Next<LivingManagerClosureRow>();
        var recovery = await Next<LivingManagerRecoveryRow>();
        var requests = await Next<LivingManagerRequestRow>();
        var callbacks = await Next<LivingManagerCallbackRow>();
        var pulses = await Next<LivingManagerPulseRow>();
        var assistant = (await Next<string>()).FirstOrDefault();
        return new LivingManagerRead(directory, events, amenities, closures, recovery, requests, callbacks, pulses, assistant,
            await Next<LivingManagerDutyRow>(), await Next<LivingManagerShiftRequestRow>(), await Next<DeskHandoffRow>(), await Next<AssistantConcernRow>(), await Next<AssistantAnnouncementRow>(),
            await Next<LivingManagerNoticeFlagRow>(), await Next<LivingManagerBroadcastRow>(), await Next<LivingManagerLeaseRow>(), await Next<string>(), await Next<LivingManagerCountRow>(),
            await Next<LivingManagerHandedRow>(), await Next<LivingManagerActionRow>(), await Next<LivingManagerUpdateRow>());
    }

    public Task AddEntryAsync(LivingManagerPropertyRow me, string title, string detail, string owner, DateOnly effective, DateOnly review, CancellationToken ct) => ExecAsync(
        "INSERT INTO app.ServiceDirectoryEntry(PropertyKey, Title, DetailText, OwnerText, EffectiveDate, ReviewDate, StateCode) VALUES(@PropertyKey, @title, @detail, @owner, @effective, @review, N'DRAFT')",
        new { me.PropertyKey, title, detail, owner, effective, review }, ct);

    public async Task<bool> ApproveEntryAsync(LivingManagerPropertyRow me, Guid entryId, DateTime nowUtc, CancellationToken ct) => await ExecAsync(
        "UPDATE app.ServiceDirectoryEntry SET StateCode = N'APPROVED', ApprovedByUserKey = @UserKey, ApprovedAtUtc = @nowUtc WHERE PublicId = @entryId AND PropertyKey = @PropertyKey AND StateCode = N'DRAFT'",
        new { me.UserKey, me.PropertyKey, entryId, nowUtc }, ct) == 1;

    public Task AddEventAsync(LivingManagerPropertyRow me, string kind, string title, string detail, string place, DateOnly date, int start, int duration, int? capacity, CancellationToken ct) => ExecAsync("""
        INSERT INTO app.CommunityEvent(PropertyKey, KindCode, Title, DetailText, PlaceText, EventDate, StartMinute, DurationMinutes, Capacity)
        VALUES(@PropertyKey, @kind, @title, @detail, @place, @date, @start, @duration, @capacity)
        """, new { me.PropertyKey, kind, title, detail, place, date, start, duration, capacity }, ct);

    public async Task<bool> CancelEventAsync(LivingManagerPropertyRow me, Guid eventId, DateTime nowUtc, CancellationToken ct) => await ExecAsync(
        "UPDATE app.CommunityEvent SET CancelledAtUtc = @nowUtc WHERE PublicId = @eventId AND PropertyKey = @PropertyKey AND CancelledAtUtc IS NULL",
        new { me.PropertyKey, eventId, nowUtc }, ct) == 1;

    public async Task<bool> AddClosureAsync(LivingManagerPropertyRow me, Guid amenityId, DateOnly from, DateOnly to, string reason, CancellationToken ct) => await ExecAsync("""
        INSERT INTO app.AmenityClosure(AmenityKey, FromDate, ToDate, ReasonCode, ByUserKey)
        SELECT a.AmenityKey, @from, @to, @reason, @UserKey FROM app.Amenity a WHERE a.PublicId = @amenityId AND a.PropertyKey = @PropertyKey
          AND NOT EXISTS(SELECT 1 FROM app.AmenityClosure c WHERE c.AmenityKey = a.AmenityKey AND c.EndedAtUtc IS NULL AND c.FromDate <= @to AND c.ToDate >= @from)
        """, new { me.UserKey, me.PropertyKey, amenityId, from, to, reason }, ct) == 1;

    public async Task<bool> EndClosureAsync(LivingManagerPropertyRow me, Guid closureId, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE c SET c.EndedAtUtc = @nowUtc FROM app.AmenityClosure c JOIN app.Amenity a ON a.AmenityKey = c.AmenityKey
        WHERE c.PublicId = @closureId AND a.PropertyKey = @PropertyKey AND c.EndedAtUtc IS NULL
        """, new { me.PropertyKey, closureId, nowUtc }, ct) == 1;

    public async Task<bool> ReplyRecoveryAsync(LivingManagerPropertyRow me, Guid caseId, string reply, bool close, DateOnly today, CancellationToken ct) => await ExecAsync($"""
        UPDATE k SET k.ReplyText = @reply, k.StatusCode = CASE WHEN @close = 1 THEN N'CLOSED' ELSE N'OPEN' END, k.ClosedDate = CASE WHEN @close = 1 THEN @today END
        FROM app.ResidentRecoveryCase k JOIN app.ResidentRequest q ON q.ResidentRequestKey = k.ResidentRequestKey JOIN {Leases} l ON l.ResidentProfileKey = q.ResidentProfileKey
        WHERE k.PublicId = @caseId AND l.PropertyKey = @PropertyKey AND k.StatusCode = N'OPEN'
        """, new { me.PropertyKey, caseId, reply, close, today }, ct) == 1;

    public async Task<bool> CompleteCallbackAsync(LivingManagerPropertyRow me, Guid callbackId, CancellationToken ct) => await ExecAsync(
        "UPDATE app.DeskCallback SET StateCode = N'COMPLETED' WHERE PublicId = @callbackId AND PropertyKey = @PropertyKey AND StateCode = N'ESCALATED'",
        new { me.PropertyKey, callbackId }, ct) == 1;

    // A demonstration resident keeps a day offset, so the story stays current, like the seed.
    public Task<int> AddPulseAsync(LivingManagerPropertyRow me, string question, DateOnly today, DateTime nowUtc, CancellationToken ct) => ScalarAsync($"""
        SET XACT_ABORT ON;
        DECLARE @code NVARCHAR(40) = N'MGRP_' + REPLACE(CONVERT(NVARCHAR(36), NEWID()), N'-', N'');
        DECLARE @new TABLE([Key] BIGINT);
        BEGIN TRANSACTION;
        INSERT INTO app.ManagerPulse(PropertyKey, TemplateCode, QuestionText, ByUserKey, CreatedAtUtc) VALUES(@PropertyKey, @code, @question, @UserKey, @nowUtc);
        INSERT INTO app.ResidentTouchpoint(ResidentProfileKey, TemplateCode, KindCode, CategoryCode, StageCode, TitleText, BodyText, StatusCode, IssuedDate, IssuedOffsetDays, UpdatedAtUtc)
        OUTPUT inserted.ResidentTouchpointKey INTO @new
        SELECT l.ResidentProfileKey, @code, N'PULSE', N'COMMUNITY', N'DAILY', N'A quick question from your community', @question, N'DELIVERED',
               CASE WHEN l.IsDemo = 1 THEN NULL ELSE @today END, CASE WHEN l.IsDemo = 1 THEN 0 END, @nowUtc
        FROM {Leases} l WHERE l.PropertyKey = @PropertyKey AND l.StartDate <= @today AND l.EndDate >= @today;
        INSERT INTO app.ResidentTouchpointEvent(ResidentTouchpointKey, EventCode, ChannelCode, ActorKindCode, OccurredAtUtc)
        SELECT n.[Key], e.EventCode, N'IN_APP', N'STAFF', @nowUtc FROM @new n CROSS JOIN (VALUES(N'CREATED'), (N'DELIVERED')) e(EventCode);
        COMMIT TRANSACTION;
        SELECT COUNT(*) FROM @new;
        """, new { me.PropertyKey, me.UserKey, question, today, nowUtc }, ct);

    public async Task<bool> AddDutyAsync(LivingManagerPropertyRow me, string title, string purpose, string place, DateOnly due, int dueMinute, bool evidence, DateOnly today, CancellationToken ct) => await ExecAsync("""
        INSERT INTO app.StaffDuty(PropertyKey, AssigneeUserKey, Title, PurposeText, PlaceText, DueDate, DueMinute, SafetyText, EscalationText, EvidenceRequired, StateCode)
        SELECT TOP 1 a.PropertyKey, a.AppUserKey, @title, @purpose, @place, @due, @dueMinute, N'Stop and ask if anything looks unsafe.', N'Tell the community manager.', @evidence, N'OPEN'
        FROM app.StaffAppointment a
        WHERE a.PropertyKey = @PropertyKey AND a.StartDate <= @today AND COALESCE(a.EndDate, DATEADD(DAY, a.EndOffsetDays, @today)) >= @due
        ORDER BY a.StaffAppointmentKey
        """, new { me.PropertyKey, title, purpose, place, due, dueMinute, evidence, today }, ct) == 1;

    public async Task<bool> DecideShiftAsync(LivingManagerPropertyRow me, Guid shiftId, string decision, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE q SET q.DecisionCode = @decision, q.DecidedByUserKey = @UserKey, q.DecidedAtUtc = @nowUtc FROM app.StaffShiftRequest q JOIN app.StaffShift s ON s.StaffShiftKey = q.StaffShiftKey
        WHERE s.PublicId = @shiftId AND s.PropertyKey = @PropertyKey AND q.DecisionCode IS NULL
        """, new { me.UserKey, me.PropertyKey, shiftId, decision, nowUtc }, ct) == 1;

    public async Task<bool> AcknowledgeHandoffAsync(LivingManagerPropertyRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE app.DeskHandoff SET AcknowledgedByUserKey = @UserKey, AcknowledgedAtUtc = @nowUtc
        WHERE PublicId = @handoffId AND PropertyKey = @PropertyKey AND AcknowledgedByUserKey IS NULL AND FromUserKey <> @UserKey
        """, new { me.PropertyKey, me.UserKey, handoffId, nowUtc }, ct) == 1;

    public async Task<bool> DecideAnnouncementAsync(LivingManagerPropertyRow me, Guid announcementId, bool approve, DateOnly today, CancellationToken ct) => await ScalarAsync("""
        SET XACT_ABORT ON;
        DECLARE @done TABLE(Title NVARCHAR(80), BodyText NVARCHAR(400), AudienceCode NVARCHAR(10));
        BEGIN TRANSACTION;
        UPDATE app.StaffAnnouncement SET StateCode = CASE WHEN @approve = 1 THEN N'APPROVED' ELSE N'RETURNED' END
        OUTPUT inserted.Title, inserted.BodyText, inserted.AudienceCode INTO @done
        WHERE PublicId = @announcementId AND PropertyKey = @PropertyKey AND StateCode = N'PENDING';
        INSERT INTO app.PropertyAnnouncement(PropertyKey, CategoryCode, Title, BodyText, PostedDate)
        SELECT @PropertyKey, N'COMMUNITY', Title, BodyText, @today FROM @done WHERE @approve = 1 AND AudienceCode = N'BUILDING';
        COMMIT TRANSACTION;
        SELECT COUNT(*) FROM @done;
        """, new { me.PropertyKey, announcementId, approve, today }, ct) == 1;

    public Task SetRuleAsync(LivingManagerPropertyRow me, string ruleCode, bool paused, CancellationToken ct) => ExecAsync("""
        DELETE FROM app.LifecycleRulePause WHERE PropertyKey = @PropertyKey AND RuleCode = @ruleCode;
        IF @paused = 1 INSERT INTO app.LifecycleRulePause(PropertyKey, RuleCode, ByUserKey) VALUES(@PropertyKey, @ruleCode, @UserKey);
        """, new { me.PropertyKey, me.UserKey, ruleCode, paused }, ct);

    public async Task<bool> HandFindingAsync(LivingManagerPropertyRow me, string findingCode, string owner, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        INSERT INTO app.FindingHandoff(PropertyKey, FindingCode, OwnerCode, ByUserKey, CreatedAtUtc)
        SELECT @PropertyKey, @findingCode, @owner, @UserKey, @nowUtc WHERE NOT EXISTS(SELECT 1 FROM app.FindingHandoff WITH (UPDLOCK, HOLDLOCK) WHERE PropertyKey = @PropertyKey AND FindingCode = @findingCode)
        """, new { me.PropertyKey, me.UserKey, findingCode, owner, nowUtc }, ct) == 1;

    public async Task<bool> AddUpdateAsync(LivingManagerPropertyRow me, string youSaid, string weDid, Guid actionId, DateTime nowUtc, CancellationToken ct) => await ExecAsync($"""
        INSERT INTO app.YouSaidUpdate(PropertyKey, YouSaidText, WeDidText, ActionKind, ActionPublicId, StateCode, ByUserKey, CreatedAtUtc)
        SELECT @PropertyKey, @youSaid, @weDid, x.Kind, @actionId, N'DRAFT', @UserKey, @nowUtc FROM
        (SELECT N'RECOVERY' AS Kind FROM app.ResidentRecoveryCase k JOIN app.ResidentRequest q ON q.ResidentRequestKey = k.ResidentRequestKey
           JOIN (SELECT rp.ResidentProfileKey, a.PropertyKey FROM app.ResidentProfile rp JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey) l ON l.ResidentProfileKey = q.ResidentProfileKey
          WHERE k.PublicId = @actionId AND l.PropertyKey = @PropertyKey AND k.StatusCode = N'CLOSED'
         UNION ALL SELECT N'DUTY' FROM app.StaffDuty WHERE PublicId = @actionId AND PropertyKey = @PropertyKey AND StateCode = N'DONE') x
        """, new { me.PropertyKey, me.UserKey, youSaid, weDid, actionId, nowUtc }, ct) == 1;

    public async Task<bool> PublishUpdateAsync(LivingManagerPropertyRow me, Guid updateId, DateOnly today, CancellationToken ct) => await ScalarAsync("""
        SET XACT_ABORT ON;
        DECLARE @done TABLE(YouSaidText NVARCHAR(200), WeDidText NVARCHAR(200));
        BEGIN TRANSACTION;
        UPDATE app.YouSaidUpdate SET StateCode = N'PUBLISHED' OUTPUT inserted.YouSaidText, inserted.WeDidText INTO @done
        WHERE PublicId = @updateId AND PropertyKey = @PropertyKey AND StateCode = N'DRAFT';
        INSERT INTO app.PropertyAnnouncement(PropertyKey, CategoryCode, Title, BodyText, PostedDate)
        SELECT @PropertyKey, N'COMMUNITY', N'You said, we did', LEFT(N'You said: ' + YouSaidText + NCHAR(10) + N'We did: ' + WeDidText, 400), @today FROM @done;
        COMMIT TRANSACTION;
        SELECT COUNT(*) FROM @done;
        """, new { me.PropertyKey, updateId, today }, ct) == 1;
}
