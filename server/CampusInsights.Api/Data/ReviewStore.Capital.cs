namespace CampusInsights.Api.Data;

// Capital and debt: what the review reads.

public sealed class LoanRow
{
    public string LoanCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public string LenderName { get; set; } = "";
    public decimal Balance { get; set; }
    public decimal RatePercent { get; set; }
    public DateOnly MaturityDate { get; set; }
    public decimal MinimumDscr { get; set; }
}

public sealed class CovenantRow
{
    public string LoanCode { get; set; } = "";
    public DateOnly TestDate { get; set; }
    public decimal TrailingNoi { get; set; }
    public decimal TrailingDebtService { get; set; }
}

public sealed class ReviewProjectRow
{
    public Guid ProjectId { get; set; }
    public string ProjectCode { get; set; } = "";
    public string ProjectName { get; set; } = "";
    public decimal ApprovedBudget { get; set; }
    public decimal ContingencyBudget { get; set; }
    public decimal PercentComplete { get; set; }
    public DateOnly BaselineStartDate { get; set; }
    public DateOnly BaselineEndDate { get; set; }
    public DateOnly? ForecastEndDate { get; set; }
}

/// <summary>A property's internal value estimate at one date.</summary>
public sealed class ReviewValuationRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly ValuationDate { get; set; }
    public decimal ValueAmount { get; set; }
}

/// <summary>This year's cash in and out across the properties in scope. Capital spend is only of projects the person has a grant for.</summary>
public sealed class CashRow
{
    public decimal Noi { get; set; }
    public decimal Interest { get; set; }
    public decimal Principal { get; set; }
    public decimal Reserve { get; set; }
    public decimal CapitalSpend { get; set; }
}

public sealed record CapitalFacts(IReadOnlyList<LoanRow> Loans, IReadOnlyList<CovenantRow> Tests, IReadOnlyList<ReviewProjectRow> Projects, IReadOnlyList<ReviewValuationRow>? Valuations = null, CashRow? Cash = null);

public sealed partial class DapperReviewStore
{
    public async Task<CapitalFacts> CapitalAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var loans = await Query<LoanRow>(Scoped + """
            SELECT l.LoanCode, sp.PropertyCode, l.LenderName, l.Balance, l.RatePercent, l.MaturityDate, l.MinimumDscr FROM dw.FactLoan l JOIN sp ON sp.PropertyKey = l.PropertyKey
            """, args, ct);
        var tests = await Query<CovenantRow>(Scoped + """
            SELECT l.LoanCode, t.TestDate, t.TrailingNoi, t.TrailingDebtService
            FROM dw.FactCovenantTest t JOIN dw.FactLoan l ON l.LoanKey = t.LoanKey JOIN sp ON sp.PropertyKey = l.PropertyKey WHERE t.TestDate <= @AsOf
            """, args, ct);
        // A project is reached only through a grant of its own, never through property or region access.
        var projects = await Query<ReviewProjectRow>("""
            SELECT pr.PublicId AS ProjectId, pr.ProjectCode, pr.ProjectName, pr.ApprovedBudget, k.ContingencyBudget, k.PercentComplete, pr.BaselineStartDate, pr.BaselineEndDate,
                   (SELECT MAX(m.ForecastDate) FROM sem.fnProjectMilestones(@AsOf) m WHERE m.ProjectKey = pr.ProjectKey) AS ForecastEndDate
            FROM dw.DimProject pr JOIN app.fnAllowedProject(@UserKey, @Now) j ON j.ProjectKey = pr.ProjectKey
            JOIN dw.FactProjectContingency k ON k.ProjectKey = pr.ProjectKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
            WHERE @PropertyId IS NULL OR p.PublicId = @PropertyId
            """, args, ct);
        var valuations = await Query<ReviewValuationRow>(Scoped + """
            SELECT sp.PropertyCode, v.ValuationDate, v.ValueAmount FROM dw.FactPropertyValuation v JOIN sp ON sp.PropertyKey = v.PropertyKey WHERE v.ValuationDate <= @AsOf
            """, args, ct);
        // Closed months only, so income and debt service cover the same months.
        var cash = await Query<CashRow>(Scoped + """
            , closed AS(SELECT DISTINCT a.PropertyKey, a.MonthStartDate FROM sem.fnFinanceActuals(DATEFROMPARTS(YEAR(@AsOf), 1, 1), DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1)) a
                        WHERE a.MonthStartDate < DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1))
            SELECT
              (SELECT COALESCE(SUM(CASE WHEN a.NoiClassCode = N'REVENUE' THEN a.Amount WHEN a.NoiClassCode IN(N'CONTRA_REVENUE', N'OPERATING_EXPENSE') THEN -a.Amount ELSE 0 END), 0)
                 FROM sem.fnFinanceActuals(DATEFROMPARTS(YEAR(@AsOf), 1, 1), DATEFROMPARTS(YEAR(@AsOf), MONTH(@AsOf), 1)) a
                 JOIN sp ON sp.PropertyKey = a.PropertyKey JOIN closed c ON c.PropertyKey = a.PropertyKey AND c.MonthStartDate = a.MonthStartDate) AS Noi,
              (SELECT COALESCE(SUM(d.InterestAmount), 0) FROM dw.FactDebtService d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN closed c ON c.PropertyKey = d.PropertyKey AND c.MonthStartDate = d.MonthStartDate) AS Interest,
              (SELECT COALESCE(SUM(d.PrincipalAmount), 0) FROM dw.FactDebtService d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN closed c ON c.PropertyKey = d.PropertyKey AND c.MonthStartDate = d.MonthStartDate) AS Principal,
              (SELECT COALESCE(SUM(d.ReplacementReserve), 0) FROM dw.FactDebtService d JOIN sp ON sp.PropertyKey = d.PropertyKey JOIN closed c ON c.PropertyKey = d.PropertyKey AND c.MonthStartDate = d.MonthStartDate) AS Reserve,
              (SELECT COALESCE(SUM(x.SpentCost), 0) FROM sem.fnCapitalProjects(@AsOf) x JOIN app.fnAllowedProject(@UserKey, @Now) j ON j.ProjectKey = x.ProjectKey
                 JOIN dw.DimProject pr ON pr.ProjectKey = x.ProjectKey LEFT JOIN dw.DimProperty p ON p.PropertyKey = pr.PropertyKey
                 WHERE @PropertyId IS NULL OR p.PublicId = @PropertyId) AS CapitalSpend
            """, args, ct);
        return new CapitalFacts(loans, tests, projects, valuations, cash.FirstOrDefault());
    }
}
