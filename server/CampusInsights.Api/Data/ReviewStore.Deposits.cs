namespace CampusInsights.Api.Data;

// Security deposits (E4): move-outs in the twelve months up to the as-of date, and what Campus Living's own residents hold.

public sealed class DepositReviewRow
{
    public string LeaseCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public decimal HeldAmount { get; set; }
    public DateOnly MoveOutDate { get; set; }
    public DateOnly DeadlineDate { get; set; }
    public DateOnly? ReturnedDate { get; set; }
    public DateOnly? DisputedDate { get; set; }
    public decimal Deducted { get; set; }
}

public sealed class DeductionRow
{
    public string TypeCode { get; set; } = "";
    public decimal Amount { get; set; }
    public int Count { get; set; }
}

public sealed class LivingDepositRow
{
    public string AccountCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public decimal HeldAmount { get; set; }
    public decimal Deducted { get; set; }
    public int Lines { get; set; }
}

public sealed record DepositFacts(IReadOnlyList<DepositReviewRow> Deposits, IReadOnlyList<DeductionRow> Deductions, IReadOnlyList<LivingDepositRow> Living);

public sealed partial class DapperReviewStore
{
    public async Task<DepositFacts> DepositsAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var deposits = await Query<DepositReviewRow>(Scoped + """
            SELECT l.LeaseBusinessCode AS LeaseCode, sp.PropertyCode, d.HeldAmount, d.MoveOutDate, d.DeadlineDate,
                   CASE WHEN d.ReturnedDate <= @AsOf THEN d.ReturnedDate END AS ReturnedDate, CASE WHEN d.DisputedDate <= @AsOf THEN d.DisputedDate END AS DisputedDate,
                   COALESCE((SELECT SUM(x.DeductionAmount) FROM dw.FactDepositDeduction x WHERE x.DepositKey = d.DepositKey), 0) AS Deducted
            FROM dw.FactDeposit d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN dw.FactLeaseAgreement l ON l.LeaseKey = d.LeaseKey
            WHERE d.MoveOutDate > @YearAgo AND d.MoveOutDate <= @AsOf
            """, args, ct);
        var deductions = await Query<DeductionRow>(Scoped + """
            SELECT x.DeductionTypeCode AS TypeCode, SUM(x.DeductionAmount) AS Amount, COUNT(*) AS Count
            FROM dw.FactDeposit d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN dw.FactDepositDeduction x ON x.DepositKey = d.DepositKey
            WHERE d.MoveOutDate > @YearAgo AND d.MoveOutDate <= @AsOf
            GROUP BY x.DeductionTypeCode
            """, args, ct);
        var living = await Query<LivingDepositRow>(Scoped + """
            SELECT a.AccountCode, sp.PropertyCode, d.HeldAmount,
                   COALESCE((SELECT SUM(x.Amount) FROM app.ResidentDepositLine x WHERE x.ResidentProfileKey = d.ResidentProfileKey), 0) AS Deducted,
                   (SELECT COUNT(*) FROM app.ResidentDepositLine x WHERE x.ResidentProfileKey = d.ResidentProfileKey) AS Lines
            FROM app.ResidentDeposit d
            JOIN app.ResidentProfile r ON r.ResidentProfileKey = d.ResidentProfileKey
            JOIN dw.DimResidentAccount a ON a.ResidentAccountKey = r.ResidentAccountKey
            JOIN sp ON sp.PropertyKey = a.PropertyKey
            """, args, ct);
        return new DepositFacts(deposits, deductions, living);
    }
}
