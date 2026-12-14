using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>
/// Turns an expense and vendor result into the procurement <see cref="DashboardData"/>. Framework-free and pure, so it is tested without a database. It never calculates a metric: every number is a
/// calculator result, shown or arranged. A figure without a value stays null with its reason.
/// </summary>
public static class ProcurementDashboardBuilder
{
    private static string Money(decimal v) => (v < 0 ? "-" : "") + "$" + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture);

    private static string Percent(decimal v) => (v * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Date(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    private static KpiCard Card(string key, MetricValue v, MetricStatus status, string? subtitle, string? severity = null) =>
        new(key, MetricRegistry.Get(v.MetricCode).Name, FinanceDashboardBuilder.Metric(v, status), v.HasValue ? subtitle : "No value for this scope and period", severity);

    public static IReadOnlyList<KpiCard> Cards(ProcurementResult r)
    {
        var m = r.Metrics;
        return
        [
            Card("vendor-concentration", m.Concentration, r.Status, $"Top {ExpenseParameters.TopVendorCount} of {r.Vendors.Count:N0} vendors; {Money(r.VendorSpend)} total work-order spend"),
            Card("vendor-sla", m.VendorSla, r.Status, m.VendorSla is { Numerator: { } ok, Denominator: { } all } ? $"{ok:N0} of {all:N0} vendor work orders within target" : null),
            Card("utility-cost", m.UtilityCost, r.Status, $"{Money(r.UtilityActual)} utilities over {r.ClosedMonths:N0} closed months"),
            Card("controllable-variance", m.ControllableVariance, r.Status, $"{Money(r.ControllableActual)} actual against {Money(r.ControllableBudget)} budget",
                m.ControllableVariance.Value is > 0m ? "WARNING" : null),
            .. m.CommitmentExposure is { } exposure ? new[] { Card("commitment-exposure", exposure, r.Status, "This year's invoices plus orders not yet invoiced") } : [],
        ];
    }

    public static string Briefing(ProcurementResult r)
    {
        if (r.PropertiesWithData == 0) return "There is no vendor work or closed-month expense for this scope and period.";
        var m = r.Metrics;
        var text = m.Concentration.Value is { } c ? $"{Percent(c)} of {Money(r.VendorSpend)} work-order spend sits with the top {ExpenseParameters.TopVendorCount} vendors." : "No vendor completed work in the period.";
        text += m.VendorSla.Value is { } sla ? $" {Percent(sla)} of vendor work met its target." : "";
        text += m.ControllableVariance.Value is { } v ? $" Controllable expense is {Percent(Math.Abs(v))} {(v > 0m ? "over" : "under")} budget for the closed months." : " There is no controllable budget variance for the period.";
        return text;
    }

    public static string Basis(ProcurementResult r) =>
        $"Vendor work is completed between {Date(r.From)} and {Date(r.To)}; expenses are the closed or restated months in the same period. {ExpenseParameters.VendorBasis} The data is synthetic.";

    public static Widget VendorTable(ProcurementResult r)
    {
        var rows = r.Vendors.Take(ExpenseParameters.VendorLimit).Select(v => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["vendor"] = v.VendorName, ["category"] = v.VendorCategoryCode, ["spend"] = v.Spend, ["share"] = v.Share.Value, ["completed"] = v.Completed, ["sla"] = v.SlaCompliance.Value,
        }).ToList();
        var table = new DataTableWidget("Vendors by work-order spend",
        [
            Col("vendor", "Vendor", "TEXT", false), Col("category", "Category", "TEXT", false), Col("spend", "Spend", "CURRENCY"), Col("share", "Share of spend", "PERCENT"),
            Col("completed", "Completed", "COUNT"), Col("sla", "Within target", "PERCENT"),
        ], rows, TotalRows: r.Vendors.Count);
        table = TableTotals.WithSums(table, "spend", "completed");
        table = TableTotals.WithMetrics(table, ("sla", MetricRegistry.VendorSlaCompliance));
        return new Widget("vendor-spend", "TABLE", "Vendors by work-order spend", 30, true, "Spend is the actual cost of completed work orders. Each share is a ratio of the vendor's spend to all vendor spend.", Table: table);
    }

    /// <summary>Work-order spend by vendor as bars (the chart offers treemap and donut views too). Only vendors with spend appear; the table lists the rest.</summary>
    public static Widget? VendorSpendChart(ProcurementResult r)
    {
        var points = r.Vendors.Where(v => v.Spend > 0m).Take(ExpenseParameters.VendorLimit).Select(v => new ChartPoint(v.VendorName, (double)v.Spend, v.VendorName)).ToList();
        if (points.Count < 2) return null;
        var chart = new ChartWidget("BAR", "Work-order spend by vendor", [new ChartSeries("vendor-spend", "Spend", "CURRENCY", points)],
            "Actual cost of completed work orders for each vendor, largest first. Switch the view to see each vendor's share of the whole.");
        return new Widget("vendor-spend-chart", "BAR", "Work-order spend by vendor", 25, true, chart.Description, Chart: chart);
    }

    /// <summary>
    /// Phase 27 C8f: each vendor as one dot, cost per completed work order across and the share finished within target up. A vendor with too few completed work orders has no dot. It carries
    /// EXP-010 so the measure page, Winston, findings and next steps attach to it. Work orders differ in size and trade, and the description says so.
    /// </summary>
    public static Widget? VendorScatter(ProcurementResult r)
    {
        var shown = r.Vendors.Where(v => v.Completed >= VendorValueDefaults.MinimumCompleted && v.Spend > 0m && v.SlaCompliance.HasValue).ToList();
        if (shown.Count < 3) return null;
        var left = r.Vendors.Count(v => v.Completed > 0) - shown.Count;
        var small = left > 0 ? $" {left} {(left == 1 ? "vendor with" : "vendors with")} fewer than {VendorValueDefaults.MinimumCompleted} completed work orders {(left == 1 ? "is" : "are")} not drawn." : "";
        var points = shown.Select(v => new ChartPoint((double)(v.Spend / v.Completed), (double)v.SlaCompliance.Value!.Value, v.VendorName)).ToList();
        var title = "Cost per work order against on time, by vendor";
        var chart = new ChartWidget("SCATTER", title, [new ChartSeries("vendor-value", "Vendors", "PERCENT", points, "CURRENCY")],
            "Each dot is a vendor: actual cost per completed work order across, share finished within target up. " + VendorValueDefaults.Basis + small, "Cost per work order", "Within target", null, null, MetricRegistry.VendorSlaCompliance);
        return new Widget("vendor-scatter", "SCATTER", title, 27, true, chart.Description, Chart: chart);
    }

    public static Widget PropertyTable(ProcurementResult r)
    {
        var rows = r.Properties.OrderBy(p => p.Property.PropertyName, StringComparer.Ordinal).Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["property"] = p.Property.PropertyName, ["actual"] = p.HasData ? p.ControllableActual : null, ["budget"] = p.HasData ? p.ControllableBudget : null,
            ["variance"] = p.ControllableVariance.Value, ["utility"] = p.UtilityCost.Value,
        }).ToList();
        var table = new DataTableWidget("Property expenses",
        [
            Col("property", "Property", "TEXT", false), Col("actual", "Controllable actual", "CURRENCY"), Col("budget", "Controllable budget", "CURRENCY"),
            Col("variance", "Variance", "PERCENT"), Col("utility", "Utilities per bed-month", "CURRENCY"),
        ], rows, TotalRows: rows.Count);
        return new Widget("property-expenses", "TABLE", "Property expenses", 40, true, "Each rate is that property's own; the portfolio rate is a ratio of sums, not an average of these. A blank means no closed-month data.", Table: table);
    }

    public static DashboardData Build(ProcurementResult r, ScopeContext scope)
    {
        var cards = Cards(r);
        var widgets = new List<Widget>
        {
            new("procurement-kpis", "KPI_STRIP", "Procurement scorecard", 10, true, "Vendor spend concentration and SLA, utility cost and controllable expense variance.", Kpis: cards),
            new("procurement-basis", "NARRATIVE", "Briefing and basis", 20, true, Text: Briefing(r) + " " + Basis(r)),
            VendorTable(r), PropertyTable(r),
        };
        if (VendorSpendChart(r) is { } spendChart) widgets.Add(spendChart);
        if (VendorScatter(r) is { } vendorScatter) widgets.Add(vendorScatter);
        var title = scope.PropertyName ?? "Procurement";
        var subtitle = $"{r.PropertiesWithData} of {r.PropertiesInScope} {(r.PropertiesInScope == 1 ? "property" : "properties")} with vendor work or closed-month expense, {Date(r.From)} to {Date(r.To)}";
        return new DashboardData("PROCUREMENT", "P12", title, scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), subtitle,
            ["regionId", "marketId", "campusId", "propertyId", "asOfDate", "fromDate", "toDate"], LastUpdatedText: $"Data as of {Date(r.AsOf)}");
    }
}

public interface IProcurementDashboardService
{
    Task<DashboardResult> ProcurementAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct);
}

/// <summary>Composes the expense and vendor result into the procurement dashboard. It adds no calculation and no data access of its own, so scope is enforced where the store enforces it.</summary>
public sealed class ProcurementDashboardService(IExpenseService expenses) : IProcurementDashboardService
{
    public async Task<DashboardResult> ProcurementAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        var result = await expenses.AnalyseAsync(userKey, asOf, from, to, filter, ct);
        var named = filter.PropertyId is not null && result.Properties.Count == 1 ? scope with { PropertyName = result.Properties[0].Property.PropertyName } : scope;
        return new DashboardResult(ProcurementDashboardBuilder.Build(result, named), result.Quality, result.PropertiesWithData > 0, result.PropertiesInScope);
    }
}
