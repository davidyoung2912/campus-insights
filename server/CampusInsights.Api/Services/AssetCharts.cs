using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Further views of the asset figures (industry expansion V1). Pure: every number is already in the investment answer or the finance results.</summary>
public static class AssetCharts
{
    private static Widget Chart(string key, int priority, ChartWidget chart) => new(key, chart.WidgetType, chart.Title, priority, true, chart.Description, Chart: chart);

    private static string Route(Guid propertyId) => FinanceDashboardBuilder.PropertyRoutePrefix + propertyId.ToString("D");

    private static string Date(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    /// <summary>Each property's value at the two latest valuation dates anyone in scope has. A property without both is not shown.</summary>
    public static Widget? ValueChange(AssetInvestmentAnswer a)
    {
        var history = a.ValuationHistory ?? [];
        var dates = history.Select(v => v.ValuationDate).Distinct().OrderDescending().Take(2).Order().ToList();
        if (dates.Count < 2) return null;
        var values = history.GroupBy(v => (v.PropertyId, v.ValuationDate)).ToDictionary(g => g.Key, g => g.Last().ValueAmount);
        var both = a.Result.Properties.Where(p => dates.All(d => values.ContainsKey((p.Property.PropertyId, d)))).ToList();
        if (both.Count == 0) return null;
        var series = dates.Select((d, i) => new ChartSeries(i == 0 ? "value-earlier" : "value-later", Date(d), "CURRENCY",
            both.Select(p => new ChartPoint(p.Property.PropertyName, (double)values[(p.Property.PropertyId, d)], Route: Route(p.Property.PropertyId))).ToList())).ToList();
        return Chart("asset-value-change", 41, new ChartWidget("SLOPE", "Value at the last two valuations", series,
            "Synthetic value estimates, not appraisals.", "Valuation date", "Value estimate"));
    }

    /// <summary>Across is the cap rate, up is NOI growth, area is value. A property without all three is not shown.</summary>
    public static Widget? YieldGrowthSize(AssetInvestmentAnswer a, IReadOnlyDictionary<Guid, decimal> growth)
    {
        var points = a.Result.Properties.Where(p => p.CapRate.Value is not null && p.Value is not null && growth.ContainsKey(p.Property.PropertyId))
            .Select(p => new ChartPoint((double)p.CapRate.Value!.Value, (double)growth[p.Property.PropertyId], p.Property.PropertyName, Route: Route(p.Property.PropertyId),
                Size: (double)p.Value!.Value)).ToList();
        if (points.Count < 2) return null;
        var missing = a.Result.Properties.Count - points.Count;
        var description = $"Cap rate over the twelve closed months to {a.Period.ToMonth.ToString("MMMM yyyy", CultureInfo.InvariantCulture)}, NOI growth on the same months a year earlier, "
            + "and value as the area." + (missing > 0 ? $" {missing} {(missing == 1 ? "property is" : "properties are")} not shown: no cap rate, value or full year to compare with." : "");
        return Chart("asset-yield-growth", 42, new ChartWidget("BUBBLE", "Yield, growth and size", [new ChartSeries("property", "NOI growth", "PERCENT", points, "PERCENT")],
            description, "Cap rate", "NOI growth"));
    }

    public static Widget? PlanProgress(AssetInvestmentAnswer a)
    {
        var points = a.Result.Properties.Where(p => p.MilestonesDue > 0)
            .Select(p => new ChartPoint(p.Property.PropertyName, p.MilestonesCompleted, Target: p.MilestonesDue, Route: Route(p.Property.PropertyId))).ToList();
        if (points.Count == 0) return null;
        return Chart("asset-plan-progress", 43, new ChartWidget("BULLET", "Asset plan progress", [new ChartSeries("milestones", "Milestones done", "COUNT", points)],
            "Milestones done against milestones due in the period.", "Property", "Milestones"));
    }
}
