using System.Globalization;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the finance metrics. Untuned: flagged in docs/kpi-fixtures.md section 13, changed here and nowhere else.</summary>
public static class FinanceParameters
{
    /// <summary>The longest period (in months) one finance request may cover.</summary>
    public const int MaxPeriodMonths = 36;

    /// <summary>NOI behind budget by at least this share of the absolute budget NOI puts a WARNING on the NOI card.</summary>
    public const decimal NoiWarningShare = 0.02m;

    /// <summary>The finance dashboard's ranking lists at most this many properties; the table has them all.</summary>
    public const int RankingLimit = 10;
}

/// <summary>Receivable aging: the buckets in order, and which of them count as delinquent for REV-010. Untuned: see docs/kpi-fixtures.md section 13.</summary>
public static class ReceivablesParameters
{
    public static readonly IReadOnlyList<string> Buckets = ["CURRENT", "1_30", "31_60", "61_90", "90_PLUS"];

    /// <summary>Buckets 31 or more days past due.</summary>
    public static readonly IReadOnlyList<string> DelinquentBuckets = ["31_60", "61_90", "90_PLUS"];

    public static string Label(string bucket) => bucket switch
    {
        "CURRENT" => "Current",
        "1_30" => "1 to 30 days",
        "31_60" => "31 to 60 days",
        "61_90" => "61 to 90 days",
        "90_PLUS" => "Over 90 days",
        _ => bucket,
    };
}

/// <summary>The mapped class of a ledger account for one month. UNMAPPED means no approved mapping was in effect: it is never counted and blocks certification.</summary>
public static class NoiClasses
{
    public const string Revenue = "REVENUE";
    public const string ContraRevenue = "CONTRA_REVENUE";
    public const string OperatingExpense = "OPERATING_EXPENSE";
    public const string Excluded = "EXCLUDED";
    public const string Unmapped = "UNMAPPED";
}

/// <summary>The period statuses of <c>dw.FinancialPeriodStatus</c>.</summary>
public static class PeriodStatuses
{
    public const string Open = "OPEN";
    public const string Provisional = "PROVISIONAL";
    public const string Closed = "CLOSED";
    public const string Restated = "RESTATED";
}

/// <summary>One ledger, budget or forecast amount for a property, month and account (a positive magnitude; the class says whether it adds to revenue or to cost). Version is set for budget and forecast.</summary>
public sealed record FinanceLine(Guid PropertyId, string PropertyCode, string PropertyName, DateOnly MonthStart, string AccountCode, string AccountName, string NoiClassCode,
    string CategoryCode, bool IsControllable, string CurrencyCode, decimal Amount, string? VersionCode);

public sealed record FinanceProperty(Guid PropertyId, string PropertyCode, string PropertyName);

/// <summary>The month-end rentable beds of a property in a month (MonthStart is the first day of that month).</summary>
public sealed record FinanceBedRow(Guid PropertyId, DateOnly MonthStart, int RentableBeds);

public sealed record FinancePeriodRow(DateOnly MonthStart, string StatusCode);

/// <summary>Everything the finance store reads for one request. Amounts only; ratios are computed by <see cref="FinanceCalculator"/>.</summary>
public sealed record FinanceFacts(IReadOnlyList<FinanceProperty> Properties, IReadOnlyList<FinanceLine> Actuals, IReadOnlyList<FinanceLine> Budget, IReadOnlyList<FinanceLine> Forecast,
    IReadOnlyList<FinanceBedRow> Beds, IReadOnlyList<FinancePeriodRow> Periods);

/// <summary>The sums of one basis (actual, budget or forecast). HasRows is false when the basis has no mapped operating line at all: then nothing is known, which is not the same as 0.</summary>
public sealed record BasisTotals(bool HasRows, decimal Revenue, decimal Contra, decimal Expenses, decimal ControllableExpenses)
{
    public decimal NetRevenue => Revenue - Contra;
    public decimal Noi => Revenue - Contra - Expenses;
    public static readonly BasisTotals Empty = new(false, 0m, 0m, 0m, 0m);
}

public sealed record FinanceMetricSet(MetricValue OperatingRevenue, MetricValue OperatingExpenses, MetricValue Noi, MetricValue NoiMargin, MetricValue RevenuePerBed,
    MetricValue ExpensePerBed, MetricValue NoiPerBed, MetricValue ControllableExpensePerBed, decimal? AverageRentableBeds);

/// <summary>Whether a higher amount is good (revenue, NOI) or bad (expenses, concessions).</summary>
public enum Direction
{
    HigherIsFavorable,
    LowerIsFavorable,
}

/// <summary>An actual against a comparison basis: amount (actual minus comparison, FIN-005..007, 009), percent (FIN-008) and favorability. Amount is null when either side is unknown.</summary>
public sealed record Variance(decimal? Actual, decimal? Comparison, decimal? Amount, MetricValue Percent, string Favorability);

public sealed record PnlRow(string Key, string Label, string Section, bool IsSubtotal, Direction Direction, decimal? Actual, decimal? Budget, decimal? Forecast, Variance VsBudget, Variance VsForecast);

public sealed record BridgeStep(string Key, string Label, string Section, decimal Actual, decimal Budget, decimal NoiImpact, string Favorability);

/// <summary>The NOI variance split into the parts that add up to it. Unexplained is what the parts do not cover and must be 0.</summary>
public sealed record NoiBridge(decimal? Starting, decimal? Ending, decimal? Variance, IReadOnlyList<BridgeStep> Steps, decimal Unexplained)
{
    public bool Reconciles => Unexplained == 0m;
}

public sealed record AccountRow(string AccountCode, string AccountName, string NoiClassCode, string CategoryCode, bool IsControllable, decimal Actual, decimal? Budget, decimal? Forecast, Variance VsBudget);

public sealed record FinanceMonth(DateOnly MonthStart, string? StatusCode, decimal? Revenue, decimal? Expenses, decimal? Noi, decimal? BudgetNoi, decimal? ForecastNoi);

public sealed record FinancePropertyResult(FinanceProperty Property, bool HasData, MetricValue Revenue, MetricValue Noi, MetricValue NoiMargin, Variance NoiVsBudget);

/// <summary>One property's open balance in one aging bucket at its latest snapshot on or before the as-of date.</summary>
public sealed record ReceivableRow(Guid PropertyId, DateOnly SnapshotDate, string BucketCode, string CurrencyCode, decimal OpenBalance, decimal PastDueBalance);

/// <summary>
/// The finance calculations. Framework-free and pure, so it is tested without a database. Every ratio is a ratio of sums (never an average of property percentages),
/// a ratio without a denominator is UNAVAILABLE (never 0), and a basis with no lines is unknown (never 0). Amounts are summed in decimal, so the NOI bridge parts add up exactly.
/// </summary>
public static class FinanceCalculator
{
    public static DateOnly FirstOfMonth(DateOnly d) => new(d.Year, d.Month, 1);

    public static DateOnly LastOfMonth(DateOnly d) => new(d.Year, d.Month, DateTime.DaysInMonth(d.Year, d.Month));

    /// <summary>The latest month that is over on the as-of date: the as-of date's own month only when the as-of date is its last day.</summary>
    public static DateOnly LastCompleteMonth(DateOnly asOf) => asOf == LastOfMonth(asOf) ? FirstOfMonth(asOf) : FirstOfMonth(asOf).AddMonths(-1);

    public static int MonthsBetween(DateOnly fromMonth, DateOnly toMonth) => (toMonth.Year - fromMonth.Year) * 12 + toMonth.Month - fromMonth.Month + 1;

    private static bool IsOperating(string noiClass) => noiClass is NoiClasses.Revenue or NoiClasses.ContraRevenue or NoiClasses.OperatingExpense;

    public static BasisTotals Totals(IEnumerable<FinanceLine> lines)
    {
        var any = false;
        decimal revenue = 0m, contra = 0m, expenses = 0m, controllable = 0m;
        foreach (var l in lines)
        {
            switch (l.NoiClassCode)
            {
                case NoiClasses.Revenue: any = true; revenue += l.Amount; break;
                case NoiClasses.ContraRevenue: any = true; contra += l.Amount; break;
                case NoiClasses.OperatingExpense:
                    any = true;
                    expenses += l.Amount;
                    if (l.IsControllable) controllable += l.Amount;
                    break;
            }
        }
        return any ? new BasisTotals(true, revenue, contra, expenses, controllable) : BasisTotals.Empty;
    }

    /// <summary>
    /// The average rentable beds of the period: the sum of month-end rentable beds over the months that have actuals, divided by how many such months there are. Only
    /// property-months that also have actuals count, so the bed basis matches the money. Null when there is nothing to average.
    /// </summary>
    public static decimal? AverageRentableBeds(IReadOnlyCollection<FinanceLine> actuals, IEnumerable<FinanceBedRow> beds)
    {
        var months = actuals.Where(l => IsOperating(l.NoiClassCode)).Select(l => l.MonthStart).Distinct().ToHashSet();
        if (months.Count == 0) return null;
        var pairs = actuals.Where(l => IsOperating(l.NoiClassCode)).Select(l => (l.PropertyId, l.MonthStart)).ToHashSet();
        var matched = beds.Where(b => pairs.Contains((b.PropertyId, b.MonthStart))).ToList();
        if (matched.Count == 0) return null;
        return matched.Sum(b => (decimal)b.RentableBeds) / months.Count;
    }

    public static FinanceMetricSet Metrics(BasisTotals actual, decimal? averageBeds)
    {
        if (!actual.HasRows)
        {
            MetricValue none(string code) => MetricValue.Unavailable(code, UnavailableReason.NoData);
            return new FinanceMetricSet(none(MetricRegistry.OperatingRevenue), none(MetricRegistry.OperatingExpenses), none(MetricRegistry.Noi), none(MetricRegistry.NoiMargin),
                none(MetricRegistry.RevenuePerBed), none(MetricRegistry.ExpensePerBed), none(MetricRegistry.NoiPerBed), none(MetricRegistry.ControllableExpensePerBed), averageBeds);
        }
        MetricValue perBed(string code, decimal amount) =>
            averageBeds is { } beds ? MetricValue.Ratio(code, amount, beds) : MetricValue.Unavailable(code, UnavailableReason.NoData);
        return new FinanceMetricSet(
            MetricValue.Count(MetricRegistry.OperatingRevenue, actual.NetRevenue),
            MetricValue.Count(MetricRegistry.OperatingExpenses, actual.Expenses),
            MetricValue.Count(MetricRegistry.Noi, actual.Noi),
            MetricValue.Ratio(MetricRegistry.NoiMargin, actual.Noi, actual.NetRevenue),
            perBed(MetricRegistry.RevenuePerBed, actual.NetRevenue),
            perBed(MetricRegistry.ExpensePerBed, actual.Expenses),
            perBed(MetricRegistry.NoiPerBed, actual.Noi),
            perBed(MetricRegistry.ControllableExpensePerBed, actual.ControllableExpenses),
            averageBeds);
    }

    // ---- Variance ---------------------------------------------------------------------------------------------------------------------------------------------------

    public static string Favorability(Direction direction, decimal amount)
    {
        if (amount == 0m) return "NEUTRAL";
        var up = amount > 0m;
        return up == (direction == Direction.HigherIsFavorable) ? "FAVORABLE" : "UNFAVORABLE";
    }

    /// <summary>Actual minus comparison, with the percent of the absolute comparison (a zero comparison gives an amount but no percent, never infinity) and the favorability.</summary>
    public static Variance Compare(Direction direction, decimal? actual, decimal? comparison)
    {
        if (actual is not { } a || comparison is not { } c)
            return new Variance(actual, comparison, null, MetricValue.Unavailable(MetricRegistry.BudgetVariancePercent, UnavailableReason.NoData), "NOT_APPLICABLE");
        var amount = a - c;
        return new Variance(a, c, amount, MetricValue.Ratio(MetricRegistry.BudgetVariancePercent, amount, Math.Abs(c)), Favorability(direction, amount));
    }

    /// <summary>The metric value of a variance amount under the given code (FIN-005, 006, 007 or 009).</summary>
    public static MetricValue AmountMetric(string code, Variance v) =>
        v.Amount is { } amount ? MetricValue.Count(code, amount) : MetricValue.Unavailable(code, UnavailableReason.NoData);

    // ---- Profit and loss and the NOI bridge -------------------------------------------------------------------------------------------------------------------------

    private sealed record CategoryKey(string NoiClass, string Category);

    private static int SectionOrder(string noiClass) => noiClass switch
    {
        NoiClasses.Revenue => 0,
        NoiClasses.ContraRevenue => 1,
        _ => 2,
    };

    private static string SectionName(string noiClass) => noiClass switch
    {
        NoiClasses.Revenue => "REVENUE",
        NoiClasses.ContraRevenue => "CONTRA_REVENUE",
        _ => "EXPENSE",
    };

    private static Dictionary<CategoryKey, decimal> ByCategory(IEnumerable<FinanceLine> lines) =>
        lines.Where(l => IsOperating(l.NoiClassCode)).GroupBy(l => new CategoryKey(l.NoiClassCode, l.CategoryCode)).ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));

    /// <summary>The label of a category: the name of its lowest-numbered account (every category in the seed has one account), else the category code in words.</summary>
    private static Dictionary<CategoryKey, string> Labels(IEnumerable<FinanceLine> lines) =>
        lines.Where(l => IsOperating(l.NoiClassCode)).GroupBy(l => new CategoryKey(l.NoiClassCode, l.CategoryCode))
            .ToDictionary(g => g.Key, g => g.Select(l => l.AccountCode).Distinct().Count() == 1 ? g.First().AccountName : Words(g.Key.Category));

    private static string Words(string code)
    {
        var text = code.Replace('_', ' ').ToLowerInvariant();
        return text.Length == 0 ? text : char.ToUpper(text[0], CultureInfo.InvariantCulture) + text[1..];
    }

    private static List<CategoryKey> OrderedKeys(params IEnumerable<FinanceLine>[] sources) =>
        sources.SelectMany(s => s.Where(l => IsOperating(l.NoiClassCode)).Select(l => new CategoryKey(l.NoiClassCode, l.CategoryCode))).Distinct()
            .OrderBy(k => SectionOrder(k.NoiClass)).ThenBy(k => k.Category, StringComparer.Ordinal).ToList();

    private static decimal? Amount(Dictionary<CategoryKey, decimal> byCategory, bool basisKnown, CategoryKey key) =>
        !basisKnown ? null : byCategory.TryGetValue(key, out var v) ? v : 0m;

    /// <summary>
    /// The profit and loss: each revenue, concession and expense category with actual, budget, forecast and the variances, then the subtotals and NOI. A category absent from a
    /// basis that has lines is 0 in that basis; a basis with no lines at all is unknown (null).
    /// </summary>
    public static IReadOnlyList<PnlRow> Pnl(IReadOnlyCollection<FinanceLine> actuals, IReadOnlyCollection<FinanceLine> budget, IReadOnlyCollection<FinanceLine> forecast)
    {
        var a = ByCategory(actuals);
        var b = ByCategory(budget);
        var f = ByCategory(forecast);
        var labels = Labels(actuals.Concat(budget).Concat(forecast));
        var at = Totals(actuals);
        var bt = Totals(budget);
        var ft = Totals(forecast);
        var rows = new List<PnlRow>();

        PnlRow Row(string key, string label, string section, bool subtotal, Direction direction, decimal? av, decimal? bv, decimal? fv) =>
            new(key, label, section, subtotal, direction, av, bv, fv, Compare(direction, av, bv), Compare(direction, av, fv));

        foreach (var key in OrderedKeys(actuals, budget, forecast))
        {
            var direction = key.NoiClass == NoiClasses.Revenue ? Direction.HigherIsFavorable : Direction.LowerIsFavorable;
            rows.Add(Row(key.Category, labels[key], SectionName(key.NoiClass), false, direction,
                Amount(a, at.HasRows, key), Amount(b, bt.HasRows, key), Amount(f, ft.HasRows, key)));
        }

        // Subtotals follow their section; the list is built in section order, so insert each after its last category.
        decimal? Pick(BasisTotals t, Func<BasisTotals, decimal> choose) => t.HasRows ? choose(t) : null;
        var result = new List<PnlRow>();
        foreach (var section in new[] { "REVENUE", "CONTRA_REVENUE", "EXPENSE" })
        {
            result.AddRange(rows.Where(r => r.Section == section));
            if (section == "CONTRA_REVENUE")
                result.Add(Row("OPERATING_REVENUE", "Operating revenue", "TOTAL", true, Direction.HigherIsFavorable,
                    Pick(at, t => t.NetRevenue), Pick(bt, t => t.NetRevenue), Pick(ft, t => t.NetRevenue)));
            if (section == "EXPENSE")
                result.Add(Row("OPERATING_EXPENSES", "Operating expenses", "TOTAL", true, Direction.LowerIsFavorable,
                    Pick(at, t => t.Expenses), Pick(bt, t => t.Expenses), Pick(ft, t => t.Expenses)));
        }
        result.Add(Row("NOI", "Net operating income", "TOTAL", true, Direction.HigherIsFavorable, Pick(at, t => t.Noi), Pick(bt, t => t.Noi), Pick(ft, t => t.Noi)));
        return result;
    }

    /// <summary>
    /// The NOI budget variance split by category. A revenue category adds its (actual minus budget); a concession or expense category subtracts it. Because NOI is exactly
    /// revenue minus concessions minus expenses, the steps add up to the total with nothing double counted; <see cref="NoiBridge.Unexplained"/> proves it. With no budget
    /// the bridge is unknown, not empty-and-zero.
    /// </summary>
    public static NoiBridge Bridge(IReadOnlyCollection<FinanceLine> actuals, IReadOnlyCollection<FinanceLine> budget)
    {
        var at = Totals(actuals);
        var bt = Totals(budget);
        if (!at.HasRows || !bt.HasRows) return new NoiBridge(bt.HasRows ? bt.Noi : null, at.HasRows ? at.Noi : null, null, [], 0m);
        var a = ByCategory(actuals);
        var b = ByCategory(budget);
        var labels = Labels(actuals.Concat(budget));
        var steps = new List<BridgeStep>();
        foreach (var key in OrderedKeys(actuals, budget))
        {
            var actual = a.TryGetValue(key, out var av) ? av : 0m;
            var planned = b.TryGetValue(key, out var bv) ? bv : 0m;
            var impact = key.NoiClass == NoiClasses.Revenue ? actual - planned : planned - actual;
            steps.Add(new BridgeStep(key.Category, labels[key], SectionName(key.NoiClass), actual, planned, impact, Favorability(Direction.HigherIsFavorable, impact)));
        }
        var variance = at.Noi - bt.Noi;
        return new NoiBridge(bt.Noi, at.Noi, variance, steps, variance - steps.Sum(s => s.NoiImpact));
    }

    /// <summary>Per account: the actual, the budget and forecast of the same account, and the variance. Accounts without an approved mapping are listed with their class UNMAPPED.</summary>
    public static IReadOnlyList<AccountRow> Accounts(IReadOnlyCollection<FinanceLine> actuals, IReadOnlyCollection<FinanceLine> budget, IReadOnlyCollection<FinanceLine> forecast)
    {
        var budgetKnown = Totals(budget).HasRows;
        var forecastKnown = Totals(forecast).HasRows;
        var budgetBy = budget.GroupBy(l => l.AccountCode).ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));
        var forecastBy = forecast.GroupBy(l => l.AccountCode).ToDictionary(g => g.Key, g => g.Sum(l => l.Amount));
        var codes = actuals.Select(l => l.AccountCode).Concat(budget.Select(l => l.AccountCode)).Distinct().OrderBy(c => c, StringComparer.Ordinal);
        var rows = new List<AccountRow>();
        foreach (var code in codes)
        {
            // The class and name come from the latest month that has the account, so a mapping change reads as its current state.
            var latest = actuals.Where(l => l.AccountCode == code).OrderByDescending(l => l.MonthStart).Cast<FinanceLine?>().FirstOrDefault()
                         ?? budget.Where(l => l.AccountCode == code).OrderByDescending(l => l.MonthStart).First();
            var actual = actuals.Where(l => l.AccountCode == code).Sum(l => l.Amount);
            decimal? planned = !budgetKnown ? null : budgetBy.TryGetValue(code, out var bv) ? bv : 0m;
            decimal? forecasted = !forecastKnown ? null : forecastBy.TryGetValue(code, out var fv) ? fv : 0m;
            var direction = latest!.NoiClassCode == NoiClasses.Revenue ? Direction.HigherIsFavorable : Direction.LowerIsFavorable;
            rows.Add(new AccountRow(code, latest.AccountName, latest.NoiClassCode, latest.CategoryCode, latest.IsControllable, actual, planned, forecasted,
                IsOperating(latest.NoiClassCode) ? Compare(direction, actual, planned) : Compare(direction, null, null)));
        }
        return rows;
    }

    public static IReadOnlyList<FinanceMonth> Months(DateOnly fromMonth, DateOnly toMonth, IReadOnlyCollection<FinanceLine> actuals, IReadOnlyCollection<FinanceLine> budget,
        IReadOnlyCollection<FinanceLine> forecast, IReadOnlyCollection<FinancePeriodRow> periods)
    {
        var months = new List<FinanceMonth>();
        for (var m = fromMonth; m <= toMonth; m = m.AddMonths(1))
        {
            var a = Totals(actuals.Where(l => l.MonthStart == m));
            var b = Totals(budget.Where(l => l.MonthStart == m));
            var f = Totals(forecast.Where(l => l.MonthStart == m));
            months.Add(new FinanceMonth(m, periods.FirstOrDefault(p => p.MonthStart == m)?.StatusCode,
                a.HasRows ? a.NetRevenue : null, a.HasRows ? a.Expenses : null, a.HasRows ? a.Noi : null, b.HasRows ? b.Noi : null, f.HasRows ? f.Noi : null));
        }
        return months;
    }

    public static FinancePropertyResult PropertyResult(FinanceProperty property, IReadOnlyCollection<FinanceLine> actuals, IReadOnlyCollection<FinanceLine> budget)
    {
        var a = Totals(actuals.Where(l => l.PropertyId == property.PropertyId));
        var b = Totals(budget.Where(l => l.PropertyId == property.PropertyId));
        var m = Metrics(a, null);
        return new FinancePropertyResult(property, a.HasRows, m.OperatingRevenue, m.Noi, m.NoiMargin, Compare(Direction.HigherIsFavorable, a.HasRows ? a.Noi : null, b.HasRows ? b.Noi : null));
    }

    // ---- Receivables ------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>REV-007: the open balance, summed over the properties' own latest snapshots. Unavailable when no property has a snapshot.</summary>
    public static MetricValue Balance(IReadOnlyCollection<ReceivableRow> rows) =>
        rows.Count == 0 ? MetricValue.Unavailable(MetricRegistry.ReceivablesBalance, UnavailableReason.NoData) : MetricValue.Count(MetricRegistry.ReceivablesBalance, rows.Sum(r => r.OpenBalance));

    /// <summary>REV-010: the open balance 31 or more days past due over the whole open balance (both sums are kept so a screen can show the denominator).</summary>
    public static MetricValue Delinquent(IReadOnlyCollection<ReceivableRow> rows)
    {
        if (rows.Count == 0) return MetricValue.Unavailable(MetricRegistry.DelinquentRate, UnavailableReason.NoData);
        var late = rows.Where(r => ReceivablesParameters.DelinquentBuckets.Contains(r.BucketCode)).Sum(r => r.OpenBalance);
        return MetricValue.Ratio(MetricRegistry.DelinquentRate, late, rows.Sum(r => r.OpenBalance));
    }

    /// <summary>REV-008: the open balance in one bucket.</summary>
    public static MetricValue Aged(IReadOnlyCollection<ReceivableRow> rows, string bucket) =>
        rows.Count == 0 ? MetricValue.Unavailable(MetricRegistry.AgedReceivables, UnavailableReason.NoData)
            : MetricValue.Count(MetricRegistry.AgedReceivables, rows.Where(r => r.BucketCode == bucket).Sum(r => r.OpenBalance));
}
