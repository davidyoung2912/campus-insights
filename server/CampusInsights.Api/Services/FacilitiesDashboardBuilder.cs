using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>
/// Turns a facilities result or a marketing result into a <see cref="DashboardData"/>. Framework-free and pure, so it is tested without a database. It never calculates a
/// metric: every number is a calculator result, shown or arranged. A figure without a value stays null with its reason.
/// </summary>
public static class FacilitiesDashboardBuilder
{
    private static string Money(decimal v) => (v < 0 ? "-" : "") + "$" + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture);

    private static string Days(decimal v) => v.ToString("0.0", CultureInfo.InvariantCulture) + (v == 1m ? " day" : " days");

    private static string Percent(decimal v) => (v * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Date(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    private static KpiCard Card(string key, MetricValue v, MetricStatus status, string? subtitle, string? severity = null) =>
        new(key, MetricRegistry.Get(v.MetricCode).Name, FinanceDashboardBuilder.Metric(v, status), v.HasValue ? subtitle : "No value for this scope and period", severity);

    // ---- Facilities -------------------------------------------------------------------------------------------------------------------------------------------------

    public static IReadOnlyList<KpiCard> FacilitiesCards(FacilitiesResult r)
    {
        var m = r.Metrics;
        return
        [
            Card("open-work-orders", m.OpenWorkOrders, r.Status, $"{r.OverdueOpen} past target, {r.OnHold} on hold", r.OverdueOpen > 0 ? "WARNING" : null),
            Card("backlog-age", m.BacklogAge, r.Status, "Average age of open work orders"),
            Card("sla", m.SlaCompliance, r.Status, m.SlaCompliance is { Numerator: { } ontime, Denominator: { } done } ? $"{ontime:N0} of {done:N0} completed work orders within target" : null),
            Card("turn-cycle", m.TurnCycleTime, r.Status, r.Percentiles.Median is { } med && r.Percentiles.P90 is { } p90 ? $"Median {Days(med)}, 90th percentile {Days(p90)}" : null),
            Card("ready-by-date", m.ReadyByDateRate, r.Status, m.ReadyByDateRate is { Numerator: { } ok, Denominator: { } all } ? $"{ok:N0} of {all:N0} turns ready by their required date" : null),
            Card("exposure", m.FutureAvailabilityExposure, r.Status, $"{r.Exposure.ExposedBeds:N0} beds in units late or due within {FacilitiesParameters.ExposureHorizonDays} days", r.Exposure.OverdueTurns > 0 ? "WARNING" : null),
        ];
    }

    public static string FacilitiesBriefing(FacilitiesResult r)
    {
        if (r.PropertiesWithData == 0) return "There are no work orders or unit turns for this scope and period.";
        var m = r.Metrics;
        var text = $"{m.OpenWorkOrders.Value:N0} work orders are open";
        text += m.BacklogAge.Value is { } age ? $", {Days(age)} old on average" : "";
        text += r.OverdueOpen > 0 ? $"; {r.OverdueOpen:N0} of them are past their target." : ".";
        text += m.SlaCompliance.Value is { } sla ? $" {Percent(sla)} of work completed in the period met its target." : " No work was completed in the period, so there is no SLA rate.";
        text += $" {r.Exposure.OpenTurns:N0} unit turns are open";
        text += r.Exposure.OverdueTurns > 0 ? $", {r.Exposure.OverdueTurns:N0} of them past their required-ready date." : ", none of them late.";
        return text;
    }

    public static string FacilitiesBasis(FacilitiesResult r) =>
        $"Open work orders and open turns are as of {Date(r.AsOf)}. Completed work orders and ready turns are those finished between {Date(r.From)} and {Date(r.To)}. {FacilitiesMapper.SlaBasis} The data is synthetic.";

    public static Widget AgeTable(FacilitiesResult r)
    {
        var a = r.Ages;
        var rows = new[] { ("Up to 7 days", a.Age0To7), ("8 to 14 days", a.Age8To14), ("15 to 30 days", a.Age15To30), ("Over 30 days", a.Age31Plus) }
            .Select(x => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?> { ["age"] = x.Item1, ["open"] = x.Item2 }).ToList();
        var table = new DataTableWidget("Open work orders by age", [Col("age", "Age", "TEXT", false), Col("open", "Open work orders", "COUNT")], rows, TotalRows: rows.Count);
        table = TableTotals.WithSums(table, "open");
        return new Widget("backlog-by-age", "TABLE", "Open work orders by age", 30, true, "Each open work order is counted once, in the bucket for its age on the as-of date.", Table: table);
    }

    /// <summary>
    /// Phase 27 C8c: open work orders by age band for each property, the property with the most over 30 days first. Counts only, each cell prints its number. It carries MNT-002 so the measure page,
    /// Winston and the findings attach to it; the age bands are counts, and the average age on the card is that measure's own ratio of sums.
    /// </summary>
    public static Widget BacklogAgeHeat(FacilitiesResult r)
    {
        var shown = r.Properties.Where(p => p.HasData && p.Ages is { } a && a.Age0To7 + a.Age8To14 + a.Age15To30 + a.Age31Plus > 0)
            .OrderByDescending(p => p.Ages!.Age31Plus).ThenBy(p => p.Property.PropertyCode, StringComparer.Ordinal).ToList();
        var cases = r.Properties.Where(p => p.Ages is not null).Select(p => new BacklogCase(p.Property.PropertyId, p.Property.PropertyCode, p.Property.PropertyName, "ALL", p.Open, p.Ages!.Age31Plus, 0));
        var small = BacklogAgeCalculator.Calculate(cases).Excluded.Count is > 0 and var n ? $" {n} properties with fewer than {BacklogAgeDefaults.MinimumOpen} open work orders are drawn but left out of the comparison." : "";
        var series = shown.Select(p => new ChartSeries(p.Property.PropertyName, p.Property.PropertyName, "COUNT",
            [new ChartPoint("Up to 7 days", p.Ages!.Age0To7, Route: "/facilities"), new ChartPoint("8 to 14 days", p.Ages.Age8To14, Route: "/facilities"), new ChartPoint("15 to 30 days", p.Ages.Age15To30, Route: "/facilities"), new ChartPoint("Over 30 days", p.Ages.Age31Plus, Route: "/facilities")])).ToList();
        var title = "Open work orders by age and property";
        return new Widget("backlog-age-heat", "HEATMAP", title, 35, true, Route: "/facilities", Chart: new ChartWidget("HEATMAP", title, series, BacklogAgeDefaults.Basis + small, "Age", "Open work orders", "No work order is open.", "/facilities", "MNT-002"));
    }

    /// <summary>
    /// CRW-004 on a chart: reviewed Campus Crew jobs by property, accepted first time and sent back. Counts only; it carries CRW-004 so the measure page, Winston, Mycroft's findings (OPS-006) and the
    /// recommended steps attach to it. Null when no property has a reviewed job.
    /// </summary>
    public static Widget? CrewReworkHeat(IReadOnlyList<CrewReworkCase> cases)
    {
        var shown = cases.Where(c => c.Reviewed > 0).OrderByDescending(c => c.Reworked).ThenBy(c => c.PropertyCode, StringComparer.Ordinal).ToList();
        if (shown.Count == 0) return null;
        var small = CrewReworkCalculator.Calculate(cases).Excluded.Count is > 0 and var n ? $" {n} properties with fewer than {CrewReworkDefaults.MinimumReviewed} reviewed jobs are drawn but left out of the comparison." : "";
        var series = shown.Select(c => new ChartSeries(c.PropertyName, c.PropertyName, "COUNT",
            [new ChartPoint("Accepted first time", c.Reviewed - c.Reworked, Route: "/crew-review"), new ChartPoint("Sent back", c.Reworked, Route: "/crew-review")])).ToList();
        var title = "Crew jobs reviewed by property";
        return new Widget("crew-rework-heat", "HEATMAP", title, 36, true, Route: "/crew-review", Chart: new ChartWidget("HEATMAP", title, series, CrewReworkDefaults.Basis + small, "Outcome", "Reviewed jobs", "No crew job has been reviewed.", "/crew-review", "CRW-004"));
    }

    public static Widget PriorityTable(FacilitiesResult r)
    {
        var rows = r.Priorities.Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["priority"] = FacilitiesParameters.Label(p.PriorityCode), ["target"] = p.TargetDays, ["open"] = p.Open, ["overdue"] = p.Overdue, ["age"] = p.BacklogAge.Value,
            ["completed"] = p.Completed, ["sla"] = p.SlaCompliance.Value,
        }).ToList();
        var table = new DataTableWidget("Backlog and SLA by priority",
        [
            Col("priority", "Priority", "TEXT", false), Col("target", "Target days", "COUNT"), Col("open", "Open", "COUNT"), Col("overdue", "Past target", "COUNT"),
            Col("age", "Average age (days)", "DAYS"), Col("completed", "Completed in period", "COUNT"), Col("sla", "Within target", "PERCENT"),
        ], rows, TotalRows: rows.Count);
        table = TableTotals.WithSums(table, "open", "overdue", "completed");
        return new Widget("priority-sla", "TABLE", "Backlog and SLA by priority", 40, true, "Open work past its target stays in the backlog; the within-target rate covers completed work only.", Table: table);
    }

    public static Widget? PropertyRanking(FacilitiesResult r, bool singleProperty)
    {
        if (singleProperty) return null;
        var items = r.Properties.Where(p => p.HasData).OrderByDescending(p => p.Overdue).ThenByDescending(p => p.Open).ThenBy(p => p.Property.PropertyCode, StringComparer.Ordinal)
            .Take(FacilitiesParameters.RankingLimit)
            .Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
            {
                ["label"] = p.Property.PropertyName, ["value"] = p.Overdue, ["unit"] = "COUNT",
                ["note"] = $"{p.Open:N0} open" + (p.BacklogAge.Value is { } age ? $", {Days(age)} average age" : "") + (p.OverdueOpenTurns > 0 ? $", {p.OverdueOpenTurns:N0} turns late" : ""),
                ["propertyId"] = p.Property.PropertyId,
            }).ToList();
        return new Widget("properties-by-backlog", "RANKING", "Properties by work orders past target", 50, true, "Most open work orders past their target first.", Items: items);
    }

    public static Widget PropertyTable(FacilitiesResult r)
    {
        var rows = r.Properties.OrderBy(p => p.Property.PropertyName, StringComparer.Ordinal).Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["property"] = p.Property.PropertyName, ["open"] = p.HasData ? p.Open : null, ["overdue"] = p.HasData ? p.Overdue : null, ["age"] = p.BacklogAge.Value, ["sla"] = p.SlaCompliance.Value,
            ["ready"] = p.ReadyByDateRate.Value, ["late"] = p.HasData ? p.OverdueOpenTurns : null,
        }).ToList();
        var table = new DataTableWidget("Property facilities",
        [
            Col("property", "Property", "TEXT", false), Col("open", "Open work orders", "COUNT"), Col("overdue", "Past target", "COUNT"), Col("age", "Average age (days)", "DAYS"),
            Col("sla", "Within target", "PERCENT"), Col("ready", "Turns ready by date", "PERCENT"), Col("late", "Turns late", "COUNT"),
        ], rows, TotalRows: rows.Count);
        table = TableTotals.WithSums(table, "open", "overdue", "late");
        return new Widget("property-facilities", "TABLE", "Property facilities", 60, true, "Each rate is that property's own; the portfolio rate is a ratio of sums, not an average of these. A blank means the property has no data.", Table: table);
    }

    public static DashboardData Facilities(FacilitiesResult r, ScopeContext scope, Widget? crewRework = null)
    {
        var cards = FacilitiesCards(r);
        var widgets = new List<Widget>
        {
            new("facilities-kpis", "KPI_STRIP", "Facilities scorecard", 10, true, "Work-order backlog and SLA, unit turns and availability exposure.", Kpis: cards),
            new("facilities-basis", "NARRATIVE", "Briefing and basis", 20, true, Text: FacilitiesBriefing(r) + " " + FacilitiesBasis(r)),
            AgeTable(r), BacklogAgeHeat(r), PriorityTable(r),
        };
        if (PropertyRanking(r, scope.PropertyIds is { Length: > 0 }) is { } ranking) widgets.Add(ranking);
        if (crewRework is not null) widgets.Add(crewRework);
        widgets.Add(PropertyTable(r));
        widgets.AddRange(FacilitiesCharts.All(r));
        var title = scope.PropertyName ?? "Facilities";
        var subtitle = $"{r.PropertiesWithData} of {r.PropertiesInScope} {(r.PropertiesInScope == 1 ? "property" : "properties")} with work orders or turns, {Date(r.From)} to {Date(r.To)}";
        return new DashboardData("FACILITIES", "P11", title, scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), subtitle,
            ["regionId", "marketId", "campusId", "propertyId", "asOfDate", "fromDate", "toDate"], LastUpdatedText: $"Data as of {Date(r.AsOf)}");
    }

    // ---- Marketing --------------------------------------------------------------------------------------------------------------------------------------------------

    public static IReadOnlyList<KpiCard> MarketingCards(MarketingResult r)
    {
        var m = r.Metrics;
        return
        [
            Card("spend", m.Spend, r.Status, $"{r.Channels.Count} channels, amounts in {r.CurrencyCode}"),
            Card("cost-per-lead", m.CostPerLead, r.Status, $"Per unique prospect ({m.Prospects:N0}); {m.InquiryEvents:N0} inquiry events"),
            Card("cost-per-application", m.CostPerApplication, r.Status, $"Over {m.Applications:N0} applications"),
            Card("cost-per-lease", m.CostPerExecutedLease, r.Status, $"Over {m.Leases:N0} executed leases"),
            Card("lead-to-lease", m.LeadToLease, r.Status, m.LeadToLease is { Numerator: { } l, Denominator: { } p } ? $"{l:N0} leases from {p:N0} prospects" : null),
        ];
    }

    public static string MarketingBriefing(MarketingResult r)
    {
        var m = r.Metrics;
        if (!m.Spend.HasValue && m.Prospects == 0) return "There is no marketing spend or prospect activity for this scope and period.";
        var text = m.Spend.Value is { } spend ? $"Marketing spend is {Money(spend)}" : "There is no marketing spend";
        text += m.CostPerLead.Value is { } cpl ? $", or {Money(cpl)} per unique prospect." : ".";
        var priced = r.Channels.Where(c => c.Metrics.CostPerLead.HasValue).OrderBy(c => c.Metrics.CostPerLead.Value).ToList();
        if (priced.Count >= 2)
            text += $" {priced[0].LeadSourceName} is the cheapest source per prospect ({Money(priced[0].Metrics.CostPerLead.Value!.Value)}) and {priced[^1].LeadSourceName} the dearest ({Money(priced[^1].Metrics.CostPerLead.Value!.Value)}).";
        return text;
    }

    public static Widget ChannelTable(MarketingResult r)
    {
        var rows = r.Channels.Select(c => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["channel"] = c.LeadSourceName, ["group"] = c.ChannelGroupCode, ["spend"] = c.Metrics.Spend.Value, ["prospects"] = c.Metrics.Prospects, ["costPerLead"] = c.Metrics.CostPerLead.Value,
            ["applications"] = c.Metrics.Applications, ["costPerApplication"] = c.Metrics.CostPerApplication.Value, ["leases"] = c.Metrics.Leases, ["costPerLease"] = c.Metrics.CostPerExecutedLease.Value,
            ["conversion"] = c.Metrics.LeadToLease.Value,
        }).ToList();
        var table = new DataTableWidget("Marketing channels",
        [
            Col("channel", "Channel", "TEXT", false), Col("group", "Group", "TEXT", false), Col("spend", "Spend", "CURRENCY"), Col("prospects", "Prospects", "COUNT"), Col("costPerLead", "Cost per lead", "CURRENCY"),
            Col("applications", "Applications", "COUNT"), Col("costPerApplication", "Cost per application", "CURRENCY"), Col("leases", "Executed leases", "COUNT"), Col("costPerLease", "Cost per lease", "CURRENCY"),
            Col("conversion", "Lead to lease", "PERCENT"),
        ], rows, TotalRows: rows.Count);
        table = TableTotals.WithSums(table, "spend", "prospects", "applications", "leases");
        table = TableTotals.WithMetrics(table, ("spend", MetricRegistry.MarketingSpend), ("costPerLead", MetricRegistry.CostPerLead), ("costPerApplication", MetricRegistry.CostPerApplication), ("costPerLease", MetricRegistry.CostPerExecutedLease), ("conversion", MetricRegistry.ChannelLeadToLease));
        return new Widget("marketing-channels", "TABLE", "Marketing channels", 40, true, "Each cost is that channel's spend over its own outcomes; the overall cost is total spend over total outcomes, not an average of these. A blank has no value.", Table: table);
    }

    /// <summary>Marketing spend by channel as bars (treemap and donut views are offered too). A channel without spend has no bar.</summary>
    public static Widget? ChannelSpendChart(MarketingResult r)
    {
        var points = r.Channels.Where(c => c.Metrics.Spend.Value is > 0m).OrderByDescending(c => c.Metrics.Spend.Value).Select(c => new ChartPoint(c.LeadSourceName, (double)c.Metrics.Spend.Value!.Value, c.LeadSourceName)).ToList();
        if (points.Count < 2) return null;
        var chart = new ChartWidget("BAR", "Marketing spend by channel", [new ChartSeries("channel-spend", "Spend", "CURRENCY", points)],
            "Spend for each first-source channel, largest first. Spend is not value: compare it with the lease columns in the table.");
        return new Widget("channel-spend-chart", "BAR", "Marketing spend by channel", 35, true, chart.Description, Chart: chart);
    }

    /// <summary>
    /// Where each channel's prospects ended up: executed a lease, applied but did not lease, or did not apply (first-source attribution, counts only). The three outcomes add up to the
    /// channel's prospects; a channel whose applications or leases exceed its prospects (windows differ) is left out of the flow rather than shown with a negative part.
    /// </summary>
    public static Widget? ChannelFlow(MarketingResult r)
    {
        var rows = r.Channels.Where(c => c.Metrics.Prospects > 0 && c.Metrics.Leases <= c.Metrics.Applications && c.Metrics.Applications <= c.Metrics.Prospects).ToList();
        if (rows.Count < 2) return null;
        ChartSeries Outcome(string id, string name, Func<ChannelResult, int> value) => new(id, name, "COUNT", rows.Select(c => new ChartPoint(c.LeadSourceName, value(c), c.LeadSourceName)).ToList());
        var chart = new ChartWidget("SANKEY", "Where each channel's prospects end up",
        [
            Outcome("flow-leased", "Executed lease", c => c.Metrics.Leases),
            Outcome("flow-applied", "Applied, no lease", c => c.Metrics.Applications - c.Metrics.Leases),
            Outcome("flow-none", "No application", c => c.Metrics.Prospects - c.Metrics.Applications),
        ], "Each prospect is counted once, under the channel it first came from. The widest flows are volume, not quality: read the lease share of each channel in the table.");
        return new Widget("channel-flow", "SANKEY", chart.Title, 36, true, chart.Description, Chart: chart);
    }

    /// <summary>
    /// Phase 27 C8e: each channel as one dot, cost per lead across and the share of its prospects that reached an executed lease up, so a channel that costs more and converts less stands apart.
    /// A channel with too few prospects has no dot (it is counted in the description, never drawn at zero). It carries MKT-002 so the measure page, Winston, findings and next steps attach to it.
    /// </summary>
    public static Widget? ChannelScatter(MarketingResult r)
    {
        var shown = r.Channels.Where(c => c.Metrics.CostPerLead.HasValue && c.Metrics.LeadToLease.HasValue && c.Metrics.Prospects >= MarketingChannelDefaults.MinimumProspects).ToList();
        if (shown.Count < 3) return null;
        var left = r.Channels.Count(c => c.Metrics.Prospects > 0) - shown.Count;
        var small = left > 0 ? $" {left} {(left == 1 ? "channel with" : "channels with")} fewer than {MarketingChannelDefaults.MinimumProspects} prospects, or no cost, {(left == 1 ? "is" : "are")} not drawn." : "";
        var points = shown.Select(c => new ChartPoint((double)c.Metrics.CostPerLead.Value!.Value, (double)c.Metrics.LeadToLease.Value!.Value, c.LeadSourceName)).ToList();
        var title = "Cost per lead against lead to lease, by channel";
        var chart = new ChartWidget("SCATTER", title, [new ChartSeries("channel-value", "Channels", "PERCENT", points, "CURRENCY")],
            "Each dot is a channel: cost per lead across, share of its prospects that reached an executed lease up. " + MarketingChannelDefaults.Basis + small, "Cost per lead", "Lead to lease", null, null, MetricRegistry.CostPerLead);
        return new Widget("channel-scatter", "SCATTER", title, 37, true, chart.Description, Chart: chart);
    }

    /// <summary>One small chart a lead source: prospects, applications and leases. Counts only; a later step can lag the period's prospects.</summary>
    public static Widget? ChannelFunnel(MarketingResult r)
    {
        var rows = r.Channels.Where(c => c.Metrics.Prospects > 0).OrderByDescending(c => c.Metrics.Prospects).ThenBy(c => c.LeadSourceCode, StringComparer.Ordinal).Take(9).ToList();
        if (rows.Count < 2) return null;
        var series = rows.Select(c => new ChartSeries("funnel-" + c.LeadSourceCode, c.LeadSourceName, "COUNT",
            [new ChartPoint("Prospects", c.Metrics.Prospects), new ChartPoint("Applications", c.Metrics.Applications), new ChartPoint("Leases", c.Metrics.Leases)])).ToList();
        var chart = new ChartWidget("MULTIPLES", "Funnel by lead source", series,
            "Prospects, applications and executed leases for each first-source channel. Recent applications may not have had time to become leases.");
        return new Widget("channel-funnel", "MULTIPLES", chart.Title, 34, true, chart.Description, Chart: chart);
    }

    public static Widget? ChannelRanking(MarketingResult r)
    {
        var items = r.Channels.Where(c => c.Metrics.CostPerLead.HasValue).OrderBy(c => c.Metrics.CostPerLead.Value).ThenBy(c => c.LeadSourceCode, StringComparer.Ordinal)
            .Select(c => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
            {
                ["label"] = c.LeadSourceName, ["value"] = c.Metrics.CostPerLead.Value, ["unit"] = "CURRENCY",
                ["note"] = $"{c.Metrics.Prospects:N0} prospects, " + (c.Metrics.LeadToLease.Value is { } conv ? $"{Percent(conv)} lead to lease" : "no lead-to-lease rate"),
            }).ToList();
        return items.Count == 0 ? null : new Widget("channels-by-cost", "RANKING", "Channels by cost per lead", 30, true, "Cheapest per unique prospect first. Cost per lead is not value: see the lease columns before shifting spend.", Items: items);
    }

    /// <summary>Each campaign from its start to its end, as days. No state is judged: an end date is the planned one.</summary>
    public static Widget? CampaignRiver(MarketingResult r)
    {
        static double Day(DateOnly d) => d.DayNumber - new DateOnly(1970, 1, 1).DayNumber;
        var points = r.Campaigns.OrderBy(c => c.StartDate).ThenBy(c => c.CampaignCode, StringComparer.Ordinal)
            .Select(c => new ChartPoint(c.CampaignCode, null, $"{c.CampaignCode}, {c.PropertyName}", Low: Day(c.StartDate), High: Day(c.EndDate))).ToList();
        if (points.Count < 2) return null;
        var chart = new ChartWidget("RIVER", "Campaigns by date", [new ChartSeries("campaigns", "Campaigns", null, points)],
            "Each campaign that ran in the period, from its start date to its end date. The dates say nothing about what it brought in.");
        return new Widget("campaign-river", "RIVER", chart.Title, 38, true, chart.Description, Chart: chart);
    }

    public static DashboardData Marketing(MarketingResult r, ScopeContext scope)
    {
        var cards = MarketingCards(r);
        var widgets = new List<Widget>
        {
            new("marketing-kpis", "KPI_STRIP", "Marketing scorecard", 10, true, "Spend and what it bought, by first-source attribution.", Kpis: cards),
            new("marketing-basis", "NARRATIVE", "Briefing and attribution", 20, true, Text: $"{MarketingBriefing(r)} Period {Date(r.From)} to {Date(r.To)}. {MarketingParameters.AttributionBasis} The data is synthetic."),
        };
        if (ChannelRanking(r) is { } ranking) widgets.Add(ranking);
        if (ChannelSpendChart(r) is { } spendChart) widgets.Add(spendChart);
        if (ChannelFlow(r) is { } flow) widgets.Add(flow);
        if (ChannelFunnel(r) is { } funnel) widgets.Add(funnel);
        if (ChannelScatter(r) is { } scatter) widgets.Add(scatter);
        if (CampaignRiver(r) is { } river) widgets.Add(river);
        widgets.Add(ChannelTable(r));
        var title = scope.PropertyName ?? "Marketing";
        var subtitle = $"{r.PropertiesWithData} of {r.PropertiesInScope} {(r.PropertiesInScope == 1 ? "property" : "properties")} with spend or prospects, {Date(r.From)} to {Date(r.To)}";
        return new DashboardData("MARKETING", "P09", title, scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), subtitle,
            ["regionId", "marketId", "campusId", "propertyId", "asOfDate", "fromDate", "toDate"], LastUpdatedText: $"Data as of {Date(r.AsOf)}");
    }
}

public interface IFacilitiesDashboardService
{
    Task<DashboardResult> FacilitiesAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct);

    Task<DashboardResult> MarketingAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct);
}

/// <summary>Composes the facilities and marketing results into their dashboards. It adds no calculation and no data access of its own, so scope is enforced where the stores enforce it.</summary>
public sealed class FacilitiesDashboardService(IFacilitiesService facilities, IMarketingService marketing, ICrewPerformanceStore crew, IClock clock) : IFacilitiesDashboardService
{
    public async Task<DashboardResult> FacilitiesAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        var result = await facilities.FacilitiesAsync(userKey, asOf, from, to, filter, ct);
        var named = filter.PropertyId is not null && result.Properties.Count == 1 ? scope with { PropertyName = result.Properties[0].Property.PropertyName } : scope;
        var now = clock.UtcNow;
        // The chart reads the person's whole scope or one property. A region, market or campus filter is not applied to crew jobs, so the chart is left off rather than shown wider than the page.
        IReadOnlyList<CrewReworkCase> cases = filter.RegionId is null && filter.MarketId is null && filter.CampusId is null
            ? await crew.ReworkByPropertyAsync(userKey, now, now.AddDays(-CrewPerformanceParameters.WindowDays), ct) : [];
        if (filter.PropertyId is { } one) cases = cases.Where(c => c.PropertyId == one).ToList();
        return new DashboardResult(FacilitiesDashboardBuilder.Facilities(result, named, FacilitiesDashboardBuilder.CrewReworkHeat(cases)), result.Quality, result.PropertiesWithData > 0, result.PropertiesInScope);
    }

    public async Task<DashboardResult> MarketingAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        var result = await marketing.ChannelsAsync(userKey, asOf, from, to, filter, ct);
        return new DashboardResult(FacilitiesDashboardBuilder.Marketing(result, scope), result.Quality, result.Metrics.Spend.HasValue, result.PropertiesInScope);
    }
}
