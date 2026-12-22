using Dapper;

namespace CampusInsights.Api.Data;

public sealed record ChargeRow(string Type, DateOnly Due, decimal Amount, decimal Paid, decimal WrittenOff);
public sealed record RequestRow(Guid Id, string Category, string Description, string Status, DateOnly Created, bool Enter, bool Pets, string? Photo, int? Rating, bool FollowUp,
    string Urgency = "ROUTINE", string? Location = null, string Contact = "APP", DateOnly? UpdatedOn = null);
public sealed record NoteRow(Guid RequestId, bool FromTeam, string Kind, string Text, DateOnly Date);
public sealed record CaseRow(Guid RequestId, string Status, string Reason, string? Reply, DateOnly Opened);
public sealed record RequestDetail(string Urgency, string? Location, string Contact);
public sealed record DefectRow(string Area, string Note, string? Photo);
public sealed record RequestsRead(IReadOnlyList<RequestRow> Items, IReadOnlyList<DefectRow> Defects, IReadOnlyList<NoteRow>? Notes = null, IReadOnlyList<CaseRow>? Cases = null);
public sealed record PackageRow(Guid Id, string Carrier, DateOnly Received, DateOnly? PickedUp, string PickupCode, string? Shelf, string? IssueCode = null, string? IssueStatus = null, string? IssueReply = null);
public sealed record GuestRow(Guid Id, string Name, DateOnly Visit, int Nights, string Code, bool Cancelled);
public sealed record AmenityRow(Guid Id, string Code, string Label, int Capacity, int SlotMinutes, int Open, int Close, string? Rules = null, string? Access = null);
public sealed record WaitRow(Guid Id, Guid AmenityId, DateOnly Date, int Start);
public sealed record AmenityTakenRow(Guid AmenityId, DateOnly Date, int Start, int Taken, bool Mine);
public sealed record MyBookingRow(Guid Id, Guid AmenityId, DateOnly Date, int Start, bool CheckedIn, bool Cancelled);
public sealed record AmenityRead(IReadOnlyList<AmenityRow> Amenities, IReadOnlyList<AmenityTakenRow> Taken, IReadOnlyList<MyBookingRow> Mine, IReadOnlyList<WaitRow>? Waiting = null);

public enum GuestOutcome { Added, TooMany }
public enum NoteOutcome { Added, NotFound, TooMany }
public enum WaitOutcome { Joined, NoSuchAmenity, NotFull, AlreadyWaiting, AlreadyBooked, TooMany, Closed }
public enum AmenityOutcome { Booked, NoSuchAmenity, Full, AlreadyBooked, TooMany, Closed }

/// <summary>
/// The daily routine's data (Campus Living CL9). Every read and write goes through <c>app.fnResidentSelf</c>, so "me" is the token and a resident can never name another resident's row.
/// A row is addressed by its public id and the resident check is in the same statement. A null read means the user is not a resident.
/// </summary>
public interface IDailyStore
{
    Task<IReadOnlyList<ChargeRow>?> ChargesAsync(long userKey, DateOnly today, CancellationToken ct);

    Task<RequestsRead?> RequestsAsync(long userKey, DateOnly today, CancellationToken ct);
    Task<bool> AddRequestAsync(long userKey, string category, string description, bool enter, bool pets, string? photo, DateOnly today, RequestDetail detail, CancellationToken ct);
    Task<NoteOutcome> AddNoteAsync(long userKey, Guid id, string kind, string text, int maxNotes, DateOnly today, CancellationToken ct);
    Task<bool> OpenRecoveryAsync(long userKey, Guid id, string reason, DateOnly today, CancellationToken ct);
    Task<bool> ReportPackageAsync(long userKey, Guid id, string code, string? note, DateOnly today, CancellationToken ct);
    Task<WaitOutcome> JoinWaitlistAsync(long userKey, Guid amenityId, DateOnly date, int start, int max, DateOnly today, CancellationToken ct);
    Task<bool> LeaveWaitlistAsync(long userKey, Guid id, CancellationToken ct);
    /// <summary>Moves a request on only if it is still in <paramref name="expected"/> (demonstration control).</summary>
    Task<bool> SetRequestStatusAsync(long userKey, Guid id, string expected, string status, CancellationToken ct);
    /// <summary>Rates a finished request once. False when it is not the resident's, not done, or already rated.</summary>
    Task<bool> RateRequestAsync(long userKey, Guid id, int rating, string? note, bool followUp, CancellationToken ct);

    Task<IReadOnlyList<PackageRow>?> PackagesAsync(long userKey, DateOnly today, CancellationToken ct);
    Task<bool> CollectPackageAsync(long userKey, Guid id, DateOnly today, CancellationToken ct);

    Task<IReadOnlyList<GuestRow>?> GuestsAsync(long userKey, DateOnly today, CancellationToken ct);
    Task<GuestOutcome> AddGuestAsync(long userKey, string name, DateOnly visit, int nights, string code, int maxActive, DateOnly today, CancellationToken ct);
    Task<bool> CancelGuestAsync(long userKey, Guid id, CancellationToken ct);

    Task<AmenityRead?> AmenitiesAsync(long userKey, DateOnly from, DateOnly to, DateOnly today, CancellationToken ct);
    Task<AmenityOutcome> BookAmenityAsync(long userKey, Guid amenityId, DateOnly date, int start, int maxUpcoming, DateOnly today, CancellationToken ct);
    Task<bool> CancelBookingAsync(long userKey, Guid id, CancellationToken ct);
}

public sealed class DapperDailyStore(IDbConnectionFactory db) : IDailyStore
{
    private const string SelfProfile = "SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)";

    private sealed class ChargeDb { public string ChargeTypeCode { get; set; } = ""; public DateOnly DueDate { get; set; } public decimal Amount { get; set; } public decimal PaidAmount { get; set; } public decimal WrittenOffAmount { get; set; } }
    private sealed class RequestDb { public Guid PublicId { get; set; } public string CategoryCode { get; set; } = ""; public string DescriptionText { get; set; } = ""; public string StatusCode { get; set; } = ""; public DateOnly CreatedOn { get; set; } public bool PermissionToEnter { get; set; } public bool HasPets { get; set; } public string? PhotoCode { get; set; } public int? Rating { get; set; } public bool FollowUpWanted { get; set; } public string UrgencyCode { get; set; } = ""; public string? LocationCode { get; set; } public string ContactCode { get; set; } = ""; public DateOnly UpdatedOn { get; set; } }
    private sealed class NoteDb { public Guid RequestId { get; set; } public bool FromTeam { get; set; } public string KindCode { get; set; } = ""; public string NoteText { get; set; } = ""; public DateOnly NoteOn { get; set; } }
    private sealed class CaseDb { public Guid RequestId { get; set; } public string StatusCode { get; set; } = ""; public string ReasonText { get; set; } = ""; public string? ReplyText { get; set; } public DateOnly OpenedDate { get; set; } }
    private sealed class WaitDb { public Guid PublicId { get; set; } public Guid AmenityId { get; set; } public DateOnly BookDate { get; set; } public int StartMinute { get; set; } }
    private sealed class DefectDb { public string AreaCode { get; set; } = ""; public string NoteText { get; set; } = ""; public string? PhotoCode { get; set; } }
    private sealed class PackageDb { public Guid PublicId { get; set; } public string CarrierLabel { get; set; } = ""; public DateOnly ReceivedOn { get; set; } public DateOnly? PickedUpOn { get; set; } public string PickupCode { get; set; } = ""; public string? ShelfCode { get; set; } public string? IssueCode { get; set; } public string? IssueStatus { get; set; } public string? ReplyText { get; set; } }
    private sealed class GuestDb { public Guid PublicId { get; set; } public string GuestName { get; set; } = ""; public DateOnly VisitOn { get; set; } public int Nights { get; set; } public string PassCode { get; set; } = ""; public bool Cancelled { get; set; } }
    private sealed class AmenityDb { public Guid PublicId { get; set; } public string AmenityCode { get; set; } = ""; public string Label { get; set; } = ""; public int Capacity { get; set; } public int SlotMinutes { get; set; } public int OpenMinute { get; set; } public int CloseMinute { get; set; } public string? RulesText { get; set; } public string? AccessText { get; set; } }
    private sealed class TakenDb { public Guid AmenityId { get; set; } public DateOnly BookOn { get; set; } public int StartMinute { get; set; } public int Taken { get; set; } public bool Mine { get; set; } }
    private sealed class MineDb { public Guid PublicId { get; set; } public Guid AmenityId { get; set; } public DateOnly BookOn { get; set; } public int StartMinute { get; set; } public bool CheckedIn { get; set; } public bool Cancelled { get; set; } }
    private sealed class MeDb { public long Profile { get; set; } public long Property { get; set; } }
    private sealed class AmenityKeyDb { public long Key { get; set; } public int Capacity { get; set; } public int SlotMinutes { get; set; } public int OpenMinute { get; set; } public int CloseMinute { get; set; } }

    public async Task<IReadOnlyList<ChargeRow>?> ChargesAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ResidentAccountKey FROM app.fnResidentSelf(@userKey)", new { userKey }, cancellationToken: ct));
        if (me is null) return null;
        var from = today.AddDays(-Domain.DailyParameters.LedgerLookbackDays);
        var to = today.AddDays(Domain.DailyParameters.UpcomingChargeDays);
        return (await c.QueryAsync<ChargeDb>(new CommandDefinition("""
            SELECT ChargeTypeCode, DueDate, Amount, PaidAmount, WrittenOffAmount FROM app.ResidentCharge
            WHERE ResidentAccountKey = @account AND DueDate BETWEEN @from AND @to ORDER BY DueDate DESC, ResidentChargeKey DESC
            """, new { account = me, from, to }, cancellationToken: ct)))
            .Select(r => new ChargeRow(r.ChargeTypeCode, r.DueDate, r.Amount, r.PaidAmount, r.WrittenOffAmount)).ToList();
    }

    public async Task<RequestsRead?> RequestsAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        var items = (await c.QueryAsync<RequestDb>(new CommandDefinition("""
            SELECT PublicId, CategoryCode, DescriptionText, StatusCode, COALESCE(CreatedDate, DATEADD(DAY, OffsetDays, @today)) AS CreatedOn, PermissionToEnter, HasPets, PhotoCode, Rating, FollowUpWanted, UrgencyCode, LocationCode, ContactCode,
                   CASE WHEN CAST(UpdatedAtUtc AS DATE) > @today THEN @today ELSE CAST(UpdatedAtUtc AS DATE) END AS UpdatedOn
            FROM app.ResidentRequest WHERE ResidentProfileKey = @profile ORDER BY CreatedOn DESC, ResidentRequestKey DESC
            """, new { profile, today }, cancellationToken: ct)))
            .Select(r => new RequestRow(r.PublicId, r.CategoryCode, r.DescriptionText, r.StatusCode, r.CreatedOn, r.PermissionToEnter, r.HasPets, r.PhotoCode, r.Rating, r.FollowUpWanted, r.UrgencyCode, r.LocationCode, r.ContactCode, r.UpdatedOn)).ToList();
        var defects = (await c.QueryAsync<DefectDb>(new CommandDefinition(
            "SELECT AreaCode, NoteText, PhotoCode FROM app.ResidentInspection WHERE ResidentProfileKey = @profile AND ConditionCode = N'DEFECT' ORDER BY AreaCode", new { profile }, cancellationToken: ct)))
            .Select(d => new DefectRow(d.AreaCode, d.NoteText, d.PhotoCode)).ToList();
        var notes = (await c.QueryAsync<NoteDb>(new CommandDefinition("""
            SELECT r.PublicId AS RequestId, CAST(CASE WHEN n.AuthorCode = N'TEAM' THEN 1 ELSE 0 END AS BIT) AS FromTeam, n.KindCode, n.NoteText,
                   COALESCE(n.CreatedDate, DATEADD(DAY, n.OffsetDays, @today)) AS NoteOn
            FROM app.ResidentRequestNote n JOIN app.ResidentRequest r ON r.ResidentRequestKey = n.ResidentRequestKey
            WHERE r.ResidentProfileKey = @profile AND COALESCE(n.CreatedDate, DATEADD(DAY, n.OffsetDays, @today)) <= @today ORDER BY NoteOn, n.ResidentRequestNoteKey
            """, new { profile, today }, cancellationToken: ct)))
            .Select(n => new NoteRow(n.RequestId, n.FromTeam, n.KindCode, n.NoteText, n.NoteOn)).ToList();
        var cases = (await c.QueryAsync<CaseDb>(new CommandDefinition("""
            SELECT r.PublicId AS RequestId, k.StatusCode, k.ReasonText, k.ReplyText, k.OpenedDate
            FROM app.ResidentRecoveryCase k JOIN app.ResidentRequest r ON r.ResidentRequestKey = k.ResidentRequestKey WHERE r.ResidentProfileKey = @profile
            """, new { profile }, cancellationToken: ct)))
            .Select(k => new CaseRow(k.RequestId, k.StatusCode, k.ReasonText, k.ReplyText, k.OpenedDate)).ToList();
        return new RequestsRead(items, defects, notes, cases);
    }

    public async Task<bool> AddRequestAsync(long userKey, string category, string description, bool enter, bool pets, string? photo, DateOnly today, RequestDetail detail, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ResidentRequest(ResidentProfileKey, CategoryCode, DescriptionText, PermissionToEnter, HasPets, PhotoCode, StatusCode, CreatedDate, UrgencyCode, LocationCode, ContactCode)
            SELECT s.ResidentProfileKey, @category, @description, @enter, @pets, @photo, N'RECEIVED', @today, @urgency, @location, @contact FROM app.fnResidentSelf(@userKey) s
            """, new { userKey, category, description, enter, pets, photo, today, urgency = detail.Urgency, location = detail.Location, contact = detail.Contact }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> SetRequestStatusAsync(long userKey, Guid id, string expected, string status, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE r SET StatusCode = @status, UpdatedAtUtc = SYSUTCDATETIME()
            FROM app.ResidentRequest r JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = r.ResidentProfileKey
            WHERE r.PublicId = @id AND r.StatusCode = @expected
            """, new { userKey, id, expected, status }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> RateRequestAsync(long userKey, Guid id, int rating, string? note, bool followUp, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE r SET Rating = @rating, RatingNote = @note, FollowUpWanted = @followUp, UpdatedAtUtc = SYSUTCDATETIME()
            FROM app.ResidentRequest r JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = r.ResidentProfileKey
            WHERE r.PublicId = @id AND r.StatusCode = N'DONE' AND r.Rating IS NULL
            """, new { userKey, id, rating, note, followUp }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<PackageRow>?> PackagesAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        return (await c.QueryAsync<PackageDb>(new CommandDefinition("""
            SELECT p.PublicId, p.CarrierLabel, COALESCE(p.ReceivedDate, DATEADD(DAY, p.OffsetDays, @today)) AS ReceivedOn,
                   CASE WHEN p.PickedUpDate IS NOT NULL THEN p.PickedUpDate WHEN p.PickedUpOffsetDays IS NOT NULL THEN DATEADD(DAY, p.PickedUpOffsetDays, @today) END AS PickedUpOn, p.PickupCode, p.ShelfCode,
                   i.IssueCode, i.StatusCode AS IssueStatus, i.ReplyText
            FROM app.ResidentPackage p
            OUTER APPLY(SELECT TOP (1) x.IssueCode, x.StatusCode, x.ReplyText FROM app.ResidentPackageIssue x WHERE x.ResidentPackageKey = p.ResidentPackageKey ORDER BY x.ResidentPackageIssueKey DESC) i
            WHERE p.ResidentProfileKey = @profile ORDER BY ReceivedOn DESC, p.ResidentPackageKey DESC
            """, new { profile, today }, cancellationToken: ct)))
            .Select(p => new PackageRow(p.PublicId, p.CarrierLabel, p.ReceivedOn, p.PickedUpOn, p.PickupCode, p.ShelfCode, p.IssueCode, p.IssueStatus, p.ReplyText)).ToList();
    }

    public async Task<bool> CollectPackageAsync(long userKey, Guid id, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE p SET PickedUpDate = @today, PickedUpOffsetDays = NULL
            FROM app.ResidentPackage p JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = p.ResidentProfileKey
            WHERE p.PublicId = @id AND p.PickedUpDate IS NULL AND p.PickedUpOffsetDays IS NULL
            """, new { userKey, id, today }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<GuestRow>?> GuestsAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition(SelfProfile, new { userKey }, cancellationToken: ct));
        if (profile is null) return null;
        return (await c.QueryAsync<GuestDb>(new CommandDefinition("""
            SELECT PublicId, GuestName, COALESCE(VisitDate, DATEADD(DAY, OffsetDays, @today)) AS VisitOn, Nights, PassCode, CAST(CASE WHEN CancelledAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Cancelled
            FROM app.GuestPass WHERE ResidentProfileKey = @profile ORDER BY VisitOn DESC, GuestPassKey DESC
            """, new { profile, today }, cancellationToken: ct)))
            .Select(g => new GuestRow(g.PublicId, g.GuestName, g.VisitOn, g.Nights, g.PassCode, g.Cancelled)).ToList();
    }

    public async Task<GuestOutcome> AddGuestAsync(long userKey, string name, DateOnly visit, int nights, string code, int maxActive, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var profile = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ResidentProfileKey FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));
        if (profile is null) return GuestOutcome.TooMany;
        // One resident's guest passes are counted and added under this lock, so two taps cannot pass the limit.
        await c.ExecuteAsync(new CommandDefinition("SELECT 1 FROM app.ResidentProfile WITH (UPDLOCK, HOLDLOCK) WHERE ResidentProfileKey = @profile", new { profile }, tx, cancellationToken: ct));
        var active = await c.QuerySingleAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.GuestPass WHERE ResidentProfileKey = @profile AND CancelledAtUtc IS NULL
              AND DATEADD(DAY, Nights - 1, COALESCE(VisitDate, DATEADD(DAY, OffsetDays, @today))) >= @today
            """, new { profile, today }, tx, cancellationToken: ct));
        if (active >= maxActive) return GuestOutcome.TooMany;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.GuestPass(ResidentProfileKey, GuestName, VisitDate, Nights, PassCode) VALUES(@profile, @name, @visit, @nights, @code)", new { profile, name, visit, nights, code }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return GuestOutcome.Added;
    }

    public async Task<bool> CancelGuestAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE g SET CancelledAtUtc = SYSUTCDATETIME()
            FROM app.GuestPass g JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = g.ResidentProfileKey
            WHERE g.PublicId = @id AND g.CancelledAtUtc IS NULL
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }

    public async Task<AmenityRead?> AmenitiesAsync(long userKey, DateOnly from, DateOnly to, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var me = await c.QuerySingleOrDefaultAsync<MeDb>(new CommandDefinition("SELECT ResidentProfileKey AS Profile, PropertyKey AS Property FROM app.fnResidentSelf(@userKey)", new { userKey }, cancellationToken: ct));
        if (me is null) return null;
        var profile = me.Profile;
        var property = me.Property;
        var amenities = (await c.QueryAsync<AmenityDb>(new CommandDefinition(
            "SELECT PublicId, AmenityCode, Label, Capacity, SlotMinutes, OpenMinute, CloseMinute, RulesText, AccessText FROM app.Amenity WHERE PropertyKey = @property ORDER BY Label", new { property }, cancellationToken: ct)))
            .Select(a => new AmenityRow(a.PublicId, a.AmenityCode, a.Label, a.Capacity, a.SlotMinutes, a.OpenMinute, a.CloseMinute, a.RulesText, a.AccessText)).ToList();
        var taken = (await c.QueryAsync<TakenDb>(new CommandDefinition("""
            SELECT a.PublicId AS AmenityId, d.BookOn, b.StartMinute, COUNT(*) AS Taken,
                   CAST(MAX(CASE WHEN b.ResidentProfileKey = @profile THEN 1 ELSE 0 END) AS BIT) AS Mine
            FROM app.AmenityBooking b JOIN app.Amenity a ON a.AmenityKey = b.AmenityKey
            CROSS APPLY(SELECT COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) AS BookOn) d
            WHERE a.PropertyKey = @property AND b.CancelledAtUtc IS NULL AND d.BookOn BETWEEN @from AND @to
            GROUP BY a.PublicId, d.BookOn, b.StartMinute
            """, new { profile, property, today, from, to }, cancellationToken: ct)))
            .Select(t => new AmenityTakenRow(t.AmenityId, t.BookOn, t.StartMinute, t.Taken, t.Mine)).ToList();
        var mine = (await c.QueryAsync<MineDb>(new CommandDefinition("""
            SELECT b.PublicId, a.PublicId AS AmenityId, d.BookOn, b.StartMinute, b.CheckedIn, CAST(CASE WHEN b.CancelledAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Cancelled
            FROM app.AmenityBooking b JOIN app.Amenity a ON a.AmenityKey = b.AmenityKey
            CROSS APPLY(SELECT COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) AS BookOn) d
            WHERE b.ResidentProfileKey = @profile AND d.BookOn >= DATEADD(DAY, -30, @today) ORDER BY d.BookOn, b.StartMinute
            """, new { profile, today }, cancellationToken: ct)))
            .Select(m => new MyBookingRow(m.PublicId, m.AmenityId, m.BookOn, m.StartMinute, m.CheckedIn, m.Cancelled)).ToList();
        var waiting = (await c.QueryAsync<WaitDb>(new CommandDefinition("""
            SELECT w.PublicId, a.PublicId AS AmenityId, w.BookDate, w.StartMinute FROM app.AmenityWaitlist w JOIN app.Amenity a ON a.AmenityKey = w.AmenityKey
            WHERE w.ResidentProfileKey = @profile AND w.BookDate >= @today ORDER BY w.BookDate, w.StartMinute
            """, new { profile, today }, cancellationToken: ct)))
            .Select(w => new WaitRow(w.PublicId, w.AmenityId, w.BookDate, w.StartMinute)).ToList();
        return new AmenityRead(amenities, taken, mine, waiting);
    }

    public async Task<AmenityOutcome> BookAmenityAsync(long userKey, Guid amenityId, DateOnly date, int start, int maxUpcoming, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var me = await c.QuerySingleOrDefaultAsync<MeDb>(new CommandDefinition("SELECT ResidentProfileKey AS Profile, PropertyKey AS Property FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));
        if (me is null) return AmenityOutcome.NoSuchAmenity;
        var profile = me.Profile;
        var property = me.Property;
        var a = await c.QuerySingleOrDefaultAsync<AmenityKeyDb>(new CommandDefinition(
            "SELECT AmenityKey AS [Key], Capacity, SlotMinutes, OpenMinute, CloseMinute FROM app.Amenity WITH (UPDLOCK, HOLDLOCK) WHERE PublicId = @amenityId AND PropertyKey = @property",
            new { amenityId, property }, tx, cancellationToken: ct));
        if (a is null || !Domain.AmenityRules.SlotStarts(a.OpenMinute, a.CloseMinute, a.SlotMinutes).Contains(start)) return AmenityOutcome.NoSuchAmenity;
        var same = await c.QuerySingleAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.AmenityBooking b WHERE b.AmenityKey = @key AND b.ResidentProfileKey = @profile AND b.CancelledAtUtc IS NULL
              AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) = @date
            """, new { key = a.Key, profile, today, date }, tx, cancellationToken: ct));
        if (await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.AmenityClosure WHERE AmenityKey = @key AND EndedAtUtc IS NULL AND @date BETWEEN FromDate AND ToDate", new { key = a.Key, date }, tx, cancellationToken: ct)) > 0) return AmenityOutcome.Closed;
        if (same > 0) return AmenityOutcome.AlreadyBooked;
        var upcoming = await c.QuerySingleAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.AmenityBooking b WHERE b.ResidentProfileKey = @profile AND b.CancelledAtUtc IS NULL
              AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) >= @today
            """, new { profile, today }, tx, cancellationToken: ct));
        if (upcoming >= maxUpcoming) return AmenityOutcome.TooMany;
        var taken = await c.QuerySingleAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.AmenityBooking b WHERE b.AmenityKey = @key AND b.CancelledAtUtc IS NULL AND b.StartMinute = @start
              AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) = @date
            """, new { key = a.Key, today, date, start }, tx, cancellationToken: ct));
        if (taken >= a.Capacity) return AmenityOutcome.Full;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.AmenityBooking(ResidentProfileKey, AmenityKey, BookDate, StartMinute) VALUES(@profile, @key, @date, @start)", new { profile, key = a.Key, date, start }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.AmenityWaitlist WHERE ResidentProfileKey = @profile AND AmenityKey = @key AND BookDate = @date AND StartMinute = @start", new { profile, key = a.Key, date, start }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return AmenityOutcome.Booked;
    }

    public async Task<bool> CancelBookingAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE b SET CancelledAtUtc = SYSUTCDATETIME()
            FROM app.AmenityBooking b JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = b.ResidentProfileKey
            WHERE b.PublicId = @id AND b.CancelledAtUtc IS NULL
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }

    public async Task<NoteOutcome> AddNoteAsync(long userKey, Guid id, string kind, string text, int maxNotes, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        // The request row is locked while its notes are counted, so two taps cannot pass the limit.
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT r.ResidentRequestKey FROM app.ResidentRequest r WITH (UPDLOCK, HOLDLOCK) JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = r.ResidentProfileKey WHERE r.PublicId = @id
            """, new { userKey, id }, tx, cancellationToken: ct));
        if (key is null) return NoteOutcome.NotFound;
        var count = await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ResidentRequestNote WHERE ResidentRequestKey = @key AND AuthorCode = N'RESIDENT'", new { key }, tx, cancellationToken: ct));
        if (count >= maxNotes) return NoteOutcome.TooMany;
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ResidentRequestNote(ResidentRequestKey, AuthorCode, KindCode, NoteText, CreatedDate) VALUES(@key, N'RESIDENT', @kind, @text, @today);
            UPDATE app.ResidentRequest SET UpdatedAtUtc = SYSUTCDATETIME() WHERE ResidentRequestKey = @key;
            """, new { key, kind, text, today }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return NoteOutcome.Added;
    }

    public async Task<bool> OpenRecoveryAsync(long userKey, Guid id, string reason, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ResidentRecoveryCase(ResidentRequestKey, ReasonText, StatusCode, OpenedDate)
            SELECT r.ResidentRequestKey, @reason, N'OPEN', @today FROM app.ResidentRequest r JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = r.ResidentProfileKey
            WHERE r.PublicId = @id AND r.StatusCode = N'DONE' AND NOT EXISTS(SELECT 1 FROM app.ResidentRecoveryCase k WITH (UPDLOCK, HOLDLOCK) WHERE k.ResidentRequestKey = r.ResidentRequestKey)
            """, new { userKey, id, reason, today }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> ReportPackageAsync(long userKey, Guid id, string code, string? note, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ResidentPackageIssue(ResidentPackageKey, IssueCode, NoteText, StatusCode, ReportedDate)
            SELECT p.ResidentPackageKey, @code, @note, N'OPEN', @today FROM app.ResidentPackage p JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = p.ResidentProfileKey
            WHERE p.PublicId = @id AND NOT EXISTS(SELECT 1 FROM app.ResidentPackageIssue x WITH (UPDLOCK, HOLDLOCK) WHERE x.ResidentPackageKey = p.ResidentPackageKey AND x.StatusCode = N'OPEN')
            """, new { userKey, id, code, note, today }, cancellationToken: ct)) > 0;
    }

    public async Task<WaitOutcome> JoinWaitlistAsync(long userKey, Guid amenityId, DateOnly date, int start, int max, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var me = await c.QuerySingleOrDefaultAsync<MeDb>(new CommandDefinition("SELECT ResidentProfileKey AS Profile, PropertyKey AS Property FROM app.fnResidentSelf(@userKey)", new { userKey }, tx, cancellationToken: ct));
        if (me is null) return WaitOutcome.NoSuchAmenity;
        var a = await c.QuerySingleOrDefaultAsync<AmenityKeyDb>(new CommandDefinition(
            "SELECT AmenityKey AS [Key], Capacity, SlotMinutes, OpenMinute, CloseMinute FROM app.Amenity WITH (UPDLOCK, HOLDLOCK) WHERE PublicId = @amenityId AND PropertyKey = @property",
            new { amenityId, property = me.Property }, tx, cancellationToken: ct));
        if (a is null || !Domain.AmenityRules.SlotStarts(a.OpenMinute, a.CloseMinute, a.SlotMinutes).Contains(start)) return WaitOutcome.NoSuchAmenity;
        var args = new { key = a.Key, profile = me.Profile, today, date, start };
        if (await c.QuerySingleAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.AmenityClosure WHERE AmenityKey = @key AND EndedAtUtc IS NULL AND @date BETWEEN FromDate AND ToDate", args, tx, cancellationToken: ct)) > 0) return WaitOutcome.Closed;
        var counts = await c.QuerySingleAsync<(int Taken, int Mine, int Already, int Held)>(new CommandDefinition("""
            SELECT
              (SELECT COUNT(*) FROM app.AmenityBooking b WHERE b.AmenityKey = @key AND b.CancelledAtUtc IS NULL AND b.StartMinute = @start AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) = @date),
              (SELECT COUNT(*) FROM app.AmenityBooking b WHERE b.AmenityKey = @key AND b.ResidentProfileKey = @profile AND b.CancelledAtUtc IS NULL AND COALESCE(b.BookDate, DATEADD(DAY, b.OffsetDays, @today)) = @date),
              (SELECT COUNT(*) FROM app.AmenityWaitlist w WHERE w.ResidentProfileKey = @profile AND w.AmenityKey = @key AND w.BookDate = @date AND w.StartMinute = @start),
              (SELECT COUNT(*) FROM app.AmenityWaitlist w WHERE w.ResidentProfileKey = @profile AND w.BookDate >= @today)
            """, args, tx, cancellationToken: ct));
        if (counts.Mine > 0) return WaitOutcome.AlreadyBooked;
        if (counts.Already > 0) return WaitOutcome.AlreadyWaiting;
        if (counts.Taken < a.Capacity) return WaitOutcome.NotFull;
        if (counts.Held >= max) return WaitOutcome.TooMany;
        await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.AmenityWaitlist(ResidentProfileKey, AmenityKey, BookDate, StartMinute) VALUES(@profile, @key, @date, @start)", args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return WaitOutcome.Joined;
    }

    public async Task<bool> LeaveWaitlistAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            DELETE w FROM app.AmenityWaitlist w JOIN app.fnResidentSelf(@userKey) s ON s.ResidentProfileKey = w.ResidentProfileKey WHERE w.PublicId = @id
            """, new { userKey, id }, cancellationToken: ct)) > 0;
    }
}
