namespace CampusInsights.Api.Data;

// Budget and close: what the review reads.

public sealed class CloseTaskRow
{
    public string TaskCode { get; set; } = "";
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string TaskName { get; set; } = "";
    public DateOnly DueDate { get; set; }
    public DateOnly? CompletedDate { get; set; }
}

public sealed class VarianceRow
{
    public string PropertyCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string CategoryCode { get; set; } = "";
    public decimal Actual { get; set; }
    public decimal Budget { get; set; }
}

public sealed class BaseYearRow
{
    public string PropertyCode { get; set; } = "";
    public decimal Revenue { get; set; }
    public decimal Expense { get; set; }
    public int OccupiedBeds { get; set; }
    public int RentableBeds { get; set; }
    public decimal Payroll { get; set; }
    public decimal Utilities { get; set; }
}

/// <summary>One month's actual, budget or forecast for a category, added over the properties in scope.</summary>
public sealed class PlanLineRow
{
    public string SourceCode { get; set; } = "";
    public DateOnly MonthStartDate { get; set; }
    public string NoiClassCode { get; set; } = "";
    public string CategoryCode { get; set; } = "";
    public decimal Amount { get; set; }
}

public sealed record CloseFacts(IReadOnlyList<CloseTaskRow> Tasks, IReadOnlyList<VarianceRow> Variances, IReadOnlyList<BaseYearRow> BaseYear, IReadOnlyList<PlanLineRow> Plan);

public sealed partial class DapperReviewStore
{
    public async Task<CloseFacts> CloseAsync(ReviewScope scope, CancellationToken ct)
    {
        var tasks = await Query<CloseTaskRow>(Scoped + """
            SELECT k.TaskCode, sp.PropertyCode, k.MonthStartDate, k.TaskName, k.DueDate, k.CompletedDate
            FROM dw.FactCloseTask k JOIN sp ON sp.PropertyKey = k.PropertyKey WHERE k.MonthStartDate < @AsOf
            """, Args(scope), ct);
        if (tasks.Count == 0) return new CloseFacts(tasks, [], [], []);
        var month = tasks.Max(t => t.MonthStartDate);
        var args = new { scope.UserKey, scope.Now, scope.AsOf, scope.PropertyId, month, from = month.AddMonths(-11), yearStart = new DateOnly(month.Year, 1, 1), yearEnd = new DateOnly(month.Year, 12, 1) };
        var variances = await Query<VarianceRow>(Scoped + """
            SELECT sp.PropertyCode, @month AS MonthStartDate, x.CategoryCode, SUM(x.Actual) AS Actual, SUM(x.Budget) AS Budget
            FROM(SELECT a.PropertyKey, a.CategoryCode, a.Amount AS Actual, CAST(0 AS DECIMAL(19,4)) AS Budget FROM sem.fnFinanceActuals(@month, @month) a
                 WHERE a.NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')
                 UNION ALL
                 SELECT b.PropertyKey, b.CategoryCode, 0, b.Amount FROM sem.fnFinanceBudget(@month, @month) b
                 WHERE b.NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')) x
            JOIN sp ON sp.PropertyKey = x.PropertyKey
            GROUP BY sp.PropertyCode, x.CategoryCode
            """, args, ct);
        var baseYear = await Query<BaseYearRow>(Scoped + """
            SELECT sp.PropertyCode, f.Revenue, f.Expense, f.Payroll, f.Utilities, ISNULL(o.PhysicalOccupiedBeds, 0) AS OccupiedBeds, ISNULL(o.RentableBeds, 0) AS RentableBeds
            FROM(SELECT a.PropertyKey,
                        SUM(CASE a.NoiClassCode WHEN N'REVENUE' THEN a.Amount WHEN N'CONTRA_REVENUE' THEN -a.Amount ELSE 0 END) AS Revenue,
                        SUM(CASE a.NoiClassCode WHEN N'OPERATING_EXPENSE' THEN a.Amount ELSE 0 END) AS Expense,
                        SUM(CASE WHEN a.NoiClassCode = N'OPERATING_EXPENSE' AND a.CategoryCode = N'PAYROLL' THEN a.Amount ELSE 0 END) AS Payroll,
                        SUM(CASE WHEN a.NoiClassCode = N'OPERATING_EXPENSE' AND a.CategoryCode = N'UTILITIES' THEN a.Amount ELSE 0 END) AS Utilities
                 FROM sem.fnFinanceActuals(@from, @month) a GROUP BY a.PropertyKey) f
            JOIN sp ON sp.PropertyKey = f.PropertyKey
            LEFT JOIN sem.fnOccupancyInventoryAsOf(@AsOf) o ON o.PropertyKey = f.PropertyKey
            """, args, ct);
        var plan = await Query<PlanLineRow>(Scoped + """
            SELECT x.SourceCode, x.MonthStartDate, x.NoiClassCode, x.CategoryCode, SUM(x.Amount) AS Amount
            FROM(SELECT N'ACTUAL' AS SourceCode, a.PropertyKey, a.MonthStartDate, a.NoiClassCode, a.CategoryCode, a.Amount FROM sem.fnFinanceActuals(@yearStart, @month) a
                 UNION ALL SELECT N'BUDGET', b.PropertyKey, b.MonthStartDate, b.NoiClassCode, b.CategoryCode, b.Amount FROM sem.fnFinanceBudget(@yearStart, @yearEnd) b
                 UNION ALL SELECT N'FORECAST', c.PropertyKey, c.MonthStartDate, c.NoiClassCode, c.CategoryCode, c.Amount FROM sem.fnFinanceForecast(@yearStart, @yearEnd) c) x
            JOIN sp ON sp.PropertyKey = x.PropertyKey
            WHERE x.NoiClassCode IN(N'REVENUE', N'CONTRA_REVENUE', N'OPERATING_EXPENSE')
            GROUP BY x.SourceCode, x.MonthStartDate, x.NoiClassCode, x.CategoryCode
            """, args, ct);
        return new CloseFacts(tasks, variances, baseYear, plan);
    }
}
