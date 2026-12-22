namespace CampusInsights.Api.Data;

// Renewal desk (E26): what the review reads. This year's fall leases and last year's, each with its offer as of the date asked for.

/// <summary><c>IsCurrent</c> false is last year's cycle, read as it stood a year before the as-of date.</summary>
public sealed class RenewalLeaseRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string FloorPlanName { get; set; } = "";
    public bool IsCurrent { get; set; }
    public int Beds { get; set; }
    public decimal MonthlyRent { get; set; }
    public DateOnly? OfferDate { get; set; }
    public DateOnly? DeadlineDate { get; set; }
    public decimal? OfferedRent { get; set; }
    public string? ResponseCode { get; set; }
    public DateOnly? ResponseDate { get; set; }
    public decimal? CounterRent { get; set; }
}

public sealed record RenewalDeskFacts(IReadOnlyList<RenewalLeaseRow> Leases);

public sealed partial class DapperReviewStore
{
    public async Task<RenewalDeskFacts> RenewalsAsync(ReviewScope scope, CancellationToken ct)
    {
        var leases = await Query<RenewalLeaseRow>(Scoped + """
            SELECT l.LeaseBusinessCode AS LeaseCode, sp.PropertyCode, COALESCE(fp.FloorPlanName, N'Unknown') AS FloorPlanName, c.IsCurrent, l.AllocatedBedCount AS Beds,
                   l.ContractualMonthlyRent AS MonthlyRent, o.OfferDate, o.DeadlineDate, o.OfferedMonthlyRent AS OfferedRent,
                   CASE WHEN o.ResponseDate <= c.SeenTo THEN o.ResponseCode END AS ResponseCode, CASE WHEN o.ResponseDate <= c.SeenTo THEN o.ResponseDate END AS ResponseDate,
                   o.CounterMonthlyRent AS CounterRent
            FROM dw.FactLeaseAgreement l
            JOIN sp ON sp.PropertyKey = l.PropertyKey
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL'
            JOIN dw.DimDate x ON x.DateKey = l.ExecutedDateKey
            CROSS APPLY(SELECT CONVERT(bit, CASE WHEN t.StartDate > DATEADD(YEAR, -1, @AsOf) THEN 1 ELSE 0 END) AS IsCurrent,
                               CASE WHEN t.StartDate > DATEADD(YEAR, -1, @AsOf) THEN @AsOf ELSE DATEADD(YEAR, -1, @AsOf) END AS SeenTo) c
            OUTER APPLY(SELECT TOP(1) u.FloorPlanKey FROM dw.BridgeLeaseSpaceAllocation b JOIN dw.DimUnit u ON u.UnitKey = b.UnitKey WHERE b.LeaseKey = l.LeaseKey) a
            LEFT JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = a.FloorPlanKey
            LEFT JOIN dw.FactRenewalOffer o ON o.LeaseKey = l.LeaseKey AND o.OfferDate <= c.SeenTo
            WHERE l.LeaseStatusCode <> N'CANCELLED' AND x.DateValue <= c.SeenTo AND t.StartDate <= @AsOf AND t.StartDate > DATEADD(YEAR, -2, @AsOf)
            """, Args(scope), ct);
        return new RenewalDeskFacts(leases);
    }
}
