using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

public sealed record BenchmarkMeasure(string Code, string Label, string Permission);

/// <summary>
/// The benchmark workbench (V5d, docs/industry-expansion-v5-plan.md): every property in scope on one governed measure. A region's or the portfolio's value is the ratio of the
/// sums, never an average of property ratios, and a month with nothing to divide by is a gap.
/// </summary>
public static class BenchmarkReviews
{
    public const string Code = "benchmarks";
    public const string PhysicalOccupancy = "PHYSICAL_OCCUPANCY";
    public const string LeasedOccupancy = "LEASED_OCCUPANCY";
    public const string NoiMargin = "NOI_MARGIN";

    public static readonly IReadOnlyList<BenchmarkMeasure> Measures =
    [
        new(PhysicalOccupancy, "Physical occupancy", "PORTFOLIO.READ"),
        new(LeasedOccupancy, "Leased occupancy", "PORTFOLIO.READ"),
        new(NoiMargin, "NOI margin", "FINANCE.READ"),
    ];

    /// <summary>The months the rank chart follows.</summary>
    private const int RankMonths = 6;

    public static decimal? Value(IEnumerable<BenchmarkRow> rows)
    {
        var all = rows.ToList();
        return all.Count == 0 ? null : GrowthReviews.Ratio(all.Sum(r => r.Numerator), all.Sum(r => r.Denominator), 4);
    }

    /// <summary>1 is the highest value. Ties are settled by property code, so a rank never moves on its own.</summary>
    public static IReadOnlyDictionary<string, int> Ranks(IEnumerable<BenchmarkRow> month) =>
        month.GroupBy(r => r.PropertyCode).Select(g => (Code: g.Key, Value: Value(g))).Where(x => x.Value is not null)
            .OrderByDescending(x => x.Value).ThenBy(x => x.Code, StringComparer.Ordinal).Select((x, i) => (x.Code, Rank: i + 1)).ToDictionary(x => x.Code, x => x.Rank, StringComparer.Ordinal);

    public static BuiltReview Benchmark(ReviewPage page, IReadOnlyList<BenchmarkRow> rows, BenchmarkMeasure measure, IReadOnlyList<BenchmarkMeasure> offered, string? selectedProperty)
    {
        var months = rows.Select(r => r.MonthStart).Distinct().Order().ToList();
        DateOnly? latest = months.Count == 0 ? null : months[^1];
        var now = rows.Where(r => r.MonthStart == latest).ToList();
        var before = rows.Where(r => latest is { } l && r.MonthStart == l.AddMonths(-12)).ToList();
        var names = rows.GroupBy(r => r.PropertyCode).ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        var values = names.Keys.Select(code => (Code: code, Now: Value(now.Where(r => r.PropertyCode == code)), Before: Value(before.Where(r => r.PropertyCode == code))))
            .Where(v => v.Now is not null).OrderByDescending(v => v.Now).ThenBy(v => v.Code, StringComparer.Ordinal).ToList();
        var ranks = Ranks(now);
        string Month(DateOnly m) => m.ToString("MMM yy", CultureInfo.InvariantCulture);

        var when = latest is { } at ? Month(at) : null;
        page.Figure("portfolio", "All properties shown", "PERCENT", Value(now), when);
        page.Figure("highest", "Highest", "PERCENT", values.Count == 0 ? null : values[0].Now, values.Count == 0 ? null : names[values[0].Code].PropertyName);
        page.Figure("lowest", "Lowest", "PERCENT", values.Count == 0 ? null : values[^1].Now, values.Count == 0 ? null : names[values[^1].Code].PropertyName);
        page.Figure("properties", "Properties with a value", "COUNT", values.Count);

        page.Shape("STRIP", $"{measure.Label} across properties", "No value this month.", "PERCENT",
            values.Select(v => new ChartPoint(names[v.Code].PropertyName, (double)v.Now!.Value, Group: names[v.Code].PropertyName == selectedProperty ? "SELECTED" : null)));

        var ranked = months.TakeLast(RankMonths).ToDictionary(m => m, m => Ranks(rows.Where(r => r.MonthStart == m)));
        page.Chart("BUMP", $"Rank by {measure.Label.ToLowerInvariant()}, month by month", "No months to rank.",
            [.. values.Select(v => ReviewPage.Series(v.Code, names[v.Code].PropertyName, "COUNT",
                ranked.OrderBy(r => r.Key).Select(r => (Month(r.Key), r.Value.TryGetValue(v.Code, out var rank) ? (decimal?)rank : null))))]);

        var regions = rows.Select(r => r.RegionName).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("MULTIPLES", "By region, month by month", "Not enough months or regions.",
            [.. regions.Select(region => ReviewPage.Series(region, region, "PERCENT",
                months.Select(m => (Month(m), Value(rows.Where(r => r.RegionName == region && r.MonthStart == m))))))]);

        var compared = values.Where(v => v.Before is not null).ToList();
        page.Chart("DUMBBELL", "Now against a year earlier", "No value a year earlier.",
            [.. compared.Count == 0 ? [] : new[]
            {
                ReviewPage.Series("before", "A year earlier", "PERCENT", compared.Select(v => (names[v.Code].PropertyName, v.Before))),
                ReviewPage.Series("now", "Latest", "PERCENT", compared.Select(v => (names[v.Code].PropertyName, v.Now))),
            }]);

        page.List("properties", "Properties, highest first", [("Property", "TEXT"), ("Region", "TEXT"), ("Rank", "COUNT"), ("Latest", "PERCENT"), ("A year earlier", "PERCENT"), ("Change", "PERCENT")],
            values.Select(v => new ReviewLine(v.Code, [names[v.Code].PropertyName, names[v.Code].RegionName, ranks[v.Code], v.Now, v.Before, v.Now - v.Before], names[v.Code].PropertyName)),
            "No property has a value.");

        var basis = measure.Code == NoiMargin
            ? "Net operating income over net operating revenue, complete months only. A region or the whole is the ratio of the sums."
            : "Beds over rentable beds at each month's last snapshot, up to the as-of date. A region or the whole is the ratio of the sums.";
        var built = page.Build(basis);
        return built with { Data = built.Data with { Picker = new ReviewPicker("measure", "Measure", measure.Code, offered.Select(m => new ReviewOption(m.Code, m.Label)).ToList()) } };
    }
}
