using Dapper;

namespace CampusInsights.Api.Data;

// Rows of the front desk (LVP4). Keys never leave the API. A dated row carries either a date or a day offset from today (seeded rows).
public sealed class DeskSelfRow { public long UserKey { get; set; } public long PropertyKey { get; set; } public string PropertyName { get; set; } = ""; public string StaffName { get; set; } = ""; }
public sealed class DeskResidentRow
{
    public long ProfileKey { get; set; } public Guid Ref { get; set; } public string Name { get; set; } = ""; public string Unit { get; set; } = "";
    public DateOnly? LeaseStartDate { get; set; } public DateOnly? LeaseEndDate { get; set; } public int? LeaseStartOffsetDays { get; set; } public int? LeaseEndOffsetDays { get; set; }
}
public sealed class DeskRequestRow { public long ProfileKey { get; set; } public Guid Id { get; set; } public string CategoryCode { get; set; } = ""; public string StatusCode { get; set; } = ""; public string ContactCode { get; set; } = ""; public DateOnly? CreatedDate { get; set; } public int? OffsetDays { get; set; } }
public sealed class DeskPackageRow { public Guid Id { get; set; } public string Resident { get; set; } = ""; public string Unit { get; set; } = ""; public string Carrier { get; set; } = ""; public string? Shelf { get; set; } public DateOnly? ReceivedDate { get; set; } public int? OffsetDays { get; set; } public Guid? IssueId { get; set; } public string? IssueCode { get; set; } }
public sealed class DeskGuestRow { public string GuestName { get; set; } = ""; public DateOnly? VisitDate { get; set; } public int? OffsetDays { get; set; } public int Nights { get; set; } public bool Arrived { get; set; } }
public sealed class DeskPassRow { public long Key { get; set; } public DateOnly? VisitDate { get; set; } public int? OffsetDays { get; set; } public int Nights { get; set; } public bool Cancelled { get; set; } }
public sealed class DeskQuestionRow { public Guid Id { get; set; } public string CategoryCode { get; set; } = ""; public string? SummaryText { get; set; } public string? Resident { get; set; } public bool Closed { get; set; } public DateTime AtUtc { get; set; } }
public sealed class DeskNoticeRow { public Guid Id { get; set; } public string CategoryCode { get; set; } = ""; public string Title { get; set; } = ""; public string BodyText { get; set; } = ""; public DateOnly? PostedDate { get; set; } public int? OffsetDays { get; set; } public bool Flagged { get; set; } }
public sealed class DeskFlagRow { public string KindCode { get; set; } = ""; public string NoteText { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class DeskBookingRow { public Guid Id { get; set; } public string Amenity { get; set; } = ""; public int StartMinute { get; set; } public int SlotMinutes { get; set; } public int Capacity { get; set; } public string Resident { get; set; } = ""; public bool Arrived { get; set; } public bool Released { get; set; } public string? RulesText { get; set; } }
public sealed class FrontDeskCallbackRow { public Guid Id { get; set; } public string Resident { get; set; } = ""; public string Unit { get; set; } = ""; public string TopicCode { get; set; } = ""; public string MethodCode { get; set; } = ""; public string UrgencyCode { get; set; } = ""; public string WindowCode { get; set; } = ""; public string StateCode { get; set; } = ""; public string Owner { get; set; } = ""; public DateTime AtUtc { get; set; } public DateTime? FirstAttemptedAtUtc { get; set; } }
public sealed class DeskHandoffRow { public Guid Id { get; set; } public string PriorityCode { get; set; } = ""; public string BodyText { get; set; } = ""; public long FromUserKey { get; set; } public string FromName { get; set; } = ""; public string? AcknowledgedName { get; set; } public DateTime AtUtc { get; set; } }

public sealed record DeskRead(IReadOnlyList<DeskPackageRow> Packages, IReadOnlyList<DeskGuestRow> Guests, IReadOnlyList<DeskQuestionRow> Questions, IReadOnlyList<DeskNoticeRow> Notices,
    IReadOnlyList<DeskFlagRow> Flags, IReadOnlyList<DeskBookingRow> Bookings, IReadOnlyList<FrontDeskCallbackRow> Callbacks, IReadOnlyList<DeskHandoffRow> Handoffs);
public sealed record DeskFound(IReadOnlyList<DeskResidentRow> Residents, IReadOnlyList<DeskRequestRow> Requests);

/// <summary>
/// The front desk's data (LVP4). <see cref="SelfAsync"/> finds the staff member's one assigned property through <c>app.fnAllowedProperty</c>; every other call takes that row and reads or writes
/// only within that property. A false result means the item is not there, or is not in a state that allows the step.
/// </summary>
public interface IDeskStore
{
    Task<DeskSelfRow?> SelfAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    Task<DeskRead> ReadAsync(DeskSelfRow me, DateOnly today, CancellationToken ct);
    Task<DeskFound> FindAsync(DeskSelfRow me, string term, int max, CancellationToken ct);
    Task<bool> AddPackageAsync(DeskSelfRow me, Guid residentRef, string carrier, string labelReference, string shelf, string pickupCode, DateOnly today, CancellationToken ct);
    Task<bool> ReleasePackageAsync(DeskSelfRow me, Guid packageId, string pickupCode, DateOnly today, CancellationToken ct);
    Task<bool> ResolveIssueAsync(DeskSelfRow me, Guid issueId, string reply, CancellationToken ct);
    Task<DeskPassRow?> PassAsync(DeskSelfRow me, string passCode, CancellationToken ct);
    Task RecordArrivalAsync(DeskSelfRow me, long passKey, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddQuestionAsync(DeskSelfRow me, string category, string? summary, Guid? residentRef, DateTime nowUtc, CancellationToken ct);
    Task<bool> CloseQuestionAsync(DeskSelfRow me, Guid questionId, CancellationToken ct);
    Task<bool> CommentRequestAsync(DeskSelfRow me, Guid requestId, string text, string? contact, DateOnly today, int maxNotes, CancellationToken ct);
    Task<bool> AddFlagAsync(DeskSelfRow me, string kind, Guid? noticeId, string note, DateTime nowUtc, CancellationToken ct);
    Task<bool> ArriveBookingAsync(DeskSelfRow me, Guid bookingId, DateOnly today, CancellationToken ct);
    Task<bool> ReleaseBookingAsync(DeskSelfRow me, Guid bookingId, DateOnly today, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddCallbackAsync(DeskSelfRow me, Guid residentRef, string topic, string method, string urgency, string window, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetCallbackOutcomeAsync(DeskSelfRow me, Guid callbackId, string outcome, DateTime nowUtc, CancellationToken ct);
    Task AddHandoffAsync(DeskSelfRow me, string priority, string text, DateTime nowUtc, CancellationToken ct);
    Task<bool> AcknowledgeAsync(DeskSelfRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct);
    Task LogAsync(DeskSelfRow me, string actionCode, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperDeskStore(IDbConnectionFactory db) : IDeskStore
{
    private const string SelfSql = """
        SELECT TOP 1 u.AppUserKey AS UserKey, p.PropertyKey, p.PropertyName, u.DisplayName AS StaffName
        FROM app.AppUser u
        JOIN app.Relationship r ON r.AppUserKey = u.AppUserKey AND r.ProductCode = N'living' AND r.RelationshipCode = N'FRONT_DESK'
        CROSS APPLY app.fnAllowedProperty(u.AppUserKey, @nowUtc) al
        JOIN dw.DimProperty p ON p.PropertyKey = al.PropertyKey
        WHERE u.AppUserKey = @userKey
        ORDER BY p.PropertyCode
        """;

    /// <summary>The residents of the desk's property, as the desk may see them.</summary>
    private const string Residents = """
        (SELECT rp.ResidentProfileKey, rp.PublicId, u.DisplayName, n.UnitCode, rp.LeaseStartDate, rp.LeaseEndDate, rp.LeaseStartOffsetDays, rp.LeaseEndOffsetDays, a.PropertyKey
         FROM app.ResidentProfile rp
         JOIN app.AppUser u ON u.AppUserKey = rp.AppUserKey
         JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = rp.ResidentAccountKey
         JOIN dw.DimUnit n ON n.UnitKey = a.UnitKey)
        """;

    private async Task<int> ExecAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public async Task<DeskSelfRow?> SelfAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<DeskSelfRow>(new CommandDefinition(SelfSql, new { userKey, nowUtc }, cancellationToken: ct));
    }

    private const string ReadSql = $"""
        SELECT k.PublicId AS Id, r.DisplayName AS Resident, r.UnitCode AS Unit, k.CarrierLabel AS Carrier, k.ShelfCode AS Shelf, k.ReceivedDate, k.OffsetDays, i.PublicId AS IssueId, i.IssueCode
        FROM app.ResidentPackage k
        JOIN {Residents} r ON r.ResidentProfileKey = k.ResidentProfileKey
        LEFT JOIN app.ResidentPackageIssue i ON i.ResidentPackageKey = k.ResidentPackageKey AND i.StatusCode = N'OPEN'
        WHERE r.PropertyKey = @PropertyKey AND ((k.PickedUpDate IS NULL AND k.PickedUpOffsetDays IS NULL) OR i.ResidentPackageIssueKey IS NOT NULL)
        ORDER BY k.ResidentPackageKey;
        SELECT g.GuestName, g.VisitDate, g.OffsetDays, CAST(g.Nights AS INT) AS Nights,
               CAST(CASE WHEN EXISTS(SELECT 1 FROM app.DeskGuestArrival x WHERE x.GuestPassKey = g.GuestPassKey) THEN 1 ELSE 0 END AS BIT) AS Arrived
        FROM app.GuestPass g JOIN {Residents} r ON r.ResidentProfileKey = g.ResidentProfileKey
        WHERE r.PropertyKey = @PropertyKey AND g.CancelledAtUtc IS NULL AND COALESCE(g.VisitDate, DATEADD(DAY, g.OffsetDays, @today)) = @today
        ORDER BY g.GuestPassKey;
        SELECT q.PublicId AS Id, q.CategoryCode, q.SummaryText, r.DisplayName AS Resident, CAST(CASE WHEN q.ClosedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Closed, q.CreatedAtUtc AS AtUtc
        FROM app.DeskQuestion q LEFT JOIN {Residents} r ON r.ResidentProfileKey = q.ResidentProfileKey
        WHERE q.PropertyKey = @PropertyKey ORDER BY q.DeskQuestionKey DESC;
        SELECT n.PublicId AS Id, n.CategoryCode, n.Title, n.BodyText, n.PostedDate, n.OffsetDays,
               CAST(CASE WHEN EXISTS(SELECT 1 FROM app.DeskNoticeFlag f WHERE f.PropertyAnnouncementKey = n.PropertyAnnouncementKey) THEN 1 ELSE 0 END AS BIT) AS Flagged
        FROM app.PropertyAnnouncement n
        WHERE n.PropertyKey = @PropertyKey AND n.CategoryCode IN(N'NOTICE', N'MAINTENANCE', N'SAFETY') AND COALESCE(n.PostedDate, DATEADD(DAY, n.OffsetDays, @today)) <= @today
        ORDER BY n.PropertyAnnouncementKey;
        SELECT KindCode, NoteText, CreatedAtUtc AS AtUtc FROM app.DeskNoticeFlag WHERE PropertyKey = @PropertyKey ORDER BY DeskNoticeFlagKey DESC;
        SELECT b.PublicId AS Id, a.Label AS Amenity, b.StartMinute, a.SlotMinutes, a.Capacity, r.DisplayName AS Resident, b.CheckedIn AS Arrived,
               CAST(CASE WHEN b.ReleasedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Released, a.RulesText
        FROM app.AmenityBooking b JOIN app.Amenity a ON a.AmenityKey = b.AmenityKey JOIN {Residents} r ON r.ResidentProfileKey = b.ResidentProfileKey
        WHERE a.PropertyKey = @PropertyKey AND b.CancelledAtUtc IS NULL AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) = @today
        ORDER BY b.StartMinute, b.AmenityBookingKey;
        SELECT c.PublicId AS Id, r.DisplayName AS Resident, r.UnitCode AS Unit, c.TopicCode, c.MethodCode, c.UrgencyCode, c.WindowCode, c.StateCode, o.DisplayName AS Owner,
               c.CreatedAtUtc AS AtUtc, c.FirstAttemptedAtUtc
        FROM app.DeskCallback c JOIN {Residents} r ON r.ResidentProfileKey = c.ResidentProfileKey JOIN app.AppUser o ON o.AppUserKey = c.OwnerUserKey
        WHERE c.PropertyKey = @PropertyKey ORDER BY c.DeskCallbackKey DESC;
        SELECT h.PublicId AS Id, h.PriorityCode, h.BodyText, h.FromUserKey, f.DisplayName AS FromName, a.DisplayName AS AcknowledgedName, h.CreatedAtUtc AS AtUtc
        FROM app.DeskHandoff h JOIN app.AppUser f ON f.AppUserKey = h.FromUserKey LEFT JOIN app.AppUser a ON a.AppUserKey = h.AcknowledgedByUserKey
        WHERE h.PropertyKey = @PropertyKey ORDER BY h.DeskHandoffKey DESC;
        """;

    public async Task<DeskRead> ReadAsync(DeskSelfRow me, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var g = await c.QueryMultipleAsync(new CommandDefinition(ReadSql, new { me.PropertyKey, today }, cancellationToken: ct));
        return new DeskRead(
            (await g.ReadAsync<DeskPackageRow>()).ToList(), (await g.ReadAsync<DeskGuestRow>()).ToList(), (await g.ReadAsync<DeskQuestionRow>()).ToList(), (await g.ReadAsync<DeskNoticeRow>()).ToList(),
            (await g.ReadAsync<DeskFlagRow>()).ToList(), (await g.ReadAsync<DeskBookingRow>()).ToList(), (await g.ReadAsync<FrontDeskCallbackRow>()).ToList(), (await g.ReadAsync<DeskHandoffRow>()).ToList());
    }

    private const string FindSql = $"""
        DECLARE @found TABLE(ProfileKey BIGINT PRIMARY KEY);
        INSERT INTO @found SELECT TOP (@max) r.ResidentProfileKey FROM {Residents} r
        WHERE r.PropertyKey = @PropertyKey AND (r.DisplayName = @term OR r.UnitCode = @term) ORDER BY r.ResidentProfileKey;
        SELECT r.ResidentProfileKey AS ProfileKey, r.PublicId AS Ref, r.DisplayName AS Name, r.UnitCode AS Unit, r.LeaseStartDate, r.LeaseEndDate, r.LeaseStartOffsetDays, r.LeaseEndOffsetDays
        FROM {Residents} r JOIN @found f ON f.ProfileKey = r.ResidentProfileKey;
        SELECT q.ResidentProfileKey AS ProfileKey, q.PublicId AS Id, q.CategoryCode, q.StatusCode, q.ContactCode, q.CreatedDate, q.OffsetDays
        FROM app.ResidentRequest q JOIN @found f ON f.ProfileKey = q.ResidentProfileKey WHERE q.StatusCode <> N'DONE' ORDER BY q.ResidentRequestKey;
        """;

    public async Task<DeskFound> FindAsync(DeskSelfRow me, string term, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var g = await c.QueryMultipleAsync(new CommandDefinition(FindSql, new { me.PropertyKey, term, max }, cancellationToken: ct));
        return new DeskFound((await g.ReadAsync<DeskResidentRow>()).ToList(), (await g.ReadAsync<DeskRequestRow>()).ToList());
    }

    public async Task<bool> AddPackageAsync(DeskSelfRow me, Guid residentRef, string carrier, string labelReference, string shelf, string pickupCode, DateOnly today, CancellationToken ct) => await ExecAsync($"""
        INSERT INTO app.ResidentPackage(ResidentProfileKey, CarrierLabel, ReceivedDate, PickupCode, ShelfCode, LabelReference)
        SELECT r.ResidentProfileKey, @carrier, @today, @pickupCode, @shelf, @labelReference FROM {Residents} r WHERE r.PublicId = @residentRef AND r.PropertyKey = @PropertyKey
        """, new { me.PropertyKey, residentRef, carrier, labelReference, shelf, pickupCode, today }, ct) == 1;

    public async Task<bool> ReleasePackageAsync(DeskSelfRow me, Guid packageId, string pickupCode, DateOnly today, CancellationToken ct) => await ExecAsync($"""
        UPDATE k SET k.PickedUpDate = @today FROM app.ResidentPackage k JOIN {Residents} r ON r.ResidentProfileKey = k.ResidentProfileKey
        WHERE k.PublicId = @packageId AND r.PropertyKey = @PropertyKey AND k.PickupCode = @pickupCode AND k.PickedUpDate IS NULL AND k.PickedUpOffsetDays IS NULL
        """, new { me.PropertyKey, packageId, pickupCode, today }, ct) == 1;

    public async Task<bool> ResolveIssueAsync(DeskSelfRow me, Guid issueId, string reply, CancellationToken ct) => await ExecAsync($"""
        UPDATE i SET i.StatusCode = N'RESOLVED', i.ReplyText = @reply
        FROM app.ResidentPackageIssue i JOIN app.ResidentPackage k ON k.ResidentPackageKey = i.ResidentPackageKey JOIN {Residents} r ON r.ResidentProfileKey = k.ResidentProfileKey
        WHERE i.PublicId = @issueId AND r.PropertyKey = @PropertyKey AND i.StatusCode = N'OPEN'
        """, new { me.PropertyKey, issueId, reply }, ct) == 1;

    public async Task<DeskPassRow?> PassAsync(DeskSelfRow me, string passCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<DeskPassRow>(new CommandDefinition($"""
            SELECT g.GuestPassKey AS [Key], g.VisitDate, g.OffsetDays, CAST(g.Nights AS INT) AS Nights, CAST(CASE WHEN g.CancelledAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Cancelled
            FROM app.GuestPass g JOIN {Residents} r ON r.ResidentProfileKey = g.ResidentProfileKey WHERE g.PassCode = @passCode AND r.PropertyKey = @PropertyKey
            """, new { me.PropertyKey, passCode }, cancellationToken: ct));
    }

    public Task RecordArrivalAsync(DeskSelfRow me, long passKey, DateTime nowUtc, CancellationToken ct) => ExecAsync("""
        INSERT INTO app.DeskGuestArrival(GuestPassKey, ByUserKey, ArrivedAtUtc)
        SELECT @passKey, @UserKey, @nowUtc WHERE NOT EXISTS(SELECT 1 FROM app.DeskGuestArrival WHERE GuestPassKey = @passKey)
        """, new { passKey, me.UserKey, nowUtc }, ct);

    public async Task<bool> AddQuestionAsync(DeskSelfRow me, string category, string? summary, Guid? residentRef, DateTime nowUtc, CancellationToken ct) => await ExecAsync($"""
        INSERT INTO app.DeskQuestion(PropertyKey, CategoryCode, SummaryText, ResidentProfileKey, ByUserKey, CreatedAtUtc)
        SELECT @PropertyKey, @category, @summary, r.ResidentProfileKey, @UserKey, @nowUtc
        FROM (SELECT 1 AS x) one LEFT JOIN {Residents} r ON r.PublicId = @residentRef AND r.PropertyKey = @PropertyKey
        WHERE @residentRef IS NULL OR r.ResidentProfileKey IS NOT NULL
        """, new { me.PropertyKey, me.UserKey, category, summary, residentRef, nowUtc }, ct) == 1;

    public async Task<bool> CloseQuestionAsync(DeskSelfRow me, Guid questionId, CancellationToken ct) => await ExecAsync(
        "UPDATE app.DeskQuestion SET ClosedAtUtc = SYSUTCDATETIME() WHERE PublicId = @questionId AND PropertyKey = @PropertyKey AND ClosedAtUtc IS NULL",
        new { me.PropertyKey, questionId }, ct) == 1;

    public async Task<bool> CommentRequestAsync(DeskSelfRow me, Guid requestId, string text, string? contact, DateOnly today, int maxNotes, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition($"""
            DECLARE @key BIGINT = (SELECT q.ResidentRequestKey FROM app.ResidentRequest q JOIN {Residents} r ON r.ResidentProfileKey = q.ResidentProfileKey
                                   WHERE q.PublicId = @requestId AND r.PropertyKey = @PropertyKey AND q.StatusCode <> N'DONE');
            IF @key IS NULL OR (SELECT COUNT(*) FROM app.ResidentRequestNote WHERE ResidentRequestKey = @key) >= @maxNotes SELECT 0;
            ELSE
            BEGIN
                INSERT INTO app.ResidentRequestNote(ResidentRequestKey, AuthorCode, KindCode, NoteText, CreatedDate) VALUES(@key, N'TEAM', N'REPLY', @text, @today);
                UPDATE app.ResidentRequest SET ContactCode = COALESCE(@contact, ContactCode), UpdatedAtUtc = SYSUTCDATETIME() WHERE ResidentRequestKey = @key;
                SELECT 1;
            END
            """, new { me.PropertyKey, requestId, text, contact, today, maxNotes }, cancellationToken: ct)) == 1;
    }

    public async Task<bool> AddFlagAsync(DeskSelfRow me, string kind, Guid? noticeId, string note, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        INSERT INTO app.DeskNoticeFlag(PropertyKey, PropertyAnnouncementKey, KindCode, NoteText, ByUserKey, CreatedAtUtc)
        SELECT @PropertyKey, n.PropertyAnnouncementKey, @kind, @note, @UserKey, @nowUtc
        FROM (SELECT 1 AS x) one LEFT JOIN app.PropertyAnnouncement n ON n.PublicId = @noticeId AND n.PropertyKey = @PropertyKey
        WHERE @noticeId IS NULL OR n.PropertyAnnouncementKey IS NOT NULL
        """, new { me.PropertyKey, me.UserKey, kind, noticeId, note, nowUtc }, ct) == 1;

    private const string TodayBooking = """
        FROM app.AmenityBooking b JOIN app.Amenity a ON a.AmenityKey = b.AmenityKey
        WHERE b.PublicId = @bookingId AND a.PropertyKey = @PropertyKey AND b.CancelledAtUtc IS NULL AND b.ReleasedAtUtc IS NULL AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) = @today
        """;

    public async Task<bool> ArriveBookingAsync(DeskSelfRow me, Guid bookingId, DateOnly today, CancellationToken ct) =>
        await ExecAsync("UPDATE b SET b.CheckedIn = 1 " + TodayBooking + " AND b.CheckedIn = 0", new { me.PropertyKey, bookingId, today }, ct) == 1;

    public async Task<bool> ReleaseBookingAsync(DeskSelfRow me, Guid bookingId, DateOnly today, DateTime nowUtc, CancellationToken ct) =>
        await ExecAsync("UPDATE b SET b.ReleasedAtUtc = @nowUtc " + TodayBooking, new { me.PropertyKey, bookingId, today, nowUtc }, ct) == 1;

    public async Task<bool> AddCallbackAsync(DeskSelfRow me, Guid residentRef, string topic, string method, string urgency, string window, DateTime nowUtc, CancellationToken ct) => await ExecAsync($"""
        INSERT INTO app.DeskCallback(PropertyKey, ResidentProfileKey, TopicCode, MethodCode, UrgencyCode, WindowCode, StateCode, OwnerUserKey, CreatedAtUtc)
        SELECT @PropertyKey, r.ResidentProfileKey, @topic, @method, @urgency, @window, N'OPEN', @UserKey, @nowUtc FROM {Residents} r WHERE r.PublicId = @residentRef AND r.PropertyKey = @PropertyKey
        """, new { me.PropertyKey, me.UserKey, residentRef, topic, method, urgency, window, nowUtc }, ct) == 1;

    public async Task<bool> SetCallbackOutcomeAsync(DeskSelfRow me, Guid callbackId, string outcome, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE app.DeskCallback SET StateCode = @outcome, FirstAttemptedAtUtc = COALESCE(FirstAttemptedAtUtc, @nowUtc)
        WHERE PublicId = @callbackId AND PropertyKey = @PropertyKey AND StateCode IN(N'OPEN', N'ATTEMPTED')
        """, new { me.PropertyKey, callbackId, outcome, nowUtc }, ct) == 1;

    public Task AddHandoffAsync(DeskSelfRow me, string priority, string text, DateTime nowUtc, CancellationToken ct) => ExecAsync(
        "INSERT INTO app.DeskHandoff(PropertyKey, PriorityCode, BodyText, FromUserKey, CreatedAtUtc) VALUES(@PropertyKey, @priority, @text, @UserKey, @nowUtc)",
        new { me.PropertyKey, me.UserKey, priority, text, nowUtc }, ct);

    public async Task<bool> AcknowledgeAsync(DeskSelfRow me, Guid handoffId, DateTime nowUtc, CancellationToken ct) => await ExecAsync("""
        UPDATE app.DeskHandoff SET AcknowledgedByUserKey = @UserKey, AcknowledgedAtUtc = @nowUtc
        WHERE PublicId = @handoffId AND PropertyKey = @PropertyKey AND AcknowledgedByUserKey IS NULL AND FromUserKey <> @UserKey
        """, new { me.PropertyKey, me.UserKey, handoffId, nowUtc }, ct) == 1;

    public Task LogAsync(DeskSelfRow me, string actionCode, DateTime nowUtc, CancellationToken ct) => ExecAsync(
        "INSERT INTO app.DeskAccessLog(AppUserKey, PropertyKey, ActionCode, OccurredAtUtc) VALUES(@UserKey, @PropertyKey, @actionCode, @nowUtc)",
        new { me.UserKey, me.PropertyKey, actionCode, nowUtc }, ct);
}
