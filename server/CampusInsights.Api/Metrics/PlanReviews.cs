using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 35).</summary>
public static class PlanParameters
{
    public const int MaturityWindowMonths = 18;
    public const decimal ThinHeadroom = 0.15m;
    /// <summary>Points by which contingency used may run ahead of physical progress before it is called out.</summary>
    public const decimal ContingencyLeadPoints = 20m;
    public const decimal VariancePercent = 5m;
    public const decimal VarianceAmount = 5000m;
}

/// <summary>Capital, debt, budget and month close (D9, D10).</summary>
public static class PlanReviews
{
    public static decimal? Dscr(decimal noi, decimal debtService) => GrowthReviews.Ratio(noi, debtService, 2);

    /// <summary>Years to recover the cost from the stated benefit; null when no benefit is claimed.</summary>
    public static decimal? Payback(decimal cost, decimal annualBenefit) => GrowthReviews.Ratio(cost, annualBenefit, 1);

    /// <summary>A variance needs an explanation when it is both large in money and large against the budget.</summary>
    public static bool IsMaterial(decimal actual, decimal budget) =>
        budget != 0 && Math.Abs(actual - budget) >= PlanParameters.VarianceAmount && Math.Abs(actual - budget) / Math.Abs(budget) * 100 >= PlanParameters.VariancePercent;

    /// <summary>What each budget driver adds to net operating income. A cost that grows takes from it, so its effect is negative.</summary>
    public sealed record DriverEffects(decimal Rent, decimal Occupancy, decimal Payroll, decimal Utilities, decimal OtherExpense)
    {
        public decimal Total => Rent + Occupancy + Payroll + Utilities + OtherExpense;
    }

    /// <summary>
    /// Rent growth and the occupancy target move revenue; payroll, utility rate and other expense growth move cost. <paramref name="payroll"/> and <paramref name="utilities"/>
    /// are the parts of <paramref name="expense"/> with their own driver. Null without a current occupancy to scale from.
    /// </summary>
    public static DriverEffects? Drivers(decimal revenue, decimal expense, int occupiedBeds, int rentableBeds, decimal rentGrowthPercent, decimal occupancyTargetPercent, decimal expenseGrowthPercent,
        decimal payroll = 0, decimal utilities = 0, decimal payrollGrowthPercent = 0, decimal utilityGrowthPercent = 0)
    {
        if (occupiedBeds <= 0 || rentableBeds <= 0) return null;
        var current = (decimal)occupiedBeds / rentableBeds;
        var rent = revenue * rentGrowthPercent / 100;
        return new DriverEffects(rent, (revenue + rent) * (occupancyTargetPercent / 100 / current - 1),
            -payroll * payrollGrowthPercent / 100, -utilities * utilityGrowthPercent / 100, -(expense - payroll - utilities) * expenseGrowthPercent / 100);
    }

    /// <summary>Next year's NOI: this year's, plus what the drivers add.</summary>
    public static decimal? ProposedNoi(decimal revenue, decimal expense, int occupiedBeds, int rentableBeds, decimal rentGrowthPercent, decimal occupancyTargetPercent, decimal expenseGrowthPercent,
        decimal payroll = 0, decimal utilities = 0, decimal payrollGrowthPercent = 0, decimal utilityGrowthPercent = 0) =>
        Drivers(revenue, expense, occupiedBeds, rentableBeds, rentGrowthPercent, occupancyTargetPercent, expenseGrowthPercent, payroll, utilities, payrollGrowthPercent, utilityGrowthPercent) is { } d
            ? Math.Round(revenue - expense + d.Total, 0, MidpointRounding.AwayFromZero)
            : null;

    /// <summary>A line's effect on net operating income: revenue adds, everything else taken here subtracts.</summary>
    private static decimal Noi(PlanLineRow line) => line.NoiClassCode == "REVENUE" ? line.Amount : -line.Amount;

    /// <summary>The value at the earliest of the last two valuation dates, each property's change, and the value at the latest. Only properties valued on both dates are in it.</summary>
    public static IReadOnlyList<ChartPoint> ValueBridge(IReadOnlyList<ReviewValuationRow> rows, Func<string, string> name)
    {
        var dates = rows.Select(r => r.ValuationDate).Distinct().OrderByDescending(d => d).Take(2).OrderBy(d => d).ToList();
        if (dates.Count < 2) return [];
        var before = rows.Where(r => r.ValuationDate == dates[0]).ToDictionary(r => r.PropertyCode, r => r.ValueAmount);
        var both = rows.Where(r => r.ValuationDate == dates[1] && before.ContainsKey(r.PropertyCode)).ToList();
        if (both.Count == 0) return [];
        return ReviewPage.Bridge((dates[0].ToString("d MMM yyyy", CultureInfo.InvariantCulture), both.Sum(r => before[r.PropertyCode])),
            both.Select(r => (name(r.PropertyCode), r.ValueAmount - before[r.PropertyCode])).OrderByDescending(x => x.Item2),
            dates[1].ToString("d MMM yyyy", CultureInfo.InvariantCulture));
    }

    /// <summary>Operating income less debt service, reserve and capital spend.</summary>
    public static IReadOnlyList<ChartPoint> CashWaterfall(CashRow c) =>
        ReviewPage.Bridge(("Operating income", c.Noi), [("Interest", -c.Interest), ("Principal", -c.Principal), ("Replacement reserve", -c.Reserve), ("Capital projects you can see", -c.CapitalSpend)], "Left");

    public static BuiltReview Capital(ReviewPage page, CapitalFacts f)
    {
        var maturityEdge = page.AsOf.AddMonths(PlanParameters.MaturityWindowMonths);
        var loans = f.Loans.Select(l =>
        {
            var test = f.Tests.Where(t => t.LoanCode == l.LoanCode && t.TestDate <= page.AsOf).OrderByDescending(t => t.TestDate).FirstOrDefault();
            var dscr = test is null ? null : Dscr(test.TrailingNoi, test.TrailingDebtService);
            return (Loan: l, Test: test, Dscr: dscr, Headroom: dscr - l.MinimumDscr);
        }).OrderBy(x => x.Headroom ?? decimal.MaxValue).ToList();

        var approved = page.Of("CHANGE_ORDER").Where(r => r.StatusCode == ReviewStatus.Approved).GroupBy(r => r.ProjectId).ToDictionary(g => g.Key ?? Guid.Empty, g => g.Sum(r => r.Amount ?? 0));
        var projects = f.Projects.Select(p => (Project: p, Used: GrowthReviews.Ratio(approved.GetValueOrDefault(p.ProjectId), p.ContingencyBudget, 4))).ToList();

        page.Figure("requests", "Capital waiting for a decision", "CURRENCY", page.Of("CAPITAL_REQUEST").Where(r => r.StatusCode == ReviewStatus.Pending).Sum(r => r.Amount ?? 0));
        page.Figure("changes", "Change orders waiting", "CURRENCY", page.Of("CHANGE_ORDER").Where(r => r.StatusCode == ReviewStatus.Pending).Sum(r => r.Amount ?? 0));
        page.Figure("headroom", "Thinnest covenant headroom", "RATIO", loans.Count == 0 ? null : loans[0].Headroom, "Cover above the lender's minimum");
        page.Figure("maturing", $"Debt maturing within {PlanParameters.MaturityWindowMonths} months", "CURRENCY", f.Loans.Where(l => l.MaturityDate <= maturityEdge).Sum(l => l.Balance));

        var bridge = ValueBridge(f.Valuations ?? [], page.Name);
        page.Shape("WATERFALL", "Portfolio value bridge", "Two valuation dates are needed.", "CURRENCY", bridge);
        page.Shape("WATERFALL", "Cash this year: income to what is left", "No closed month yet.", "CURRENCY", f.Cash is { Noi: not 0 } cash ? CashWaterfall(cash) : []);
        page.Chart("BAR", "Debt maturity ladder", "No loans.",
            ReviewPage.Series("balance", "Balance", "CURRENCY", f.Loans.GroupBy(l => l.MaturityDate.Year).OrderBy(g => g.Key).Select(g => (g.Key.ToString(CultureInfo.InvariantCulture), (decimal?)g.Sum(l => l.Balance)))));
        page.Chart("LINE", "Debt service cover, thinnest loans", "No covenant tests.",
            [.. loans.Take(3).Select(x => ReviewPage.Series(x.Loan.LoanCode, page.Name(x.Loan.PropertyCode), "RATIO",
                f.Tests.Where(t => t.LoanCode == x.Loan.LoanCode && t.TestDate <= page.AsOf).OrderBy(t => t.TestDate)
                    .Select(t => (t.TestDate.ToString("MMM yy", CultureInfo.InvariantCulture), Dscr(t.TrailingNoi, t.TrailingDebtService)))))]);
        page.Chart("BAR", "Contingency used against progress", "No projects in your project access.",
            ReviewPage.Series("used", "Contingency used", "PERCENT", projects.Select(p => (p.Project.ProjectName, p.Used))),
            ReviewPage.Series("progress", "Work complete", "PERCENT", projects.Select(p => (p.Project.ProjectName, (decimal?)(p.Project.PercentComplete / 100)))));

        page.Shape("TIMELINE", "Projects: baseline start to forecast finish", "No projects in your project access.", "PERCENT",
            projects.OrderBy(p => p.Project.BaselineStartDate).Select(p =>
            {
                var finish = p.Project.ForecastEndDate is { } d && d > p.Project.BaselineEndDate ? d : p.Project.BaselineEndDate;
                return new ChartPoint(p.Project.ProjectName, (double)(p.Project.PercentComplete / 100), Low: ReviewPage.Day(p.Project.BaselineStartDate), High: ReviewPage.Day(finish));
            }));
        page.Chart("SCATTER", "Capital requests: cost against yearly benefit", "No capital requests.", "Cost", "Yearly benefit",
            new ChartSeries("requests", "Requests", "CURRENCY", page.Of("CAPITAL_REQUEST").Where(r => r.StatusCode != ReviewStatus.Rejected)
                .Select(r => new ChartPoint((double)(r.Amount ?? 0), (double)(r.SecondAmount ?? 0), r.Title)).ToList()));

        page.RecordList("requests", "Capital requests", ["CAPITAL_REQUEST"],
            [("Cost", "CURRENCY", r => r.Amount), ("Annual benefit", "CURRENCY", r => r.SecondAmount), ("Payback, years", "NUMBER", r => Payback(r.Amount ?? 0, r.SecondAmount ?? 0)),
             ("Reason", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? "")), ("Needed by", "DATE", r => r.TargetDate), ("Priority", "NUMBER", r => r.ThirdAmount)], "No capital requests.");
        page.RecordList("draws", "Draws", ["DRAW_REQUEST"], [("Amount", "CURRENCY", r => r.Amount)], "No draws requested.");
        page.RecordList("changes", "Change orders", ["CHANGE_ORDER"],
            [("Added cost", "CURRENCY", r => r.Amount), ("Added days", "NUMBER", r => r.SecondAmount), ("Reason", "TEXT", r => ReviewCatalog.Words(r.ChoiceCode ?? ""))], "No change orders.");
        page.List("projects", "Projects", [("Project", "TEXT"), ("Budget", "CURRENCY"), ("Contingency", "CURRENCY"), ("Used", "PERCENT"), ("Complete", "PERCENT"), ("Watch", "TEXT")],
            projects.OrderByDescending(p => p.Used ?? 0).Select(p => new ReviewLine(p.Project.ProjectCode,
                [p.Project.ProjectName, p.Project.ApprovedBudget, p.Project.ContingencyBudget, p.Used, p.Project.PercentComplete / 100,
                    p.Used is { } u && u * 100 - p.Project.PercentComplete >= PlanParameters.ContingencyLeadPoints ? "Contingency running ahead of work" : ""],
                p.Project.ProjectName, ProjectId: p.Project.ProjectId, Actions: ["raise-change-order", "request-draw"])),
            "No projects in your project access.");
        page.List("loans", "Loans", [("Property", "TEXT"), ("Lender", "TEXT"), ("Balance", "CURRENCY"), ("Rate", "PERCENT"), ("Matures", "DATE"), ("Cover", "NUMBER"), ("Minimum", "NUMBER"), ("Watch", "TEXT")],
            loans.Select(x => new ReviewLine(x.Test is null ? x.Loan.LoanCode : $"CERT-{x.Loan.LoanCode}-{x.Test.TestDate:yyyyMMdd}",
                [page.Name(x.Loan.PropertyCode), x.Loan.LenderName, x.Loan.Balance, x.Loan.RatePercent / 100, x.Loan.MaturityDate, x.Dscr, x.Loan.MinimumDscr,
                    x.Headroom < PlanParameters.ThinHeadroom ? "Thin headroom" : x.Loan.MaturityDate <= maturityEdge ? "Maturing soon" : ""],
                $"Covenant certificate for {x.Loan.LoanCode}", page.Property(x.Loan.PropertyCode)?.PropertyId,
                Actions: x.Test is not null && page.Latest("COVENANT_CERTIFICATE", $"CERT-{x.Loan.LoanCode}-{x.Test.TestDate:yyyyMMdd}") is null ? ["sign-certificate"] : [])),
            "No loans.");
        page.Command("submit-request");
        return page.Build("Cover is trailing net operating income over trailing debt service at the latest test. Projects appear only with project access. Payback uses the benefit the requester stated.");
    }

    public static BuiltReview Close(ReviewPage page, CloseFacts f)
    {
        var month = f.Tasks.Count == 0 ? (DateOnly?)null : f.Tasks.Max(t => t.MonthStartDate);
        var tasks = f.Tasks.Where(t => t.MonthStartDate == month).ToList();
        bool Done(CloseTaskRow t) => (t.CompletedDate is { } d && d <= page.AsOf) || page.Latest("CLOSE_TASK", t.TaskCode) is not null;
        var open = tasks.Where(t => !Done(t)).OrderBy(t => t.DueDate).ThenBy(t => t.PropertyCode, StringComparer.Ordinal).ToList();
        string VarianceKey(VarianceRow v) => $"VAR-{v.PropertyCode}-{v.MonthStartDate:yyyyMM}-{v.CategoryCode}";
        var material = f.Variances.Where(v => IsMaterial(v.Actual, v.Budget)).OrderByDescending(v => Math.Abs(v.Actual - v.Budget)).ToList();
        var unexplained = material.Where(v => page.Latest("VARIANCE_NOTE", VarianceKey(v)) is null).ToList();
        var budgetYear = page.AsOf.Year + 1;
        string BudgetKey(string code) => $"BUD-{budgetYear}-{code}";

        var budgets = f.BaseYear.Select(b =>
        {
            var record = page.Latest("BUDGET", BudgetKey(b.PropertyCode));
            // A budget submitted without its own payroll or utility figure grows them with the other expenses.
            var effects = record is null ? null : Drivers(b.Revenue, b.Expense, b.OccupiedBeds, b.RentableBeds, record.Amount ?? 0, record.SecondAmount ?? 0, record.ThirdAmount ?? 0,
                b.Payroll, b.Utilities, record.FourthAmount ?? record.ThirdAmount ?? 0, record.FifthAmount ?? record.ThirdAmount ?? 0);
            var noi = b.Revenue - b.Expense;
            return (Base: b, Record: record, Noi: noi, Effects: effects, Proposed: effects is null ? (decimal?)null : Math.Round(noi + effects.Total, 0, MidpointRounding.AwayFromZero));
        }).OrderBy(x => x.Base.PropertyCode, StringComparer.Ordinal).ToList();

        page.Figure("progress", month is null ? "Close tasks done" : $"{month.Value.ToString("MMMM", CultureInfo.InvariantCulture)} close done", "PERCENT", GrowthReviews.Ratio(tasks.Count - open.Count, tasks.Count, 4));
        page.Figure("overdue", "Close tasks overdue", "COUNT", open.Count(t => t.DueDate < page.AsOf));
        page.Figure("variances", "Variances to explain", "COUNT", unexplained.Count, $"At least ${PlanParameters.VarianceAmount:N0} and {PlanParameters.VariancePercent}% from budget");
        page.Figure("budgets", $"{budgetYear} budgets approved", "COUNT", budgets.Count(b => b.Record?.StatusCode == ReviewStatus.Approved), $"Of {budgets.Count} properties");

        page.Chart("STATUS", "Close progress by property and task", "No close tasks.",
            [.. tasks.GroupBy(t => t.PropertyCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => new ChartSeries(g.Key, page.Name(g.Key), "COUNT",
                g.OrderBy(t => t.DueDate).ThenBy(t => t.TaskName, StringComparer.Ordinal)
                    .Select(t => new ChartPoint(t.TaskName, Done(t) ? 2 : t.DueDate < page.AsOf ? 0 : 1, Done(t) ? "Done" : t.DueDate < page.AsOf ? "Overdue" : "To do")).ToList()))]);
        var submitted = budgets.Where(b => b.Proposed is not null).ToList();
        page.Chart("BAR", $"{budgetYear} proposed net operating income", "No budget has been submitted.",
            ReviewPage.Series("base", "Last 12 months", "CURRENCY", submitted.Select(b => (page.Name(b.Base.PropertyCode), (decimal?)b.Noi))),
            ReviewPage.Series("proposed", "Proposed", "CURRENCY", submitted.Select(b => (page.Name(b.Base.PropertyCode), b.Proposed))));
        page.Shape("WATERFALL", $"What drives the submitted {budgetYear} budgets", "No budget has been submitted.", "CURRENCY",
            submitted.Count == 0 ? [] : ReviewPage.Bridge(("Last 12 months NOI", submitted.Sum(b => b.Noi)),
                [("Rent", submitted.Sum(b => b.Effects!.Rent)), ("Occupancy", submitted.Sum(b => b.Effects!.Occupancy)), ("Payroll", submitted.Sum(b => b.Effects!.Payroll)),
                 ("Utility rates", submitted.Sum(b => b.Effects!.Utilities)), ("Other expense", submitted.Sum(b => b.Effects!.OtherExpense))], $"Proposed {budgetYear} NOI"));

        var planBudget = f.Plan.Where(l => l.SourceCode == "BUDGET").ToList();
        var planForecast = f.Plan.Where(l => l.SourceCode == "FORECAST").ToList();
        page.Shape("WATERFALL", "Budget to current forecast, net operating income", "No forecast for this year.", "CURRENCY",
            planBudget.Count == 0 || planForecast.Count == 0 ? [] : ReviewPage.Bridge(("Budget", planBudget.Sum(Noi)),
                planBudget.Concat(planForecast).Select(l => l.CategoryCode).Distinct()
                    .Select(c => (Label: ReviewCatalog.Words(c), Change: planForecast.Where(l => l.CategoryCode == c).Sum(Noi) - planBudget.Where(l => l.CategoryCode == c).Sum(Noi)))
                    .Where(x => x.Change != 0).OrderByDescending(x => Math.Abs(x.Change)), "Forecast"));
        var planMonths = f.Plan.Select(l => l.MonthStartDate).Distinct().Order().ToList();
        ChartSeries ByMonth(string source, string name) => ReviewPage.Series(source, name, "CURRENCY", planMonths.Select(m =>
        {
            var lines = f.Plan.Where(l => l.SourceCode == source && l.MonthStartDate == m).ToList();
            return (m.ToString("MMM yy", CultureInfo.InvariantCulture), lines.Count == 0 ? (decimal?)null : lines.Sum(Noi));
        }));
        page.Chart("LINE", "Net operating income by month: budget, forecast and actual", "No plan for this year.",
            ByMonth("BUDGET", "Budget"), ByMonth("FORECAST", "Forecast"), ByMonth("ACTUAL", "Actual"));

        page.List("tasks", "Close tasks to do", [("Property", "TEXT"), ("Task", "TEXT"), ("Due", "DATE"), ("State", "TEXT")],
            open.Select(t => new ReviewLine(t.TaskCode, [page.Name(t.PropertyCode), t.TaskName, t.DueDate, t.DueDate < page.AsOf ? "Overdue" : "To do"],
                $"{t.TaskName}, {page.Name(t.PropertyCode)}", page.Property(t.PropertyCode)?.PropertyId, Actions: ["complete-task"])),
            "The month's tasks are all done.");
        page.List("variances", "Variances to explain", [("Property", "TEXT"), ("Category", "TEXT"), ("Actual", "CURRENCY"), ("Budget", "CURRENCY"), ("Difference", "CURRENCY")],
            unexplained.Select(v => new ReviewLine(VarianceKey(v), [page.Name(v.PropertyCode), ReviewCatalog.Words(v.CategoryCode), v.Actual, v.Budget, v.Actual - v.Budget],
                $"{ReviewCatalog.Words(v.CategoryCode)} variance, {page.Name(v.PropertyCode)}", page.Property(v.PropertyCode)?.PropertyId, Actions: ["explain-variance"])),
            "Every material variance has an explanation.");
        page.RecordList("notes", "Explanations", ["VARIANCE_NOTE"], [], "No explanations yet.");
        page.List("drivers", $"{budgetYear} budget by property", [("Property", "TEXT"), ("NOI, last 12 months", "CURRENCY"), ("Proposed NOI", "CURRENCY"), ("State", "TEXT")],
            budgets.Select(b => new ReviewLine(BudgetKey(b.Base.PropertyCode),
                [page.Name(b.Base.PropertyCode), b.Noi, b.Proposed, b.Record is null ? "Not submitted" : ReviewCatalog.Words(b.Record.StatusCode)],
                $"{budgetYear} budget for {page.Name(b.Base.PropertyCode)}", page.Property(b.Base.PropertyCode)?.PropertyId,
                Actions: b.Record is null || b.Record.StatusCode == ReviewStatus.Rejected ? ["submit-budget"] : [])),
            "No properties.");
        page.RecordList("budgets", "Budget submissions", ["BUDGET"],
            [("Rent growth", "PERCENT", r => r.Amount / 100), ("Occupancy", "PERCENT", r => r.SecondAmount / 100), ("Other expense growth", "PERCENT", r => r.ThirdAmount / 100),
             ("Payroll growth", "PERCENT", r => r.FourthAmount / 100), ("Utility rate growth", "PERCENT", r => r.FifthAmount / 100)], "Nothing submitted.");
        return page.Build("Variances compare the latest close month with the approved budget by category. Proposed NOI scales the last 12 months by rent growth and the occupancy target, and payroll, utilities and other expenses by their own growth. The monthly forecast is the current one; earlier forecast versions hold no monthly lines.");
    }
}
