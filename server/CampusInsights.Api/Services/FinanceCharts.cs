using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>
/// Further views of one finance result (industry expansion V1): no query and no new measure, only the calculator's figures arranged. A view that compares properties is left
/// out when fewer than two have a value, and a missing value stays a gap.
/// </summary>
public static class FinanceCharts
{
    /// <summary>Starting value, untuned: a treemap stays readable to this many tiles; the smallest amounts are added together in the last one.</summary>
    public const int TreemapTiles = 40;

    private static double? D(decimal? v) => v is null ? null : (double)v.Value;

    private static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static string Route(Guid propertyId) => FinanceDashboardBuilder.PropertyRoutePrefix + propertyId.ToString("D");

    private static Widget Chart(string key, int priority, ChartWidget chart) => new(key, chart.WidgetType, chart.Title, priority, true, chart.Description, Chart: chart);

    public static Widget? RevenueByMonth(FinanceResult r)
    {
        if (!r.Actual.HasRows) return null;
        var series = new ChartSeries("net-revenue", "Net revenue", "CURRENCY", r.Months.Select(m => new ChartPoint(Day(m.MonthStart), D(m.Revenue))).ToList());
        return Chart("finance-revenue-month", 31, new ChartWidget("BAR", "Net revenue by month", [series], "Operating revenue net of concessions. A month without ledger lines has no bar.",
            "Month", "Net revenue", "No ledger months in this period.", MetricCode: MetricRegistry.OperatingRevenue));
    }

    public static Widget? CashByMonth(CashApplicationResult cash)
    {
        if (cash.Total.Entries == 0) return null;
        ChartSeries Series(string id, string name, Func<CashTotals, decimal> part) => new(id, name, "CURRENCY",
            cash.Months.Select(m => new ChartPoint(Day(m.MonthStart), m.Totals.Entries == 0 ? null : (double)part(m.Totals))).ToList());
        return Chart("finance-cash", 32, new ChartWidget("STACKED_BAR", "Cash applied by month",
            [Series("cash-net", "Net received", t => t.NetReceived), Series("cash-reversed", "Reversed", t => t.Reversals)],
            "Each column is that month's receipts: the part that stayed and the part later reversed. Synthetic ledger; adjustments are not included.",
            "Month", "Receipts", "No cash was applied in this period."));
    }

    public static Widget? NoiAgainstBudget(FinanceResult r)
    {
        var points = r.Properties.Where(p => p.NoiVsBudget.Amount is not null).OrderBy(p => p.NoiVsBudget.Amount)
            .Select(p => new ChartPoint(p.Property.PropertyName, D(p.NoiVsBudget.Amount), Route: Route(p.Property.PropertyId))).ToList();
        if (points.Count < 2) return null;
        return Chart("finance-noi-vs-budget", 61, new ChartWidget("DIVERGING", "NOI against budget by property", [new ChartSeries("noi-vs-budget", "Actual less budget", "CURRENCY", points)],
            "Behind budget to one side, ahead to the other. A property with no budget is not shown.", "Property", "NOI less budget"));
    }

    public static Widget? MarginStrip(FinanceResult r)
    {
        var points = r.Properties.Where(p => p.NoiMargin.Value is not null)
            .Select(p => new ChartPoint(p.Property.PropertyName, D(p.NoiMargin.Value), Route: Route(p.Property.PropertyId))).ToList();
        if (points.Count < 2) return null;
        return Chart("finance-margin-strip", 62, new ChartWidget("STRIP", "NOI margin across properties", [new ChartSeries("noi-margin", "NOI margin", "PERCENT", points)],
            "Every property on one line, each margin over its own revenue.", "NOI margin", MetricCode: MetricRegistry.NoiMargin));
    }

    /// <summary>A ranking, so that it can also be read as tiles grouped by region. No region rate is worked out.</summary>
    public static Widget? MarginTiles(FinanceResult r)
    {
        var items = r.Properties.Where(p => p.NoiMargin.Value is not null).OrderByDescending(p => p.NoiMargin.Value).ThenBy(p => p.Property.PropertyCode, StringComparer.Ordinal)
            .Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
            {
                ["label"] = p.Property.PropertyName, ["value"] = p.NoiMargin.Value, ["unit"] = "PERCENT", ["note"] = "NOI margin", ["route"] = Route(p.Property.PropertyId),
                ["propertyId"] = p.Property.PropertyId,
            }).ToList();
        return items.Count < 2 ? null : new Widget("finance-margin-map", "RANKING", "NOI margin by property and region", 63, true,
            "Highest margin first. The tile view groups properties by region; it shows each property's own margin, not a region's.", Items: items);
    }

    private static List<(FinanceProperty Property, AccountRow Account)> ByAccount(FinanceResult r, string noiClass) =>
        (r.PropertyAccounts ?? []).SelectMany(p => p.Accounts.Where(a => a.NoiClassCode == noiClass && a.Actual > 0m).Select(a => (p.Property, Account: a))).ToList();

    public static Widget? RevenueMix(FinanceResult r)
    {
        var cells = ByAccount(r, NoiClasses.Revenue);
        var properties = cells.GroupBy(c => c.Property).OrderByDescending(g => g.Sum(c => c.Account.Actual)).Select(g => g.Key).ToList();
        if (properties.Count < 2) return null;
        var series = cells.GroupBy(c => (c.Account.AccountCode, c.Account.AccountName)).OrderBy(g => g.Key.AccountCode, StringComparer.Ordinal)
            .Select(g => new ChartSeries("revenue-" + g.Key.AccountCode, g.Key.AccountName, "CURRENCY", properties
                .Select(p => new ChartPoint(p.PropertyName, g.Where(c => c.Property == p).Select(c => (double?)(double)c.Account.Actual).SingleOrDefault())).ToList()))
            .ToList();
        return Chart("finance-revenue-mix", 64, new ChartWidget("MARIMEKKO", "Revenue size and mix by property", series,
            "A column's width is the property's revenue; its parts are the accounts. Concessions are not a part, so this is revenue before them.", "Property", "Share of revenue"));
    }

    public static Widget? ExpenseMap(FinanceResult r)
    {
        var cells = ByAccount(r, NoiClasses.OperatingExpense).OrderByDescending(c => c.Account.Actual).ThenBy(c => c.Property.PropertyCode, StringComparer.Ordinal)
            .ThenBy(c => c.Account.AccountCode, StringComparer.Ordinal).ToList();
        if (cells.Count < 3) return null;
        var shown = cells.Count > TreemapTiles ? TreemapTiles - 1 : cells.Count;
        var points = cells.Take(shown).Select(c => new ChartPoint($"{c.Account.AccountName}, {c.Property.PropertyName}", (double)c.Account.Actual)).ToList();
        if (shown < cells.Count) points.Add(new ChartPoint($"{cells.Count - shown} smaller amounts", (double)cells.Skip(shown).Sum(c => c.Account.Actual)));
        return Chart("finance-expense-map", 81, new ChartWidget("TREEMAP", "Expense by account and property", [new ChartSeries("expense", "Operating expense", "CURRENCY", points)],
            "A tile is one account at one property; its area is the amount. Capital is excluded.", EmptyMessage: "No operating expense in this period."));
    }

    public static IEnumerable<Widget> All(FinanceResult r, CashApplicationResult? cash, bool singleProperty)
    {
        Widget?[] widgets =
        [
            RevenueByMonth(r), cash is null ? null : CashByMonth(cash), singleProperty ? null : NoiAgainstBudget(r), singleProperty ? null : MarginStrip(r),
            singleProperty ? null : MarginTiles(r), singleProperty ? null : RevenueMix(r), ExpenseMap(r),
        ];
        return widgets.OfType<Widget>();
    }
}
