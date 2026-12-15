using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record FunnelFactRows(IReadOnlyList<FunnelLeadFact> Leads, IReadOnlyList<FunnelTourFact> Tours, IReadOnlyList<FunnelListingRow> Listings, IReadOnlyList<FunnelQuestionFact> Questions);
/// <summary>A published property in scope and the date of its latest property count (null when none).</summary>
public sealed record FunnelListingRow(Guid PropertyId, string PropertyCode, string PropertyName, DateTime? SnapshotDate);
public sealed record FunnelLeadWorkRow(Guid LeadId, Guid PropertyId, string PropertyName, string GivenName, DateTime CreatedAtUtc, string FollowUpCode);
public sealed record FunnelTourWorkRow(Guid BookingId, Guid PropertyId, string PropertyName, string GivenName, DateTime SlotDate, TimeSpan SlotTime);
public sealed record FunnelQuestionWorkRow(Guid QuestionId, Guid PropertyId, string PropertyName, string GivenName, string TopicCode, string? NoteText, DateTime CreatedAtUtc, string FollowUpCode);
public sealed record FunnelWorkRows(IReadOnlyList<FunnelLeadWorkRow> Leads, IReadOnlyList<FunnelTourWorkRow> Tours, IReadOnlyList<FunnelQuestionWorkRow> Questions, int LeadsWaiting, int ToursWaiting, int QuestionsWaiting);
public enum FunnelChange { Done, NotFound, WrongState }

public interface ILeasingFunnelStore
{
    /// <summary>Leads made and tours held in the window at the properties the person may see (scope applied in SQL), and the published properties with their latest count date. Counts and codes only. Read-only.</summary>
    Task<FunnelFactRows> FactsAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, DateOnly today, CancellationToken ct);
    /// <summary>New leads and booked tours whose day has come, oldest first, at most <paramref name="limit"/> of each, with the total waiting. No address or number is read.</summary>
    Task<FunnelWorkRows> WorkAsync(long userKey, DateTime nowUtc, DateOnly today, int limit, CancellationToken ct);
    /// <summary>Marks a NEW lead contacted. The scope and the state are checked in the one statement.</summary>
    Task<FunnelChange> MarkContactedAsync(long userKey, Guid leadId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records ATTENDED or NO_SHOW for a BOOKED tour whose day has come. The scope and the state are checked in the one statement.</summary>
    Task<FunnelChange> RecordOutcomeAsync(long userKey, Guid bookingId, string outcome, DateTime nowUtc, DateOnly today, CancellationToken ct);
    /// <summary>Marks a NEW question answered. The scope and the state are checked in the one statement. A question with no property is outside every scope.</summary>
    Task<FunnelChange> MarkQuestionAnsweredAsync(long userKey, Guid questionId, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperLeasingFunnelStore(IDbConnectionFactory db) : ILeasingFunnelStore
{
    private sealed class LeadRow { public Guid PropertyId { get; set; } public string PropertyCode { get; set; } = ""; public string PropertyName { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public DateTime? ContactedAtUtc { get; set; } public int RepeatCount { get; set; } public bool HasTour { get; set; } public bool HasApplication { get; set; } }
    private sealed class QuestionRow { public Guid PropertyId { get; set; } public string PropertyCode { get; set; } = ""; public string PropertyName { get; set; } = ""; public DateTime CreatedAtUtc { get; set; } public DateTime? AnsweredAtUtc { get; set; } }
    private sealed class TourRow { public Guid PropertyId { get; set; } public string PropertyCode { get; set; } = ""; public string PropertyName { get; set; } = ""; public string StatusCode { get; set; } = ""; public bool HasApplication { get; set; } }

    public async Task<FunnelFactRows> FactsAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var todayDate = today.ToDateTime(TimeOnly.MinValue);
        var sinceDate = DateOnly.FromDateTime(sinceUtc).ToDateTime(TimeOnly.MinValue);
        var leads = (await c.QueryAsync<LeadRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, l.CreatedAtUtc, l.ContactedAtUtc, l.RepeatCount,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingTourBooking b WHERE b.PropertyKey = l.PropertyKey AND b.Email = l.Email AND b.StatusCode <> N'CANCELLED' AND b.CreatedAtUtc >= l.CreatedAtUtc) THEN 1 ELSE 0 END AS BIT) AS HasTour,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingHandoff h JOIN app.AppUser u ON u.AppUserKey = h.AppUserKey WHERE h.PropertyKey = l.PropertyKey AND u.EmailAddress = l.Email AND h.CreatedAtUtc >= l.CreatedAtUtc) THEN 1 ELSE 0 END AS BIT) AS HasApplication
            FROM app.LeasingLead l
            JOIN dw.DimProperty p ON p.PropertyKey = l.PropertyKey AND p.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
            WHERE l.CreatedAtUtc >= @sinceUtc AND l.CreatedAtUtc <= @nowUtc
            """, new { userKey, nowUtc, sinceUtc }, cancellationToken: ct))).Select(r => new FunnelLeadFact(r.PropertyId, r.PropertyCode, r.PropertyName, r.CreatedAtUtc, r.ContactedAtUtc, r.RepeatCount, r.HasTour, r.HasApplication)).ToList();
        var tours = (await c.QueryAsync<TourRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, b.StatusCode,
                   CAST(CASE WHEN EXISTS (SELECT 1 FROM app.LeasingHandoff h JOIN app.AppUser u ON u.AppUserKey = h.AppUserKey WHERE h.PropertyKey = b.PropertyKey AND u.EmailAddress = b.Email AND h.CreatedAtUtc >= b.CreatedAtUtc) THEN 1 ELSE 0 END AS BIT) AS HasApplication
            FROM app.LeasingTourBooking b
            JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey AND p.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
            WHERE b.StatusCode <> N'CANCELLED' AND b.SlotDate >= @sinceDate AND b.SlotDate <= @todayDate
            """, new { userKey, nowUtc, sinceDate, todayDate }, cancellationToken: ct))).Select(r => new FunnelTourFact(r.PropertyId, r.PropertyCode, r.PropertyName, r.StatusCode, r.HasApplication)).ToList();
        var listings = (await c.QueryAsync<FunnelListingRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, i.SnapshotDate
            FROM app.LeasingListing li
            JOIN dw.DimProperty p ON p.PropertyKey = li.PropertyKey AND p.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
            LEFT JOIN sem.fnOccupancyInventoryAsOf(@todayDate) i ON i.PropertyKey = p.PropertyKey
            WHERE li.IsPublished = 1
            """, new { userKey, nowUtc, todayDate }, cancellationToken: ct))).ToList();
        var questions = (await c.QueryAsync<QuestionRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, q.CreatedAtUtc, q.AnsweredAtUtc
            FROM app.LeasingQuestion q
            JOIN dw.DimProperty p ON p.PropertyKey = q.PropertyKey AND p.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
            WHERE q.CreatedAtUtc >= @sinceUtc AND q.CreatedAtUtc <= @nowUtc
            """, new { userKey, nowUtc, sinceUtc }, cancellationToken: ct))).Select(r => new FunnelQuestionFact(r.PropertyId, r.PropertyCode, r.PropertyName, r.CreatedAtUtc, r.AnsweredAtUtc)).ToList();
        return new FunnelFactRows(leads, tours, listings, questions);
    }

    public async Task<FunnelWorkRows> WorkAsync(long userKey, DateTime nowUtc, DateOnly today, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var todayDate = today.ToDateTime(TimeOnly.MinValue);
        var p = new { userKey, nowUtc, todayDate, limit };
        var leads = (await c.QueryAsync<FunnelLeadWorkRow>(new CommandDefinition("""
            SELECT TOP (@limit) l.PublicId AS LeadId, pr.PublicId AS PropertyId, pr.PropertyName, l.GivenName, l.CreatedAtUtc, l.FollowUpCode
            FROM app.LeasingLead l JOIN dw.DimProperty pr ON pr.PropertyKey = l.PropertyKey AND pr.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = pr.PropertyKey
            WHERE l.StatusCode = N'NEW' ORDER BY l.CreatedAtUtc, l.LeasingLeadKey
            """, p, cancellationToken: ct))).ToList();
        var tours = (await c.QueryAsync<FunnelTourWorkRow>(new CommandDefinition("""
            SELECT TOP (@limit) b.PublicId AS BookingId, pr.PublicId AS PropertyId, pr.PropertyName, b.GivenName, b.SlotDate, b.SlotTime
            FROM app.LeasingTourBooking b JOIN dw.DimProperty pr ON pr.PropertyKey = b.PropertyKey AND pr.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = pr.PropertyKey
            WHERE b.StatusCode = N'BOOKED' AND b.SlotDate <= @todayDate ORDER BY b.SlotDate, b.SlotTime, b.LeasingTourBookingKey
            """, p, cancellationToken: ct))).ToList();
        var questions = (await c.QueryAsync<FunnelQuestionWorkRow>(new CommandDefinition("""
            SELECT TOP (@limit) q.PublicId AS QuestionId, pr.PublicId AS PropertyId, pr.PropertyName, q.GivenName, q.TopicCode, q.NoteText, q.CreatedAtUtc, q.FollowUpCode
            FROM app.LeasingQuestion q JOIN dw.DimProperty pr ON pr.PropertyKey = q.PropertyKey AND pr.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = pr.PropertyKey
            WHERE q.StatusCode = N'NEW' ORDER BY q.CreatedAtUtc, q.LeasingQuestionKey
            """, p, cancellationToken: ct))).ToList();
        var counts = await c.QuerySingleAsync<(int Leads, int Tours, int Questions)>(new CommandDefinition("""
            SELECT (SELECT COUNT(*) FROM app.LeasingLead l JOIN dw.DimProperty pr ON pr.PropertyKey = l.PropertyKey AND pr.IsActive = 1
                    JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = pr.PropertyKey WHERE l.StatusCode = N'NEW') AS Leads,
                   (SELECT COUNT(*) FROM app.LeasingTourBooking b JOIN dw.DimProperty pr ON pr.PropertyKey = b.PropertyKey AND pr.IsActive = 1
                    JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = pr.PropertyKey WHERE b.StatusCode = N'BOOKED' AND b.SlotDate <= @todayDate) AS Tours,
                   (SELECT COUNT(*) FROM app.LeasingQuestion q JOIN dw.DimProperty pr ON pr.PropertyKey = q.PropertyKey AND pr.IsActive = 1
                    JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = pr.PropertyKey WHERE q.StatusCode = N'NEW') AS Questions
            """, p, cancellationToken: ct));
        return new FunnelWorkRows(leads, tours, questions, counts.Leads, counts.Tours, counts.Questions);
    }

    public async Task<FunnelChange> MarkContactedAsync(long userKey, Guid leadId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var done = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE l SET StatusCode = N'CONTACTED', ContactedAtUtc = @nowUtc
            FROM app.LeasingLead l JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = l.PropertyKey
            WHERE l.PublicId = @leadId AND l.StatusCode = N'NEW'
            """, new { userKey, leadId, nowUtc }, cancellationToken: ct));
        if (done > 0) return FunnelChange.Done;
        var exists = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingLead l JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = l.PropertyKey WHERE l.PublicId = @leadId", new { userKey, leadId, nowUtc }, cancellationToken: ct));
        return exists > 0 ? FunnelChange.WrongState : FunnelChange.NotFound;
    }

    public async Task<FunnelChange> MarkQuestionAnsweredAsync(long userKey, Guid questionId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var done = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE q SET StatusCode = N'ANSWERED', AnsweredAtUtc = @nowUtc
            FROM app.LeasingQuestion q JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = q.PropertyKey
            WHERE q.PublicId = @questionId AND q.StatusCode = N'NEW'
            """, new { userKey, questionId, nowUtc }, cancellationToken: ct));
        if (done > 0) return FunnelChange.Done;
        var exists = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingQuestion q JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = q.PropertyKey WHERE q.PublicId = @questionId", new { userKey, questionId, nowUtc }, cancellationToken: ct));
        return exists > 0 ? FunnelChange.WrongState : FunnelChange.NotFound;
    }

    public async Task<FunnelChange> RecordOutcomeAsync(long userKey, Guid bookingId, string outcome, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var todayDate = today.ToDateTime(TimeOnly.MinValue);
        var done = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE b SET StatusCode = @outcome, UpdatedAtUtc = @nowUtc
            FROM app.LeasingTourBooking b JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = b.PropertyKey
            WHERE b.PublicId = @bookingId AND b.StatusCode = N'BOOKED' AND b.SlotDate <= @todayDate
            """, new { userKey, bookingId, outcome, nowUtc, todayDate }, cancellationToken: ct));
        if (done > 0) return FunnelChange.Done;
        var exists = await c.QuerySingleAsync<int>(new CommandDefinition(
            "SELECT COUNT(*) FROM app.LeasingTourBooking b JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = b.PropertyKey WHERE b.PublicId = @bookingId", new { userKey, bookingId, nowUtc }, cancellationToken: ct));
        return exists > 0 ? FunnelChange.WrongState : FunnelChange.NotFound;
    }
}
