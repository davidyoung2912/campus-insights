using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Starting values for dashboard presentation. Untuned: flagged in docs/kpi-fixtures.md, changed here and nowhere else.</summary>
public static class DashboardParameters
{
    /// <summary>Starting value, untuned: the months of trend a dashboard draws (ending on the as-of date), and the spans a person may choose (12 or 24). 24 shows a year-on-year read.</summary>
    public const int TrendMonths = 12;
    public static readonly IReadOnlyList<int> TrendMonthChoices = [12, 24];

    /// <summary>A prior-year pace delta at or below minus this many percentage points puts a WARNING on the pace card.</summary>
    public const decimal PaceBehindWarningPoints = 5m;

    /// <summary>A prior-year pace delta smaller than this many percentage points (either way) reads as flat.</summary>
    public const decimal FlatBandPoints = 0.05m;

    /// <summary>The ranking widget lists at most this many properties; the full list is in the table.</summary>
    public const int RankingLimit = 10;

    /// <summary>A property whose pace moved at least this many percentage points against the same point last year (either way) is a material movement on the executive cockpit.</summary>
    public const decimal MaterialMovementPoints = 3m;

    /// <summary>The executive and operations cockpits list at most this many movements, properties needing attention, exceptions and actions; the work tab has the rest.</summary>
    public const int CockpitListLimit = 8;
}

/// <summary>The exceptions and actions the caller may see, already scoped by the action service, with how many exist in all (the lists are capped).</summary>
public sealed record DashboardExtras(IReadOnlyList<ExceptionSummary> Exceptions, int ExceptionTotal, IReadOnlyList<ActionSummary> Actions, int ActionTotal);

/// <summary>What the composite dashboards are made from: the results of the leasing and occupancy services, already scoped and qualified. Parts a dashboard does not use are null.</summary>
public sealed record DashboardInputs(DateOnly AsOf, string TermTypeCode, LeasingSummaryResult Summary, OccupancyResult Occupancy, LeasingPaceResult? Pace = null,
    OccupancyTrendResult? Trend = null, FunnelResult? Funnel = null, StageAgingResult? Aging = null, CancellationResult? Cancellations = null, PreleasingResult? Preleasing = null,
    DashboardExtras? Extras = null, IReadOnlyList<LeaseSigningRow>? Signings = null, RenewalResult? Renewals = null);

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
    /// <summary>The month-end history behind an occupancy card, when the dashboard loaded the trend and it has at least three months.</summary>
    private static KpiSpark? Spark(DashboardInputs i, Func<OccupancyTrendPoint, MetricValue> pick)
    {
        if (i.Trend is not { } t || t.Points.Count < 3) return null;
        return new KpiSpark(Day(t.Points[0]), Day(t.Points[^1]), t.Points.Select(p => D(pick(p).Value)).ToList());
    }

    private static string Day(OccupancyTrendPoint p) => p.SnapshotDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static KpiCard PhysicalCard(DashboardInputs i) =>
        Card("physical-occupancy", i.Occupancy.Metrics.PhysicalOccupancy, i.Occupancy.Status, Beds(i.Occupancy.Metrics.PhysicalOccupancy, "rentable beds") + " have a resident today") with { Spark = Spark(i, p => p.Metrics.PhysicalOccupancy) };

    private static KpiCard LeasedCard(DashboardInputs i) =>
        Card("leased-occupancy", i.Occupancy.Metrics.LeasedOccupancy, i.Occupancy.Status, Beds(i.Occupancy.Metrics.LeasedOccupancy, "rentable beds") + " have a signed lease") with { Spark = Spark(i, p => p.Metrics.LeasedOccupancy) };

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
            "Days before term start", "Leasing pace", "No pace snapshots for this scope and term.", MetricCode: MetricRegistry.PriorYearPaceDelta);
    }

    public static ChartWidget? OccupancyTrend(DashboardInputs i)
    {
        if (i.Trend is null) return null;
        string X(OccupancyTrendPoint p) => p.SnapshotDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var physical = new ChartSeries("occupancy-physical", "Physical occupancy", "PERCENT", i.Trend.Points.Select(p => new ChartPoint(X(p), D(p.Metrics.PhysicalOccupancy.Value))).ToList());
        var leased = new ChartSeries("occupancy-leased", "Leased occupancy", "PERCENT", i.Trend.Points.Select(p => new ChartPoint(X(p), D(p.Metrics.LeasedOccupancy.Value))).ToList());
        return new ChartWidget("LINE", "Occupancy trend", [physical, leased], "Month-end snapshots. Physical occupancy counts residents in beds; leased occupancy counts signed leases.",
            "Snapshot date", "Occupancy", "No occupancy snapshots in this period.", MetricCode: MetricRegistry.LeasedOccupancy);
    }

    /// <summary>
    /// One funnel stage's conversion by property (Phase 27 C8a): bars lowest first, the scope's own rate as each bar's target line, a property with too few cases past the stage's window left out.
    /// The rates come from the calculator's counts as a ratio of sums; nothing here is an average of rates. It carries the stage's metric code so findings and next steps attach to it.
    /// </summary>
    public static ChartWidget? ConversionByProperty(DashboardInputs i, string stage)
    {
        if (i.Funnel is null) return null;
        var r = StageConversionCalculator.Calculate(i.Funnel.Properties.Select(p => p.Row), stage);
        if (r.ScopeRate is not { } scope) return null;
        var counted = i.Funnel.Properties.Select(p => p.Row).Where(row => StageConversionCalculator.Counts(row, stage).Eligible >= StageConversionDefaults.MinimumEligible)
            .Select(row => { var (n, k) = StageConversionCalculator.Counts(row, stage); return (Row: row, Rate: (decimal)k / n); })
            .OrderBy(x => x.Rate).ThenBy(x => x.Row.PropertyCode, StringComparer.Ordinal).ToList();
        var name = ConversionStages.Words(stage);
        var points = counted.Select(x => new ChartPoint(x.Row.PropertyName, D(x.Rate), x.Row.PropertyName, Target: D(scope), Route: RouteOf(x.Row.PropertyId))).ToList();
        var series = new ChartSeries("conversion-" + stage.ToLowerInvariant(), char.ToUpperInvariant(name[0]) + name[1..], "PERCENT", points);
        var window = stage == ConversionStages.LeadToApplication ? LeasingParameters.LeadToApplicationWindowDays : LeasingParameters.ApplicationToLeaseWindowDays;
        var left = r.Excluded.Count == 0 ? "" : $" {r.Excluded.Count} properties with fewer than {StageConversionDefaults.MinimumEligible} cases past the window are left out.";
        return new ChartWidget("BAR", $"{char.ToUpperInvariant(name[0]) + name[1..]} by property", [series],
            $"Share of cases that reached the next stage within {window} days, last {LeasingParameters.DefaultCohortDays} days, cases still inside the window left out. The target line is the scope's own rate ({(Math.Round(scope * 1000m) / 10m).ToString("0.0", CultureInfo.InvariantCulture)}%), not an approved target.{left}",
            "Property", "Conversion", "No property has enough cases past the window.", MetricCode: ConversionStages.MetricCode(stage));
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

    /// <summary>Leasing pace by property as bars; each bar drills to its property page. A property without a pace value has a gap, never zero.</summary>
    public static ChartWidget? PaceByPropertyChart(DashboardInputs i)
    {
        var rows = i.Summary.Properties.OrderBy(p => p.Row.PropertyCode, StringComparer.Ordinal).ToList();
        if (rows.Count < 2) return null;
        var points = rows.Select(p => new ChartPoint(p.Row.PropertyName, D(p.Metrics.LeasingPace.Value), p.Row.PropertyName, Route: RouteOf(p.Row.PropertyId))).ToList();
        return new ChartWidget("BAR", "Leasing pace by property", [new ChartSeries("pace-by-property", "Leasing pace", "PERCENT", points)],
            "Net leased beds over target rentable beds for each property. Select a property to open its detail.", Route: null);
    }

    /// <summary>
    /// Each property as one dot: leasing pace across, physical occupancy up, so a property that is full but behind on leasing (or the reverse) stands apart. A property missing either value
    /// has no dot, never a zero. Each dot drills to its property page.
    /// </summary>
    public static ChartWidget? PaceOccupancyScatter(DashboardInputs i)
    {
        var occupancy = i.Occupancy.Properties.ToDictionary(p => p.PropertyId);
        var points = i.Summary.Properties.OrderBy(p => p.Row.PropertyCode, StringComparer.Ordinal).Select(p =>
        {
            occupancy.TryGetValue(p.Row.PropertyId, out var occ);
            return (pace: p.Metrics.LeasingPace.Value, physical: occ?.Metrics.PhysicalOccupancy.Value, p.Row);
        }).Where(t => t.pace.HasValue && t.physical.HasValue)
          .Select(t => new ChartPoint(D(t.pace)!.Value, D(t.physical), t.Row.PropertyName, Route: RouteOf(t.Row.PropertyId))).ToList();
        if (points.Count < 3) return null;
        return new ChartWidget("SCATTER", "Leasing pace against physical occupancy", [new ChartSeries("pace-occupancy", "Properties", "PERCENT", points)],
            "Each dot is a property: leasing pace across, physical occupancy up. A property with either value missing is not shown. Select a dot to open the property.", "Leasing pace", "Physical occupancy");
    }

    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    /// <summary>Property comparison for the regional manager: pace, change against last year, and occupancy side by side.</summary>
    public static Widget ComparisonTable(DashboardInputs i, string key = "property-comparison", string title = "Property comparison", int priority = 40)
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
        var table = new DataTableWidget(title,
        [
            Col("property", "Property", "LINK", false), Col("pace", "Leasing pace", "PERCENT"), Col("paceChange", "Pace vs last year (pp)", "NUMBER"),
            Col("physicalOccupancy", "Physical occupancy", "PERCENT"), Col("leasedOccupancy", "Leased occupancy", "PERCENT"), Col("availableBeds", "Available beds", "NUMBER"),
        ], rows, TotalRows: rows.Count);
        return new Widget(key, "TABLE", title, priority, true, "Pace change is in percentage points against the same point last year.", Table: table);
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
        table = TableTotals.WithSums(table, "prospects");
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
        Add(widgets, "conversion-lead", "Lead to application by property", 52, ConversionByProperty(i, ConversionStages.LeadToApplication));
        Add(widgets, "conversion-lease", "Application to lease by property", 54, ConversionByProperty(i, ConversionStages.ApplicationToLease));
        Add(widgets, "occupancy-trend", "Occupancy trend", 70, OccupancyTrend(i));
        var signings = i.Signings ?? [];
        Widget?[] more =
        [
            LeasingCharts.WeeklyByPlan(signings, i.AsOf), LeasingCharts.SignedByMonth(signings, i.AsOf, i.Summary.Year.AcademicYearCode), LeasingCharts.PaceRank(i.Pace, i.Summary.Properties),
            LeasingCharts.PaceAgainstLastYear(i.Summary.Properties), LeasingCharts.StageSpread(i.Aging),
        ];
        widgets.AddRange(more.OfType<Widget>());
        return new DashboardData("LEASING", "P04", "Leasing analysis", scope, [PaceCard(i), NetLeasedCard(i), AttainmentCard(i), CancellationCard(i), PhysicalCard(i), LeasedCard(i)],
            Order(widgets), $"{i.Summary.Year.AcademicYearCode} {i.TermTypeCode.ToLowerInvariant()} term, {i.Summary.PropertiesWithData} of {i.Summary.PropertiesInScope} properties with data",
            ["regionId", "marketId", "campusId", "propertyId", "academicYearId", "termType", "asOfDate", "fromDate", "toDate"], LastUpdatedText: Updated(i));
    }

    public static DashboardData Regional(DashboardInputs i, ScopeContext scope)
    {
        var widgets = new List<Widget> { PaceRanking(i), ComparisonTable(i) };
        Add(widgets, "occupancy-trend", "Occupancy trend", 20, OccupancyTrend(i));
        Add(widgets, "pace-by-property", "Leasing pace by property", 25, PaceByPropertyChart(i));
        Add(widgets, "pace-occupancy-scatter", "Leasing pace against physical occupancy", 27, PaceOccupancyScatter(i));
        Widget?[] further = [OccupancyCharts.VacancyByProperty(i.Trend, i.Occupancy.Properties), OccupancyCharts.RenewalTiles(i.Renewals)];
        widgets.AddRange(further.OfType<Widget>());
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

    // ---- Executive and operations cockpits (Phase 8) --------------------------------------------------------------------------------------------------------------

    private static KpiCard OfflineCard(DashboardInputs i) =>
        Card("offline-beds", i.Occupancy.Metrics.OfflineBeds, i.Occupancy.Status, "Excluded from rentable inventory");

    private static string Percent(decimal v) => (v * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";

    private static string Points(decimal v) => $"{Math.Abs(v).ToString("0.0", CultureInfo.InvariantCulture)} percentage points";

    private static string Count(decimal v) => v.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>The sentence about leasing pace. Every figure is a calculator result printed as text; with no value it says so rather than showing 0.</summary>
    private static string PaceSentence(DashboardInputs i)
    {
        var pace = i.Summary.Metrics.LeasingPace;
        if (pace.Value is not { } value) return "Leasing pace has no value for this scope and term.";
        var text = $"Leasing pace is {Percent(value)} of target beds";
        if (i.Summary.Metrics.PriorYear.Delta.Value is not { } delta) return text + ", with no prior-year comparison for this scope.";
        if (Math.Abs(delta) < DashboardParameters.FlatBandPoints) return text + ", level with the same point last year.";
        return text + $", {Points(delta)} {(delta > 0 ? "ahead of" : "behind")} the same point last year.";
    }

    private static string OccupancySentence(DashboardInputs i)
    {
        var m = i.Occupancy.Metrics;
        var parts = new List<string>();
        parts.Add(m.PhysicalOccupancy.Value is { } p ? $"Physical occupancy is {Percent(p)}" : "Physical occupancy has no value");
        if (m.LeasedOccupancy.Value is { } l) parts.Add($"leased occupancy is {Percent(l)}");
        var text = string.Join(" and ", parts) + ".";
        if (m.AvailableBeds.Value is { } a) text += $" {Count(a)} rentable beds have no lease.";
        return text;
    }

    private static string ExceptionSentence(DashboardInputs i) => i.Extras is null
        ? ""
        : i.Extras.ExceptionTotal == 0 ? " No open exceptions are in your scope." : $" {Count(i.Extras.ExceptionTotal)} open {(i.Extras.ExceptionTotal == 1 ? "exception needs" : "exceptions need")} attention.";

    private static Widget Briefing(string key, string title, int priority, string text) => new(key, "NARRATIVE", title, priority, true, Text: text);

    /// <summary>Properties whose pace moved most against last year, largest move first. Only moves of at least <see cref="DashboardParameters.MaterialMovementPoints"/> points are listed.</summary>
    public static Widget MaterialMovements(DashboardInputs i, int priority)
    {
        var items = i.Summary.Properties.Where(p => p.Metrics.PriorYear.Delta.Value is { } d && Math.Abs(d) >= DashboardParameters.MaterialMovementPoints)
            .OrderByDescending(p => Math.Abs(p.Metrics.PriorYear.Delta.Value!.Value)).ThenBy(p => p.Row.PropertyCode, StringComparer.Ordinal)
            .Take(DashboardParameters.CockpitListLimit)
            .Select(p => (IReadOnlyDictionary<string, object?>)Item(p.Row.PropertyName, p.Metrics.PriorYear.Delta.Value, "PERCENT_POINTS",
                $"Pace {(p.Metrics.LeasingPace.Value is { } now ? Percent(now) : "n/a")} against {(p.Metrics.PriorYear.PriorYearPace.Value is { } before ? Percent(before) : "n/a")} last year", p.Row.PropertyId)).ToList();
        return new Widget("material-movements", "RANKING", "Material movements", priority, true,
            $"Properties whose leasing pace moved {DashboardParameters.MaterialMovementPoints:0.#} percentage points or more against the same point last year, largest first.", Items: items);
    }

    /// <summary>Properties with the lowest physical occupancy first; a property without a value goes last and says why.</summary>
    public static Widget NeedingAttention(DashboardInputs i, int priority)
    {
        var items = i.Occupancy.Properties.OrderBy(p => p.Metrics.PhysicalOccupancy.Value ?? decimal.MaxValue).ThenBy(p => p.PropertyName, StringComparer.Ordinal)
            .Take(DashboardParameters.CockpitListLimit)
            .Select(p => (IReadOnlyDictionary<string, object?>)Item(p.PropertyName, p.Metrics.PhysicalOccupancy.Value, "PERCENT",
                p.Metrics.AvailableBeds.Value is { } a ? $"{Count(a)} rentable beds without a lease" : "No occupancy snapshot yet", p.PropertyId)).ToList();
        return new Widget("properties-needing-attention", "RANKING", "Properties needing attention", priority, true, "Lowest physical occupancy first. Select a property for its detail.", Items: items);
    }

    private static Dictionary<string, object?> ExceptionItem(ExceptionSummary e) => new()
    {
        ["exceptionId"] = e.ExceptionId, ["severityCode"] = e.SeverityCode, ["statusCode"] = e.StatusCode, ["title"] = e.Title, ["exceptionCode"] = e.ExceptionCode, ["propertyId"] = e.PropertyId,
        ["propertyName"] = e.PropertyName, ["metricCode"] = e.MetricCode, ["detectedAtUtc"] = e.DetectedAtUtc, ["estimatedExposure"] = e.EstimatedExposure, ["currencyCode"] = e.CurrencyCode,
    };

    private static Dictionary<string, object?> ActionItem(ActionSummary a) => new()
    {
        ["actionId"] = a.ActionId, ["title"] = a.Title, ["priorityCode"] = a.PriorityCode, ["statusCode"] = a.StatusCode, ["dueDate"] = a.DueDate, ["assignedToName"] = a.AssignedToName,
        ["propertyId"] = a.PropertyId, ["propertyName"] = a.PropertyName, ["isOverdue"] = a.IsOverdue,
    };

    private static Widget? ExceptionQueue(DashboardInputs i, int priority) => i.Extras is null ? null : new Widget("exception-queue", "EXCEPTION_LIST", "Exception queue", priority, true,
        i.Extras.ExceptionTotal > i.Extras.Exceptions.Count ? $"Showing {i.Extras.Exceptions.Count} of {Count(i.Extras.ExceptionTotal)}. The Work tab has the full list." : null,
        Items: i.Extras.Exceptions.Select(e => (IReadOnlyDictionary<string, object?>)ExceptionItem(e)).ToList(), Route: "/work");

    private static Widget? ActionQueueWidget(DashboardInputs i, int priority) => i.Extras is null ? null : new Widget("action-queue", "ACTION_QUEUE", "Action queue", priority, true,
        i.Extras.ActionTotal > i.Extras.Actions.Count ? $"Showing {i.Extras.Actions.Count} of {Count(i.Extras.ActionTotal)}. The Work tab has the full list." : null,
        Items: i.Extras.Actions.Select(a => (IReadOnlyDictionary<string, object?>)ActionItem(a)).ToList(), Route: "/work");

    /// <summary>The executive cockpit (P01): the portfolio at a glance, what moved, and what needs a decision.</summary>
    public static DashboardData Executive(DashboardInputs i, ScopeContext scope)
    {
        var kpis = new List<KpiCard> { PaceCard(i), PhysicalCard(i), LeasedCard(i), AttainmentCard(i) };
        if (i.Cancellations is not null) kpis.Add(CancellationCard(i));
        var widgets = new List<Widget>
        {
            new("executive-kpis", "KPI_STRIP", "Portfolio scorecard", 10, true, "Leasing and occupancy for everything in your scope.", Kpis: kpis),
            Briefing("executive-briefing", "Briefing", 20, PaceSentence(i) + " " + OccupancySentence(i) + ExceptionSentence(i)),
            ComparisonTable(i, "portfolio-scorecard", "Property scorecard", 30),
            MaterialMovements(i, 40),
        };
        Add(widgets, "occupancy-trend", "Occupancy trend", 50, OccupancyTrend(i));
        if (ExceptionQueue(i, 60) is { } queue) widgets.Add(queue);
        return new DashboardData("EXECUTIVE", "P01", "Executive cockpit", scope, kpis, Order(widgets),
            $"{i.Summary.PropertiesInScope} {(i.Summary.PropertiesInScope == 1 ? "property" : "properties")} in scope, {i.Summary.Year.AcademicYearCode} {i.TermTypeCode.ToLowerInvariant()} term",
            ["regionId", "marketId", "campusId", "academicYearId", "termType", "asOfDate"], i.Extras?.Exceptions, i.Extras?.Actions, LastUpdatedText: Updated(i));
    }

    /// <summary>The COO operations cockpit (P02): occupancy and leasing across properties, which need attention, and the open work. Work orders join in Phase 10a.</summary>
    public static DashboardData Operations(DashboardInputs i, ScopeContext scope)
    {
        var kpis = new List<KpiCard> { PhysicalCard(i), LeasedCard(i), AvailableCard(i), OfflineCard(i), PaceCard(i) };
        if (i.Preleasing is not null) kpis.Add(PreleasingCard(i));
        if (i.Cancellations is not null) kpis.Add(CancellationCard(i));
        var widgets = new List<Widget>
        {
            new("operations-kpis", "KPI_STRIP", "Operations at a glance", 10, true, "Occupancy, availability and leasing for everything in your scope.", Kpis: kpis),
            Briefing("operations-briefing", "Briefing", 20, OccupancySentence(i) + " " + PaceSentence(i) + ExceptionSentence(i)),
            NeedingAttention(i, 30),
            ComparisonTable(i, "property-comparison", "Property comparison", 40),
        };
        Add(widgets, "occupancy-trend", "Occupancy trend", 50, OccupancyTrend(i));
        if (OccupancyCharts.OccupiedOfHundred(i.Occupancy) is { } waffle) widgets.Add(waffle);
        if (ExceptionQueue(i, 60) is { } queue) widgets.Add(queue);
        if (ActionQueueWidget(i, 70) is { } actions) widgets.Add(actions);
        return new DashboardData("OPERATIONS", "P02", "Operations cockpit", scope, kpis, Order(widgets),
            $"{i.Summary.PropertiesInScope} {(i.Summary.PropertiesInScope == 1 ? "property" : "properties")} in scope, {i.Summary.Year.AcademicYearCode} {i.TermTypeCode.ToLowerInvariant()} term",
            ["regionId", "marketId", "campusId", "academicYearId", "termType", "asOfDate"], i.Extras?.Exceptions, i.Extras?.Actions, LastUpdatedText: Updated(i));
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
