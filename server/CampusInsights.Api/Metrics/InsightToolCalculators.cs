using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/tool-fixtures.md).</summary>
public static class InsightToolParameters
{
    /// <summary>Rows a table lists at most.</summary>
    public const int ListLimit = 20;

    /// <summary>Days ahead the expiring records tool looks.</summary>
    public const int ExpiryDays = 90;

    /// <summary>Months averaged for the run rate.</summary>
    public const int RunRateMonths = 3;

    /// <summary>Share of an adverse category taken as recovered.</summary>
    public const decimal RecoverPercent = 25m;

    /// <summary>Room to the watchlist line, as a share of budget, at or under which a property is close.</summary>
    public const decimal NearWatchlist = 0.02m;

    /// <summary>Saved scenarios set side by side at most.</summary>
    public const int Scenarios = 4;

    /// <summary>Days back the dates tool starts from.</summary>
    public const int SinceDays = 30;

    /// <summary>History points a trend check lists at most.</summary>
    public const int TrendPoints = 12;
}

/// <summary>One open item of the roll-up: an action of the person's, or an open exception.</summary>
public sealed record RollupItem(string Property, DateOnly Since, bool IsAction, bool IsOverdue);

/// <summary>Arithmetic of the home, measure and performance tools, over figures the governed services returned. A figure that cannot be worked out has no value, never 0.</summary>
public static partial class ToolCalculators
{
    private static ToolResultData Insight(string code, IReadOnlyDictionary<string, decimal> inputs, ToolFactData[] facts, string basis, string? summary, ToolTableData? table = null,
        ToolInputValueData[]? used = null, IReadOnlyList<ToolChooserData>? choosers = null, string? currency = null, string? draft = null) =>
        new(code, inputs.Count > 0, currency, used ?? [], facts, null, table, [], basis, summary, draft, choosers);

    public static ToolResultData WorkRollup(IReadOnlyList<RollupItem> items, DateOnly asOf, bool more)
    {
        int Age(DateOnly since) => Math.Max(0, asOf.DayNumber - since.DayNumber);
        var by = items.GroupBy(i => i.Property).Select(g => (Property: g.Key, Actions: g.Count(i => i.IsAction), Overdue: g.Count(i => i.IsOverdue),
                Exceptions: g.Count(i => !i.IsAction), Oldest: g.Max(i => Age(i.Since))))
            .OrderByDescending(x => x.Overdue).ThenByDescending(x => x.Actions + x.Exceptions).ThenBy(x => x.Property, StringComparer.Ordinal).ToList();
        return Insight("work-rollup", new Dictionary<string, decimal>(),
            [Fact("actions", "Your open actions", "COUNT", items.Count(i => i.IsAction)), Fact("overdue", "Of them overdue", "COUNT", items.Count(i => i.IsOverdue)),
                Fact("exceptions", "Open exceptions", "COUNT", items.Count(i => !i.IsAction))],
            "Actions assigned to you that are not finished, and exceptions you may see that are not resolved. Age is days since each was raised." + (more ? " There are more than were read." : ""),
            by.Count == 0 ? "Nothing is open." : $"Start with {by[0].Property}: {N0(by[0].Overdue)} overdue, {N0(by[0].Actions + by[0].Exceptions)} open.",
            Rows("By property", ["Actions", "Overdue", "Exceptions", "Oldest, days"],
                by.Take(InsightToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Property, x.Property, "COUNT", [x.Actions, x.Overdue, x.Exceptions, x.Oldest]))));
    }

    private static bool IsShort(string status) => status is YardstickStatuses.Behind or YardstickStatuses.Watch;

    public static ToolResultData KpiGap(KpiDetailData data, ToolChooserData chooser)
    {
        var unit = data.Definition.Unit;
        var measured = data.Properties.Where(p => p.Value is not null && p.Yardstick.Value is not null).ToList();
        var shortOf = measured.Where(p => IsShort(p.Yardstick.StatusCode)).ToList();
        return Insight("kpi-gap", new Dictionary<string, decimal>(),
            [Fact("measured", "Properties measured", "COUNT", measured.Count == 0 ? null : measured.Count), Fact("short", "Short of the yardstick", "COUNT", measured.Count == 0 ? null : shortOf.Count)],
            "Worst first. Each property is measured against its own yardstick: an approved target, a standard, the budget or last year. The difference is the figure less the yardstick.",
            data.Note ?? (measured.Count == 0 ? "No property has both a figure and a yardstick." : shortOf.Count == 0 ? "No property is short of its yardstick." : $"Start with {shortOf[0].PropertyName}."),
            Rows(data.Definition.Name, ["Now", "Yardstick", "Difference"], measured.Take(InsightToolParameters.ListLimit)
                .Select(p => new ToolTableRowData(p.PropertyId.ToString("D"), p.PropertyName, unit, [p.Value, p.Yardstick.Value, p.Value - p.Yardstick.Value]))),
            choosers: [chooser], currency: data.CurrencyCode);
    }

    public static ToolResultData KpiMove(KpiDetailData data, ToolChooserData chooser)
    {
        var unit = data.Definition.Unit;
        var metric = data.Metric;
        decimal? now = metric?.Value, yardstick = metric?.Yardstick?.Value, top = metric?.Numerator, bottom = metric?.Denominator;
        var facts = new List<ToolFactData> { Fact("now", "Now", unit, now), Fact("yardstick", "Yardstick", unit, yardstick) };
        var ratio = top is not null && bottom is > 0m;
        if (ratio)
        {
            decimal? topChange = yardstick is { } y ? Math.Round(y * bottom!.Value - top!.Value, 1, MidpointRounding.AwayFromZero) : null;
            decimal? bottomChange = yardstick is { } z && z != 0m ? Math.Round(top!.Value / z - bottom!.Value, 1, MidpointRounding.AwayFromZero) : null;
            facts.Add(Fact("top", "Change in the top alone", "NUMBER", topChange));
            facts.Add(Fact("bottom", "Or in the bottom alone", "NUMBER", bottomChange));
        }
        else facts.Add(Fact("change", "Change needed", unit, yardstick - now));
        return Insight("kpi-move", new Dictionary<string, decimal>(), [.. facts],
            (ratio ? $"The sum is {N1(top!.Value)} over {N1(bottom!.Value)}. Each change is the one that alone reaches the yardstick exactly; a figure below zero is a fall. " : "The yardstick less the figure. ")
                + data.Definition.Formula + ". It says nothing about how to make the change.",
            data.Note ?? (yardstick is null ? "This measure has no yardstick here." : metric!.Yardstick!.Text),
            choosers: [chooser], currency: data.CurrencyCode);
    }

    public static ToolResultData KpiTrend(KpiDetailData data, ToolChooserData chooser)
    {
        var unit = data.Definition.Unit;
        var points = data.Trend.Where(p => p.Value is not null).Select(p => (p.Label, Value: p.Value!.Value)).ToList();
        var run = 0;
        var direction = points.Count > 1 ? Math.Sign(points[^1].Value - points[^2].Value) : 0;
        for (var i = points.Count - 1; i > 0 && direction != 0 && Math.Sign(points[i].Value - points[i - 1].Value) == direction; i--) run++;
        var high = points.Count == 0 ? default : points.MaxBy(p => p.Value);
        var low = points.Count == 0 ? default : points.MinBy(p => p.Value);
        return Insight("kpi-trend", new Dictionary<string, decimal>(),
            [Fact("latest", "Latest", unit, points.Count == 0 ? null : points[^1].Value), Fact("high", "Highest", unit, points.Count == 0 ? null : high.Value),
                Fact("low", "Lowest", unit, points.Count == 0 ? null : low.Value), Fact("run", "Steps in the latest direction", "COUNT", points.Count > 1 ? run : null)],
            points.Count == 0 ? "The history of this measure." : $"Highest at {high.Label}, lowest at {low.Label}. A step with no figure is skipped. A run is not a forecast.",
            data.Note ?? (points.Count < 2 ? "There is not enough history to say." : direction == 0 ? "Unchanged at the last step." : $"{(direction > 0 ? "Up" : "Down")} for {N0(run)} {(run == 1 ? "step" : "steps")} running."),
            Rows("Recent", ["Figure"], points.TakeLast(InsightToolParameters.TrendPoints).Select(p => new ToolTableRowData(p.Label, p.Label, unit, [p.Value]))),
            choosers: [chooser], currency: data.CurrencyCode);
    }

    public static ToolResultData BedsNeeded(MetricValue group, IReadOnlyList<PropertyOccupancy> properties)
    {
        var average = group.Value;
        var below = average is not { } a ? [] : properties
            .Where(p => p.Metrics.LeasedOccupancy is { Value: { } v, Denominator: > 0m } && v < a)
            .Select(p => (p.PropertyId, p.PropertyName, Now: p.Metrics.LeasedOccupancy.Value!.Value, Need: Math.Ceiling(a * p.Metrics.LeasedOccupancy.Denominator!.Value - p.Metrics.LeasedOccupancy.Numerator!.Value)))
            .OrderByDescending(x => x.Need).ThenBy(x => x.PropertyName, StringComparer.Ordinal).ToList();
        return Insight("beds-needed", new Dictionary<string, decimal>(),
            [Fact("average", "Leased occupancy, all shown", "PERCENT", average), Fact("below", "Properties below it", "COUNT", average is null ? null : below.Count),
                Fact("beds", "Beds they need between them", "BEDS", average is null ? null : below.Sum(x => x.Need))],
            "Leased beds over rentable beds, across the properties shown. Leasing those beds would also raise the average itself.",
            average is null ? "There is no leased occupancy to compare with." : below.Count == 0 ? "No property is below the average." : $"{below[0].PropertyName} needs the most: {N0(below[0].Need)}.",
            Rows("Beds needed", ["Beds"], below.Take(InsightToolParameters.ListLimit).Select(x => new ToolTableRowData(x.PropertyId.ToString("D"), x.PropertyName, "BEDS", [x.Need]))));
    }

    public static ToolResultData RenewalTarget(IReadOnlyList<RenewalPropertyResult> properties, MetricValue conversion, IReadOnlyDictionary<string, decimal> inputs)
    {
        var target = Typed(inputs, "targetPercent") / 100m ?? conversion.Value;
        var cohorts = properties.Where(p => p.HasCohort && p.Eligible > 0).ToList();
        var list = target is not { } t ? [] : cohorts.Select(p => (p.Property.PropertyId, p.Property.PropertyName, Need: Math.Max(0m, Math.Ceiling(t * p.Eligible) - p.Executed), p.Pending))
            .Where(x => x.Need > 0m).OrderByDescending(x => x.Need).ThenBy(x => x.PropertyName, StringComparer.Ordinal).ToList();
        var known = target is not null && cohorts.Count > 0;
        return Insight("renewal-target", inputs,
            [Fact("rate", "Renewal rate now", "PERCENT", conversion.Value), Fact("needed", "Renewals still needed", "BEDS", known ? list.Sum(x => x.Need) : null),
                Fact("pending", "Undecided where needed", "BEDS", known ? list.Sum(x => x.Pending) : null)],
            "Signed renewals over eligible beds in each property's latest cohort, rounded up to a bed. Where fewer are undecided than are needed, the target cannot be met from this cohort.",
            !known ? "No property has a renewal cohort." : list.Count == 0 ? "Every property is at the target." : $"{list[0].PropertyName} needs the most: {N0(list[0].Need)}, with {N0(list[0].Pending)} undecided.",
            Rows("By property", ["Needed", "Undecided"], list.Take(InsightToolParameters.ListLimit).Select(x => new ToolTableRowData(x.PropertyId.ToString("D"), x.PropertyName, "BEDS", [x.Need, x.Pending]))),
            [new ToolInputValueData("targetPercent", target * 100m, !inputs.ContainsKey("targetPercent"))]);
    }
}
