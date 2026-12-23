using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Arithmetic of the capital, budget, tax and cash review tools (TE3). Nothing is written or sent, and no money is moved.</summary>
public static partial class ToolCalculators
{
    public static ToolResultData PaybackRanking(IReadOnlyList<ReviewRecordRow> records)
    {
        var waiting = records.Where(r => r.KindCode == "CAPITAL_REQUEST" && r.StatusCode == ReviewStatus.Pending)
            .Select(r => (Record: r, Years: PlanReviews.Payback(r.Amount ?? 0m, r.SecondAmount ?? 0m)))
            .OrderBy(x => x.Years ?? decimal.MaxValue).ThenBy(x => x.Record.Sequence).ToList();
        return ReviewResult("payback-ranking", new Dictionary<string, decimal>(),
            [Fact("waiting", "Requests waiting", "COUNT", waiting.Count), Fact("cost", "Their cost", "CURRENCY", waiting.Sum(x => x.Record.Amount ?? 0m)),
                Fact("none", "With no benefit claimed", "COUNT", waiting.Count(x => x.Years is null))],
            "Cost over the yearly benefit the requester stated, which nothing here checks. Life safety work is not ranked above others; read the reason. Priority is set on the review.",
            waiting.Count == 0 ? "No request is waiting." : null,
            Rows("Quickest first", ["Years to pay back", "Cost"], waiting.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"r{x.Record.Sequence}",
                $"{x.Record.Title}, {ReviewCatalog.Words(x.Record.ChoiceCode ?? "")}", "NUMBER", [x.Years, x.Record.Amount]))));
    }

    public static ToolResultData ContingencyBurn(IReadOnlyList<ReviewProjectRow> projects, IReadOnlyList<ReviewRecordRow> records)
    {
        decimal Orders(Guid project, string status) => records.Where(r => r.KindCode == "CHANGE_ORDER" && r.ProjectId == project && r.StatusCode == status).Sum(r => r.Amount ?? 0m);
        var rows = projects.Select(p => (Project: p, Used: Fraction(Orders(p.ProjectId, ReviewStatus.Approved), p.ContingencyBudget),
                Waiting: Orders(p.ProjectId, ReviewStatus.Pending)))
            .OrderByDescending(x => x.Used is { } u ? u * 100m - x.Project.PercentComplete : decimal.MinValue).ThenBy(x => x.Project.ProjectCode, StringComparer.Ordinal).ToList();
        var ahead = rows.Count(x => x.Used is { } u && u * 100m - x.Project.PercentComplete >= PlanParameters.ContingencyLeadPoints);
        return ReviewResult("contingency-burn", new Dictionary<string, decimal>(),
            [Fact("ahead", "Projects running ahead", "COUNT", ahead), Fact("waiting", "Change orders waiting", "CURRENCY", rows.Sum(x => x.Waiting))],
            $"Approved change orders over contingency, against physical progress. Ahead means by {N0(PlanParameters.ContingencyLeadPoints)} points or more. Only projects you have access to.",
            rows.Count == 0 ? "No projects in your project access." : null,
            Rows("Used and complete, percent", ["Used", "Complete"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Project.ProjectCode,
                x.Project.ProjectName, "PERCENT", [x.Used, x.Project.PercentComplete / 100m]))));
    }

    public static ToolResultData LoanLadder(IReadOnlyList<LoanRow> loans, DateOnly asOf)
    {
        var total = loans.Sum(l => l.Balance);
        var soon = loans.Where(l => l.MaturityDate <= asOf.AddMonths(PlanParameters.MaturityWindowMonths)).Sum(l => l.Balance);
        return ReviewResult("loan-ladder", new Dictionary<string, decimal>(),
            [Fact("debt", "Debt", "CURRENCY", total), Fact("soon", $"Due within {PlanParameters.MaturityWindowMonths} months", "CURRENCY", soon), Fact("share", "Share due by then", "PERCENT", Fraction(soon, total))],
            "Loan balances by the year of maturity, at the properties in view. Extensions are not assumed.",
            loans.Count == 0 ? "No loans." : null,
            Rows("By year of maturity", ["Balance"], loans.GroupBy(l => l.MaturityDate.Year).OrderBy(g => g.Key).Select(g => new ToolTableRowData($"y{g.Key}",
                $"{g.Key} ({N0(g.Count())})", "CURRENCY", [g.Sum(l => l.Balance)]))));
    }

    public static ToolResultData BudgetTrial(IReadOnlyList<BaseYearRow> baseYear, IReadOnlyDictionary<string, decimal> inputs)
    {
        decimal Rate(string key) => Typed(inputs, key) ?? 0m;
        var occupancy = Typed(inputs, "occupancyPercent");
        var rows = baseYear.Select(b => (Base: b, Effects: PlanReviews.Drivers(b.Revenue, b.Expense, b.OccupiedBeds, b.RentableBeds, Rate("rentPercent"),
            occupancy ?? (b.RentableBeds > 0 ? 100m * b.OccupiedBeds / b.RentableBeds : 0m), Rate("otherPercent"), b.Payroll, b.Utilities, Rate("payrollPercent"), Rate("utilityPercent"))))
            .Where(x => x.Effects is not null).Select(x => (x.Base, Effects: x.Effects!)).ToList();
        decimal? now = rows.Count == 0 ? null : rows.Sum(x => x.Base.Revenue - x.Base.Expense);
        decimal? change = rows.Count == 0 ? null : Math.Round(rows.Sum(x => x.Effects.Total), 0, MidpointRounding.AwayFromZero);
        (string Key, string Label, decimal Value)[] drivers =
        [
            ("rent", "Rent", rows.Sum(x => x.Effects.Rent)), ("occupancy", "Occupancy", rows.Sum(x => x.Effects.Occupancy)), ("payroll", "Payroll", rows.Sum(x => x.Effects.Payroll)),
            ("utilities", "Utility rates", rows.Sum(x => x.Effects.Utilities)), ("other", "Other expense", rows.Sum(x => x.Effects.OtherExpense)),
        ];
        return ReviewResult("budget-trial", inputs,
            [Fact("now", "Income after costs, last 12 months", "CURRENCY", now), Fact("proposed", "Next year on these rates", "CURRENCY", now + change), Fact("change", "Change", "CURRENCY", change)],
            "The budget review's own drivers on the last twelve months. A blank rate is no change. Nothing is submitted.",
            rows.Count == 0 ? "No property has a year of figures and occupancy." : null,
            Rows("What each driver adds", ["Amount"], rows.Count == 0 ? [] : drivers.Select(d => new ToolTableRowData(d.Key, d.Label, "CURRENCY", [Math.Round(d.Value, 0, MidpointRounding.AwayFromZero)]))));
    }

    public static ToolResultData VariancePerBed(IReadOnlyList<VarianceRow> variances, IReadOnlyList<ReviewPropertyRow> properties)
    {
        var property = properties.ToDictionary(p => p.PropertyCode, StringComparer.Ordinal);
        var rows = variances.Where(v => property.TryGetValue(v.PropertyCode, out var p) && p.Beds > 0 && PlanReviews.IsMaterial(v.Actual, v.Budget))
            .Select(v => (Row: v, PerBed: Math.Round((v.Actual - v.Budget) / property[v.PropertyCode].Beds, 2, MidpointRounding.AwayFromZero)))
            .OrderByDescending(x => Math.Abs(x.PerBed)).ThenBy(x => x.Row.PropertyCode, StringComparer.Ordinal).ThenBy(x => x.Row.CategoryCode, StringComparer.Ordinal).ToList();
        return ReviewResult("variance-per-bed", new Dictionary<string, decimal>(),
            [Fact("material", "Material variances", "COUNT", rows.Count), Fact("largest", "Largest a bed", "CURRENCY", rows.Count == 0 ? null : rows[0].PerBed)],
            "Actual less budget for the latest close month over the property's beds, where the review would ask for an explanation. More than budget is above zero, for income as for cost.",
            rows.Count == 0 ? "No variance is large enough to explain." : null,
            Rows("Actual less budget, a bed", ["A bed"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.Row.PropertyCode}-{x.Row.CategoryCode}",
                $"{ReviewCatalog.Words(x.Row.CategoryCode)}, {property[x.Row.PropertyCode].PropertyName}", "CURRENCY", [x.PerBed]))));
    }

    private static List<TaxRow> LatestYear(IReadOnlyList<TaxRow> rows) => rows.Count == 0 ? [] : rows.Where(r => r.TaxYear == rows.Max(x => x.TaxYear)).ToList();

    public static ToolResultData AccrualGap(IReadOnlyList<TaxRow> assessments, IReadOnlyList<ReviewRecordRow> records, IReadOnlyList<ReviewPropertyRow> properties)
    {
        var rows = LatestYear(assessments).Select(a =>
        {
            var property = properties.FirstOrDefault(p => p.PropertyCode == a.PropertyCode);
            var accrual = records.Where(r => r.KindCode == "TAX_ACCRUAL" && r.PropertyId == property?.PropertyId && r.RequestedDate.Year >= a.NoticeDate.Year)
                .OrderByDescending(r => r.Sequence).FirstOrDefault()?.Amount;
            return (a.PropertyCode, Name: property?.PropertyName ?? a.PropertyCode, Bill: TaxReviews.Bill(a), Held: accrual ?? a.BudgetTax, Updated: accrual is not null);
        }).OrderByDescending(x => x.Bill - x.Held).ThenBy(x => x.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("accrual-gap", new Dictionary<string, decimal>(),
            [Fact("bill", "Expected bills", "CURRENCY", rows.Count == 0 ? null : rows.Sum(x => x.Bill)), Fact("gap", "Above what is held", "CURRENCY", rows.Count == 0 ? null : rows.Sum(x => x.Bill - x.Held)),
                Fact("updated", "Accruals updated here", "COUNT", rows.Count(x => x.Updated))],
            "Assessed value times rate for the latest tax year, against the accrual recorded on the review since the notice, else the budget. Appeals still open are not taken off.",
            rows.Count == 0 ? "No assessment on file." : null,
            Rows("Bill less accrual or budget", ["Gap"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.PropertyCode, x.Name, "CURRENCY", [x.Bill - x.Held]))));
    }

    public static ToolResultData AppealHistory(IReadOnlyList<TaxRow> assessments, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var decided = assessments.Where(r => r.ResultCode is not null).ToList();
        var won = decided.Count(r => r.ReducedValue < r.AssessedValue);
        var cut = Fraction(decided.Sum(r => r.AssessedValue - (r.ReducedValue ?? r.AssessedValue)), decided.Sum(r => r.AssessedValue));
        var open = LatestYear(assessments).Where(r => r.AppealDeadline >= asOf && r.FiledDate is null).OrderByDescending(TaxReviews.Bill).ToList();
        var (item, chooser) = Chosen(open, choices, "Open window", r => $"{r.PropertyCode}-{r.TaxYear}", r => $"{name(r.PropertyCode)} {r.TaxYear}");
        decimal? saving = item is null || cut is not { } c ? null : TaxReviews.AppealValue(TaxReviews.Bill(item), c, TaxReviews.FeeBase, TaxReviews.YearsBase);
        return ReviewResult("appeal-history", new Dictionary<string, decimal>(),
            [Fact("decided", "Appeals decided", "COUNT", decided.Count), Fact("reduced", "That lowered the value", "COUNT", won), Fact("cut", "Value cut across all of them", "PERCENT", cut),
                Fact("saving", "Applied to this window", "CURRENCY", saving)],
            "Every decided appeal in the records, lost ones counting as no cut, with the review's starting fee and years. Few cases; it says what happened before, not what will.",
            decided.Count == 0 ? "No appeal has been decided." : item is null ? "No appeal window is open." : null,
            choosers: [chooser]);
    }

    public static ToolResultData FilingCountdown(IReadOnlyList<TaxRow> assessments, DateOnly asOf, Func<string, string> name)
    {
        var open = LatestYear(assessments).Where(r => r.AppealDeadline >= asOf && r.FiledDate is null).OrderBy(r => r.AppealDeadline).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("filing-countdown", new Dictionary<string, decimal>(),
            [Fact("open", "Windows open and not filed", "COUNT", open.Count), Fact("next", "Days to the next deadline", "COUNT", open.Count == 0 ? null : open[0].AppealDeadline.DayNumber - asOf.DayNumber)],
            "The latest tax year's appeal deadlines from the as-of date. Calendar days; check the notice.",
            open.Count == 0 ? "No appeal window is open." : null,
            Rows("Days left", ["Days"], open.Take(ReviewToolParameters.ListLimit).Select(r => new ToolTableRowData(r.PropertyCode,
                $"{name(r.PropertyCode)}, by {Day(r.AppealDeadline)}", "COUNT", [r.AppealDeadline.DayNumber - asOf.DayNumber]))));
    }

    public static ToolResultData TransferFinder(CashFacts facts, Func<string, string> name)
    {
        var rows = facts.Weeks.GroupBy(w => w.PropertyCode).Select(g =>
        {
            var ordered = g.OrderBy(w => w.WeekStart).ToList();
            var last = ordered[^1];
            var ahead = CashReviews.Project(last.WeekStart, last.ClosingBalance, ordered.TakeLast(CashReviews.HistoryWeeks).Select(w => w.Receipts - w.Payments).ToList(),
                facts.Due.Where(d => d.PropertyCode == g.Key).Select(d => (d.DueDate, d.Amount)).ToList(), CashReviews.HorizonWeeks);
            var lowest = ahead.Count == 0 ? last.ClosingBalance : Math.Min(last.ClosingBalance, ahead.Min(a => a.Balance));
            return (Code: g.Key, last.EntityName, Spare: lowest - last.FloorBalance);
        }).ToList();
        var needs = rows.Where(x => x.Spare < 0m).OrderBy(x => x.Spare).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
        var sources = rows.Where(x => x.Spare > 0m).OrderByDescending(x => x.Spare).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
        return ReviewResult("transfer-finder", new Dictionary<string, decimal>(),
            [Fact("short", "Needed to stay at the floors", "CURRENCY", -needs.Sum(x => x.Spare)), Fact("spare", "Spare above the floors", "CURRENCY", sources.Sum(x => x.Spare))],
            $"The lowest balance now or in the next {CashReviews.HorizonWeeks} projected weeks, less the floor. Whether one company may lend to another is not checked: compare the owning entity.",
            needs.Count == 0 ? "No property is projected below its floor." : null,
            Rows("Short first, then spare", ["Against floor"], needs.Concat(sources).Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Code,
                $"{name(x.Code)} ({x.EntityName})", "CURRENCY", [x.Spare]))));
    }

    public static ToolResultData DrawRoom(IReadOnlyList<ReserveRow> reserves, Func<string, string> name)
    {
        var rows = reserves.Select(r => (Row: r, Room: r.BalanceAmount - r.RequiredAmount)).OrderBy(x => x.Room).ThenBy(x => x.Row.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("draw-room", new Dictionary<string, decimal>(),
            [Fact("room", "Held above requirements", "CURRENCY", rows.Sum(x => Math.Max(0m, x.Room))), Fact("short", "Short of requirements", "CURRENCY", rows.Sum(x => Math.Max(0m, -x.Room)))],
            "Balance less requirement for each reserve as last stated. A surplus in one reserve does not cover another, and a lender's terms may limit a draw.",
            rows.Count == 0 ? "No reserves recorded." : null,
            Rows("Shortest first", ["Above requirement"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.Row.PropertyCode}-{x.Row.ReserveCode}",
                $"{ReviewCatalog.Words(x.Row.ReserveCode)}, {name(x.Row.PropertyCode)}", "CURRENCY", [x.Room]))));
    }

    public static ToolResultData RateRise(IReadOnlyList<HedgeRow> hedges, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs)
    {
        var shift = Typed(inputs, "shiftPercent") ?? MoneyToolParameters.RateShiftPercent;
        var rows = hedges.Select(h => (Row: h, Extra: CashReviews.Interest(h.LoanBalance, h.RatePercent, shift, h.StrikePercent) - CashReviews.Interest(h.LoanBalance, h.RatePercent, 0m, h.StrikePercent)))
            .OrderByDescending(x => x.Extra).ThenBy(x => x.Row.LoanCode, StringComparer.Ordinal).ToList();
        return ReviewResult("rate-rise", inputs,
            [Fact("extra", "Extra interest a year", "CURRENCY", rows.Sum(x => x.Extra)), Fact("uncapped", "Of it on loans with no cap", "CURRENCY", rows.Where(x => x.Row.StrikePercent is null).Sum(x => x.Extra))],
            "Floating loans at today's balance, held to each cap's strike. A cap that ends within the year is taken to last it.",
            rows.Count == 0 ? "No floating loans." : null,
            Rows("By loan", ["Extra a year"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Row.LoanCode,
                $"{name(x.Row.PropertyCode)}, {(x.Row.ExpiryDate is { } e ? $"cap to {Day(e)}" : "no cap")}", "CURRENCY", [x.Extra]))),
            used: [Used("shiftPercent", shift, inputs)]);
    }
}
