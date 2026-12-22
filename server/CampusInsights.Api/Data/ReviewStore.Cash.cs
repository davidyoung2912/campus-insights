namespace CampusInsights.Api.Data;

// Cash, reserves and rate hedges (E10): weekly cash up to the as-of date, the reserves last stated by then, floating loans with their caps and the tax bills still to pay.

public sealed class CashWeekRow
{
    public string PropertyCode { get; set; } = "";
    public string EntityName { get; set; } = "";
    public DateOnly WeekStart { get; set; }
    public decimal Receipts { get; set; }
    public decimal Payments { get; set; }
    public decimal ClosingBalance { get; set; }
    public decimal PlannedNet { get; set; }
    public decimal FloorBalance { get; set; }
}

public sealed class ReserveRow
{
    public string PropertyCode { get; set; } = "";
    public string ReserveCode { get; set; } = "";
    public decimal RequiredAmount { get; set; }
    public decimal BalanceAmount { get; set; }
}

/// <summary>A floating loan. No cap and no expiry mean it has no cover.</summary>
public sealed class HedgeRow
{
    public string LoanCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public decimal LoanBalance { get; set; }
    public decimal RatePercent { get; set; }
    public DateOnly MaturityDate { get; set; }
    public decimal? StrikePercent { get; set; }
    public DateOnly? ExpiryDate { get; set; }
}

public sealed class CashDueRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
}

public sealed record CashFacts(IReadOnlyList<CashWeekRow> Weeks, IReadOnlyList<ReserveRow> Reserves, IReadOnlyList<HedgeRow> Hedges, IReadOnlyList<CashDueRow> Due);

public sealed partial class DapperReviewStore
{
    public async Task<CashFacts> CashAsync(ReviewScope scope, CancellationToken ct)
    {
        var weeks = await Query<CashWeekRow>(Scoped + """
            SELECT sp.PropertyCode, e.LegalEntityName AS EntityName, w.WeekStart, w.Receipts, w.Payments, w.ClosingBalance, w.PlannedNet, w.FloorBalance
            FROM dw.FactCashWeek w JOIN sp ON sp.PropertyKey = w.PropertyKey JOIN dw.DimLegalEntity e ON e.LegalEntityKey = w.LegalEntityKey
            WHERE w.WeekStart <= DATEADD(DAY, -6, @AsOf) AND w.WeekStart > DATEADD(WEEK, -30, @AsOf)
            """, Args(scope), ct);
        var reserves = await Query<ReserveRow>(Scoped + """
            SELECT sp.PropertyCode, r.ReserveCode, r.RequiredAmount, r.BalanceAmount
            FROM dw.FactReserve r JOIN sp ON sp.PropertyKey = r.PropertyKey
            WHERE r.AsOfDate = (SELECT MAX(x.AsOfDate) FROM dw.FactReserve x WHERE x.PropertyKey = r.PropertyKey AND x.ReserveCode = r.ReserveCode AND x.AsOfDate <= @AsOf)
            """, Args(scope), ct);
        var hedges = await Query<HedgeRow>(Scoped + """
            SELECT l.LoanCode, sp.PropertyCode, l.Balance AS LoanBalance, l.RatePercent, l.MaturityDate, h.StrikePercent, h.ExpiryDate
            FROM dw.FactLoan l JOIN sp ON sp.PropertyKey = l.PropertyKey
            OUTER APPLY(SELECT TOP 1 x.StrikePercent, x.ExpiryDate FROM dw.FactRateHedge x WHERE x.LoanKey = l.LoanKey AND x.StartDate <= @AsOf AND x.ExpiryDate >= @AsOf ORDER BY x.ExpiryDate DESC) h
            WHERE l.IsFixedRate = 0
            """, Args(scope), ct);
        var due = await Query<CashDueRow>(Scoped + """
            SELECT sp.PropertyCode, t.PaymentDueDate AS DueDate, CAST(ROUND(t.AssessedValue * t.TaxRate, 2) AS DECIMAL(19,4)) AS Amount
            FROM dw.FactTaxAssessment t JOIN sp ON sp.PropertyKey = t.PropertyKey
            WHERE t.NoticeDate <= @AsOf AND t.PaymentDueDate > @AsOf
            """, Args(scope), ct);
        return new CashFacts(weeks, reserves, hedges, due);
    }
}
