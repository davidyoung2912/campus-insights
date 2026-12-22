using Dapper;

namespace CampusInsights.Api.Data;

public sealed class TourDayPropertyRow { public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public string Name { get; set; } = ""; public string? MeetingPoint { get; set; } public string? AccessText { get; set; } public string? EmergencyText { get; set; } public int? RouteVersion { get; set; } public DateTime? ReviewedOn { get; set; } public bool SelfGuided { get; set; } }
public sealed class TourDayStopRow { public long PropertyKey { get; set; } public string Kind { get; set; } = ""; public string Name { get; set; } = ""; public string Points { get; set; } = ""; public bool NeedsLiveCheck { get; set; } public string? Closed { get; set; } public string? Alternative { get; set; } }
public sealed class TourDayUnitRow { public long PropertyKey { get; set; } public string Label { get; set; } = ""; }
public sealed class TourDayWindowRow { public long PropertyKey { get; set; } public int Weekday { get; set; } public TimeSpan Start { get; set; } public int Capacity { get; set; } public string? HostName { get; set; } }

public sealed class TourDayBookingRow
{
    public long Key { get; set; } public Guid Id { get; set; } public long PropertyKey { get; set; } public Guid PropertyId { get; set; } public DateTime SlotDate { get; set; } public TimeSpan Start { get; set; }
    public string GivenName { get; set; } = ""; public string Email { get; set; } = ""; public string? Phone { get; set; } public string FollowUp { get; set; } = ""; public string ConsentVersion { get; set; } = "";
    public string Status { get; set; } = ""; public int Reschedules { get; set; } public int PartySize { get; set; } public string? AccessNeed { get; set; } public string? HostName { get; set; } public bool EmailVerified { get; set; }
    public bool WalkIn { get; set; } public DateTime? ArrivedAtUtc { get; set; } public int? ArrivedParty { get; set; } public string? Shown { get; set; } public string? Questions { get; set; } public string? Interest { get; set; }
    public string? Reason { get; set; } public bool FollowUpRequested { get; set; } public string? Impression { get; set; } public DateTime? OutcomeAtUtc { get; set; }
}

public sealed class TourDayCredentialRow { public long Key { get; set; } public long BookingKey { get; set; } public string LastFour { get; set; } = ""; public DateTime IssuedAtUtc { get; set; } public DateTime? RevokedAtUtc { get; set; } }
public sealed class TourDayEventRow { public long CredentialKey { get; set; } public string Kind { get; set; } = ""; public string Resource { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class TourDayReadinessRow { public long PropertyKey { get; set; } public DateTime CheckDate { get; set; } public string FailedItems { get; set; } = ""; public string? SubstituteUnit { get; set; } public string? Note { get; set; } public string By { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class TourDayExceptionRow { public Guid Id { get; set; } public long BookingKey { get; set; } public string Reason { get; set; } = ""; public string? Note { get; set; } public long OwnerKey { get; set; } public string Owner { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public string? Resolution { get; set; } public DateTime? ClosedAtUtc { get; set; } }
public sealed class TourDayMessageRow { public long BookingKey { get; set; } public string Kind { get; set; } = ""; public string Channel { get; set; } = ""; public DateTime AtUtc { get; set; } }
public sealed class TourDayCloseoutRow { public long PropertyKey { get; set; } public DateTime CloseDate { get; set; } public string? Note { get; set; } public string By { get; set; } = ""; public DateTime AtUtc { get; set; } }

public sealed record TourDayRows(
    IReadOnlyList<TourDayPropertyRow> Properties, IReadOnlyList<TourDayStopRow> Stops, IReadOnlyList<TourDayUnitRow> Units, IReadOnlyList<TourDayWindowRow> Windows, IReadOnlyList<TourDayBookingRow> Bookings,
    IReadOnlyList<TourDayCredentialRow> Credentials, IReadOnlyList<TourDayEventRow> Events, IReadOnlyList<TourDayReadinessRow> Readiness, IReadOnlyList<TourDayExceptionRow> Exceptions,
    IReadOnlyList<TourDayMessageRow> Messages, IReadOnlyList<TourDayCloseoutRow> Closeouts);

public sealed record NewTourOutcome(long BookingKey, bool Attended, string? Shown, string? Questions, string? Interest, string? Reason, bool FollowUpRequested, string? Impression);

/// <summary>
/// The tour coordinator's records (LSG14). Every read and write is limited to the signed-in person's properties through <c>app.fnAllowedProperty</c> in SQL, so a booking key from an earlier read cannot
/// reach another property. A write answers false when the record is no longer as expected.
/// </summary>
public interface ILeasingTourDayStore
{
    Task<TourDayRows> LoadAsync(long userKey, DateTime nowUtc, DateOnly from, DateOnly to, CancellationToken ct);
    /// <summary>The bookings made with one verified address, from a date, with their site, readiness and credential: the prospect's own self-guided view.</summary>
    Task<TourDayRows> ForVisitorAsync(string email, DateOnly from, CancellationToken ct);
    Task<bool> CheckInAsync(long userKey, long bookingKey, string match, int party, bool walkIn, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetHostAsync(long userKey, long bookingKey, string hostName, DateTime nowUtc, CancellationToken ct);
    Task<bool> RecordOutcomeAsync(long userKey, NewTourOutcome outcome, DateTime nowUtc, CancellationToken ct);
    Task<bool> IssueAsync(long userKey, long bookingKey, string lastFour, string resource, DateTime nowUtc, CancellationToken ct);
    Task<bool> RevokeAsync(long userKey, long bookingKey, string resource, DateTime nowUtc, CancellationToken ct);
    Task SaveReadinessAsync(long userKey, long propertyKey, DateOnly date, string failed, string? unit, string? note, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddMessageAsync(long userKey, long bookingKey, string kind, string channel, DateTime nowUtc, CancellationToken ct);
    Task<Guid?> AddExceptionAsync(long userKey, long bookingKey, string reason, string? note, DateTime nowUtc, CancellationToken ct);
    Task<bool> CloseExceptionAsync(long userKey, Guid exceptionId, string resolution, DateTime nowUtc, CancellationToken ct);
    Task<bool> CloseDayAsync(long userKey, long propertyKey, DateOnly date, string? note, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperLeasingTourDayStore(IDbConnectionFactory db) : ILeasingTourDayStore
{
    private const string Mine = " JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = ";
    /// <summary>True when the booking is at one of the person's properties.</summary>
    private const string OwnBooking = " EXISTS (SELECT 1 FROM app.LeasingTourBooking ob JOIN app.fnAllowedProperty(@userKey, @nowUtc) oal ON oal.PropertyKey = ob.PropertyKey WHERE ob.LeasingTourBookingKey = @bookingKey) ";
    private const string OwnProperty = " EXISTS (SELECT 1 FROM app.fnAllowedProperty(@userKey, @nowUtc) al WHERE al.PropertyKey = @propertyKey) ";

    private const string PropertyColumns = "SELECT p.PropertyKey, p.PublicId AS PropertyId, p.PropertyName AS Name, s.MeetingPointText AS MeetingPoint, s.AccessText, s.EmergencyText, s.RouteVersion, s.ReviewedOn, ISNULL(s.SelfGuided, 0) AS SelfGuided FROM dw.DimProperty p LEFT JOIN app.LeasingTourSite s ON s.PropertyKey = p.PropertyKey";
    private const string BookingColumns = """
        SELECT b.LeasingTourBookingKey AS [Key], b.PublicId AS Id, b.PropertyKey, p.PublicId AS PropertyId, b.SlotDate, b.SlotTime AS Start, b.GivenName, LOWER(b.Email) AS Email, b.PhoneText AS Phone,
               b.FollowUpCode AS FollowUp, b.ConsentVersion, b.StatusCode AS Status, b.RescheduleCount AS Reschedules, b.PartySize, b.AccessNeedCode AS AccessNeed, b.HostName,
               CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingProspectProfile pp JOIN app.AppUser pu ON pu.AppUserKey = pp.AppUserKey WHERE pu.EmailAddress = b.Email AND pp.EmailVerifiedAtUtc IS NOT NULL) THEN 1 ELSE 0 END AS BIT) AS EmailVerified,
               ISNULL(v.WalkIn, 0) AS WalkIn, v.ArrivedAtUtc, v.ArrivedParty, v.ShownText AS Shown, v.QuestionsText AS Questions, v.InterestCode AS Interest, v.ReasonCode AS Reason,
               ISNULL(v.FollowUpRequested, 0) AS FollowUpRequested, v.ImpressionText AS Impression, v.OutcomeAtUtc
        FROM app.LeasingTourBooking b JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey AND p.IsActive = 1
        LEFT JOIN app.LeasingTourVisit v ON v.LeasingTourBookingKey = b.LeasingTourBookingKey
        """;
    private const string CredentialColumns = "SELECT c.LeasingTourCredentialKey AS [Key], c.LeasingTourBookingKey AS BookingKey, c.LastFour, c.IssuedAtUtc, c.RevokedAtUtc FROM app.LeasingTourCredential c JOIN app.LeasingTourBooking b ON b.LeasingTourBookingKey = c.LeasingTourBookingKey";
    private const string ReadinessColumns = "SELECT r.PropertyKey, r.CheckDate, r.FailedItems, r.SubstituteUnit, r.NoteText AS Note, u.DisplayName AS [By], r.AtUtc FROM app.LeasingTourReadiness r JOIN app.AppUser u ON u.AppUserKey = r.ByUserKey";

    public async Task<TourDayRows> LoadAsync(long userKey, DateTime nowUtc, DateOnly from, DateOnly to, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, nowUtc, from = from.ToDateTime(TimeOnly.MinValue), to = to.ToDateTime(TimeOnly.MinValue) };
        async Task<List<T>> Read<T>(string sql) => (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
        const string InRange = " WHERE b.SlotDate BETWEEN @from AND @to";

        return new TourDayRows(
            await Read<TourDayPropertyRow>(PropertyColumns + Mine + "p.PropertyKey WHERE p.IsActive = 1 ORDER BY p.PropertyName"),
            await Read<TourDayStopRow>("SELECT s.PropertyKey, s.KindCode AS Kind, s.StopName AS Name, s.PointsText AS Points, s.NeedsLiveCheck, s.ClosedText AS Closed, s.AlternativeText AS Alternative FROM app.LeasingTourStop s" + Mine + "s.PropertyKey ORDER BY s.PropertyKey, s.KindCode, s.SortNumber"),
            await Read<TourDayUnitRow>("SELECT u.PropertyKey, u.UnitLabel AS Label FROM app.LeasingTourUnit u" + Mine + "u.PropertyKey ORDER BY u.UnitLabel"),
            await Read<TourDayWindowRow>("SELECT w.PropertyKey, w.WeekdayNumber AS Weekday, w.StartTime AS Start, w.Capacity, w.HostName FROM app.LeasingTourWindow w" + Mine + "w.PropertyKey ORDER BY w.StartTime"),
            await Read<TourDayBookingRow>(BookingColumns + Mine + "b.PropertyKey" + InRange + " OR EXISTS (SELECT 1 FROM app.LeasingTourException ox WHERE ox.LeasingTourBookingKey = b.LeasingTourBookingKey AND ox.ClosedAtUtc IS NULL) ORDER BY b.SlotDate, b.SlotTime, b.LeasingTourBookingKey"),
            await Read<TourDayCredentialRow>(CredentialColumns + Mine + "b.PropertyKey" + InRange + " ORDER BY c.LeasingTourCredentialKey"),
            await Read<TourDayEventRow>("SELECT e.LeasingTourCredentialKey AS CredentialKey, e.KindCode AS Kind, e.ResourceText AS Resource, e.AtUtc FROM app.LeasingTourAccessEvent e JOIN app.LeasingTourCredential c ON c.LeasingTourCredentialKey = e.LeasingTourCredentialKey JOIN app.LeasingTourBooking b ON b.LeasingTourBookingKey = c.LeasingTourBookingKey" + Mine + "b.PropertyKey" + InRange + " ORDER BY e.AtUtc"),
            await Read<TourDayReadinessRow>(ReadinessColumns + Mine + "r.PropertyKey WHERE r.CheckDate BETWEEN @from AND @to"),
            await Read<TourDayExceptionRow>("SELECT x.PublicId AS Id, x.LeasingTourBookingKey AS BookingKey, x.ReasonCode AS Reason, x.NoteText AS Note, x.OwnerUserKey AS OwnerKey, u.DisplayName AS Owner, x.CreatedAtUtc, x.ResolutionText AS Resolution, x.ClosedAtUtc FROM app.LeasingTourException x JOIN app.AppUser u ON u.AppUserKey = x.OwnerUserKey JOIN app.LeasingTourBooking b ON b.LeasingTourBookingKey = x.LeasingTourBookingKey" + Mine + "b.PropertyKey" + InRange + " OR x.ClosedAtUtc IS NULL ORDER BY x.CreatedAtUtc DESC"),
            await Read<TourDayMessageRow>("SELECT m.LeasingTourBookingKey AS BookingKey, m.KindCode AS Kind, m.ChannelCode AS Channel, m.AtUtc FROM app.LeasingTourMessage m JOIN app.LeasingTourBooking b ON b.LeasingTourBookingKey = m.LeasingTourBookingKey" + Mine + "b.PropertyKey" + InRange + " ORDER BY m.AtUtc DESC"),
            await Read<TourDayCloseoutRow>("SELECT x.PropertyKey, x.CloseDate, x.NoteText AS Note, u.DisplayName AS [By], x.AtUtc FROM app.LeasingTourCloseout x JOIN app.AppUser u ON u.AppUserKey = x.ByUserKey" + Mine + "x.PropertyKey WHERE x.CloseDate BETWEEN @from AND @to"));
    }

    public async Task<TourDayRows> ForVisitorAsync(string email, DateOnly from, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { email, from = from.ToDateTime(TimeOnly.MinValue) };
        async Task<List<T>> Read<T>(string sql) => (await c.QueryAsync<T>(new CommandDefinition(sql, args, cancellationToken: ct))).ToList();
        const string Theirs = " WHERE b.Email = @email AND b.SlotDate >= @from AND b.StatusCode = N'BOOKED'";
        var bookings = await Read<TourDayBookingRow>(BookingColumns + Theirs + " ORDER BY b.SlotDate, b.SlotTime");
        return new TourDayRows(
            await Read<TourDayPropertyRow>(PropertyColumns + " WHERE EXISTS (SELECT 1 FROM app.LeasingTourBooking b" + Theirs + " AND b.PropertyKey = p.PropertyKey)"),
            [], [], [], bookings,
            await Read<TourDayCredentialRow>(CredentialColumns + Theirs + " ORDER BY c.LeasingTourCredentialKey"),
            [],
            await Read<TourDayReadinessRow>(ReadinessColumns + " WHERE r.CheckDate >= @from"),
            [], [], []);
    }

    private async Task<bool> ExecuteAsync(string sql, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(sql, args, cancellationToken: ct)) > 0;
    }

    private const string EnsureVisit = "IF NOT EXISTS (SELECT 1 FROM app.LeasingTourVisit WITH (UPDLOCK, HOLDLOCK) WHERE LeasingTourBookingKey = @bookingKey) AND " + OwnBooking
        + " INSERT INTO app.LeasingTourVisit(LeasingTourBookingKey) VALUES(@bookingKey); ";

    public Task<bool> CheckInAsync(long userKey, long bookingKey, string match, int party, bool walkIn, DateTime nowUtc, CancellationToken ct) =>
        ExecuteAsync("SET NOCOUNT ON; SET XACT_ABORT ON; BEGIN TRAN; " + EnsureVisit + "SET NOCOUNT OFF; UPDATE app.LeasingTourVisit SET ArrivedAtUtc = @nowUtc, ArrivedParty = @party, MatchCode = @match, WalkIn = @walkIn WHERE LeasingTourBookingKey = @bookingKey AND ArrivedAtUtc IS NULL AND " + OwnBooking + "; COMMIT;",
            new { userKey, bookingKey, match, party, walkIn, nowUtc }, ct);

    public Task<bool> SetHostAsync(long userKey, long bookingKey, string hostName, DateTime nowUtc, CancellationToken ct) =>
        ExecuteAsync("UPDATE app.LeasingTourBooking SET HostName = @hostName, UpdatedAtUtc = @nowUtc WHERE LeasingTourBookingKey = @bookingKey AND StatusCode = N'BOOKED' AND " + OwnBooking,
            new { userKey, bookingKey, hostName, nowUtc }, ct);

    public async Task<bool> RecordOutcomeAsync(long userKey, NewTourOutcome o, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var args = new { userKey, bookingKey = o.BookingKey, status = o.Attended ? "ATTENDED" : "NO_SHOW", shown = o.Shown, questions = o.Questions, interest = o.Interest, reason = o.Reason, followUp = o.FollowUpRequested, impression = o.Impression, nowUtc };
        var changed = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.LeasingTourBooking SET StatusCode = @status, UpdatedAtUtc = @nowUtc WHERE LeasingTourBookingKey = @bookingKey AND StatusCode = N'BOOKED' AND " + OwnBooking, args, tx, cancellationToken: ct));
        if (changed == 0) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition(EnsureVisit + "UPDATE app.LeasingTourVisit SET ShownText = @shown, QuestionsText = @questions, InterestCode = @interest, ReasonCode = @reason, FollowUpRequested = @followUp, ImpressionText = @impression, OutcomeByUserKey = @userKey, OutcomeAtUtc = @nowUtc WHERE LeasingTourBookingKey = @bookingKey",
            args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    private const string AddEvent = "INSERT INTO app.LeasingTourAccessEvent(LeasingTourCredentialKey, KindCode, ResourceText, AtUtc) ";

    public async Task<bool> IssueAsync(long userKey, long bookingKey, string lastFour, string resource, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var args = new { userKey, bookingKey, lastFour, resource, nowUtc };
        var added = await c.ExecuteAsync(new CommandDefinition(
            "INSERT INTO app.LeasingTourCredential(LeasingTourBookingKey, LastFour, IssuedAtUtc, IssuedByUserKey) SELECT @bookingKey, @lastFour, @nowUtc, @userKey WHERE " + OwnBooking
            + "AND NOT EXISTS (SELECT 1 FROM app.LeasingTourCredential WITH (UPDLOCK, HOLDLOCK) WHERE LeasingTourBookingKey = @bookingKey AND RevokedAtUtc IS NULL)", args, tx, cancellationToken: ct));
        if (added == 0) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition(AddEvent + "SELECT LeasingTourCredentialKey, N'ISSUED', @resource, @nowUtc FROM app.LeasingTourCredential WHERE LeasingTourBookingKey = @bookingKey AND RevokedAtUtc IS NULL", args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task<bool> RevokeAsync(long userKey, long bookingKey, string resource, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var args = new { userKey, bookingKey, resource, nowUtc };
        var added = await c.ExecuteAsync(new CommandDefinition(AddEvent + "SELECT LeasingTourCredentialKey, N'REVOKED', @resource, @nowUtc FROM app.LeasingTourCredential WITH (UPDLOCK, HOLDLOCK) WHERE LeasingTourBookingKey = @bookingKey AND RevokedAtUtc IS NULL AND " + OwnBooking, args, tx, cancellationToken: ct));
        if (added == 0) { await tx.RollbackAsync(ct); return false; }
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingTourCredential SET RevokedAtUtc = @nowUtc WHERE LeasingTourBookingKey = @bookingKey AND RevokedAtUtc IS NULL", args, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return true;
    }

    public async Task SaveReadinessAsync(long userKey, long propertyKey, DateOnly date, string failed, string? unit, string? note, DateTime nowUtc, CancellationToken ct) =>
        await ExecuteAsync(
            "IF " + OwnProperty + "BEGIN UPDATE app.LeasingTourReadiness SET FailedItems = @failed, SubstituteUnit = @unit, NoteText = @note, ByUserKey = @userKey, AtUtc = @nowUtc WHERE PropertyKey = @propertyKey AND CheckDate = @date; "
            + "IF @@ROWCOUNT = 0 INSERT INTO app.LeasingTourReadiness(PropertyKey, CheckDate, FailedItems, SubstituteUnit, NoteText, ByUserKey, AtUtc) VALUES(@propertyKey, @date, @failed, @unit, @note, @userKey, @nowUtc); END",
            new { userKey, propertyKey, date = date.ToDateTime(TimeOnly.MinValue), failed, unit, note, nowUtc }, ct);

    public Task<bool> AddMessageAsync(long userKey, long bookingKey, string kind, string channel, DateTime nowUtc, CancellationToken ct) =>
        ExecuteAsync("INSERT INTO app.LeasingTourMessage(LeasingTourBookingKey, KindCode, ChannelCode, ByUserKey, AtUtc) SELECT @bookingKey, @kind, @channel, @userKey, @nowUtc WHERE " + OwnBooking
            + "AND NOT EXISTS (SELECT 1 FROM app.LeasingTourMessage WITH (UPDLOCK, HOLDLOCK) WHERE LeasingTourBookingKey = @bookingKey AND KindCode = @kind AND AtUtc > DATEADD(HOUR, -24, @nowUtc))",
            new { userKey, bookingKey, kind, channel, nowUtc }, ct);

    public async Task<Guid?> AddExceptionAsync(long userKey, long bookingKey, string reason, string? note, DateTime nowUtc, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        return await ExecuteAsync("INSERT INTO app.LeasingTourException(PublicId, LeasingTourBookingKey, ReasonCode, NoteText, OwnerUserKey, CreatedAtUtc) SELECT @id, @bookingKey, @reason, @note, @userKey, @nowUtc WHERE " + OwnBooking,
            new { userKey, bookingKey, id, reason, note, nowUtc }, ct) ? id : null;
    }

    public Task<bool> CloseExceptionAsync(long userKey, Guid exceptionId, string resolution, DateTime nowUtc, CancellationToken ct) =>
        ExecuteAsync("UPDATE x SET ResolutionText = @resolution, ClosedAtUtc = @nowUtc FROM app.LeasingTourException x JOIN app.LeasingTourBooking b ON b.LeasingTourBookingKey = x.LeasingTourBookingKey" + Mine + "b.PropertyKey WHERE x.PublicId = @exceptionId AND x.ClosedAtUtc IS NULL",
            new { userKey, exceptionId, resolution, nowUtc }, ct);

    public Task<bool> CloseDayAsync(long userKey, long propertyKey, DateOnly date, string? note, DateTime nowUtc, CancellationToken ct) =>
        ExecuteAsync("INSERT INTO app.LeasingTourCloseout(PropertyKey, CloseDate, NoteText, ByUserKey, AtUtc) SELECT @propertyKey, @date, @note, @userKey, @nowUtc WHERE " + OwnProperty
            + "AND NOT EXISTS (SELECT 1 FROM app.LeasingTourCloseout WITH (UPDLOCK, HOLDLOCK) WHERE PropertyKey = @propertyKey AND CloseDate = @date) "
            + "AND NOT EXISTS (SELECT 1 FROM app.LeasingTourBooking WHERE PropertyKey = @propertyKey AND SlotDate = @date AND StatusCode = N'BOOKED')",
            new { userKey, propertyKey, date = date.ToDateTime(TimeOnly.MinValue), note, nowUtc }, ct);
}
