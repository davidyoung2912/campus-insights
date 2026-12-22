using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Further occupancy views (industry expansion V1). Pure: each figure is a calculator result, or what is left of one whole after it.</summary>
public static class OccupancyCharts
{
    private static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>Vacant share by property over time. Occupancy itself sits near the top of its scale and would draw as flat.</summary>
    public static Widget? VacancyByProperty(OccupancyTrendResult? trend, IReadOnlyList<PropertyOccupancy> properties)
    {
        var byId = (trend?.Properties ?? []).ToDictionary(p => p.PropertyId);
        var dates = (trend?.Points ?? []).Select(p => p.SnapshotDate).Order().ToList();
        var shown = properties.Where(p => byId.ContainsKey(p.PropertyId)).OrderBy(p => p.PropertyCode, StringComparer.Ordinal).ToList();
        if (shown.Count < 8 || dates.Count < 2) return null;
        var series = shown.Select(p =>
        {
            var own = byId[p.PropertyId].Points.ToDictionary(x => x.SnapshotDate, x => x.Metrics.PhysicalOccupancy.Value);
            return new ChartSeries("vacancy-" + p.PropertyCode, p.PropertyName, "PERCENT",
                dates.Select(d => new ChartPoint(Day(d), own.TryGetValue(d, out var v) && v is { } occupied ? (double)Math.Max(0m, 1m - occupied) : null)).ToList());
        }).ToList();
        var chart = new ChartWidget("HORIZON", "Vacancy by property over time", series,
            "The share of rentable beds with no resident at each month-end snapshot; darker is emptier. All properties share one scale.", "Snapshot date", "Vacant");
        return new Widget("vacancy-horizon", "HORIZON", chart.Title, 22, true, chart.Description, Chart: chart);
    }

    public static Widget? OccupiedOfHundred(OccupancyResult occupancy)
    {
        if (occupancy.Metrics.PhysicalOccupancy.Value is not { } occupied) return null;
        var chart = new ChartWidget("WAFFLE", "Occupied beds out of 100", [new ChartSeries("occupied", "Occupied", "PERCENT", [new ChartPoint("Occupied", (double)occupied)])],
            "Of every 100 rentable beds in scope, those with a resident at the latest snapshot.", MetricCode: MetricRegistry.PhysicalOccupancy);
        return new Widget("occupied-waffle", "WAFFLE", chart.Title, 45, true, chart.Description, Chart: chart);
    }

    /// <summary>A ranking, so that it can also be read as tiles grouped by region. No region rate is worked out.</summary>
    public static Widget? RenewalTiles(RenewalResult? renewals)
    {
        var shown = (renewals?.Properties ?? []).Where(p => p.ConversionRate.Value is not null)
            .OrderByDescending(p => p.ConversionRate.Value).ThenBy(p => p.Property.PropertyCode, StringComparer.Ordinal).ToList();
        if (shown.Count < 2) return null;
        var items = shown.Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["label"] = p.Property.PropertyName, ["value"] = p.ConversionRate.Value, ["unit"] = "PERCENT", ["note"] = p.IsMature ? "Renewal rate" : "Renewal rate so far, cohort still open",
            ["route"] = DashboardBuilder.PropertyRoutePrefix + p.Property.PropertyId.ToString("D"), ["propertyId"] = p.Property.PropertyId,
        }).ToList();
        return new Widget("renewal-map", "RANKING", "Renewal rate by property and region", 28, true,
            "Each property's latest renewal cohort at the as-of date; the academic year and term filters do not apply. The tile view groups properties by region.", Items: items);
    }
}
