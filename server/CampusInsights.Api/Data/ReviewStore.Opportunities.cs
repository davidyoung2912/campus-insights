namespace CampusInsights.Api.Data;

// Opportunity board (V5a): the one figure no other review holds, beds against the leasing target and what a bed of that term rents for.

/// <summary><c>MonthlyRentPerBed</c> is the average over the leases signed for that term by the as-of date; null where none is signed.</summary>
public sealed class UnfilledBedsRow
{
    public string PropertyCode { get; set; } = "";
    public string TermCode { get; set; } = "";
    public int TargetBeds { get; set; }
    public int NetLeasedBeds { get; set; }
    public decimal? MonthlyRentPerBed { get; set; }
}

public sealed partial class DapperReviewStore
{
    public Task<IReadOnlyList<UnfilledBedsRow>> UnfilledBedsAsync(ReviewScope scope, CancellationToken ct)
        => Query<UnfilledBedsRow>(Scoped + """
            SELECT sp.PropertyCode, r.TermCode, r.TargetBeds, r.NetLeasedBeds,
                   (SELECT SUM(l.ContractualMonthlyRent) / NULLIF(SUM(CAST(l.AllocatedBedCount AS INT)), 0)
                    FROM dw.FactLeaseAgreement l
                    JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey
                    JOIN dw.DimDate x ON x.DateKey = l.ExecutedDateKey
                    WHERE l.PropertyKey = sp.PropertyKey AND t.AcademicTermCode = r.TermCode AND x.DateValue <= @AsOf) AS MonthlyRentPerBed
            FROM sem.fnPaceRecent(@AsOf) r
            JOIN sp ON sp.PropertyKey = r.PropertyKey
            WHERE r.SnapshotRank = 1
            """, Args(scope), ct);
}
