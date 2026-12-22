namespace CampusInsights.Api.Data;

// Add-ons (E6), short stays (E7) and move-in days (E8): what their reviews read.

public sealed class AddOnStockRow
{
    public string PropertyCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public int Capacity { get; set; }
    public decimal MonthlyPrice { get; set; }
    public int InUse { get; set; }
    public int Billed { get; set; }
    public int Waiting { get; set; }
}

public sealed class AddOnLeaseRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string KindCode { get; set; } = "";
    public DateOnly StartDate { get; set; }
    public bool IsWaiting { get; set; }
}

/// <summary>The average monthly rent a bed at one property this fall, as a sum and a count.</summary>
public sealed class RentPerBedRow
{
    public string PropertyCode { get; set; } = "";
    public decimal Rent { get; set; }
    public int Beds { get; set; }
}

public sealed record AddOnFacts(IReadOnlyList<AddOnStockRow> Stock, IReadOnlyList<AddOnLeaseRow> Leases, IReadOnlyList<RentPerBedRow> Rents);

public sealed class ShortStayRow
{
    public string BookingCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string SegmentCode { get; set; } = "";
    public int Beds { get; set; }
    public decimal NightlyRate { get; set; }
    public DateOnly ArrivalDate { get; set; }
    public DateOnly DepartureDate { get; set; }
    public DateOnly EnquiryDate { get; set; }
    public DateOnly? QuotedDate { get; set; }
    public DateOnly? HeldDate { get; set; }
    public DateOnly? ConfirmedDate { get; set; }
}

public sealed record ShortStayFacts(IReadOnlyList<ShortStayRow> Stays);

public sealed class ArrivalSlotRow
{
    public string PropertyCode { get; set; } = "";
    public DateTime SlotStart { get; set; }
    public int Capacity { get; set; }
    public int StaffCount { get; set; }
    public int Booked { get; set; }
}

public sealed class ArrivalRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateTime SlotStart { get; set; }
    public DateOnly? ArrivedDate { get; set; }
    public int? QueueMinutes { get; set; }
    public string? IssueCode { get; set; }
    public bool Confirmed { get; set; }
    public bool Assigned { get; set; }
}

public sealed record MoveDayFacts(IReadOnlyList<ArrivalSlotRow> Slots, IReadOnlyList<ArrivalRow> Arrivals);

public sealed partial class DapperReviewStore
{
    public async Task<AddOnFacts> AddOnsAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var stock = await Query<AddOnStockRow>(Scoped + """
            SELECT sp.PropertyCode, i.KindCode, i.Capacity, i.MonthlyPrice,
                   COALESCE(SUM(CASE WHEN u.IsWaiting = 0 THEN 1 ELSE 0 END), 0) AS InUse, COALESCE(SUM(CASE WHEN u.IsWaiting = 0 AND u.IsBilled = 1 THEN 1 ELSE 0 END), 0) AS Billed,
                   COALESCE(SUM(CASE WHEN u.IsWaiting = 1 THEN 1 ELSE 0 END), 0) AS Waiting
            FROM dw.FactAddOnInventory i JOIN sp ON sp.PropertyKey = i.PropertyKey
            LEFT JOIN dw.FactAddOnUse u ON u.PropertyKey = i.PropertyKey AND u.KindCode = i.KindCode AND u.StartDate <= @AsOf
            GROUP BY sp.PropertyCode, i.KindCode, i.Capacity, i.MonthlyPrice
            """, args, ct);
        var leases = await Query<AddOnLeaseRow>(Scoped + """
            SELECT l.LeaseBusinessCode AS LeaseCode, sp.PropertyCode, u.KindCode, u.StartDate, u.IsWaiting
            FROM dw.FactAddOnUse u JOIN sp ON sp.PropertyKey = u.PropertyKey JOIN dw.FactLeaseAgreement l ON l.LeaseKey = u.LeaseKey
            WHERE u.StartDate <= @AsOf AND (u.IsBilled = 0 OR u.IsWaiting = 1)
            """, args, ct);
        var rents = await Query<RentPerBedRow>(Scoped + """
            SELECT sp.PropertyCode, SUM(l.ContractualMonthlyRent) AS Rent, SUM(CONVERT(int, l.AllocatedBedCount)) AS Beds
            FROM dw.FactLeaseAgreement l JOIN sp ON sp.PropertyKey = l.PropertyKey
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL' AND t.StartDate <= @AsOf AND t.StartDate > DATEADD(YEAR, -1, @AsOf)
            WHERE l.LeaseStatusCode <> N'CANCELLED'
            GROUP BY sp.PropertyCode
            """, args, ct);
        return new AddOnFacts(stock, leases, rents);
    }

    public async Task<ShortStayFacts> ShortStaysAsync(ReviewScope scope, CancellationToken ct)
    {
        var stays = await Query<ShortStayRow>(Scoped + """
            SELECT s.BookingCode, sp.PropertyCode, s.SegmentCode, s.Beds, s.NightlyRate, s.ArrivalDate, s.DepartureDate, s.EnquiryDate, s.QuotedDate, s.HeldDate, s.ConfirmedDate
            FROM dw.FactShortStay s JOIN sp ON sp.PropertyKey = s.PropertyKey
            WHERE s.EnquiryDate <= @AsOf AND s.EnquiryDate > DATEADD(YEAR, -2, @AsOf)
            """, Args(scope), ct);
        return new ShortStayFacts(stays);
    }

    public async Task<MoveDayFacts> MoveDaysAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var slots = await Query<ArrivalSlotRow>(Scoped + """
            SELECT sp.PropertyCode, s.SlotStart, s.Capacity, s.StaffCount,
                   (SELECT COUNT(*) FROM dw.FactArrival a WHERE a.PropertyKey = s.PropertyKey AND a.SlotStart = s.SlotStart AND a.BookedDate <= @AsOf) AS Booked
            FROM dw.FactArrivalSlot s JOIN sp ON sp.PropertyKey = s.PropertyKey
            WHERE s.SlotStart > DATEADD(YEAR, -1, CONVERT(datetime2, @AsOf)) AND s.SlotStart < DATEADD(YEAR, 1, CONVERT(datetime2, @AsOf))
            """, args, ct);
        var arrivals = await Query<ArrivalRow>(Scoped + """
            SELECT l.LeaseBusinessCode AS LeaseCode, sp.PropertyCode, a.SlotStart, CASE WHEN a.ArrivedDate <= @AsOf THEN a.ArrivedDate END AS ArrivedDate,
                   CASE WHEN a.ArrivedDate <= @AsOf THEN a.QueueMinutes END AS QueueMinutes, CASE WHEN a.ArrivedDate <= @AsOf THEN a.IssueCode END AS IssueCode,
                   CONVERT(bit, CASE WHEN EXISTS(SELECT 1 FROM dw.FactArrivalConfirmation c WHERE c.LeaseKey = a.LeaseKey AND c.ConfirmedDate <= @AsOf) THEN 1 ELSE 0 END) AS Confirmed,
                   CONVERT(bit, CASE WHEN EXISTS(SELECT 1 FROM dw.FactRoomAssignment r WHERE r.LeaseKey = a.LeaseKey AND r.AssignedDate <= @AsOf) THEN 1 ELSE 0 END) AS Assigned
            FROM dw.FactArrival a JOIN sp ON sp.PropertyKey = a.PropertyKey JOIN dw.FactLeaseAgreement l ON l.LeaseKey = a.LeaseKey
            WHERE a.BookedDate <= @AsOf AND a.SlotStart > DATEADD(YEAR, -1, CONVERT(datetime2, @AsOf))
            """, args, ct);
        return new MoveDayFacts(slots, arrivals);
    }
}
