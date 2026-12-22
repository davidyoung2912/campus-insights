using Dapper;

namespace CampusInsights.Api.Data;

// Rows of the roommate's household. Keys never leave the API. A dated row carries either a date or a day offset from today (seeded rows).
public sealed class HouseholdSelfRow
{
    public long MemberKey { get; set; }
    public long HouseholdKey { get; set; }
    public long PropertyKey { get; set; }
    public string HouseholdLabel { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string SourceCode { get; set; } = "";
    public DateTime SinceUtc { get; set; }
    public DateTime? ExitedAtUtc { get; set; }
}
public sealed class HouseholdPersonRow { public long Key { get; set; } public string FirstName { get; set; } = ""; public bool Shared { get; set; } public string? IntroText { get; set; } public bool Leaseholder { get; set; } }
public sealed class HouseholdTaskRow { public long Key { get; set; } public Guid Id { get; set; } public long Creator { get; set; } public long? Assignee { get; set; } public string Title { get; set; } = ""; public bool IsPrivate { get; set; } public DateOnly? DueDate { get; set; } public int? OffsetDays { get; set; } public bool Done { get; set; } }
public sealed class HouseholdNoteRow { public long TaskKey { get; set; } public long MemberKey { get; set; } public string Text { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class HouseholdRequestRow { public Guid Id { get; set; } public long By { get; set; } public string CategoryCode { get; set; } = ""; public string StatusCode { get; set; } = ""; public DateOnly? CreatedDate { get; set; } public int? OffsetDays { get; set; } }
public sealed class HouseholdBookingRow { public Guid Id { get; set; } public long By { get; set; } public string Amenity { get; set; } = ""; public DateOnly? BookDate { get; set; } public int? OffsetDays { get; set; } public int StartMinute { get; set; } public string? ReplyCode { get; set; } }
public sealed class HouseholdSlotRow { public long MemberKey { get; set; } public DateOnly? SlotDate { get; set; } public int? OffsetDays { get; set; } public int? StartMinute { get; set; } }
public sealed class HouseholdPlanRow { public long MemberKey { get; set; } public DateOnly ArrivalDate { get; set; } public string WindowCode { get; set; } = ""; public bool Shared { get; set; } }
public sealed class HouseholdObservationRow { public string AreaCode { get; set; } = ""; public string ConditionCode { get; set; } = ""; public string? NoteText { get; set; } public string? PhotoCode { get; set; } }
public sealed class HouseholdGuideRow { public string ArrivalText { get; set; } = ""; public string ParkingText { get; set; } = ""; public string LoadingText { get; set; } = ""; public string ServicesText { get; set; } = ""; public DateOnly ReviewedOn { get; set; } }
public sealed class HouseholdNoticeRow { public string CategoryCode { get; set; } = ""; public string Title { get; set; } = ""; public string BodyText { get; set; } = ""; public DateOnly? PostedDate { get; set; } public int? OffsetDays { get; set; } }
public sealed class HouseholdLogRow { public string ActionCode { get; set; } = ""; public DateTime AtUtc { get; set; } }

public sealed record HouseholdRead(IReadOnlyList<HouseholdPersonRow> People, IReadOnlyList<HouseholdTaskRow> Tasks, IReadOnlyList<HouseholdNoteRow> Notes, IReadOnlyList<HouseholdRequestRow> Requests,
    IReadOnlyList<HouseholdBookingRow> Bookings, IReadOnlyList<HouseholdSlotRow> Slots, IReadOnlyList<HouseholdPlanRow> Plans, IReadOnlyList<HouseholdObservationRow> Observations,
    HouseholdGuideRow? Guide, IReadOnlyList<HouseholdNoticeRow> Notices, IReadOnlyList<HouseholdLogRow> Log);

/// <summary>
/// The roommate's data (LVP3). <see cref="SelfAsync"/> finds the member from the account; every other call takes that row, so nobody can name another household or member. Private tasks
/// are read only by their creator, and shares only while not revoked.
/// </summary>
public interface IHouseholdStore
{
    Task<HouseholdSelfRow?> SelfAsync(long userKey, CancellationToken ct);
    Task<HouseholdRead> ReadAsync(HouseholdSelfRow me, CancellationToken ct);
    Task AddTaskAsync(HouseholdSelfRow me, string title, long? assignee, DateOnly? due, bool isPrivate, CancellationToken ct);
    /// <summary>False when the member may not complete it (not theirs, not assigned to them or to nobody) or it is already done.</summary>
    Task<bool> CompleteTaskAsync(HouseholdSelfRow me, Guid taskId, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddNoteAsync(HouseholdSelfRow me, Guid taskId, string text, int maxNotes, CancellationToken ct);
    Task SaveArrivalAsync(HouseholdSelfRow me, DateOnly date, string window, bool shared, CancellationToken ct);
    Task SaveObservationAsync(HouseholdSelfRow me, string areaCode, string condition, string? note, string? photoCode, CancellationToken ct);
    Task<bool> ReplyBookingAsync(HouseholdSelfRow me, Guid shareId, string reply, CancellationToken ct);
    Task SaveCardAsync(HouseholdSelfRow me, bool shared, string? intro, CancellationToken ct);
    Task SetExitedAsync(HouseholdSelfRow me, DateTime? exitedAtUtc, CancellationToken ct);
    Task LogAsync(HouseholdSelfRow me, string actionCode, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperHouseholdStore(IDbConnectionFactory db) : IHouseholdStore
{
    private const string SelfSql = """
        SELECT m.HouseholdMemberKey AS MemberKey, h.ResidentHouseholdKey AS HouseholdKey, h.PropertyKey, h.HouseholdLabel, p.PropertyName, r.SourceCode, r.StartUtc AS SinceUtc, m.ExitedAtUtc
        FROM app.HouseholdMember m
        JOIN app.ResidentHousehold h ON h.ResidentHouseholdKey = m.ResidentHouseholdKey
        JOIN dw.DimProperty p ON p.PropertyKey = h.PropertyKey
        JOIN app.Relationship r ON r.AppUserKey = m.AppUserKey AND r.ProductCode = N'living' AND r.RelationshipCode = N'ROOMMATE'
        WHERE m.AppUserKey = @userKey
        """;

    public async Task<HouseholdSelfRow?> SelfAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<HouseholdSelfRow>(new CommandDefinition(SelfSql, new { userKey }, cancellationToken: ct));
    }

    private const string ReadSql = """
        SELECT HouseholdMemberKey AS [Key], FirstName, Shared, IntroText, CAST(CASE WHEN ResidentProfileKey IS NULL THEN 0 ELSE 1 END AS BIT) AS Leaseholder
        FROM app.HouseholdMember WHERE ResidentHouseholdKey = @HouseholdKey AND ExitedAtUtc IS NULL ORDER BY HouseholdMemberKey;
        SELECT HouseholdTaskKey AS [Key], PublicId AS Id, CreatorMemberKey AS Creator, AssigneeMemberKey AS Assignee, TitleText AS Title, IsPrivate, DueDate, OffsetDays,
               CAST(CASE WHEN DoneAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Done
        FROM app.HouseholdTask WHERE ResidentHouseholdKey = @HouseholdKey AND (IsPrivate = 0 OR CreatorMemberKey = @MemberKey) ORDER BY HouseholdTaskKey;
        SELECT n.HouseholdTaskKey AS TaskKey, n.HouseholdMemberKey AS MemberKey, n.NoteText AS [Text], n.CreatedAtUtc AS AtUtc
        FROM app.HouseholdTaskNote n JOIN app.HouseholdTask t ON t.HouseholdTaskKey = n.HouseholdTaskKey
        WHERE t.ResidentHouseholdKey = @HouseholdKey AND (t.IsPrivate = 0 OR t.CreatorMemberKey = @MemberKey) ORDER BY n.HouseholdTaskNoteKey;
        SELECT s.PublicId AS Id, s.ByMemberKey AS [By], r.CategoryCode, r.StatusCode, r.CreatedDate, r.OffsetDays
        FROM app.HouseholdShare s JOIN app.ResidentRequest r ON r.ResidentRequestKey = s.ResidentRequestKey
        WHERE s.ResidentHouseholdKey = @HouseholdKey AND s.KindCode = N'REQUEST' AND s.RevokedAtUtc IS NULL ORDER BY s.HouseholdShareKey;
        SELECT s.PublicId AS Id, s.ByMemberKey AS [By], a.Label AS Amenity, b.BookDate, b.OffsetDays, b.StartMinute, s.ReplyCode
        FROM app.HouseholdShare s JOIN app.AmenityBooking b ON b.AmenityBookingKey = s.AmenityBookingKey JOIN app.Amenity a ON a.AmenityKey = b.AmenityKey
        WHERE s.ResidentHouseholdKey = @HouseholdKey AND s.KindCode = N'BOOKING' AND s.ParticipantMemberKey = @MemberKey AND s.RevokedAtUtc IS NULL AND b.CancelledAtUtc IS NULL
        ORDER BY s.HouseholdShareKey;
        SELECT s.ByMemberKey AS MemberKey, v.SlotDate, v.OffsetDays, v.StartMinute
        FROM app.HouseholdShare s JOIN app.HouseholdMember m ON m.HouseholdMemberKey = s.ByMemberKey
        LEFT JOIN app.MoveInBooking k ON k.ResidentProfileKey = m.ResidentProfileKey
        LEFT JOIN app.MoveInSlot v ON v.MoveInSlotKey = k.MoveInSlotKey
        WHERE s.ResidentHouseholdKey = @HouseholdKey AND s.KindCode = N'ARRIVAL' AND s.RevokedAtUtc IS NULL;
        SELECT a.HouseholdMemberKey AS MemberKey, a.ArrivalDate, a.WindowCode, a.Shared
        FROM app.HouseholdArrival a JOIN app.HouseholdMember m ON m.HouseholdMemberKey = a.HouseholdMemberKey
        WHERE m.ResidentHouseholdKey = @HouseholdKey AND m.ExitedAtUtc IS NULL AND (a.Shared = 1 OR a.HouseholdMemberKey = @MemberKey);
        SELECT AreaCode, ConditionCode, NoteText, PhotoCode FROM app.HouseholdObservation WHERE HouseholdMemberKey = @MemberKey;
        SELECT ArrivalText, ParkingText, LoadingText, ServicesText, ReviewedOn FROM app.LeasingMoveInGuide WHERE PropertyKey = @PropertyKey;
        SELECT CategoryCode, Title, BodyText, PostedDate, OffsetDays FROM app.PropertyAnnouncement
        WHERE PropertyKey = @PropertyKey AND CategoryCode IN(N'NOTICE', N'MAINTENANCE', N'SAFETY') ORDER BY PropertyAnnouncementKey;
        SELECT TOP (20) ActionCode, OccurredAtUtc AS AtUtc FROM app.HouseholdAccessLog WHERE HouseholdMemberKey = @MemberKey ORDER BY HouseholdAccessLogKey DESC;
        """;

    public async Task<HouseholdRead> ReadAsync(HouseholdSelfRow me, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        using var q = await c.QueryMultipleAsync(new CommandDefinition(ReadSql, new { me.HouseholdKey, me.MemberKey, me.PropertyKey }, cancellationToken: ct));
        return new HouseholdRead(
            (await q.ReadAsync<HouseholdPersonRow>()).ToList(), (await q.ReadAsync<HouseholdTaskRow>()).ToList(), (await q.ReadAsync<HouseholdNoteRow>()).ToList(),
            (await q.ReadAsync<HouseholdRequestRow>()).ToList(), (await q.ReadAsync<HouseholdBookingRow>()).ToList(), (await q.ReadAsync<HouseholdSlotRow>()).ToList(),
            (await q.ReadAsync<HouseholdPlanRow>()).ToList(), (await q.ReadAsync<HouseholdObservationRow>()).ToList(), await q.ReadFirstOrDefaultAsync<HouseholdGuideRow>(),
            (await q.ReadAsync<HouseholdNoticeRow>()).ToList(), (await q.ReadAsync<HouseholdLogRow>()).ToList());
    }

    private async Task<int> RunAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct));
    }

    public Task AddTaskAsync(HouseholdSelfRow me, string title, long? assignee, DateOnly? due, bool isPrivate, CancellationToken ct) => RunAsync("""
        INSERT INTO app.HouseholdTask(ResidentHouseholdKey, CreatorMemberKey, AssigneeMemberKey, TitleText, IsPrivate, DueDate)
        VALUES(@HouseholdKey, @MemberKey, @assignee, @title, @isPrivate, @due)
        """, new { me.HouseholdKey, me.MemberKey, assignee, title, isPrivate, due }, ct);

    public async Task<bool> CompleteTaskAsync(HouseholdSelfRow me, Guid taskId, DateTime nowUtc, CancellationToken ct) => await RunAsync("""
        UPDATE app.HouseholdTask SET DoneAtUtc = @nowUtc
        WHERE PublicId = @taskId AND ResidentHouseholdKey = @HouseholdKey AND DoneAtUtc IS NULL AND (IsPrivate = 0 OR CreatorMemberKey = @MemberKey)
          AND (CreatorMemberKey = @MemberKey OR AssigneeMemberKey = @MemberKey OR AssigneeMemberKey IS NULL)
        """, new { me.HouseholdKey, me.MemberKey, taskId, nowUtc }, ct) > 0;

    public async Task<bool> AddNoteAsync(HouseholdSelfRow me, Guid taskId, string text, int maxNotes, CancellationToken ct) => await RunAsync("""
        INSERT INTO app.HouseholdTaskNote(HouseholdTaskKey, HouseholdMemberKey, NoteText)
        SELECT t.HouseholdTaskKey, @MemberKey, @text FROM app.HouseholdTask t
        WHERE t.PublicId = @taskId AND t.ResidentHouseholdKey = @HouseholdKey AND (t.IsPrivate = 0 OR t.CreatorMemberKey = @MemberKey)
          AND (SELECT COUNT(*) FROM app.HouseholdTaskNote n WHERE n.HouseholdTaskKey = t.HouseholdTaskKey) < @maxNotes
        """, new { me.HouseholdKey, me.MemberKey, taskId, text, maxNotes }, ct) > 0;

    public Task SaveArrivalAsync(HouseholdSelfRow me, DateOnly date, string window, bool shared, CancellationToken ct) => RunAsync("""
        UPDATE app.HouseholdArrival SET ArrivalDate = @date, WindowCode = @window, Shared = @shared WHERE HouseholdMemberKey = @MemberKey;
        IF @@ROWCOUNT = 0 INSERT INTO app.HouseholdArrival(HouseholdMemberKey, ArrivalDate, WindowCode, Shared) VALUES(@MemberKey, @date, @window, @shared);
        """, new { me.MemberKey, date, window, shared }, ct);

    public Task SaveObservationAsync(HouseholdSelfRow me, string areaCode, string condition, string? note, string? photoCode, CancellationToken ct) => RunAsync("""
        UPDATE app.HouseholdObservation SET ConditionCode = @condition, NoteText = @note, PhotoCode = @photoCode, UpdatedAtUtc = SYSUTCDATETIME() WHERE HouseholdMemberKey = @MemberKey AND AreaCode = @areaCode;
        IF @@ROWCOUNT = 0 INSERT INTO app.HouseholdObservation(HouseholdMemberKey, AreaCode, ConditionCode, NoteText, PhotoCode) VALUES(@MemberKey, @areaCode, @condition, @note, @photoCode);
        """, new { me.MemberKey, areaCode, condition, note, photoCode }, ct);

    public async Task<bool> ReplyBookingAsync(HouseholdSelfRow me, Guid shareId, string reply, CancellationToken ct) => await RunAsync("""
        UPDATE app.HouseholdShare SET ReplyCode = @reply
        WHERE PublicId = @shareId AND KindCode = N'BOOKING' AND ParticipantMemberKey = @MemberKey AND RevokedAtUtc IS NULL
        """, new { me.MemberKey, shareId, reply }, ct) > 0;

    public Task SaveCardAsync(HouseholdSelfRow me, bool shared, string? intro, CancellationToken ct) =>
        RunAsync("UPDATE app.HouseholdMember SET Shared = @shared, IntroText = @intro WHERE HouseholdMemberKey = @MemberKey", new { me.MemberKey, shared, intro }, ct);

    public Task SetExitedAsync(HouseholdSelfRow me, DateTime? exitedAtUtc, CancellationToken ct) =>
        RunAsync("UPDATE app.HouseholdMember SET ExitedAtUtc = @exitedAtUtc WHERE HouseholdMemberKey = @MemberKey", new { me.MemberKey, exitedAtUtc }, ct);

    public Task LogAsync(HouseholdSelfRow me, string actionCode, DateTime nowUtc, CancellationToken ct) =>
        RunAsync("INSERT INTO app.HouseholdAccessLog(HouseholdMemberKey, ActionCode, OccurredAtUtc) VALUES(@MemberKey, @actionCode, @nowUtc)", new { me.MemberKey, actionCode, nowUtc }, ct);
}
