namespace CampusInsights.Api.Data;

// Lease changes (E2): this fall's and next fall's signed leases, each with what has happened to it by the as-of date.

/// <summary><c>IsNext</c> is the fall that has not started yet.</summary>
public sealed class SignedLeaseRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public bool IsNext { get; set; }
    public int Beds { get; set; }
    public decimal MonthlyRent { get; set; }
    public DateOnly SignedDate { get; set; }
    public DateOnly StartDate { get; set; }
    public string? ChangeTypeCode { get; set; }
    public string? ReasonCode { get; set; }
    public DateOnly? ChangeDate { get; set; }
    public decimal? RecoveredAmount { get; set; }
    public DateOnly? ConfirmedDate { get; set; }
}

public sealed record ChangeFacts(IReadOnlyList<SignedLeaseRow> Leases);

public sealed partial class DapperReviewStore
{
    public async Task<ChangeFacts> ChangesAsync(ReviewScope scope, CancellationToken ct)
    {
        var leases = await Query<SignedLeaseRow>(Scoped + """
            SELECT l.LeaseBusinessCode AS LeaseCode, sp.PropertyCode, CONVERT(bit, CASE WHEN s.DateValue > @AsOf THEN 1 ELSE 0 END) AS IsNext, l.AllocatedBedCount AS Beds,
                   l.ContractualMonthlyRent AS MonthlyRent, x.DateValue AS SignedDate, s.DateValue AS StartDate,
                   c.ChangeTypeCode, c.ReasonCode, c.ChangeDate, CASE WHEN c.ReletDate <= @AsOf THEN c.RecoveredAmount END AS RecoveredAmount, a.ConfirmedDate
            FROM dw.FactLeaseAgreement l
            JOIN sp ON sp.PropertyKey = l.PropertyKey
            JOIN dw.DimAcademicTerm t ON t.AcademicTermKey = l.AcademicTermKey AND t.TermTypeCode = N'FALL'
                 AND t.StartDate > DATEADD(YEAR, -1, @AsOf) AND t.StartDate <= DATEADD(YEAR, 1, @AsOf)
            JOIN dw.DimDate x ON x.DateKey = l.ExecutedDateKey AND x.DateValue <= @AsOf
            JOIN dw.DimDate s ON s.DateKey = l.LeaseStartDateKey
            LEFT JOIN dw.FactLeaseChange c ON c.LeaseKey = l.LeaseKey AND c.ChangeDate <= @AsOf
            LEFT JOIN dw.FactArrivalConfirmation a ON a.LeaseKey = l.LeaseKey AND a.ConfirmedDate <= @AsOf
            """, Args(scope), ct);
        return new ChangeFacts(leases);
    }
}
