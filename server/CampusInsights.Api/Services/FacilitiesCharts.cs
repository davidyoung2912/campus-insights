using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Further facilities views (industry expansion V1): spread and timing, from counts of orders and turns by whole days.</summary>
public static class FacilitiesCharts
{
    /// <summary>Starting values, untuned: the most bins a histogram draws, and the fewest turns a box needs.</summary>
    public const int Bins = 12;
    public const int BoxMinimum = 5;

    private static Widget Chart(string key, int priority, ChartWidget chart) => new(key, chart.WidgetType, chart.Title, priority, true, chart.Description, Chart: chart);

    /// <summary>The value a share of the way through the counted days, interpolated as PERCENTILE_CONT does.</summary>
    public static double Quantile(IReadOnlyList<(int Days, int Count)> counted, double share)
    {
        var sorted = counted.Where(x => x.Count > 0).OrderBy(x => x.Days).ToList();
        var position = share * (sorted.Sum(x => x.Count) - 1);
        var below = (int)Math.Floor(position);
        int At(int index)
        {
            var seen = 0;
            foreach (var x in sorted) if (index < (seen += x.Count)) return x.Days;
            return sorted[^1].Days;
        }
        var low = At(below);
        return low + (At((int)Math.Ceiling(position)) - low) * (position - below);
    }

    public static Widget? DaysToComplete(WorkShapes shapes)
    {
        if (shapes.Completions.Count == 0) return null;
        var width = Math.Max(1, (shapes.Completions.Max(r => r.Days) + Bins) / Bins);
        var points = Enumerable.Range(0, shapes.Completions.Max(r => r.Days) / width + 1).Select(i => new ChartPoint(
            width == 1 ? i.ToString(CultureInfo.InvariantCulture) : $"{i * width} to {i * width + width - 1}", shapes.Completions.Where(r => r.Days / width == i).Sum(r => r.Orders))).ToList();
        return Chart("work-days-spread", 45, new ChartWidget("HISTOGRAM", "Days to complete a work order", [new ChartSeries("orders", "Work orders", "COUNT", points)],
            "Work orders completed in the period, by days from opened to completed.", "Days", "Work orders"));
    }

    public static Widget? VendorDays(WorkShapes shapes)
    {
        var points = shapes.Completions.Where(r => r.VendorName is not null).GroupBy(r => r.VendorName!).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var counted = g.Select(r => (r.Days, r.Orders)).ToList();
            var orders = g.Sum(r => r.Orders);
            return new ChartPoint(g.Key, Quantile(counted, 0.5), $"{g.Key}: {orders} completed", Low: g.Min(r => r.Days), High: g.Max(r => r.Days));
        }).ToList();
        if (points.Count == 0) return null;
        return Chart("vendor-days-range", 46, new ChartWidget("RANGE", "Fastest, typical and slowest by vendor", [new ChartSeries("vendor-days", "Days", "DAYS", points)],
            "Days to complete for each vendor's completed orders in the period: the mark is the median. Orders with no vendor are not included.", "Vendor", "Days"));
    }

    public static Widget? TurnDays(WorkShapes shapes, IReadOnlyList<FacilitiesPropertyResult> properties)
    {
        var byProperty = shapes.Turns.ToLookup(r => r.PropertyId);
        var points = properties.OrderBy(p => p.Property.PropertyCode, StringComparer.Ordinal).Select(p =>
        {
            var counted = byProperty[p.Property.PropertyId].Select(r => (r.Days, r.Turns)).ToList();
            var turns = counted.Sum(x => x.Turns);
            return turns < BoxMinimum ? null : new ChartPoint(p.Property.PropertyName, Quantile(counted, 0.5), $"{p.Property.PropertyName}: {turns} turns",
                Low: counted.Min(x => x.Days), High: counted.Max(x => x.Days), Size: turns, Q1: Quantile(counted, 0.25), Q3: Quantile(counted, 0.75));
        }).OfType<ChartPoint>().ToList();
        if (points.Count == 0) return null;
        return Chart("turn-days-spread", 75, new ChartWidget("BOXPLOT", "Turn days by property", [new ChartSeries("turn-days", "Days", "DAYS", points)],
            "Units made ready in the period, by days from turn start to ready. A property with fewer than five is left out.", "Property", "Days"));
    }

    public static Widget? OpenedByMonth(WorkShapes shapes)
    {
        if (shapes.Opened.Count == 0) return null;
        var months = shapes.Opened.Select(r => r.MonthStart).Distinct().Order().ToList();
        var series = shapes.Opened.GroupBy(r => r.CategoryCode).OrderByDescending(g => g.Sum(r => r.Orders)).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new ChartSeries("opened-" + g.Key.ToLowerInvariant(), ReviewCatalog.Words(g.Key), "COUNT",
                months.Select(m => new ChartPoint(m.ToString("MMM yy", CultureInfo.InvariantCulture), g.Where(r => r.MonthStart == m).Sum(r => r.Orders))).ToList())).ToList();
        return Chart("work-opened-heat", 47, new ChartWidget("HEATMAP", "Work orders opened by month and kind", series,
            "The twelve months to the as-of date. The first and last months may be part months."));
    }

    public static IEnumerable<Widget> All(FacilitiesResult r)
    {
        if (r.Shapes is not { } shapes) return [];
        Widget?[] widgets = [DaysToComplete(shapes), VendorDays(shapes), OpenedByMonth(shapes), TurnDays(shapes, r.Properties)];
        return widgets.OfType<Widget>();
    }
}
