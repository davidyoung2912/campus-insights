using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Further leasing views (industry expansion V1). Pure: agreements and snapshots are counted and ordered here; every rate comes from the calculator.</summary>
public static class LeasingCharts
{
    /// <summary>Starting values, untuned.</summary>
    public const int SigningWeeks = 16;
    public const int RankWeeks = 12;
    public const int RankLines = 16;
    public const int PlanSeries = 5;

    private static string Day(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static Widget Chart(string key, int priority, ChartWidget chart) => new(key, chart.WidgetType, chart.Title, priority, true, chart.Description, Chart: chart);

    private static DateOnly WeekOf(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));

    /// <summary>Agreements signed each week (Monday to Sunday) by floor plan, over the last weeks to the as-of date. The smaller plans are added together.</summary>
    public static Widget? WeeklyByPlan(IReadOnlyList<LeaseSigningRow> rows, DateOnly asOf)
    {
        var last = WeekOf(asOf);
        var first = last.AddDays(-7 * (SigningWeeks - 1));
        var shown = rows.Where(r => !r.IsPrior && WeekOf(r.ExecutedDate) >= first).ToList();
        if (shown.Count == 0) return null;
        var weeks = Enumerable.Range(0, SigningWeeks).Select(i => first.AddDays(7 * i)).ToList();
        var plans = shown.GroupBy(r => r.FloorPlanName).OrderByDescending(g => g.Sum(r => r.Leases)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
        var named = plans.Count > PlanSeries ? plans.Take(PlanSeries - 1).ToList() : plans;
        ChartSeries Series(string id, string name, Func<LeaseSigningRow, bool> mine) =>
            new(id, name, "COUNT", weeks.Select(w => new ChartPoint(Day(w), shown.Where(r => WeekOf(r.ExecutedDate) == w && mine(r)).Sum(r => r.Leases))).ToList());
        var series = named.Select((p, i) => Series($"plan-{i + 1}", p, r => r.FloorPlanName == p)).ToList();
        if (plans.Count > named.Count) series.Add(Series("plan-other", "Other plans", r => !named.Contains(r.FloorPlanName)));
        return Chart("signings-by-plan", 15, new ChartWidget("STACKED_AREA", "Weekly leases by floor plan", series,
            "Agreements signed in each week and not cancelled by the as-of date. The current week may be part of a week.", "Week beginning", "Agreements"));
    }

    /// <summary>Months between a signing and the term's start; a signing in or after the starting month is 0.</summary>
    private static int MonthsBefore(LeaseSigningRow r) => Math.Max(0, (r.TermStartDate.Year - r.ExecutedDate.Year) * 12 + r.TermStartDate.Month - r.ExecutedDate.Month);

    public static Widget? SignedByMonth(IReadOnlyList<LeaseSigningRow> rows, DateOnly asOf, string yearCode)
    {
        if (rows.Count == 0) return null;
        var months = Enumerable.Range(0, rows.Max(MonthsBefore) + 1).Reverse().ToList();
        // The selected year's months that have not happened yet are gaps, not zeroes.
        var reached = rows.Where(r => !r.IsPrior).Select(r => (r.TermStartDate.Year - asOf.Year) * 12 + r.TermStartDate.Month - asOf.Month).DefaultIfEmpty(int.MaxValue).Min();
        ChartSeries Series(string id, string name, bool prior) => new(id, name, "COUNT", months.Select(m =>
        {
            var n = rows.Where(r => r.IsPrior == prior && MonthsBefore(r) == m).Sum(r => r.Leases);
            return new ChartPoint(m == 0 ? "Start month" : $"{m} before", !prior && m < reached ? null : n);
        }).ToList());
        var series = rows.Any(r => r.IsPrior) ? [Series("signed-prior", "Year before", true), Series("signed-current", yearCode, false)] : new List<ChartSeries> { Series("signed-current", yearCode, false) };
        return Chart("signings-by-month", 16, new ChartWidget("BAR", "Leases signed by month, both years", series,
            "Agreements by how many months before the term starts they were signed, less those cancelled by the as-of date. This year's latest month may be incomplete.",
            "Months before term start", "Agreements"));
    }

    /// <summary>Each property's place by pace on each recent weekly snapshot, 1 first. Equal pace shares a place; a property without a snapshot that week has a gap.</summary>
    public static Widget? PaceRank(LeasingPaceResult? pace, IReadOnlyList<PropertyLeasing> properties)
    {
        var rows = (pace?.Snapshots ?? []).Where(r => r.BasisBeds > 0).ToList();
        var dates = rows.Select(r => r.SnapshotDate).Distinct().OrderDescending().Take(RankWeeks).Order().ToList();
        if (dates.Count < 2) return null;
        var rank = dates.ToDictionary(d => d, d =>
        {
            var week = rows.Where(r => r.SnapshotDate == d).Select(r => (r.PropertyId, Pace: (decimal)r.Net / r.BasisBeds)).ToList();
            return week.ToDictionary(x => x.PropertyId, x => 1 + week.Count(o => o.Pace > x.Pace));
        });
        var latest = rank[dates[^1]];
        var lines = properties.Where(p => latest.ContainsKey(p.Row.PropertyId)).OrderBy(p => latest[p.Row.PropertyId]).ThenBy(p => p.Row.PropertyCode, StringComparer.Ordinal).Take(RankLines).ToList();
        if (lines.Count < 2) return null;
        var series = lines.Select(p => new ChartSeries("rank-" + p.Row.PropertyCode, p.Row.PropertyName, "COUNT",
            dates.Select(d => new ChartPoint(Day(d), rank[d].TryGetValue(p.Row.PropertyId, out var n) ? n : null)).ToList())).ToList();
        return Chart("pace-rank", 31, new ChartWidget("BUMP", "Property pace rank by week", series,
            "Place by net leased beds over target rentable beds, first at the top. A rank says nothing about how far apart two properties are.", "Snapshot date", "Place"));
    }

    public static Widget? PaceAgainstLastYear(IReadOnlyList<PropertyLeasing> properties)
    {
        var both = properties.Where(p => p.Metrics.LeasingPace.Value is not null && p.Metrics.PriorYear.PriorYearPace.Value is not null)
            .OrderByDescending(p => p.Metrics.LeasingPace.Value).ThenBy(p => p.Row.PropertyCode, StringComparer.Ordinal).ToList();
        if (both.Count < 2) return null;
        ChartSeries Series(string id, string name, Func<PropertyLeasing, decimal> value) => new(id, name, "PERCENT",
            both.Select(p => new ChartPoint(p.Row.PropertyName, (double)value(p), p.Row.PropertyName, Route: DashboardBuilder.PropertyRoutePrefix + p.Row.PropertyId.ToString("D"))).ToList());
        return Chart("pace-last-year", 32, new ChartWidget("DUMBBELL", "Pace this year against last, by property",
            [Series("pace-prior", "Year before", p => p.Metrics.PriorYear.PriorYearPace.Value!.Value), Series("pace-current", "This year", p => p.Metrics.LeasingPace.Value!.Value)],
            "Leasing pace at the same number of days before term start. A property without both is not shown.", "Property", "Leasing pace"));
    }

    public static Widget? StageSpread(StageAgingResult? aging)
    {
        var points = (aging?.Stages ?? []).Select(s => s.Row)
            .Where(r => r is { MedianDays: not null, MinDays: not null, P25Days: not null, P75Days: not null, MaxDays: not null } && r.Transitions >= 5)
            .OrderBy(r => r.StageSequence)
            .Select(r => new ChartPoint(r.StageName, (double)r.MedianDays!.Value, $"{r.StageName}: {r.Transitions} completed", Low: (double)r.MinDays!.Value, High: (double)r.MaxDays!.Value,
                Size: r.Transitions, Q1: (double)r.P25Days!.Value, Q3: (double)r.P75Days!.Value)).ToList();
        if (points.Count == 0) return null;
        return Chart("stage-spread", 61, new ChartWidget("BOXPLOT", "Spread of days in each application stage", [new ChartSeries("stage-spread", "Days", "DAYS", points)],
            "Completed moves only: the box holds the middle half, the line is the median and the whiskers are the shortest and longest. Stages with fewer than five moves are left out.",
            "Stage", "Days"));
    }
}
