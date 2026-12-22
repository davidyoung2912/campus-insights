using CampusInsights.Api.Contracts;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record LeasingPropertyRow(Guid PublicId, long PropertyKey, string Name, string CampusName, string UniversityName, string MarketName, string PropertyType, string Headline, string Summary, string? WalkNote, DateTime? OpenedDate);
public sealed record LeasingAmenityRow(long PropertyKey, string AmenityCode);
public sealed record LeasingFloorPlanRow(long PropertyKey, string Code, string Name, int Bedrooms, decimal Bathrooms, int Beds);
public sealed record NewLeasingLead(long PropertyKey, string GivenName, string Email, string? Phone, string FollowUp, string? Term, string ConsentVersion, DateTime NowUtc, string? CampaignCode = null, string? Variant = null);
public sealed record LeasingPropertyRef(long Key, string Name);
public sealed record ExistingLead(Guid PublicId, long Key);
public sealed record LeadInsert(Guid PublicId, bool Duplicate, bool Capped);
public sealed record NewLeasingQuestion(long? PropertyKey, string Topic, string? Note, string GivenName, string Email, string? Phone, string FollowUp, string ConsentVersion, DateTime NowUtc);
public sealed record QuestionInsert(Guid PublicId, bool Capped);
public sealed record TourWindowRow(int Weekday, TimeSpan Start, int Capacity);
public sealed record TourTakenRow(DateTime SlotDate, TimeSpan Start, int Count);
public sealed record NewTourBooking(long PropertyKey, DateOnly SlotDate, TimeSpan Start, string GivenName, string Email, string? Phone, string FollowUp, string ConsentVersion, DateTime NowUtc, int PartySize, string? AccessNeed);
public sealed record TourInsert(Guid PublicId, bool Capped, bool Unavailable);
public sealed record TourBookingRow(Guid PublicId, Guid PropertyPublicId, string PropertyName, DateTime SlotDate, TimeSpan Start, string StatusCode, string Email, string FollowUpCode, int RescheduleCount, byte PartySize, string? AccessNeedCode, string? HostName);
public enum TourChange { Done, NotFound, Unavailable, TooMany }
public sealed record TourRef(long Key, long PropertyKey, int Count);
public sealed record LeasingPlanAvailabilityRow(long PropertyKey, string Code, int RentableBeds, int SignedBeds, decimal? Rate, DateTime? RateFrom);
public sealed record LeasingCountRow(long PropertyKey, DateTime? SnapshotDate);
/// <summary>The inputs to availability for the next Fall term: its calendar year (null when the calendar has none), each floor plan's beds and rate, and each property's latest count date.</summary>
public sealed record LeasingAvailabilityData(int? TermYear, IReadOnlyList<LeasingPlanAvailabilityRow> Plans, IReadOnlyList<LeasingCountRow> Counts);

public sealed record LeasingFactRow(long PropertyKey, string TopicCode, string FactCode, string LabelText, string DetailText, decimal? Amount, string? PeriodCode, DateTime ReviewedOn);
public sealed record LeasingPlanOfferRow(long PropertyKey, string Code, string RoomTypeCode, bool Lease5, bool Lease10, bool Lease12);
public sealed record LeasingNearbyRow(long PropertyKey, string KindCode, string PlaceName, int? WalkMinutes, int? TransitMinutes, string SourceText, DateTime ReviewedOn);
public sealed record LeasingReviewRow(long PropertyKey, DateTime? ReviewedOn);
public sealed record LeasingExtras(IReadOnlyList<LeasingFactRow> Facts, IReadOnlyList<LeasingPlanOfferRow> Offers, IReadOnlyList<LeasingNearbyRow> Nearby, IReadOnlyList<LeasingReviewRow> Reviews);

public interface ILeasingPublicStore
{
    /// <summary>LSG9. Published facts, plan offers, nearby places and review dates of published listings. Read-only.</summary>
    Task<LeasingExtras> ExtrasAsync(Guid? propertyId, CancellationToken ct);
    /// <summary>LSG9. The bookings made with one email address, latest tour date first. The caller has proved the address.</summary>
    Task<IReadOnlyList<TourBookingRow>> ToursByEmailAsync(string email, CancellationToken ct);
    /// <summary>Published listings of active properties. Read-only.</summary>
    Task<(IReadOnlyList<LeasingPropertyRow> Properties, IReadOnlyList<LeasingAmenityRow> Amenities, IReadOnlyList<LeasingFloorPlanRow> Plans)> ListAsync(Guid? propertyId, CancellationToken ct);
    /// <summary>LSG2. Rentable beds, beds on executed leases and the published rate per floor plan for the next Fall term, and each property's latest count on or before today. Read-only.</summary>
    Task<LeasingAvailabilityData> AvailabilityAsync(Guid? propertyId, DateOnly today, CancellationToken ct);
    /// <summary>Resolves a public id to the property key and name, only for a published listing of an active property.</summary>
    Task<LeasingPropertyRef?> FindPropertyAsync(Guid propertyId, CancellationToken ct);
    /// <summary>Applies the duplicate and daily-cap rules and inserts the lead in one transaction, so two quick submissions cannot both pass.</summary>
    Task<LeadInsert> AddLeadAsync(NewLeasingLead lead, int duplicateDays, int dailyCap, CancellationToken ct);
    /// <summary>LSG3. Applies the daily cap per email and inserts the question in one transaction. A question is never merged with another: each is its own hand-off.</summary>
    Task<QuestionInsert> AddQuestionAsync(NewLeasingQuestion q, int dailyCap, CancellationToken ct);
    /// <summary>LSG4. A property's weekly staffed tour windows. Read-only.</summary>
    Task<IReadOnlyList<TourWindowRow>> TourWindowsAsync(long propertyKey, CancellationToken ct);
    /// <summary>LSG4. Booked tours holding a place between two dates, counted per date and start time. Read-only.</summary>
    Task<IReadOnlyList<TourTakenRow>> TourTakenAsync(long propertyKey, DateOnly from, DateOnly to, CancellationToken ct);
    /// <summary>LSG4. Re-checks the window, the places left and the daily cap per email and inserts the booking in one serializable transaction, so two quick bookings cannot both take the last place.</summary>
    Task<TourInsert> AddTourAsync(NewTourBooking b, int dailyCap, CancellationToken ct);
    /// <summary>LSG14. A walk-in at the property: a booking made by staff at the current time, outside the offered places and the daily limit. Returns its public id.</summary>
    Task<Guid> AddWalkInAsync(NewTourBooking b, CancellationToken ct);
    /// <summary>LSG4. A booking by its reference and the email it was made with; null when either does not match, so the two cases look alike.</summary>
    Task<TourBookingRow?> FindTourAsync(Guid reference, string email, CancellationToken ct);
    /// <summary>LSG4. Moves a BOOKED tour to another offered time in one serializable transaction, within the reschedule limit.</summary>
    Task<TourChange> RescheduleTourAsync(Guid reference, string email, DateOnly date, TimeSpan start, int maxReschedules, DateTime nowUtc, CancellationToken ct);
    /// <summary>LSG4. Cancels a BOOKED tour. False when no such booking is BOOKED.</summary>
    Task<bool> CancelTourAsync(Guid reference, string email, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperLeasingPublicStore(IDbConnectionFactory db) : ILeasingPublicStore
{
    public async Task<(IReadOnlyList<LeasingPropertyRow>, IReadOnlyList<LeasingAmenityRow>, IReadOnlyList<LeasingFloorPlanRow>)> ListAsync(Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = new { propertyId };
        var props = (await c.QueryAsync<LeasingPropertyRow>(new CommandDefinition("""
            SELECT p.PublicId, p.PropertyKey, p.PropertyName AS Name, ca.CampusName, u.UniversityName, m.MarketName, p.PropertyTypeCode AS PropertyType,
                   l.Headline, l.Summary, l.WalkNote, p.OpenedDate
            FROM dw.DimProperty p
            JOIN app.LeasingListing l ON l.PropertyKey = p.PropertyKey AND l.IsPublished = 1
            JOIN dw.DimCampus ca ON ca.CampusKey = p.PrimaryCampusKey
            JOIN dw.DimUniversity u ON u.UniversityKey = ca.UniversityKey
            JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
            WHERE p.IsActive = 1 AND (@propertyId IS NULL OR p.PublicId = @propertyId)
            ORDER BY m.MarketName, p.PropertyName
            """, p, cancellationToken: ct))).ToList();
        if (props.Count == 0) return (props, [], []);
        var keys = props.Select(x => x.PropertyKey).ToArray();
        var amenities = (await c.QueryAsync<LeasingAmenityRow>(new CommandDefinition(
            "SELECT PropertyKey, AmenityCode FROM app.LeasingAmenity WHERE PropertyKey IN @keys ORDER BY PropertyKey, AmenityCode", new { keys }, cancellationToken: ct))).ToList();
        var plans = (await c.QueryAsync<LeasingFloorPlanRow>(new CommandDefinition(
            "SELECT PropertyKey, FloorPlanCode AS Code, FloorPlanName AS Name, CAST(BedroomCount AS INT) AS Bedrooms, BathroomCount AS Bathrooms, CAST(BedCapacity AS INT) AS Beds FROM dw.DimFloorPlan WHERE PropertyKey IN @keys ORDER BY PropertyKey, BedroomCount, FloorPlanCode",
            new { keys }, cancellationToken: ct))).ToList();
        return (props, amenities, plans);
    }

    public async Task<LeasingExtras> ExtrasAsync(Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = new { propertyId };
        const string published = "JOIN dw.DimProperty pr ON pr.PropertyKey = x.PropertyKey AND pr.IsActive = 1 JOIN app.LeasingListing li ON li.PropertyKey = x.PropertyKey AND li.IsPublished = 1 WHERE (@propertyId IS NULL OR pr.PublicId = @propertyId)";
        var facts = (await c.QueryAsync<LeasingFactRow>(new CommandDefinition(
            "SELECT x.PropertyKey, x.TopicCode, x.FactCode, x.LabelText, x.DetailText, x.Amount, x.PeriodCode, x.ReviewedOn FROM app.LeasingPropertyFact x " + published + " ORDER BY x.PropertyKey, x.LeasingPropertyFactKey", p, cancellationToken: ct))).ToList();
        var offers = (await c.QueryAsync<LeasingPlanOfferRow>(new CommandDefinition(
            "SELECT x.PropertyKey, x.FloorPlanCode AS Code, o.RoomTypeCode, o.Lease5, o.Lease10, o.Lease12 FROM dw.DimFloorPlan x JOIN app.LeasingPlanOffer o ON o.FloorPlanKey = x.FloorPlanKey " + published, p, cancellationToken: ct))).ToList();
        var nearby = (await c.QueryAsync<LeasingNearbyRow>(new CommandDefinition(
            "SELECT x.PropertyKey, x.KindCode, x.PlaceName, CAST(x.WalkMinutes AS INT) AS WalkMinutes, CAST(x.TransitMinutes AS INT) AS TransitMinutes, x.SourceText, x.ReviewedOn FROM app.LeasingNearbyPlace x " + published + " ORDER BY x.PropertyKey, x.LeasingNearbyPlaceKey", p, cancellationToken: ct))).ToList();
        var reviews = (await c.QueryAsync<LeasingReviewRow>(new CommandDefinition(
            "SELECT x.PropertyKey, x.ReviewedOn FROM app.LeasingListing x JOIN dw.DimProperty pr ON pr.PropertyKey = x.PropertyKey AND pr.IsActive = 1 WHERE x.IsPublished = 1 AND (@propertyId IS NULL OR pr.PublicId = @propertyId)", p, cancellationToken: ct))).ToList();
        return new LeasingExtras(facts, offers, nearby, reviews);
    }

    private const string TourSelect = """
        SELECT t.PublicId, p.PublicId AS PropertyPublicId, p.PropertyName, t.SlotDate, t.SlotTime AS Start, t.StatusCode, t.Email, t.FollowUpCode, t.RescheduleCount, t.PartySize, t.AccessNeedCode, t.HostName
        FROM app.LeasingTourBooking t JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey
        """;

    public async Task<IReadOnlyList<TourBookingRow>> ToursByEmailAsync(string email, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<TourBookingRow>(new CommandDefinition(TourSelect + " WHERE t.Email = @email ORDER BY t.SlotDate DESC, t.SlotTime DESC", new { email }, cancellationToken: ct))).ToList();
    }

    public async Task<LeasingAvailabilityData> AvailabilityAsync(Guid? propertyId, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = new { propertyId, today };
        // The year after the one in progress, as the pricing page reads it; its Fall term is the move-in a prospect is asking about.
        var year = await c.QuerySingleOrDefaultAsync<int?>(new CommandDefinition("""
            SELECT (SELECT MIN(YEAR(t.StartDate)) FROM dw.DimAcademicTerm t WHERE t.AcademicYearKey = n.AcademicYearKey AND t.TermTypeCode = N'FALL')
            FROM (SELECT TOP (1) AcademicYearKey, StartDate FROM dw.DimAcademicYear WHERE StartDate <= @today ORDER BY StartDate DESC) cur
            CROSS APPLY (SELECT TOP (1) y.AcademicYearKey FROM dw.DimAcademicYear y WHERE y.StartDate > cur.StartDate ORDER BY y.StartDate) n
            """, p, cancellationToken: ct));
        var plans = (await c.QueryAsync<LeasingPlanAvailabilityRow>(new CommandDefinition("""
            WITH Target AS (
                SELECT n.AcademicYearKey FROM (SELECT TOP (1) StartDate FROM dw.DimAcademicYear WHERE StartDate <= @today ORDER BY StartDate DESC) cur
                CROSS APPLY (SELECT TOP (1) y.AcademicYearKey FROM dw.DimAcademicYear y WHERE y.StartDate > cur.StartDate ORDER BY y.StartDate) n)
            SELECT fp.PropertyKey, fp.FloorPlanCode AS Code,
                   (SELECT COUNT(*) FROM dw.DimBed b JOIN dw.DimUnit u ON u.UnitKey = b.UnitKey
                    WHERE u.FloorPlanKey = fp.FloorPlanKey AND b.IsRentable = 1 AND u.IsRentable = 1 AND u.UnitStatusCode = N'ACTIVE') AS RentableBeds,
                   (SELECT COALESCE(SUM(CAST(l.AllocatedBedCount AS INT)), 0) FROM dw.FactLeaseAgreement l
                    JOIN Target tg ON 1 = 1
                    JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.AcademicYearKey = tg.AcademicYearKey
                    JOIN dw.DimDate e ON e.DateKey = l.ExecutedDateKey AND e.DateValue <= @today
                    WHERE l.PropertyKey = fp.PropertyKey AND l.LeaseStatusCode IN (N'EXECUTED', N'TERMINATED', N'EXPIRED')
                      AND EXISTS (SELECT 1 FROM dw.BridgeLeaseSpaceAllocation x JOIN dw.DimUnit u ON u.UnitKey = x.UnitKey WHERE x.LeaseKey = l.LeaseKey AND u.FloorPlanKey = fp.FloorPlanKey)) AS SignedBeds,
                   r.MonthlyRatePerBed AS Rate, r.EffectiveFromDate AS RateFrom
            FROM dw.DimFloorPlan fp
            JOIN dw.DimProperty pr ON pr.PropertyKey = fp.PropertyKey AND pr.IsActive = 1
            JOIN app.LeasingListing li ON li.PropertyKey = fp.PropertyKey AND li.IsPublished = 1
            OUTER APPLY (SELECT TOP (1) k.MonthlyRatePerBed, k.EffectiveFromDate FROM dw.FactRateCard k JOIN Target tg ON tg.AcademicYearKey = k.AcademicYearKey
                         WHERE k.FloorPlanKey = fp.FloorPlanKey AND k.EffectiveFromDate <= @today ORDER BY k.EffectiveFromDate DESC) r
            WHERE (@propertyId IS NULL OR pr.PublicId = @propertyId)
            """, p, cancellationToken: ct))).ToList();
        var counts = (await c.QueryAsync<LeasingCountRow>(new CommandDefinition(
            "SELECT i.PropertyKey, i.SnapshotDate FROM sem.fnOccupancyInventoryAsOf(@today) i JOIN dw.DimProperty pr ON pr.PropertyKey = i.PropertyKey WHERE (@propertyId IS NULL OR pr.PublicId = @propertyId)",
            p, cancellationToken: ct))).ToList();
        return new LeasingAvailabilityData(year, plans, counts);
    }

    public async Task<LeasingPropertyRef?> FindPropertyAsync(Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<LeasingPropertyRef>(new CommandDefinition("""
            SELECT p.PropertyKey AS [Key], p.PropertyName AS Name FROM dw.DimProperty p
            JOIN app.LeasingListing l ON l.PropertyKey = p.PropertyKey AND l.IsPublished = 1
            WHERE p.PublicId = @propertyId AND p.IsActive = 1
            """, new { propertyId }, cancellationToken: ct));
        return row;
    }

    public async Task<LeadInsert> AddLeadAsync(NewLeasingLead lead, int duplicateDays, int dailyCap, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var since = lead.NowUtc.AddDays(-duplicateDays);
        var today = lead.NowUtc.AddHours(-24);
        var existing = await c.QuerySingleOrDefaultAsync<ExistingLead>(new CommandDefinition("""
            SELECT TOP (1) PublicId, LeasingLeadKey AS [Key] FROM app.LeasingLead WITH (UPDLOCK, HOLDLOCK)
            WHERE Email = @Email AND PropertyKey = @PropertyKey AND StatusCode <> N'CLOSED' AND CreatedAtUtc >= @since ORDER BY CreatedAtUtc DESC
            """, new { lead.Email, lead.PropertyKey, since }, tx, cancellationToken: ct));
        if (existing is { } e)
        {
            await c.ExecuteAsync(new CommandDefinition("UPDATE app.LeasingLead SET RepeatCount = RepeatCount + 1, LastSeenAtUtc = @NowUtc WHERE LeasingLeadKey = @Key", new { lead.NowUtc, e.Key }, tx, cancellationToken: ct));
            await tx.CommitAsync(ct);
            return new LeadInsert(e.PublicId, true, false);
        }
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.LeasingLead WHERE Email = @Email AND CreatedAtUtc >= @today", new { lead.Email, today }, tx, cancellationToken: ct));
        if (count >= dailyCap) { await tx.RollbackAsync(ct); return new LeadInsert(Guid.Empty, false, true); }
        var id = Guid.NewGuid();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingLead(PublicId, PropertyKey, GivenName, Email, PhoneText, FollowUpCode, MoveInTermCode, ConsentVersion, ConsentAtUtc, CreatedAtUtc, LastSeenAtUtc)
            VALUES (@id, @PropertyKey, @GivenName, @Email, @Phone, @FollowUp, @Term, @ConsentVersion, @NowUtc, @NowUtc, @NowUtc)
            """, new { id, lead.PropertyKey, lead.GivenName, lead.Email, lead.Phone, lead.FollowUp, lead.Term, lead.ConsentVersion, lead.NowUtc }, tx, cancellationToken: ct));
        // LSG16: only a new lead keeps the campaign code it arrived with, so the first source stands.
        if (lead.CampaignCode is not null)
            await c.ExecuteAsync(new CommandDefinition(
                "INSERT INTO app.LeasingLeadAttribution(LeasingLeadKey, CampaignCodeText, VariantCode, AtUtc) SELECT LeasingLeadKey, @CampaignCode, @Variant, @NowUtc FROM app.LeasingLead WHERE PublicId = @id",
                new { id, lead.CampaignCode, lead.Variant, lead.NowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return new LeadInsert(id, false, false);
    }

    public async Task<QuestionInsert> AddQuestionAsync(NewLeasingQuestion q, int dailyCap, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var since = q.NowUtc.AddHours(-24);
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.LeasingQuestion WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND CreatedAtUtc >= @since", new { q.Email, since }, tx, cancellationToken: ct));
        if (count >= dailyCap) { await tx.RollbackAsync(ct); return new QuestionInsert(Guid.Empty, true); }
        var id = Guid.NewGuid();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingQuestion(PublicId, PropertyKey, TopicCode, NoteText, GivenName, Email, PhoneText, FollowUpCode, ConsentVersion, ConsentAtUtc, CreatedAtUtc)
            VALUES (@id, @PropertyKey, @Topic, @Note, @GivenName, @Email, @Phone, @FollowUp, @ConsentVersion, @NowUtc, @NowUtc)
            """, new { id, q.PropertyKey, q.Topic, q.Note, q.GivenName, q.Email, q.Phone, q.FollowUp, q.ConsentVersion, q.NowUtc }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return new QuestionInsert(id, false);
    }

    public async Task<IReadOnlyList<TourWindowRow>> TourWindowsAsync(long propertyKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<TourWindowRow>(new CommandDefinition(
            "SELECT CAST(WeekdayNumber AS INT) AS Weekday, StartTime AS Start, CAST(Capacity AS INT) AS Capacity FROM app.LeasingTourWindow WHERE PropertyKey = @propertyKey ORDER BY WeekdayNumber, StartTime",
            new { propertyKey }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<TourTakenRow>> TourTakenAsync(long propertyKey, DateOnly from, DateOnly to, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<TourTakenRow>(new CommandDefinition("""
            SELECT SlotDate, SlotTime AS Start, COUNT(*) AS [Count] FROM app.LeasingTourBooking
            WHERE PropertyKey = @propertyKey AND StatusCode = N'BOOKED' AND SlotDate BETWEEN @from AND @to GROUP BY SlotDate, SlotTime
            """, new { propertyKey, from = from.ToDateTime(TimeOnly.MinValue), to = to.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
    }

    /// <summary>The places left at one date and time inside an open transaction: the window's capacity (null when the property has no such window) less the booked tours, which stay locked until the commit.</summary>
    private static async Task<int?> PlacesLeftAsync(System.Data.IDbConnection c, System.Data.IDbTransaction tx, long propertyKey, DateTime date, TimeSpan start, Guid? exceptReference, CancellationToken ct)
    {
        var weekday = date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek;
        var capacity = await c.QuerySingleOrDefaultAsync<int?>(new CommandDefinition(
            "SELECT CAST(Capacity AS INT) FROM app.LeasingTourWindow WHERE PropertyKey = @propertyKey AND WeekdayNumber = @weekday AND StartTime = @start", new { propertyKey, weekday, start }, tx, cancellationToken: ct));
        if (capacity is null) return null;
        var used = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.LeasingTourBooking WITH (UPDLOCK, HOLDLOCK)
            WHERE PropertyKey = @propertyKey AND SlotDate = @date AND SlotTime = @start AND StatusCode = N'BOOKED' AND (@except IS NULL OR PublicId <> @except)
            """, new { propertyKey, date, start, except = exceptReference }, tx, cancellationToken: ct));
        return capacity.Value - used;
    }

    public async Task<Guid> AddWalkInAsync(NewTourBooking b, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var id = Guid.NewGuid();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingTourBooking(PublicId, PropertyKey, SlotDate, SlotTime, GivenName, Email, PhoneText, FollowUpCode, ConsentVersion, ConsentAtUtc, CreatedAtUtc, UpdatedAtUtc, PartySize)
            VALUES (@id, @PropertyKey, @date, @Start, @GivenName, @Email, @Phone, @FollowUp, @ConsentVersion, @NowUtc, @NowUtc, @NowUtc, @PartySize)
            """, new { id, b.PropertyKey, date = b.SlotDate.ToDateTime(TimeOnly.MinValue), b.Start, b.GivenName, b.Email, b.Phone, b.FollowUp, b.ConsentVersion, b.NowUtc, b.PartySize }, cancellationToken: ct));
        return id;
    }

    public async Task<TourInsert> AddTourAsync(NewTourBooking b, int dailyCap, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var date = b.SlotDate.ToDateTime(TimeOnly.MinValue);
        var left = await PlacesLeftAsync(c, tx, b.PropertyKey, date, b.Start, null, ct);
        if (left is null or <= 0) { await tx.RollbackAsync(ct); return new TourInsert(Guid.Empty, false, true); }
        var since = b.NowUtc.AddHours(-24);
        var count = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.LeasingTourBooking WITH (UPDLOCK, HOLDLOCK) WHERE Email = @Email AND CreatedAtUtc >= @since", new { b.Email, since }, tx, cancellationToken: ct));
        if (count >= dailyCap) { await tx.RollbackAsync(ct); return new TourInsert(Guid.Empty, true, false); }
        var id = Guid.NewGuid();
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.LeasingTourBooking(PublicId, PropertyKey, SlotDate, SlotTime, GivenName, Email, PhoneText, FollowUpCode, ConsentVersion, ConsentAtUtc, CreatedAtUtc, UpdatedAtUtc, PartySize, AccessNeedCode, HostName)
            VALUES (@id, @PropertyKey, @date, @Start, @GivenName, @Email, @Phone, @FollowUp, @ConsentVersion, @NowUtc, @NowUtc, @NowUtc, @PartySize, @AccessNeed,
                    (SELECT HostName FROM app.LeasingTourWindow WHERE PropertyKey = @PropertyKey AND WeekdayNumber = @weekday AND StartTime = @Start))
            """, new { id, b.PropertyKey, date, b.Start, b.GivenName, b.Email, b.Phone, b.FollowUp, b.ConsentVersion, b.NowUtc, b.PartySize, b.AccessNeed,
                weekday = date.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)date.DayOfWeek }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return new TourInsert(id, false, false);
    }

    public async Task<TourBookingRow?> FindTourAsync(Guid reference, string email, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<TourBookingRow>(new CommandDefinition(TourSelect + " WHERE t.PublicId = @reference AND t.Email = @email", new { reference, email }, cancellationToken: ct));
    }

    public async Task<TourChange> RescheduleTourAsync(Guid reference, string email, DateOnly date, TimeSpan start, int maxReschedules, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var row = await c.QuerySingleOrDefaultAsync<TourRef>(new CommandDefinition("""
            SELECT LeasingTourBookingKey AS [Key], PropertyKey, RescheduleCount AS [Count] FROM app.LeasingTourBooking WITH (UPDLOCK, HOLDLOCK)
            WHERE PublicId = @reference AND Email = @email AND StatusCode = N'BOOKED'
            """, new { reference, email }, tx, cancellationToken: ct));
        if (row is not { } r) { await tx.RollbackAsync(ct); return TourChange.NotFound; }
        if (r.Count >= maxReschedules) { await tx.RollbackAsync(ct); return TourChange.TooMany; }
        var day = date.ToDateTime(TimeOnly.MinValue);
        var left = await PlacesLeftAsync(c, tx, r.PropertyKey, day, start, reference, ct);
        if (left is null or <= 0) { await tx.RollbackAsync(ct); return TourChange.Unavailable; }
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.LeasingTourBooking SET SlotDate = @day, SlotTime = @start, RescheduleCount = RescheduleCount + 1, UpdatedAtUtc = @nowUtc, HostName = (SELECT HostName FROM app.LeasingTourWindow WHERE PropertyKey = @PropertyKey AND WeekdayNumber = @weekday AND StartTime = @start) WHERE LeasingTourBookingKey = @Key", new { day, start, nowUtc, r.Key, r.PropertyKey, weekday = day.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)day.DayOfWeek }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return TourChange.Done;
    }

    public async Task<bool> CancelTourAsync(Guid reference, string email, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE app.LeasingTourBooking SET StatusCode = N'CANCELLED', UpdatedAtUtc = @nowUtc WHERE PublicId = @reference AND Email = @email AND StatusCode = N'BOOKED'", new { reference, email, nowUtc }, cancellationToken: ct));
        return rows > 0;
    }
}
