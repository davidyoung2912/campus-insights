using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Starting values for dashboard presentation. Untuned: flagged in docs/kpi-fixtures.md, changed here and nowhere else.</summary>
public static class DashboardParameters
{
    /// <summary>A prior-year pace delta at or below minus this many percentage points puts a WARNING on the pace card.</summary>
    public const decimal PaceBehindWarningPoints = 5m;

    /// <summary>A prior-year pace delta smaller than this many percentage points (either way) reads as flat.</summary>
    public const decimal FlatBandPoints = 0.05m;

    /// <summary>The ranking widget lists at most this many properties; the full list is in the table.</summary>
    public const int RankingLimit = 10;
}

/// <summary>What the composite dashboards are made from: the results of the leasing and occupancy services, already scoped and qualified. Parts a dashboard does not use are null.</summary>
public sealed record DashboardInputs(DateOnly AsOf, string TermTypeCode, LeasingSummaryResult Summary, OccupancyResult Occupancy, LeasingPaceResult? Pace = null,
    OccupancyTrendResult? Trend = null, FunnelResult? Funnel = null, StageAgingResult? Aging = null, CancellationResult? Cancellations = null, PreleasingResult? Preleasing = null);

/// <summary>
/// Turns service results into <see cref="DashboardData"/>. Framework-free and pure, so it is tested without a database. It never calculates a metric: every number is a
/// calculator result, shown or arranged. A metric without a value stays null with its reason.
/// </summary>
public static class DashboardBuilder
{
    public const string PropertyRoutePrefix = "/performance/properties/";

    private static readonly HashSet<string> LowerIsBetter = [MetricRegistry.OfflineBeds, MetricRegistry.CancelledLeasedBeds, MetricRegistry.CancellationRate];
    private static readonly HashSet<string> NoDirection =
    [
        MetricRegistry.TotalPhysicalInventory, MetricRegistry.RentableBeds, MetricRegistry.AvailableBeds, MetricRegistry.UniqueProspects, MetricRegistry.InquiryEvents,
        MetricRegistry.ExecutedLeaseAgreements, MetricRegistry.GrossLeasedBeds, MetricRegistry.AverageDaysInStage,
    ];

    // ---- Metrics and cards ----------------------------------------------------------------------------------------------------------------------------------------

    public static KpiMetric Metric(MetricValue v, MetricStatus status, PaceComparison? prior = null)
    {
        var def = MetricRegistry.Get(v.MetricCode);
        var certification = status == MetricStatus.Provisional ? "PROVISIONAL" : MetricRegistry.IsCertified(def.CertificationStatusCode) ? "CERTIFIED" : "UNCERTIFIED";
        decimal? priorValue = null, variance = null;
        string? varianceUnit = null, trend = null, favorability = null, comparison = null;
        if (prior is not null && prior.Delta.Value is { } delta)
        {
            priorValue = prior.PriorYearPace.Value;
            variance = delta;
            varianceUnit = "PERCENT_POINTS";
            trend = Math.Abs(delta) < DashboardParameters.FlatBandPoints ? "FLAT" : delta > 0 ? "UP" : "DOWN";
            favorability = trend == "FLAT" ? "NEUTRAL" : (trend == "UP") != LowerIsBetter.Contains(v.MetricCode) ? "FAVORABLE" : "UNFAVORABLE";
            comparison = $"vs the same point last year ({prior.MatchedProperties} matched {(prior.MatchedProperties == 1 ? "property" : "properties")})";
        }
        else if (prior is not null)
        {
            comparison = "No prior-year comparison for this scope";
        }
        else if (!NoDirection.Contains(v.MetricCode)) favorability = "NOT_APPLICABLE";
        return new KpiMetric(v.MetricCode, def.Name, def.UnitCode, v.Value, certification, def.Version, PriorValue: priorValue, Variance: variance, VarianceUnit: varianceUnit, Trend: trend,
            Favorability: favorability, Numerator: v.Numerator, Denominator: v.Denominator, UnavailableReason: v.Reason?.ToString(), ComparisonLabel: comparison);
    }

    private static KpiCard Card(string key, MetricValue v, MetricStatus status, string? subtitle = null, PaceComparison? prior = null, string? severity = null, string? route = null)
    {
        var metric = Metric(v, status, prior);
        return new KpiCard(key, metric.Label, metric, v.HasValue ? subtitle : "No value for this scope and date", severity ?? Severity(metric), route);
    }

    private static string? Severity(KpiMetric m) => m.Code == MetricRegistry.LeasingPace && m.Variance <= -DashboardParameters.PaceBehindWarningPoints ? "WARNING" : null;

    private static string Beds(MetricValue v, string noun) =>
        v is { Numerator: { } n, Denominator: { } d } ? $"{n.ToString("N0", CultureInfo.InvariantCulture)} of {d.ToString("N0", CultureInfo.InvariantCulture)} {noun}" : "";

    private static KpiCard PaceCard(DashboardInputs i)
    {
        var m = i.Summary.Metrics;
        return Card("pace", m.LeasingPace, i.Summary.Quality.Status, Beds(m.LeasingPace, "target beds") + " (net leased)", m.PriorYear);
    }

    private static KpiCard NetLeasedCard(DashboardInputs i) => Card("net-leased", i.Summary.Metrics.NetLeasedBeds, i.Summary.Quality.Status, "Gross leased beds less cancelled");

    private static KpiCard AttainmentCard(DashboardInputs i) =>
        Card("attainment", i.Summary.Metrics.TargetAttainment, i.Summary.Quality.Status, "Net leased beds against the term's leasing target");

    private static KpiCard CancellationCard(DashboardInputs i) =>
        Card("cancellation", i.Cancellations!.Metrics.CancellationRate, i.Cancellations.Quality.Status, $"Of agreements past the {LeasingParameters.CancellationWindowDays}-day window");

    // Lease execution and physical occupancy are different facts and are never merged into one card.
    private static KpiCard PhysicalCard(DashboardInputs i) =>
        Card("physical-occupancy", i.Occupancy.Metrics.PhysicalOccupancy, i.Occupancy.Status, Beds(i.Occupancy.Metrics.PhysicalOccupancy, "rentable beds") + " have a resident today");

    private static KpiCard LeasedCard(DashboardInputs i) =>
        Card("leased-occupancy", i.Occupancy.Metrics.LeasedOccupancy, i.Occupancy.Status, Beds(i.Occupancy.Metrics.LeasedOccupancy, "rentable beds") + " have a signed lease");

    private static KpiCard AvailableCard(DashboardInputs i) =>
        Card("available-beds", i.Occupancy.Metrics.AvailableBeds, i.Occupancy.Status, "Rentable beds without a lease");

    private static KpiCard PreleasingCard(DashboardInputs i) =>
        Card("preleasing", i.Preleasing!.Preleasing, i.Preleasing.Status, Beds(i.Preleasing.Preleasing, "rentable beds") + " leased for the coming term");

    // ---- Charts and tables ----------------------------------------------------------------------------------------------------------------------------------------

    private static double? D(decimal? v) => v is null ? null : (double)v.Value;

    public static ChartWidget? PaceCurve(DashboardInputs i)
    {
        if (i.Pace is null) return null;
        var points = i.Pace.Points.OrderByDescending(p => p.DaysBeforeTermStart).ToList();
        string Label(PacePoint p) => $"{p.DaysBeforeTermStart} days before term start";
        var current = new ChartSeries("pace-current", i.Pace.Year.AcademicYearCode, "PERCENT", points.Select(p => new ChartPoint(p.DaysBeforeTermStart.ToString(CultureInfo.InvariantCulture), D(p.CurrentPace.Value), Label(p))).ToList());
        var prior = new ChartSeries("pace-prior", "Prior year", "PERCENT", points.Select(p => new ChartPoint(p.DaysBeforeTermStart.ToString(CultureInfo.InvariantCulture), D(p.PriorYear.PriorYearPace.Value), Label(p))).ToList());
        return new ChartWidget("LINE", "Leasing pace through the cycle", [current, prior], $"Net leased beds over target rentable beds, by days before the {i.TermTypeCode.ToLowerInvariant()} term starts.",
            "Days before term start", "Leasing pace", "No pace snapshots for this scope and term.");
    }

    public static ChartWidget? OccupancyTrend(DashboardInputs i)
    {
        if (i.Trend is null) return null;
        string X(OccupancyTrendPoint p) => p.SnapshotDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var physical = new ChartSeries("occupancy-physical", "Physical occupancy", "PERCENT", i.Trend.Points.Select(p => new ChartPoint(X(p), D(p.Metrics.PhysicalOccupancy.Value))).ToList());
        var leased = new ChartSeries("occupancy-leased", "Leased occupancy", "PERCENT", i.Trend.Points.Select(p => new ChartPoint(X(p), D(p.Metrics.LeasedOccupancy.Value))).ToList());
        return new ChartWidget("LINE", "Occupancy trend", [physical, leased], "Month-end snapshots. Physical occupancy counts residents in beds; leased occupancy counts signed leases.",
            "Snapshot date", "Occupancy", "No occupancy snapshots in this period.");
    }

    public static ChartWidget? StageAgingChart(DashboardInputs i)
    {
        if (i.Aging is null) return null;
        var series = new ChartSeries("stage-days", "Average days", "DAYS", i.Aging.Stages.OrderBy(s => s.Row.StageSequence)
            .Select(s => new ChartPoint(s.Row.StageName, D(s.Average.Value), $"{s.Row.StageName}: {s.Row.Transitions} completed")).ToList());
        return new ChartWidget("BAR", "Days in each application stage", [series], "Average days an application waited in a stage before it moved on, completed moves only.",
            "Stage", "Days", "No application stage move has completed in this period.");
    }

    private static string RouteOf(Guid propertyId) => PropertyRoutePrefix + propertyId.ToString("D");

    private static Dictionary<string, object?> Item(string label, decimal? value, string unit, string? note, Guid propertyId) =>
        new() { ["label"] = label, ["value"] = value, ["unit"] = unit, ["note"] = note, ["route"] = RouteOf(propertyId), ["propertyId"] = propertyId };

    /// <summary>Properties by leasing pace, best first; a property without a pace value goes last and says why.</summary>
    public static Widget PaceRanking(DashboardInputs i)
    {
        var items = i.Summary.Properties.OrderByDescending(p => p.Metrics.LeasingPace.Value ?? decimal.MinValue).ThenBy(p => p.Row.PropertyCode, StringComparer.Ordinal)
            .Take(DashboardParameters.RankingLimit)
            .Select(p => (IReadOnlyDictionary<string, object?>)Item(p.Row.PropertyName, p.Metrics.LeasingPace.Value, "PERCENT",
                p.Metrics.LeasingPace.HasValue ? Beds(p.Metrics.LeasingPace, "target beds") : p.Row.HasData ? "No target beds for this term" : "No pace snapshot yet", p.Row.PropertyId)).ToList();
        return new Widget("pace-ranking", "RANKING", "Properties by leasing pace", 30, true, "Net leased beds over target rentable beds. Select a property for its detail.", Items: items);
    }

    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    /// <summary>Property comparison for the regional manager: pace, change against last year, and occupancy side by side.</summary>
    public static Widget ComparisonTable(DashboardInputs i)
    {
        var occupancy = i.Occupancy.Properties.ToDictionary(p => p.PropertyId);
        var rows = i.Summary.Properties.OrderBy(p => p.Row.PropertyName, StringComparer.Ordinal).Select(p =>
        {
            occupancy.TryGetValue(p.Row.PropertyId, out var occ);
            return (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
            {
                ["property"] = p.Row.PropertyName, ["pace"] = p.Metrics.LeasingPace.Value, ["paceChange"] = p.Metrics.PriorYear.Delta.Value,
                ["physicalOccupancy"] = occ?.Metrics.PhysicalOccupancy.Value, ["leasedOccupancy"] = occ?.Metrics.LeasedOccupancy.Value, ["availableBeds"] = occ?.Metrics.AvailableBeds.Value,
                ["propertyId"] = p.Row.PropertyId, ["route"] = RouteOf(p.Row.PropertyId),
            };
        }).ToList();
        var table = new DataTableWidget("Property comparison",
        [
            Col("property", "Property", "LINK", false), Col("pace", "Leasing pace", "PERCENT"), Col("paceChange", "Pace vs last year (pp)", "NUMBER"),
            Col("physicalOccupancy", "Physical occupancy", "PERCENT"), Col("leasedOccupancy", "Leased occupancy", "PERCENT"), Col("availableBeds", "Available beds", "NUMBER"),
        ], rows, TotalRows: rows.Count);
        return new Widget("property-comparison", "TABLE", "Property comparison", 40, true, "Pace change is in percentage points against the same point last year.", Table: table);
    }

    /// <summary>Per-property funnel counts and conversion for the analyst. The rates come from the calculator; nothing is recomputed here.</summary>
    public static Widget? FunnelTable(DashboardInputs i)
    {
        if (i.Funnel is null) return null;
        var rows = i.Funnel.Properties.OrderBy(p => p.Row.PropertyName, StringComparer.Ordinal).Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["property"] = p.Row.PropertyName, ["prospects"] = p.Metrics.UniqueProspects.Value, ["leadToApplication"] = p.Metrics.LeadToApplication.Value,
            ["applicationToLease"] = p.Metrics.ApplicationToLease.Value, ["propertyId"] = p.Row.PropertyId, ["route"] = RouteOf(p.Row.PropertyId),
        }).ToList();
        var table = new DataTableWidget("Funnel by property",
        [
            Col("property", "Property", "LINK", false), Col("prospects", "Prospects", "NUMBER"), Col("leadToApplication", "Lead to application", "PERCENT"),
            Col("applicationToLease", "Application to lease", "PERCENT"),
        ], rows, TotalRows: rows.Count);
        var description = $"Prospects from {i.Funnel.From:yyyy-MM-dd} to {i.Funnel.To:yyyy-MM-dd}. Lead to application counts applications within {LeasingParameters.LeadToApplicationWindowDays} days; application to lease within {LeasingParameters.ApplicationToLeaseWindowDays} days. Cases still inside a window are left out of the rate.";
        return new Widget("funnel", "TABLE", "Leasing funnel", 50, true, description, Table: table);
    }

    private static Widget ChartWidgetOf(string key, string title, int priority, ChartWidget chart) =>
        new(key, chart.WidgetType, title, priority, true, chart.Description, Chart: chart);

    private static void Add(List<Widget> widgets, string key, string title, int priority, ChartWidget? chart)
    {
        if (chart is not null) widgets.Add(ChartWidgetOf(key, title, priority, chart));
    }

    // ---- The three dashboards -------------------------------------------------------------------------------------------------------------------------------------

    private static string Updated(DashboardInputs i) => $"Data as of {i.AsOf.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}";

    public static DashboardData Leasing(DashboardInputs i, ScopeContext scope)
    {
        var widgets = new List<Widget>();
        Add(widgets, "pace-curve", "Leasing pace through the cycle", 10, PaceCurve(i));
        widgets.Add(PaceRanking(i));
        Add(widgets, "stage-aging", "Days in each application stage", 60, StageAgingChart(i));
        if (FunnelTable(i) is { } funnel) widgets.Add(funnel);
        Add(widgets, "occupancy-trend", "Occupancy trend", 70, OccupancyTrend(i));
        return new DashboardData("LEASING", "P04", "Leasing analysis", scope, [PaceCard(i), NetLeasedCard(i), AttainmentCard(i), CancellationCard(i), PhysicalCard(i), LeasedCard(i)],
            Order(widgets), $"{i.Summary.Year.AcademicYearCode} {i.TermTypeCode.ToLowerInvariant()} term, {i.Summary.PropertiesWithData} of {i.Summary.PropertiesInScope} properties with data",
            ["regionId", "marketId", "campusId", "propertyId", "academicYearId", "termType", "asOfDate", "fromDate", "toDate"], LastUpdatedText: Updated(i));
    }

    public static DashboardData Regional(DashboardInputs i, ScopeContext scope)
    {
        var widgets = new List<Widget> { PaceRanking(i), ComparisonTable(i) };
        Add(widgets, "occupancy-trend", "Occupancy trend", 20, OccupancyTrend(i));
        var kpis = new List<KpiCard> { PaceCard(i), PhysicalCard(i), LeasedCard(i), AvailableCard(i) };
        if (i.Preleasing is not null) kpis.Add(PreleasingCard(i));
        if (i.Cancellations is not null) kpis.Add(CancellationCard(i));
        return new DashboardData("REGIONAL", "P05", "Regional briefing", scope, kpis, Order(widgets),
            $"{i.Summary.PropertiesInScope} {(i.Summary.PropertiesInScope == 1 ? "property" : "properties")} in scope, {i.Summary.Year.AcademicYearCode} {i.TermTypeCode.ToLowerInvariant()} term",
            ["regionId", "marketId", "campusId", "academicYearId", "termType", "asOfDate"], LastUpdatedText: Updated(i));
    }

    public static DashboardData Property(DashboardInputs i, ScopeContext scope)
    {
        var name = i.Summary.Properties.FirstOrDefault()?.Row.PropertyName ?? i.Occupancy.Properties.FirstOrDefault()?.PropertyName ?? "Property";
        var widgets = new List<Widget>();
        Add(widgets, "pace-curve", "Leasing pace through the cycle", 10, PaceCurve(i));
        Add(widgets, "occupancy-trend", "Occupancy trend", 20, OccupancyTrend(i));
        if (FunnelTable(i) is { } funnel) widgets.Add(funnel);
        widgets.Add(new Widget("inventory", "KPI_STRIP", "Beds", 40, true, "Physical inventory at the latest snapshot.", Kpis: Inventory(i)));
        return new DashboardData("PROPERTY", "P06", name, scope, [PaceCard(i), NetLeasedCard(i), PhysicalCard(i), LeasedCard(i), AvailableCard(i), CancellationCard(i)],
            Order(widgets), $"{i.Summary.Year.AcademicYearCode} {i.TermTypeCode.ToLowerInvariant()} term", ["propertyId", "academicYearId", "termType", "asOfDate"], LastUpdatedText: Updated(i));
    }

    private static List<KpiCard> Inventory(DashboardInputs i) =>
    [
        Card("total-inventory", i.Occupancy.Metrics.TotalPhysicalInventory, i.Occupancy.Status, "Rentable plus offline"),
        Card("rentable-beds", i.Occupancy.Metrics.RentableBeds, i.Occupancy.Status),
        Card("offline-beds", i.Occupancy.Metrics.OfflineBeds, i.Occupancy.Status, "Excluded from rentable inventory"),
    ];

    private static List<Widget> Order(List<Widget> widgets) =>
        widgets.Select((w, n) => (w, n)).OrderBy(t => t.w.Priority ?? int.MaxValue).ThenBy(t => t.n).Select(t => t.w).ToList();
}
