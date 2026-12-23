using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>One method over the filters, period and comparison of a spec. Its rows, columns and lens are not read.</summary>
public sealed record MethodRequest(AnalysisSpec? Spec, string? Method, string? Measure = null, string? Field = null, string? By = null, string? Peers = null, string? Against = null,
    decimal? PaceShiftPoints = null, decimal? RentChangePercent = null, int? OfflineBeds = null);

/// <summary>A headline figure of a method. No value is UNAVAILABLE, never 0. <c>Signed</c> marks a difference.</summary>
public sealed record MethodFigure(string Label, decimal? Value, string Unit, bool Signed = false);
public sealed record MethodColumn(string Label, string Unit, bool Signed = false);
/// <summary>A row of a method's table; <c>Values</c> line up with its columns and <c>Note</c> is a word or two about the row. <c>Key</c> is the member's
/// public id, given where the row can go into a saved set of properties. <c>Unit</c> is given where a row's figures are not in its columns' unit.</summary>
public sealed record MethodRow(string Label, IReadOnlyList<decimal?> Values, string? Note = null, string? Key = null, string? Unit = null);
public sealed record MethodOutput(string Title, IReadOnlyList<MethodFigure> Figures, IReadOnlyList<ChartWidget> Charts, string RowHeading, IReadOnlyList<MethodColumn> Columns,
    IReadOnlyList<MethodRow> Rows, IReadOnlyList<string> Notes);

public static class MethodCodes
{
    public const string Compare = "COMPARE";
    public const string Bridge = "BRIDGE";
    public const string Contribution = "CONTRIBUTION";
    public const string Funnel = "FUNNEL";
    public const string Trend = "TREND";
    public const string Pace = "PACE";
    public const string Distribution = "DISTRIBUTION";
    public const string Relationship = "RELATIONSHIP";
    public const string Cohort = "COHORT";
    public const string WhatIf = "WHATIF";
    public const string Outlook = "OUTLOOK";
    public static readonly IReadOnlyList<string> All = [Compare, Bridge, Contribution, Funnel, Trend, Pace, Distribution, Relationship, Cohort, WhatIf, Outlook];
    /// <summary>Compare each member with those of its own property type, instead of with all.</summary>
    public const string PeersByType = "TYPE";
}

/// <summary>Starting values, untuned.</summary>
public static class MethodLimits
{
    /// <summary>Fewer than this is not a peer group, so it has no middle.</summary>
    public const int PeersMinimum = 3;
    public const int BridgeSteps = 8;
    public const int ChartItems = 30;
    public const decimal MainShare = 0.8m;
    /// <summary>A bridge difference smaller than this is rounding, not a residual.</summary>
    public const decimal Rounding = 0.000001m;
    public const int CohortPeriods = 6;
    public const int CohortPeriodDays = 30;
    public const int CohortHeadline = 3;
    public const int HistogramBins = 12;
    /// <summary>A member with fewer rows has no box, as the chart itself requires.</summary>
    public const int BoxMinimum = 5;
    public const int OutliersShown = 20;
    /// <summary>A box's whiskers reach this many interquartile ranges beyond the quartiles.</summary>
    public const decimal Whisker = 1.5m;
    public const decimal TailShare = 0.9m;
    public const int RelationshipPoints = 60;
    /// <summary>Fewer points than this give no correlation.</summary>
    public const int CorrelationMinimum = 5;
    /// <summary>Below the first size two figures show no clear pattern; from the second they move closely together.</summary>
    public const double WeakCorrelation = 0.3, StrongCorrelation = 0.7;
}

/// <summary>Turns shaped results into what each method shows. Every figure is worked out here; the client only draws.</summary>
public static class DataScopeMethods
{
    private static ChartPoint Point(string x, decimal? y, decimal? low = null, decimal? high = null) =>
        new(x, (double?)y, Low: (double?)low, High: (double?)high);

    private static ChartSeries Series(string id, string name, string unit, IEnumerable<ChartPoint> points) => new(id, name, unit, points.ToList());

    public static decimal? Median(IEnumerable<decimal?> values)
    {
        var v = values.Where(x => x is not null).Select(x => x!.Value).Order().ToList();
        if (v.Count == 0) return null;
        return v.Count % 2 == 1 ? v[v.Count / 2] : (v[v.Count / 2 - 1] + v[v.Count / 2]) / 2;
    }

    /// <summary>How one figure is spread across the rows behind it, over all and within each member.</summary>
    public static MethodOutput Distribution(MeasureDef m, DimensionDef field, IReadOnlyList<SpreadRow> rows)
    {
        static List<int> Sorted(IEnumerable<SpreadRow> set) => set.OrderBy(r => r.Value).SelectMany(r => Enumerable.Repeat(r.Value, (int)r.Count)).ToList();
        static decimal At(List<int> sorted, decimal share) => ScreeningReviews.Quantile(sorted, share);
        static decimal Mean(List<int> values) => (decimal)values.Sum(v => (long)v) / values.Count;

        var title = $"How {m.Label.ToLowerInvariant()} is spread, by {field.Label.ToLowerInvariant()}";
        List<MethodColumn> columns = [new("Rows", DataScopeRegistry.Count), new("Average", m.Unit), new("Median", m.Unit), new("9 in 10 within", m.Unit), new("Longest", m.Unit)];
        var all = Sorted(rows);
        if (all.Count == 0) return new(title, [], [], field.Label, columns, [], ["There is nothing with a value in this period."]);

        var members = rows.GroupBy(r => r.Key, StringComparer.Ordinal).Select(g => (g.Key, g.First().Label, Values: Sorted(g)))
            .OrderByDescending(x => At(x.Values, MethodLimits.TailShare)).ThenBy(x => x.Label, StringComparer.Ordinal).ToList();

        var min = all[0];
        var width = Math.Max(1, (all[^1] - min + MethodLimits.HistogramBins) / MethodLimits.HistogramBins);
        var bins = Enumerable.Range(0, (all[^1] - min) / width + 1).Select(i =>
        {
            var low = min + i * width;
            var label = width == 1 ? $"{low}" : $"{low} to {low + width - 1}";
            return Point(label, all.Count(v => v >= low && v < low + width));
        });
        var charts = new List<ChartWidget> { new("HISTOGRAM", $"{m.Label}: how many rows at each length", [Series("rows", "Rows", DataScopeRegistry.Count, bins)]) };

        var boxes = members.Where(x => x.Values.Count >= MethodLimits.BoxMinimum).Take(MethodLimits.ChartItems).Select(x =>
        {
            decimal q1 = At(x.Values, 0.25m), q3 = At(x.Values, 0.75m), reach = (q3 - q1) * MethodLimits.Whisker;
            var inside = x.Values.Where(v => v >= q1 - reach && v <= q3 + reach).ToList();
            var outliers = x.Values.Where(v => v < q1 - reach || v > q3 + reach).Distinct().OrderByDescending(v => v).Take(MethodLimits.OutliersShown)
                .Select(v => (double)v).ToList();
            return new ChartPoint(x.Label, (double)At(x.Values, 0.5m), Low: inside[0], High: inside[^1], Size: x.Values.Count, Q1: (double)q1, Q3: (double)q3, Outliers: outliers);
        }).ToList();
        if (boxes.Count > 0) charts.Add(new("BOXPLOT", title, [new("box", m.Label, m.Unit, boxes)]));

        var table = members.Select(x => new MethodRow(x.Label, [x.Values.Count, Mean(x.Values), At(x.Values, 0.5m), At(x.Values, MethodLimits.TailShare), x.Values[^1]])).ToList();
        List<MethodFigure> figures =
        [
            new("Rows", all.Count, DataScopeRegistry.Count), new("Average", Mean(all), m.Unit), new("Median", At(all, 0.5m), m.Unit),
            new("9 in 10 within", At(all, MethodLimits.TailShare), m.Unit),
        ];
        var notes = new List<string> { "The longest tails are listed first. An average can look fine while the tail is not." };
        if (members.Any(x => x.Values.Count < MethodLimits.BoxMinimum)) notes.Add($"A member with fewer than {MethodLimits.BoxMinimum} rows has no box.");
        return new(title, figures, charts, field.Label, columns, table, notes);
    }

    /// <summary>The last day of a month (<c>2026-03</c>) or quarter (<c>2026-Q1</c>) a cohort is named by.</summary>
    public static DateOnly CohortEnd(string key)
    {
        var year = int.Parse(key.AsSpan(0, 4), CultureInfo.InvariantCulture);
        var month = key[5] == 'Q' ? (key[6] - '0') * 3 : int.Parse(key.AsSpan(5, 2), CultureInfo.InvariantCulture);
        return new(year, month, DateTime.DaysInMonth(year, month));
    }

    /// <summary>
    /// Each start period's share that reached a stage within 1 to 6 months. A share is blank until everyone in the cohort has had that long, so a recent cohort
    /// is never read as a weak one. <paramref name="rows"/> hold the days to the stage, -1 where it has not been reached.
    /// </summary>
    public static MethodOutput Cohorts(MeasureDef stage, DimensionDef period, IReadOnlyList<SpreadRow> rows, DateOnly asOf)
    {
        var title = $"{stage.Label} within months of first inquiry, by inquiry {period.Label.ToLowerInvariant()}";
        var within = Enumerable.Range(1, MethodLimits.CohortPeriods).Select(k => $"Within {k} {(k == 1 ? "month" : "months")}").ToList();
        List<MethodColumn> columns = [new("Prospects", DataScopeRegistry.Count), .. within.Select(w => new MethodColumn(w, DataScopeRegistry.Percent))];

        var cohorts = rows.GroupBy(r => r.Key, StringComparer.Ordinal).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var total = g.Sum(r => r.Count);
            var end = CohortEnd(g.Key);
            var reached = Enumerable.Range(1, MethodLimits.CohortPeriods).Select(k =>
                end.AddDays(k * MethodLimits.CohortPeriodDays) > asOf ? (long?)null : g.Where(r => r.Value >= 0 && r.Value <= k * MethodLimits.CohortPeriodDays).Sum(r => r.Count)).ToList();
            return (g.First().Label, Total: total, Reached: reached);
        }).ToList();

        static decimal? Share(long? part, long total) => part is null || total == 0 ? null : (decimal)part.Value / total;
        var table = cohorts.Select(c => new MethodRow(c.Label, [c.Total, .. c.Reached.Select(r => Share(r, c.Total))])).ToList();
        var seen = cohorts.Where(c => c.Reached[MethodLimits.CohortHeadline - 1] is not null).ToList();
        List<MethodFigure> figures =
        [
            new("Prospects", cohorts.Sum(c => c.Total), DataScopeRegistry.Count),
            new($"{within[MethodLimits.CohortHeadline - 1]}, cohorts seen that long", Share(seen.Count == 0 ? null : seen.Sum(c => c.Reached[MethodLimits.CohortHeadline - 1]), seen.Sum(c => c.Total)), DataScopeRegistry.Percent),
        ];
        var charts = cohorts.Count == 0 ? [] : new List<ChartWidget>
        {
            new("HEATMAP", title, [.. table.Select((r, i) => Series($"c{i}", r.Label, DataScopeRegistry.Percent, within.Select((w, k) => Point(w, r.Values[k + 1]))))]),
        };
        return new(title, figures, charts, $"Inquiry {period.Label.ToLowerInvariant()}", columns, table,
        [
            "A blank has not been seen for long enough yet. It is not a zero.",
            $"A month is {MethodLimits.CohortPeriodDays} days from the first inquiry. The first and last cohorts may cover only part of their {period.Label.ToLowerInvariant()}.",
        ]);
    }

    /// <summary>Each renewal campaign's cohort side by side. <paramref name="rows"/> are by cohort, with the dataset's figures in order.</summary>
    public static MethodOutput RenewalCohorts(IReadOnlyList<MeasureDef> measures, IReadOnlyList<ResultRow> rows)
    {
        const string title = "Renewal cohorts side by side";
        var cohorts = rows.Where(r => r.Depth == 1).OrderBy(r => r.Path[0].Key, StringComparer.Ordinal).ToList();
        var table = cohorts.Select(r => new MethodRow(r.Path[0].Label, r.Total.Select(c => c.Value).ToList())).ToList();
        var accepted = measures.Select((m, i) => (m.Code, i)).First(x => x.Code == "ACCEPT_RATE").i;
        List<MethodFigure> figures = [];
        if (table.Count > 0) figures.Add(new($"Accepted, {table[^1].Label}", table[^1].Values[accepted], DataScopeRegistry.Percent));
        if (table.Count > 1) figures.Add(new($"Against {table[^2].Label}", table[^1].Values[accepted] - table[^2].Values[accepted], DataScopeRegistry.Percent, true));
        var shares = measures.Select((m, i) => (Measure: m, i)).Where(x => x.Measure.Unit == DataScopeRegistry.Percent).ToList();
        var charts = table.Count == 0 ? [] : new List<ChartWidget>
        {
            new("HEATMAP", title, [.. table.Select((r, i) => Series($"c{i}", r.Label, DataScopeRegistry.Percent, shares.Select(x => Point(x.Measure.Label, r.Values[x.i]))))]),
        };
        return new(title, figures, charts, "Renewal cohort", [.. measures.Select(m => new MethodColumn(m.Label, m.Unit))], table,
            ["Shares are of the beds that could renew.", "A cohort with answers still pending can still rise."]);
    }

    /// <summary>Two figures of one dataset, one point for each member. <paramref name="rows"/> are one level deep with the figures as across, then up.</summary>
    public static MethodOutput Relationship(MeasureDef across, MeasureDef up, DimensionDef field, IReadOnlyList<ResultRow> rows)
    {
        var members = rows.Where(r => r.Depth == 1 && !r.IsOther && r.Total[0].Value is not null && r.Total[1].Value is not null)
            .OrderByDescending(r => r.Total[1].Value).ThenBy(r => r.Path[0].Label, StringComparer.Ordinal).ToList();
        var title = $"{up.Label} against {across.Label.ToLowerInvariant()}, by {field.Label.ToLowerInvariant()}";
        var drawn = members.Take(MethodLimits.RelationshipPoints).ToList();
        var charts = drawn.Count < 2 ? [] : new List<ChartWidget>
        {
            new("SCATTER", title, [new("points", field.Label, up.Unit, drawn.Select(r => new ChartPoint((double)r.Total[0].Value!.Value, (double)r.Total[1].Value!.Value, r.Path[0].Label)).ToList(), across.Unit)],
                XAxisLabel: across.Label, YAxisLabel: up.Label),
        };
        var table = members.Select(r => new MethodRow(r.Path[0].Label, [r.Total[0].Value, r.Total[1].Value], Key: field.Code == "PROPERTY" ? r.Path[0].Key : null)).ToList();

        var found = Correlation(members.Select(x => ((double)x.Total[0].Value!.Value, (double)x.Total[1].Value!.Value)).ToList());
        var reading = found is null ? $"Fewer than {MethodLimits.CorrelationMinimum} points, or a figure that never changes, so no pattern is read."
            : $"Correlation {found.Value.ToString("0.00", CultureInfo.InvariantCulture)} over {members.Count} points: " + (Math.Abs(found.Value) < MethodLimits.WeakCorrelation ? "no clear pattern."
                : $"they {(Math.Abs(found.Value) >= MethodLimits.StrongCorrelation ? "closely" : "loosely")} {(found > 0 ? "rise together" : "move in opposite directions")}.");
        return new(title, [new("Points", members.Count, DataScopeRegistry.Count)], charts, field.Label, [new(across.Label, across.Unit), new(up.Label, up.Unit)], table,
            [reading, "Moving together is not cause."]);
    }

    /// <summary>Pearson's r, or nothing where it would say nothing.</summary>
    public static double? Correlation(IReadOnlyList<(double X, double Y)> points)
    {
        if (points.Count < MethodLimits.CorrelationMinimum) return null;
        double mx = points.Average(p => p.X), my = points.Average(p => p.Y);
        double xy = 0, xx = 0, yy = 0;
        foreach (var (x, y) in points)
        {
            xy += (x - mx) * (y - my);
            xx += (x - mx) * (x - mx);
            yy += (y - my) * (y - my);
        }
        return xx <= 0 || yy <= 0 ? null : xy / Math.Sqrt(xx * yy);
    }

    /// <summary>The furthest stage each prospect has reached. One prospect is one row of the dataset and falls in exactly one of these.</summary>
    public static readonly IReadOnlyList<MeasureDef> FunnelStages =
    [
        Stage("AT_INQUIRY", "Inquiry only", "AtInquiry"), Stage("AT_TOUR", "Toured", "AtTour"), Stage("AT_APPLY", "Applied", "AtApply"), Stage("AT_LEASE", "Leased", "AtLease"),
    ];

    private static MeasureDef Stage(string code, string label, string part) => new(code, label, DataScopeRegistry.Count, "NONE", part, null, null, "Prospects whose furthest stage this is", []);

    /// <summary>Unique prospects reaching each stage or a later one, and where each member's prospects end up. Cells follow <see cref="FunnelStages"/>.</summary>
    public static MethodOutput Funnel(DimensionDef field, IReadOnlyList<ResultRow> rows, IReadOnlyList<Cell> total)
    {
        static decimal[] Reached(IReadOnlyList<Cell> cells)
        {
            var reached = new decimal[cells.Count];
            decimal later = 0;
            for (var i = cells.Count - 1; i >= 0; i--) reached[i] = later += cells[i].Value ?? 0;
            return reached;
        }

        string[] stages = ["Prospects", "Toured or further", "Applied or further", "Leased"];
        var all = Reached(total);
        var members = rows.Where(r => r.Depth == 1).ToList();
        var table = members.Select(r =>
        {
            var at = Reached(r.Total);
            return new MethodRow(r.Path[0].Label, [at[0], at[1], at[2], at[3], at[0] == 0 ? null : at[3] / at[0]]);
        }).ToList();

        var title = $"From inquiry to lease, by {field.Label.ToLowerInvariant()}";
        var charts = new List<ChartWidget>();
        if (all[0] > 0)
        {
            charts.Add(new("FUNNEL", "Prospects reaching each stage", [Series("prospects", "Prospects", DataScopeRegistry.Count, stages.Select((s, i) => Point(s, all[i])))]));
            var drawn = members.Take(MethodLimits.ChartItems).ToList();
            charts.Add(new("SANKEY", $"Furthest stage reached, by {field.Label.ToLowerInvariant()}",
                [.. FunnelStages.Select((s, i) => Series(s.Code, s.Label, DataScopeRegistry.Count, drawn.Select(r => Point(r.Path[0].Label, r.Total[i].Value))))]));
        }
        var figures = stages.Select((s, i) => new MethodFigure(s, all[i], DataScopeRegistry.Count)).ToList();
        figures.Add(new("Leased so far", all[0] == 0 ? null : all[3] / all[0], DataScopeRegistry.Percent));
        return new(title, figures, charts, field.Label,
            [.. stages.Select(s => new MethodColumn(s, DataScopeRegistry.Count)), new("Leased so far", DataScopeRegistry.Percent)], table,
            ["Each prospect is counted once.", "A prospect who applied without a tour counts as toured or further.", "Progress is as at the as-of date, with no time limit, so recent prospects have had less time."]);
    }

    /// <summary>One figure period by period, beside the same periods a year before where there are any.</summary>
    public static MethodOutput Trend(MeasureDef m, DimensionDef period, IReadOnlyList<ResultRow> rows, bool compared, string? note)
    {
        var members = rows.Where(r => r.Depth == 1).ToList();
        var before = compared && members.Any(r => r.Total[0].Compare is not null);
        var title = $"{m.Label} by {period.Label.ToLowerInvariant()}";
        var series = new List<ChartSeries> { Series("now", "This period", m.Unit, members.Select(r => Point(r.Path[0].Label, r.Total[0].Value))) };
        if (before) series.Add(Series("before", "Year before", m.Unit, members.Select(r => Point(r.Path[0].Label, r.Total[0].Compare))));
        var last = members.LastOrDefault(r => r.Total[0].Value is not null);
        var figures = last is null ? new List<MethodFigure>() : [new($"Latest ({last.Path[0].Label})", last.Total[0].Value, m.Unit)];
        if (last is not null && before) figures.Add(new("Against the year before", last.Total[0].Change, m.Unit, true));
        List<MethodColumn> columns = before ? [new(m.Label, m.Unit), new("Year before", m.Unit), new("Change", m.Unit, true)] : [new(m.Label, m.Unit)];
        var table = members.Select(r => new MethodRow(r.Path[0].Label, before ? [r.Total[0].Value, r.Total[0].Compare, r.Total[0].Change] : [r.Total[0].Value])).ToList();
        var notes = new List<string>();
        if (!before) notes.Add("There is nothing a year before to set these against.");
        else if (note is not null) notes.Add(note);
        return new(title, figures, members.Count == 0 ? [] : [new("LINE", title, series, MetricCode: m.MetricCode)], period.Label, columns, table, notes);
    }

    /// <summary>
    /// Leasing pace through the season against its target curve and the year before. Where last year can be compared, this year's line is the same properties
    /// as last year's, so the gap compares like with like.
    /// </summary>
    public static MethodOutput Pace(IReadOnlyList<PacePoint> points, IReadOnlyList<PaceCurveRow> snapshots, string yearCode, string term)
    {
        var target = snapshots.GroupBy(r => r.DaysBeforeTermStart).ToDictionary(g => g.Key,
            g => g.Sum(r => (long)r.BasisBeds) is var basis && basis > 0 ? (decimal?)g.Sum(r => (long)r.TargetBeds) / basis : null);
        var table = points.Select(p =>
        {
            var matched = p.PriorYear.MatchedProperties > 0;
            var now = matched ? p.PriorYear.CurrentPace.Value : p.CurrentPace.Value;
            var then = matched ? p.PriorYear.PriorYearPace.Value : null;
            var goal = target.GetValueOrDefault(p.DaysBeforeTermStart);
            return new MethodRow($"{p.DaysBeforeTermStart} days before", [now, then, goal, p.CurrentPace.Value - goal]);
        }).ToList();

        var title = $"Leasing pace for {term.ToLowerInvariant()} {yearCode}";
        ChartSeries Line(string id, string name, int column) => Series(id, name, DataScopeRegistry.Percent, table.Select(r => Point(r.Label, r.Values[column])));
        var series = new List<ChartSeries> { Line("now", "This year", 0) };
        if (table.Any(r => r.Values[1] is not null)) series.Add(Line("before", "Year before", 1));
        series.Add(Line("target", "Target", 2));
        var latest = table.Count == 0 ? null : table[^1];
        List<MethodFigure> figures = latest is null ? [] :
        [
            new("Pace now", latest.Values[0], DataScopeRegistry.Percent), new("Year before, same point", latest.Values[1], DataScopeRegistry.Percent),
            new("Against target", latest.Values[3], DataScopeRegistry.Percent, true),
        ];
        var notes = new List<string> { "Pace runs over the leasing season, not the period chosen.", "Against target uses every property with a snapshot." };
        if (points.Count > 0) notes.Add($"The year-before comparison covers {points[^1].PriorYear.MatchedProperties} of {points[^1].PropertiesWithData} properties.");
        return new(title, figures, table.Count == 0 ? [] : [new("LINE", title, series, MetricCode: MetricRegistry.LeasingPace)], "Point in the season",
            [new("This year", DataScopeRegistry.Percent), new("Year before", DataScopeRegistry.Percent), new("Target", DataScopeRegistry.Percent), new("Against target", DataScopeRegistry.Percent, true)],
            table, notes);
    }

    /// <summary>The scenario calculator's answer, beside the baseline it starts from. Nothing is kept or written back.</summary>
    public static MethodOutput WhatIf(ScenarioResult r)
    {
        var title = $"What if, for the {r.AcademicYearCode} term";
        var rows = r.Lines.Select(l => new MethodRow(l.Label, [l.Base, l.Scenario, l.Delta], Unit: l.Unit)).ToList();
        var figures = r.Lines.Select(l => new MethodFigure($"{l.Label}, what-if", l.Scenario, l.Unit)).ToList();
        var beds = r.Lines.FirstOrDefault(l => l.Key == "leased-beds");
        List<ChartWidget> charts = beds is null ? [] :
            [new("BAR", "Net leased beds at term start", [Series("beds", "Beds", DataScopeRegistry.BedsUnit, [Point("Baseline", beds.Base), Point("What-if", beds.Scenario)])])];
        List<string> notes = ["HYPOTHETICAL: worked out from the leasing-pace baseline and the changes chosen. Nothing is saved or written back.", .. r.Warnings.Distinct()];
        return new(title, figures, charts, "Line", [new("Baseline", DataScopeRegistry.Count), new("What-if", DataScopeRegistry.Count), new("Difference", DataScopeRegistry.Count, true)], rows, notes);
    }

    /// <summary>A forecast of occupancy with its range: a published version where one is given, and otherwise the live baseline, and says which.</summary>
    public static MethodOutput Outlook(OccupancyForecastData data, string source, IEnumerable<string> warnings)
    {
        const string title = "Occupancy outlook";
        var rows = data.Months.Select(m => new MethodRow(m.Month.ToString("yyyy-MM", CultureInfo.InvariantCulture), [m.Rate, m.RangeLow, m.RangeHigh])).ToList();
        ChartSeries Line(string id, string name, int column) => Series(id, name, DataScopeRegistry.Percent, rows.Select(r => Point(r.Label, r.Values[column])));
        var last = data.Months.LastOrDefault(m => m.Rate is not null);
        List<MethodFigure> figures =
        [
            new("Latest month", data.LatestRate, DataScopeRegistry.Percent),
            new("Furthest month forecast", last?.Rate, DataScopeRegistry.Percent),
            new("Its low end", last?.RangeLow, DataScopeRegistry.Percent),
            new("Its high end", last?.RangeHigh, DataScopeRegistry.Percent),
        ];
        return new(title, figures, rows.Count == 0 ? [] : [new("LINE", title, [Line("outlook", "Forecast", 0), Line("low", "Low end", 1), Line("high", "High end", 2)])], "Month",
            [new("Forecast", DataScopeRegistry.Percent), new("Low end", DataScopeRegistry.Percent), new("High end", DataScopeRegistry.Percent)],
            rows, [source, data.Method, .. warnings.Where(w => w != data.Method)]);
    }

    /// <summary>Each member against the middle (median) of its peer group. <paramref name="rows"/> are one level deep, or two with the property type first.</summary>
    public static MethodOutput Compare(MeasureDef m, DimensionDef field, IReadOnlyList<ResultRow> rows, bool byType)
    {
        var depth = byType ? 2 : 1;
        var members = rows.Where(r => r.Depth == depth && !r.IsOther).ToList();
        var groups = members.GroupBy(r => byType ? r.Path[0].Label : "").ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);
        var judged = m.Better is "HIGHER" or "LOWER";
        var sign = m.Better == "LOWER" ? -1 : 1;
        var table = new List<(MethodRow Row, decimal? Gap, string Group)>();
        var small = false;
        foreach (var (group, list) in groups.OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var valued = list.Where(r => r.Total[0].Value is not null).ToList();
            var middle = valued.Count < MethodLimits.PeersMinimum ? null : Median(valued.Select(r => r.Total[0].Value));
            small |= middle is null;
            var ranked = valued.OrderByDescending(r => r.Total[0].Value!.Value * sign).ThenBy(r => r.Path[^1].Label, StringComparer.Ordinal).ToList();
            foreach (var r in list)
            {
                var value = r.Total[0].Value;
                var gap = value - middle;
                var at = ranked.IndexOf(r);
                var note = gap is null ? null : gap == 0 ? "Level" : judged ? (gap * sign > 0 ? "Ahead" : "Behind") : gap > 0 ? "Above" : "Below";
                if (byType) note = note is null ? group : $"{note}, {group}";
                table.Add((new(r.Path[^1].Label, [value, middle, gap, at < 0 ? null : at + 1], note), gap, group));
            }
        }
        // Furthest behind first, so what needs a look is at the top.
        var ordered = table.OrderBy(t => t.Group, StringComparer.Ordinal).ThenBy(t => t.Gap is null).ThenBy(t => (t.Gap ?? 0) * sign).ThenBy(t => t.Row.Label, StringComparer.Ordinal)
            .Select(t => t.Row).ToList();

        var title = $"{m.Label}: {field.Label.ToLowerInvariant()} against {(byType ? "others of its type" : "the middle of the group")}";
        var drawn = ordered.Where(r => r.Values[0] is not null && r.Values[1] is not null).Take(MethodLimits.ChartItems).ToList();
        var charts = drawn.Count == 0 ? [] : new List<ChartWidget>
        {
            new("DUMBBELL", title, [
                Series("member", field.Label, m.Unit, drawn.Select(r => Point(r.Label, r.Values[0]))),
                Series("peers", "Peer middle", m.Unit, drawn.Select(r => Point(r.Label, r.Values[1]))),
            ], MetricCode: m.MetricCode),
        };
        var notes = new List<string> { "The peer middle is the median of the members' own figures, including the member itself." };
        if (small) notes.Add($"A group of fewer than {MethodLimits.PeersMinimum} has no middle.");
        return new(title, [new("Members compared", members.Count, DataScopeRegistry.Count)], charts, field.Label,
            [new(m.Label, m.Unit), new("Peer middle", m.Unit), new("Gap", m.Unit, true), new("Rank", DataScopeRegistry.Count)], ordered, notes);
    }

    /// <summary>
    /// A bridge from the figure it is set against to this period's: each member's own part of the change, largest first. What the members do not add up to,
    /// such as a member with no budget line, is shown as its own step and never spread over the others.
    /// </summary>
    public static MethodOutput Bridge(MeasureDef m, DimensionDef field, IReadOnlyList<ResultRow> rows, Cell total, string against)
    {
        var title = $"{m.Label}: from {against.ToLowerInvariant()} to this period, by {field.Label.ToLowerInvariant()}";
        var figures = new List<MethodFigure> { new(against, total.Compare, m.Unit), new("This period", total.Value, m.Unit), new("Change", total.Change, m.Unit, true) };
        var members = total.Change is null ? null : Explainer.Members(m, rows.Where(r => r.Depth == 1).ToList());
        if (members is null)
            return new(title, figures, [], field.Label, [], [], [$"There is no {against.ToLowerInvariant()} for this period, so there is no bridge."]);

        var ordered = members.OrderByDescending(x => Math.Abs(x.Change)).ThenBy(x => x.Key, StringComparer.Ordinal).ToList();
        var steps = ordered.Take(MethodLimits.BridgeSteps).Select(x => (x.Label, x.Change)).ToList();
        var rest = ordered.Skip(MethodLimits.BridgeSteps).ToList();
        if (rest.Count > 0) steps.Add(($"{rest.Count} others", rest.Sum(x => x.Change)));
        var residual = total.Change!.Value - members.Sum(x => x.Change);
        if (Math.Abs(residual) < MethodLimits.Rounding) residual = 0;
        if (residual != 0) steps.Add(("Not in any step", residual));
        figures.Add(new("Not in any step", residual, m.Unit, true));

        var points = new List<ChartPoint>();
        var running = total.Compare!.Value;
        points.Add(Bar(against, running, 0, running));
        foreach (var (label, change) in steps)
        {
            points.Add(Bar(label, change, running, running + change));
            running += change;
        }
        points.Add(Bar("This period", total.Value!.Value, 0, total.Value!.Value));

        var notes = new List<string>
        {
            residual == 0 ? "The steps add up to the whole change." : $"The steps do not add up to the whole change: something in it has no {field.Label.ToLowerInvariant()} or nothing to compare with.",
            "A bridge says where a change is, not what caused it.",
        };
        if (!m.AddsUp) notes.Add("For a rate, a step holds both the member's change in rate and its change in weight.");
        return new(title, figures, [new("WATERFALL", title, [Series("bridge", m.Label, m.Unit, points)], MetricCode: m.MetricCode)], field.Label,
            [new("Part of the change", m.Unit, true)], steps.Select(s => new MethodRow(s.Label, [s.Change])).ToList(), notes);

        static ChartPoint Bar(string label, decimal value, decimal a, decimal b) => Point(label, value, Math.Min(a, b), Math.Max(a, b));
    }

    /// <summary>What makes up a total, largest first, with each share and the running share. With <paramref name="by"/> a second field splits each member.</summary>
    public static MethodOutput Contribution(MeasureDef m, DimensionDef field, DimensionDef? by, ShapedResult result)
    {
        var title = $"What makes up {m.Label.ToLowerInvariant()}, by {field.Label.ToLowerInvariant()}{(by is null ? "" : $" and {by.Label.ToLowerInvariant()}")}";
        var members = result.Rows.Where(r => r.Depth == 1).OrderBy(r => r.IsOther).ThenByDescending(r => r.Total[0].Value ?? 0).ThenBy(r => r.Path[0].Key, StringComparer.Ordinal).ToList();
        var total = result.GrandTotal[0].Value;
        // Shares of a total only mean something when no part takes away from it.
        var shares = total is > 0 && members.All(r => r.Total[0].Value is >= 0);

        var table = new List<MethodRow>();
        decimal running = 0;
        int? main = null;
        foreach (var r in members)
        {
            var value = r.Total[0].Value;
            running += value ?? 0;
            table.Add(new(r.Path[0].Label, shares ? [value, (value ?? 0) / total!.Value, running / total!.Value] : [value]));
            if (shares && main is null && running >= total!.Value * MethodLimits.MainShare) main = table.Count;
        }

        var figures = new List<MethodFigure> { new(m.Label, total, m.Unit) };
        if (main is not null) figures.Add(new($"Members making up {MethodLimits.MainShare * 100:0}% of it", main, DataScopeRegistry.Count));

        var charts = new List<ChartWidget>();
        if (table.Count > 0)
        {
            var drawn = table.Take(MethodLimits.ChartItems).Select(r => Point(r.Label, r.Values[0])).ToList();
            if (table.Count > MethodLimits.ChartItems) drawn.Add(Point($"{table.Count - MethodLimits.ChartItems} others", table.Skip(MethodLimits.ChartItems).Sum(r => r.Values[0] ?? 0)));
            charts.Add(new(shares ? "PARETO" : "BAR", title, [Series("value", m.Label, m.Unit, drawn)], MetricCode: m.MetricCode));
            if (by is not null && shares && result.Columns.Count > 0)
            {
                var split = result.Columns.Select((c, i) => Series(c.Path[0].Key, c.Path[0].Label, m.Unit,
                    members.Take(MethodLimits.ChartItems).Select(r => Point(r.Path[0].Label, r.Cells[i][0].Value)))).ToList();
                charts.Add(new("MARIMEKKO", $"{m.Label}: size of each {field.Label.ToLowerInvariant()} and its mix of {by.Label.ToLowerInvariant()}", split, MetricCode: m.MetricCode));
            }
        }

        var columns = new List<MethodColumn> { new(m.Label, m.Unit) };
        if (shares) columns.AddRange([new("Share", DataScopeRegistry.Percent), new("Running share", DataScopeRegistry.Percent)]);
        IReadOnlyList<string> notes = shares || table.Count == 0 ? [] : ["Some parts are below zero or the total is not above zero, so shares are not shown."];
        return new(title, figures, charts, field.Label, columns, table, notes);
    }
}
