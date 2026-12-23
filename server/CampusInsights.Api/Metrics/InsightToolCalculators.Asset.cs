using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>Arithmetic of the asset, development, analysis and dates tools.</summary>
public static partial class ToolCalculators
{
    public static ToolResultData WatchDistance(IReadOnlyList<FinancePropertyResult> properties)
    {
        var rows = properties.Where(p => p.HasData && p.NoiVsBudget.Percent.Value is not null)
            .Select(p => (p.Property, Against: p.NoiVsBudget.Percent.Value!.Value, Room: p.NoiVsBudget.Percent.Value!.Value + AssetParameters.NoiShortfall))
            .OrderBy(x => x.Room).ThenBy(x => x.Property.PropertyName, StringComparer.Ordinal).ToList();
        var near = rows.Where(x => x.Room >= 0m && x.Room <= InsightToolParameters.NearWatchlist).ToList();
        var listed = AssetWatchlist.Evaluate(properties);
        var next = rows.FirstOrDefault(x => x.Room >= 0m);
        return Insight("watch-distance", new Dictionary<string, decimal>(),
            [Fact("listed", "On the watchlist", "COUNT", listed.Count), Fact("near", "Close to it", "COUNT", rows.Count == 0 ? null : near.Count)],
            $"A property joins at more than {N0(AssetParameters.NoiShortfall * 100m)}% under NOI budget, or with NOI below zero. Room is what is left before the first test; below zero is past it. Close is within {N0(InsightToolParameters.NearWatchlist * 100m)} points.",
            rows.Count == 0 ? "No property has a budget comparison." : next.Property is null ? "Every property with a budget is past the line." : $"{next.Property.PropertyName} is nearest of those still inside.",
            Rows("Against budget and room left", ["Against budget", "Room"], rows.Take(InsightToolParameters.ListLimit)
                .Select(x => new ToolTableRowData(x.Property.PropertyId.ToString("D"), x.Property.PropertyName, "PERCENT", [x.Against, x.Room]))));
    }

    public static ToolResultData ImprovementPayback(MetricValue capRate, MetricValue measured, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        decimal? cost = Typed(inputs, "cost"), gain = Typed(inputs, "annualGain");
        decimal? years = cost / gain, onCost = gain / cost, value = capRate.Value is > 0m && gain is { } g ? HalfUp(g / capRate.Value.Value) : null;
        return Insight("improvement-payback", inputs,
            [Fact("years", "Years to pay back", "NUMBER", years is { } y ? Math.Round(y, 1, MidpointRounding.AwayFromZero) : null), Fact("return", "Return on cost a year", "PERCENT", onCost),
                Fact("measured", "Measured on past projects", "PERCENT", measured.Value), Fact("value", "Value added at the cap rate", "CURRENCY", value)],
            "Cost over the yearly gain, undiscounted. Value added is the gain over the implied cap rate of the properties shown. The gain is yours: nothing here estimates it.",
            cost is null || gain is null ? "Enter the cost and the gain a year." : null, currency: currency);
    }

    public static ToolResultData UnderwritingChange(IReadOnlyList<AssetPropertyInvestment> properties, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        var percent = Typed(inputs, "noiChangePercent");
        var rows = properties.Where(p => p.Noi is not null && p.UnderwritingNoi is not null)
            .Select(p => (p.Property, Noi: p.Noi!.Value, Plan: p.UnderwritingNoi!.Value, Now: p.Noi!.Value - p.UnderwritingNoi!.Value))
            .OrderBy(x => x.Now).ThenBy(x => x.Property.PropertyName, StringComparer.Ordinal).ToList();
        decimal After((FinanceProperty Property, decimal Noi, decimal Plan, decimal Now) x) => HalfUp(x.Noi * (1m + (percent ?? 0m) / 100m) - x.Plan);
        var known = rows.Count > 0;
        return Insight("uw-change", inputs,
            [Fact("now", "NOI less underwriting", "CURRENCY", known ? rows.Sum(x => x.Now) : null), Fact("after", "After the change", "CURRENCY", known && percent is not null ? rows.Sum(x => After(x)) : null),
                Fact("under", "Properties under underwriting after", "COUNT", known ? rows.Count(x => After(x) < 0m) : null)],
            "Months with both a closed NOI and an underwriting figure, over the last twelve. The change applies to NOI in every property alike.",
            !known ? "No property has an underwriting comparison." : percent is null ? "Enter a change to see it." : null,
            Rows("By property", ["Now", "After"], rows.Take(InsightToolParameters.ListLimit)
                .Select(x => new ToolTableRowData(x.Property.PropertyId.ToString("D"), x.Property.PropertyName, "CURRENCY", [x.Now, percent is null ? null : After(x)]))),
            currency: currency);
    }

    public static ToolResultData ScheduleSlip(ProjectResult? project, IReadOnlyList<StageGateData> gates, ToolChooserData chooser)
    {
        var open = (project?.Milestones ?? []).Where(m => m.IsOpen).OrderByDescending(m => m.SlipDays).ThenBy(m => m.Forecast).ToList();
        var next = gates.FirstOrDefault(g => g.StatusCode != "APPROVED");
        var gate = next is null ? "No gate is left to pass."
            : $"Next gate: {next.GateName}, {next.StatusCode.Replace('_', ' ').ToLowerInvariant()}{(next.Evidence.Count == 0 ? ", with no evidence yet" : "")}.";
        return Insight("schedule-slip", new Dictionary<string, decimal>(),
            [Fact("slip", "Largest slip on an open milestone", "DAYS", open.Count == 0 ? null : Math.Max(0, open[0].SlipDays)), Fact("overdue", "Open milestones past forecast", "COUNT", project is null ? null : open.Count(m => m.IsOverdue)),
                Fact("evidence", "Evidence on the next gate", "COUNT", next?.Evidence.Count)],
            "Slip is the forecast date less the baseline date. A forecast date is the project's own, not a prediction made here.",
            project is null ? "No capital project is in your view." : gate,
            Rows("Open milestones", ["Days slipped"], open.Take(InsightToolParameters.ListLimit)
                .Select(m => new ToolTableRowData(m.Code, m.IsCritical ? $"{m.Name} (critical)" : m.Name, "DAYS", [m.SlipDays]))),
            choosers: [chooser]);
    }

    public static ToolResultData BaselineBand(PaceForecast? forecast)
    {
        return Insight("baseline-band", new Dictionary<string, decimal>(),
            [Fact("forecast", "Beds at term start", "BEDS", Whole(forecast?.ForecastNet)), Fact("low", "Low end", "BEDS", Whole(forecast?.Low)), Fact("high", "High end", "BEDS", Whole(forecast?.High)),
                Fact("target", "Target beds", "BEDS", forecast?.Target), Fact("error", "Typical miss of past forecasts", "PERCENT", forecast?.Backtest.Wape)],
            "The pace-ratio baseline. The range is the lowest and highest the past terms imply; the miss is how far the same method was out on them. Neither is a probability.",
            forecast is null ? "No upcoming term has a pace snapshot." : forecast.ForecastNet is null ? "There is no past term to forecast from."
                : forecast.High < forecast.Target ? "Even the high end is under the target." : forecast.Low >= forecast.Target ? "Even the low end reaches the target." : "The target is inside the range or cannot be placed.");

        static decimal? Whole(decimal? v) => v is { } d ? Math.Round(d, MidpointRounding.AwayFromZero) : null;
    }

    public static ToolResultData ScenariosSide(IReadOnlyList<(string Name, ScenarioResult Result)> saved)
    {
        var columns = saved.Select((s, i) => saved.Take(i).Any(x => x.Name == s.Name) ? $"{s.Name} ({i + 1})" : s.Name).ToArray();
        var lines = saved.Count == 0 ? [] : saved[0].Result.Lines;
        return Insight("scenarios-side", new Dictionary<string, decimal>(),
            [Fact("scenarios", "Scenarios shown", "COUNT", saved.Count)],
            "Your newest saved scenarios, each worked again on its own saved scope and settings with today's figures. Different scopes are not comparable.",
            saved.Count == 0 ? "You have no saved scenario." : saved.Count == 1 ? "Save a second scenario to compare." : null,
            Rows("Side by side", columns, lines.Select(l => new ToolTableRowData(l.Key, l.Label, l.Unit, saved.Select(s => s.Result.Lines.FirstOrDefault(x => x.Key == l.Key)?.Scenario).ToList()))),
            currency: saved.Select(s => s.Result.CurrencyCode).FirstOrDefault(c => c is not null));
    }

    public static ToolResultData AsOfChange(DateOnly since, DateOnly asOf, OccupancyMetricSet? then, OccupancyMetricSet? now, MetricValue? leasedThen, MetricValue? leasedNow)
    {
        var lines = then is null || now is null ? [] : new List<ToolComparisonLineData>
        {
            Line("leased", "Leased occupancy", "PERCENT", then.LeasedOccupancy.Value, now.LeasedOccupancy.Value),
            Line("physical", "Physical occupancy", "PERCENT", then.PhysicalOccupancy.Value, now.PhysicalOccupancy.Value),
            Line("available", "Available beds", "BEDS", then.AvailableBeds.Value, now.AvailableBeds.Value),
            Line("offline", "Beds out of use", "BEDS", then.OfflineBeds.Value, now.OfflineBeds.Value),
            Line("net-leased", "Net leased beds for the term", "BEDS", leasedThen?.Value, leasedNow?.Value),
        };
        return new ToolResultData("asof-change", false, null, [], [], lines.Count == 0 ? null : new ToolComparisonData(Day(since), Day(asOf), lines), null, [],
            "Each date is read as the pages read it, from the latest snapshot on or before it. A change says what moved, not why.",
            since >= asOf ? "Choose a date before the date on show." : null);
    }
}
