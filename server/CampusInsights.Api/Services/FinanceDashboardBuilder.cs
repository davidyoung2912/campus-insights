using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>
/// Turns a finance result and a receivables result into the finance <see cref="DashboardData"/>. Framework-free and pure, so it is tested without a database. It never
/// calculates a metric: every number is a calculator result, shown or arranged. A figure without a value stays null with its reason.
/// </summary>
public static class FinanceDashboardBuilder
{
    public const string PropertyRoutePrefix = "/finance/properties/";

    internal static string Money(decimal v) => (v < 0 ? "-" : "") + "$" + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture);

    internal static string Percent(decimal v) => (v * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    internal static string MonthName(DateOnly d) => d.ToString("MMMM yyyy", CultureInfo.InvariantCulture);

    private static double? D(decimal? v) => v is null ? null : (double)v.Value;

    // ---- Cards ------------------------------------------------------------------------------------------------------------------------------------------------------

    public static KpiMetric Metric(MetricValue v, MetricStatus status, Variance? comparison = null, string? comparisonLabel = null)
    {
        var def = MetricRegistry.Get(v.MetricCode);
        var certification = status == MetricStatus.Provisional ? "PROVISIONAL" : MetricRegistry.IsCertified(def.CertificationStatusCode) ? "CERTIFIED" : "UNCERTIFIED";
        decimal? prior = null, variance = null;
        string? varianceUnit = null, trend = null, favorability = null, label = null;
        if (comparison is not null)
        {
            if (comparison.Amount is { } amount)
            {
                prior = comparison.Comparison;
                variance = amount;
                varianceUnit = "CURRENCY";
                trend = amount == 0m ? "FLAT" : amount > 0m ? "UP" : "DOWN";
                favorability = comparison.Favorability;
                label = comparisonLabel;
            }
            else label = "No " + (comparisonLabel ?? "comparison") + " for this scope and period";
        }
        return new KpiMetric(v.MetricCode, def.Name, def.UnitCode, v.Value, certification, def.Version, PriorValue: prior, Variance: variance, VarianceUnit: varianceUnit, Trend: trend,
            Favorability: favorability, Numerator: v.Numerator, Denominator: v.Denominator, UnavailableReason: v.Reason?.ToString(), ComparisonLabel: label);
    }

    internal static KpiCard Card(string key, MetricValue v, MetricStatus status, string? subtitle, Variance? comparison = null, string? comparisonLabel = null, string? severity = null) =>
        new(key, MetricRegistry.Get(v.MetricCode).Name, Metric(v, status, comparison, comparisonLabel), v.HasValue ? subtitle : "No value for this scope and period", severity);

    internal static string? NoiSeverity(Variance v) =>
        v is { Amount: { } amount, Comparison: { } budget } && amount < 0m && Math.Abs(amount) >= FinanceParameters.NoiWarningShare * Math.Abs(budget) ? "WARNING" : null;

    public static IReadOnlyList<KpiCard> Cards(FinanceResult r, ReceivablesResult ar)
    {
        var m = r.Metrics;
        return
        [
            Card("revenue", m.OperatingRevenue, r.Status, "Net of concessions", r.RevenueVsBudget, "budget"),
            Card("expenses", m.OperatingExpenses, r.Status, "Operating expenses, capital excluded", r.ExpensesVsBudget, "budget"),
            Card("noi", m.Noi, r.Status, "Revenue less operating expenses", r.NoiVsBudget, "budget", NoiSeverity(r.NoiVsBudget)),
            Card("noi-margin", m.NoiMargin, r.Status, m.NoiMargin.Numerator is { } n && m.NoiMargin.Denominator is { } d ? $"{Money(n)} NOI on {Money(d)} revenue" : null),
            Card("noi-per-bed", m.NoiPerBed, r.Status, r.Metrics.AverageRentableBeds is { } beds ? $"Over {beds.ToString("N0", CultureInfo.InvariantCulture)} average rentable beds" : null),
            Card("delinquent", ar.Delinquent, ar.Status, ar.Delinquent is { Numerator: { } late, Denominator: { } open } ? $"{Money(late)} of {Money(open)} open balance, 31 or more days past due" : null),
        ];
    }

    // ---- Narrative --------------------------------------------------------------------------------------------------------------------------------------------------

    public static string BasisText(FinanceResult r)
    {
        var period = r.Period.FromMonth == r.Period.ToMonth ? MonthName(r.Period.FromMonth) : $"{MonthName(r.Period.FromMonth)} to {MonthName(r.Period.ToMonth)}";
        var parts = new List<string> { $"Period {period} ({r.Period.Months} {(r.Period.Months == 1 ? "month" : "months")}), amounts in {r.CurrencyCode}." };
        parts.Add("Ledger months: " + string.Join(", ", r.PeriodStatuses.Select(s => $"{s.Months} {s.StatusCode.ToLowerInvariant()}")) + ".");
        parts.Add(r.BudgetVersions.Count > 0 ? "Budget: " + string.Join(", ", r.BudgetVersions) + "." : "No approved budget for these months.");
        parts.Add(r.ForecastVersions.Count > 0 ? $"Forecast: {string.Join(", ", r.ForecastVersions)} (base case)." : "No forecast for these months.");
        parts.Add(r.UnmappedAccounts.Count == 0 ? "Every account has an approved mapping." : $"Accounts without an approved mapping: {string.Join(", ", r.UnmappedAccounts)}.");
        parts.Add(r.Status == MetricStatus.Provisional ? "The figures are provisional: not certified." : "The figures are certified on this basis; the data is synthetic.");
        return string.Join(" ", parts);
    }

    public static string Briefing(FinanceResult r)
    {
        if (!r.Actual.HasRows) return "There are no ledger lines for this scope and period.";
        var text = $"Operating revenue is {Money(r.Actual.NetRevenue)} and operating expenses are {Money(r.Actual.Expenses)}, so net operating income is {Money(r.Actual.Noi)}";
        if (r.Metrics.NoiMargin.Value is { } margin) text += $" ({Percent(margin)} of revenue)";
        text += ".";
        if (r.NoiVsBudget.Amount is { } v)
        {
            var side = v == 0m ? "level with" : v > 0m ? "ahead of" : "behind";
            text += v == 0m ? " That is level with budget." : $" That is {Money(Math.Abs(v))} {side} budget";
            if (v != 0m) text += r.NoiVsBudget.Percent.Value is { } pct ? $" ({Percent(Math.Abs(pct))})." : " (no percentage: the budget is 0).";
            var steps = r.Bridge.Steps.Where(s => s.NoiImpact != 0m).OrderByDescending(s => Math.Abs(s.NoiImpact)).Take(2).ToList();
            if (v != 0m && steps.Count > 0)
                text += " The largest drivers are " + string.Join(" and ", steps.Select(s => $"{s.Label.ToLowerInvariant()} ({(s.NoiImpact > 0m ? "+" : "-")}{Money(Math.Abs(s.NoiImpact))})")) + ".";
        }
        else text += " There is no budget to compare with.";
        return text;
    }

    // ---- Charts and tables ------------------------------------------------------------------------------------------------------------------------------------------

    internal static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    internal static string Judgement(string favorability) => favorability switch
    {
        "FAVORABLE" => "Favourable",
        "UNFAVORABLE" => "Unfavourable",
        "NEUTRAL" => "On budget",
        _ => "",
    };

    public static ChartWidget? NoiTrend(FinanceResult r)
    {
        if (r.Months.Count == 0) return null;
        string X(FinanceMonth m) => m.MonthStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var series = new List<ChartSeries> { new("noi-actual", "NOI actual", "CURRENCY", r.Months.Select(m => new ChartPoint(X(m), D(m.Noi))).ToList()) };
        if (r.Budget.HasRows) series.Add(new ChartSeries("noi-budget", "NOI budget", "CURRENCY", r.Months.Select(m => new ChartPoint(X(m), D(m.BudgetNoi))).ToList()));
        if (r.Forecast.HasRows) series.Add(new ChartSeries("noi-forecast", "NOI forecast", "CURRENCY", r.Months.Select(m => new ChartPoint(X(m), D(m.ForecastNoi))).ToList()));
        return new ChartWidget("LINE", "Net operating income by month", series, "Monthly NOI against the approved budget and the latest forecast. A month without a line has no value.",
            "Month", "NOI", "No ledger months in this period.", MetricCode: MetricRegistry.Noi);
    }

    public static Widget? BridgeTable(FinanceResult r)
    {
        var b = r.Bridge;
        if (b.Variance is not { } total || b.Steps.Count == 0) return null;
        var rows = b.Steps.Select(s => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["step"] = s.Label, ["budget"] = s.Budget, ["actual"] = s.Actual, ["impact"] = s.NoiImpact, ["judgement"] = Judgement(s.Favorability),
        }).ToList();
        rows.Add(new Dictionary<string, object?> { ["step"] = "NOI variance", ["budget"] = b.Starting, ["actual"] = b.Ending, ["impact"] = total, ["judgement"] = Judgement(FinanceCalculator.Favorability(Direction.HigherIsFavorable, total)) });
        var table = new DataTableWidget("NOI variance bridge",
        [
            Col("step", "Driver", "TEXT", false), Col("budget", "Budget", "CURRENCY"), Col("actual", "Actual", "CURRENCY"), Col("impact", "Effect on NOI", "CURRENCY"), Col("judgement", "Result", "STATUS", false),
        ], rows, TotalRows: rows.Count);
        var description = b.Reconciles ? "The drivers add up to the NOI variance with nothing left over. A higher expense lowers NOI; a higher concession lowers NOI." : $"The drivers leave {Money(b.Unexplained)} unexplained.";
        return new Widget("noi-bridge", "TABLE", "NOI variance bridge", 40, true, description, Table: table);
    }

    public static Widget PnlTable(FinanceResult r)
    {
        var rows = r.Pnl.Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["line"] = p.IsSubtotal ? p.Label.ToUpperInvariant() : p.Label, ["actual"] = p.Actual, ["budget"] = p.Budget, ["variance"] = p.VsBudget.Amount, ["variancePercent"] = p.VsBudget.Percent.Value,
            ["forecast"] = p.Forecast, ["judgement"] = Judgement(p.VsBudget.Favorability),
        }).ToList();
        var table = new DataTableWidget("Profit and loss",
        [
            Col("line", "Line", "TEXT", false), Col("actual", "Actual", "CURRENCY"), Col("budget", "Budget", "CURRENCY"), Col("variance", "Variance", "CURRENCY"),
            Col("variancePercent", "Variance %", "PERCENT"), Col("forecast", "Forecast", "CURRENCY"), Col("judgement", "Against budget", "STATUS", false),
        ], rows, TotalRows: rows.Count);
        return new Widget("finance-pnl", "TABLE", "Profit and loss", 50, true, "Actual, approved budget and latest forecast for the period. Variance is actual minus budget; for a cost, a positive variance is unfavourable.", Table: table);
    }

    public static Widget? PropertyRanking(FinanceResult r, bool singleProperty)
    {
        if (singleProperty) return null;
        var items = r.Properties.Where(p => p.HasData).OrderBy(p => p.NoiVsBudget.Amount ?? decimal.MaxValue).ThenBy(p => p.Property.PropertyCode, StringComparer.Ordinal)
            .Take(FinanceParameters.RankingLimit)
            .Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
            {
                ["label"] = p.Property.PropertyName, ["value"] = p.NoiVsBudget.Amount, ["unit"] = "CURRENCY",
                ["note"] = (p.NoiMargin.Value is { } margin ? $"NOI margin {Percent(margin)}" : "No NOI margin") + (p.NoiVsBudget.Amount is null ? ", no budget" : ", " + Judgement(p.NoiVsBudget.Favorability).ToLowerInvariant()),
                ["route"] = PropertyRoutePrefix + p.Property.PropertyId.ToString("D"), ["propertyId"] = p.Property.PropertyId,
            }).ToList();
        return new Widget("property-noi-ranking", "RANKING", "Properties by NOI against budget", 60, true, "Furthest behind budget first. Select a property for its profit and loss and accounts.", Items: items);
    }

    public static Widget PropertyTable(FinanceResult r)
    {
        var rows = r.Properties.OrderBy(p => p.Property.PropertyName, StringComparer.Ordinal).Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["property"] = p.Property.PropertyName, ["revenue"] = p.Revenue.Value, ["noi"] = p.Noi.Value, ["margin"] = p.NoiMargin.Value, ["noiVsBudget"] = p.NoiVsBudget.Amount,
            ["noiVsBudgetPercent"] = p.NoiVsBudget.Percent.Value,
        }).ToList();
        var table = new DataTableWidget("Property NOI",
        [
            Col("property", "Property", "TEXT", false), Col("revenue", "Operating revenue", "CURRENCY"), Col("noi", "NOI", "CURRENCY"), Col("margin", "NOI margin", "PERCENT"),
            Col("noiVsBudget", "NOI vs budget", "CURRENCY"), Col("noiVsBudgetPercent", "NOI vs budget %", "PERCENT"),
        ], rows, TotalRows: rows.Count);
        return new Widget("property-noi", "TABLE", "Property NOI", 70, true, "Each margin is that property's NOI over its own revenue; the portfolio margin is total NOI over total revenue, not an average of these.", Table: table);
    }

    public static Widget AccountTable(FinanceResult r)
    {
        var rows = r.Accounts.Select(a => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["account"] = $"{a.AccountCode} {a.AccountName}", ["class"] = Class(a.NoiClassCode), ["actual"] = a.Actual, ["budget"] = a.Budget, ["variance"] = a.VsBudget.Amount,
            ["judgement"] = Judgement(a.VsBudget.Favorability),
        }).ToList();
        var table = new DataTableWidget("Account detail",
        [
            Col("account", "Account", "TEXT", false), Col("class", "Treatment", "TEXT", false), Col("actual", "Actual", "CURRENCY"), Col("budget", "Budget", "CURRENCY"), Col("variance", "Variance", "CURRENCY"),
            Col("judgement", "Against budget", "STATUS", false),
        ], rows, TotalRows: rows.Count);
        return new Widget("account-detail", "TABLE", "Account detail", 80, true, "Ledger accounts for the period, as mapped. Excluded accounts (capital) are not in NOI.", Table: table);
    }

    private static string Class(string noiClass) => noiClass switch
    {
        NoiClasses.Revenue => "Revenue",
        NoiClasses.ContraRevenue => "Concession",
        NoiClasses.OperatingExpense => "Operating expense",
        NoiClasses.Excluded => "Excluded from NOI",
        _ => "Not mapped",
    };

    public static Widget ReceivablesTable(ReceivablesResult ar)
    {
        var rows = ar.Buckets.Select(b => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["bucket"] = ReceivablesParameters.Label(b.Bucket), ["open"] = b.Value.Value, ["delinquent"] = ReceivablesParameters.DelinquentBuckets.Contains(b.Bucket) ? "Counts as delinquent" : "",
        }).ToList();
        var table = new DataTableWidget("Receivables by age",
        [
            Col("bucket", "Age", "TEXT", false), Col("open", "Open balance", "CURRENCY"), Col("delinquent", "Delinquency", "STATUS", false),
        ], rows, TotalRows: rows.Count);
        table = TableTotals.WithSums(table, "open");
        var when = ar.SnapshotDate is { } d ? $"Snapshot of {d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}. " : "";
        return new Widget("receivables-aging", "TABLE", "Receivables by age", 90, true, when + "Balances only; no resident is named. Delinquent is 31 or more days past due, over the whole open balance.", Table: table);
    }

    // ---- The dashboard ----------------------------------------------------------------------------------------------------------------------------------------------

    public static DashboardData Build(FinanceResult r, ReceivablesResult ar, ScopeContext scope, CashApplicationResult? cash = null)
    {
        var singleProperty = scope.PropertyIds is { Length: > 0 };
        var cards = Cards(r, ar);
        var widgets = new List<Widget>
        {
            new("finance-kpis", "KPI_STRIP", "Financial scorecard", 10, true, "Operating revenue, expenses and NOI for the period, each against the approved budget.", Kpis: cards),
            new("finance-basis", "NARRATIVE", "Basis and briefing", 20, true, Text: Briefing(r) + " " + BasisText(r)),
        };
        if (NoiTrend(r) is { } trend) widgets.Add(new Widget("finance-trend", "LINE", "Net operating income by month", 30, true, trend.Description, Chart: trend));
        if (BridgeTable(r) is { } bridge) widgets.Add(bridge);
        widgets.Add(PnlTable(r));
        if (PropertyRanking(r, singleProperty) is { } ranking) widgets.Add(ranking);
        widgets.Add(PropertyTable(r));
        widgets.Add(AccountTable(r));
        widgets.Add(ReceivablesTable(ar));
        widgets.AddRange(FinanceCharts.All(r, cash, singleProperty));
        var title = scope.PropertyName ?? "Finance";
        var subtitle = $"{r.PropertiesWithData} of {r.PropertiesInScope} {(r.PropertiesInScope == 1 ? "property" : "properties")} with ledger lines, {MonthName(r.Period.FromMonth)} to {MonthName(r.Period.ToMonth)}";
        return new DashboardData("FINANCE", "P03", title, scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), subtitle,
            ["regionId", "marketId", "campusId", "propertyId", "asOfDate", "fromDate", "toDate"], LastUpdatedText: $"Data as of {r.AsOf.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}");
    }
}

public interface IFinanceDashboardService
{
    Task<DashboardResult> FinanceAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, ScopeContext scope, CancellationToken ct);
}

/// <summary>Composes the finance and receivables results into the finance dashboard. It adds no calculation and no data access of its own, so scope is enforced where the finance store enforces it.</summary>
public sealed class FinanceDashboardService(IFinanceService finance, ICashApplicationService? cash = null) : IFinanceDashboardService
{
    public async Task<DashboardResult> FinanceAsync(long userKey, DateOnly asOf, FinancePeriod period, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        var result = await finance.FinanceAsync(userKey, asOf, period, filter, ct);
        var receivables = await finance.ReceivablesAsync(userKey, asOf, filter, ct);
        var named = filter.PropertyId is not null && result.Properties.Count == 1 ? scope with { PropertyName = result.Properties[0].Property.PropertyName } : scope;
        var applied = cash is null ? null : await cash.CashAsync(userKey, asOf, period, filter, ct);
        var data = FinanceDashboardBuilder.Build(result, receivables, named, applied);
        return new DashboardResult(data, DashboardService.Merge([result.Quality, receivables.Quality]), result.Actual.HasRows, result.PropertiesInScope);
    }
}
