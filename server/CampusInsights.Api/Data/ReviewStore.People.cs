namespace CampusInsights.Api.Data;

// Staffing: what the review reads.

public sealed class StaffPositionRow
{
    public string PropertyCode { get; set; } = "";
    public string RoleCode { get; set; } = "";
    public decimal BudgetedFte { get; set; }
    public decimal FilledFte { get; set; }
}

public sealed class StaffWeekRow
{
    public string PropertyCode { get; set; } = "";
    public string RoleCode { get; set; } = "";
    public DateOnly WeekStartDate { get; set; }
    public decimal ScheduledHours { get; set; }
    public decimal OvertimeHours { get; set; }
    public int WorkItems { get; set; }
}

/// <summary>A property's payroll and benefits over the last 12 whole months, from the ledger and the approved budget.</summary>
public sealed class PayrollRow
{
    public string PropertyCode { get; set; } = "";
    public decimal Actual { get; set; }
    public decimal Budget { get; set; }
}

public sealed record PeopleFacts(IReadOnlyList<StaffPositionRow> Positions, IReadOnlyList<StaffWeekRow> Weeks, IReadOnlyList<PayrollRow> Payroll);

public sealed partial class DapperReviewStore
{
    public async Task<PeopleFacts> PeopleAsync(ReviewScope scope, CancellationToken ct)
    {
        var args = Args(scope);
        var positions = await Query<StaffPositionRow>(Scoped + """
            SELECT sp.PropertyCode, s.RoleCode, s.BudgetedFte, s.FilledFte FROM dw.FactStaffPosition s JOIN sp ON sp.PropertyKey = s.PropertyKey
            """, args, ct);
        var weeks = await Query<StaffWeekRow>(Scoped + """
            SELECT sp.PropertyCode, w.RoleCode, w.WeekStartDate, w.ScheduledHours, w.OvertimeHours, w.WorkItems
            FROM dw.FactStaffWeek w JOIN sp ON sp.PropertyKey = w.PropertyKey WHERE w.WeekStartDate <= @AsOf
            """, args, ct);
        var thisMonth = new DateOnly(scope.AsOf.Year, scope.AsOf.Month, 1);
        var payroll = await Query<PayrollRow>(Scoped + """
            SELECT sp.PropertyCode, SUM(x.Actual) AS Actual, SUM(x.Budget) AS Budget
            FROM(SELECT a.PropertyKey, a.Amount AS Actual, CAST(0 AS DECIMAL(19,4)) AS Budget FROM sem.fnFinanceActuals(@from, @to) a WHERE a.CategoryCode = N'PAYROLL'
                 UNION ALL SELECT b.PropertyKey, 0, b.Amount FROM sem.fnFinanceBudget(@from, @to) b WHERE b.CategoryCode = N'PAYROLL') x
            JOIN sp ON sp.PropertyKey = x.PropertyKey GROUP BY sp.PropertyCode
            """, new { scope.UserKey, scope.Now, scope.AsOf, scope.PropertyId, from = thisMonth.AddMonths(-12), to = thisMonth.AddMonths(-1) }, ct);
        return new PeopleFacts(positions, weeks, payroll);
    }
}
