using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The query string of every analytics endpoint. Ids are public GUIDs, resolved to internal keys only inside the stores, after the scope join.</summary>
public sealed record AnalyticsQuery(Guid? RegionId, Guid? MarketId, Guid? CampusId, Guid? PropertyId, Guid? AcademicYearId, string? TermType, DateOnly? FromDate, DateOnly? ToDate, DateOnly? AsOfDate);

/// <summary>
/// Leasing and occupancy analytics. The default as-of date is today (the seed holds snapshots later than today, and they are never read until their date). An
/// out-of-scope or unknown <c>propertyId</c> is a 404 whose body reveals nothing; an unknown academic year is a 404 too. Every answer carries its status and
/// warnings in <c>meta</c>.
/// </summary>
public static partial class AnalyticsEndpoints
{
    public const string DefaultTermType = "FALL";
    public const int MaxCohortSpanDays = 1100;
    public const int MaxTrendSpanDays = 1830;

    [GeneratedRegex("^[A-Z_]{2,20}$")] private static partial Regex TermTypePattern();

    public static RouteGroupBuilder MapAnalyticsEndpoints(this RouteGroupBuilder v1)
    {
        const string leasingTag = "Leasing Analytics";
        const string occupancyTag = "Occupancy Analytics";

        v1.MapGet("/analytics/leasing/summary", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, termType, filter) = Common(q, clock);
            var u = await current.LoadAsync(ct);
            var year = await RequireYearAsync(svc, q, termType, asOf, ct);
            var r = await svc.SummaryAsync(u.Id, asOf, year, termType, filter, ct);
            RequireProperty(q, r.PropertiesInScope);
            var data = new LeasingSummaryData(asOf, year.AcademicYearId, year.AcademicYearCode, termType, LeasingParameters.PaceBasis, MetricMapper.Map(r.Metrics),
                MetricMapper.Map(r.Metrics.PriorYear), r.PropertiesInScope, r.PropertiesWithData,
                r.Properties.Select(p => new LeasingPropertySummary(Ref(p.Row.PropertyId, p.Row.PropertyCode, p.Row.PropertyName), p.Row.PaceSnapshotDate, p.Row.DaysBeforeTermStart,
                    MetricMapper.Map(p.Metrics), MetricMapper.Map(p.Metrics.PriorYear))).ToList());
            return Respond(http, clock, data, r.Quality, r.Metrics.LeasingPace.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getLeasingSummary").WithTags(leasingTag);

        v1.MapGet("/analytics/leasing/pace", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, termType, filter) = Common(q, clock);
            var u = await current.LoadAsync(ct);
            var year = await RequireYearAsync(svc, q, termType, asOf, ct);
            var r = await svc.PaceAsync(u.Id, asOf, year, termType, filter, ct);
            RequireProperty(q, r.PropertiesInScope);
            var data = new LeasingPaceData(asOf, year.AcademicYearId, year.AcademicYearCode, termType, LeasingParameters.PaceBasis, r.PropertiesInScope, r.PropertiesWithData,
                r.Points.Select(p => new PacePointData(p.DaysBeforeTermStart, p.PropertiesWithData, MetricMapper.Map(p.CurrentPace), MetricMapper.Map(p.PriorYear))).ToList());
            return Respond(http, clock, data, r.Quality, r.Points.Count > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getLeasingPace").WithTags(leasingTag);

        v1.MapGet("/analytics/leasing/funnel", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = Common(q, clock);
            var (from, to) = Cohort(q, asOf);
            var u = await current.LoadAsync(ct);
            var r = await svc.FunnelAsync(u.Id, asOf, from, to, filter, ct);
            RequireProperty(q, r.Properties.Count);
            var data = new LeasingFunnelData(asOf, from, to, LeasingParameters.LeadToApplicationWindowDays, LeasingParameters.ApplicationToLeaseWindowDays, MetricMapper.Map(r.Metrics),
                r.EligibleProspects, r.EligibleApplications,
                r.Properties.Select(p => new FunnelPropertyData(Ref(p.Row.PropertyId, p.Row.PropertyCode, p.Row.PropertyName), MetricMapper.Map(p.Metrics))).ToList());
            return Respond(http, clock, data, r.Quality, r.Metrics.UniqueProspects.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getLeasingFunnel").WithTags(leasingTag);

        v1.MapGet("/analytics/leasing/stage-aging", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = Common(q, clock);
            var (from, to) = Cohort(q, asOf);
            var u = await current.LoadAsync(ct);
            var r = await svc.StageAgingAsync(u.Id, asOf, from, to, filter, ct);
            RequireProperty(q, r.PropertiesInScope);
            var data = new StageAgingData(asOf, from, to,
                r.Stages.Select(s => new StageAgingStage(s.Row.StageCode, s.Row.StageName, s.Row.StageSequence, s.Row.Transitions, MetricMapper.Map(s.Average), s.Row.MedianDays, s.Row.P90Days)).ToList());
            return Respond(http, clock, data, r.Quality, r.Stages.Count > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getLeasingStageAging").WithTags(leasingTag);

        v1.MapGet("/analytics/leasing/cancellations", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, termType, filter) = Common(q, clock);
            if (q.FromDate is { } f && q.ToDate is { } t && f > t) throw ApiException.Invalid("fromDate must not be after toDate.");
            var u = await current.LoadAsync(ct);
            var year = await RequireYearAsync(svc, q, termType, asOf, ct);
            var r = await svc.CancellationsAsync(u.Id, asOf, year, termType, q.FromDate, q.ToDate, filter, ct);
            RequireProperty(q, r.PropertiesInScope);
            var data = new CancellationData(asOf, year.AcademicYearId, year.AcademicYearCode, termType, LeasingParameters.CancellationWindowDays, MetricMapper.Map(r.Metrics.CancellationRate),
                r.Metrics.MatureExecuted, r.Metrics.MatureCancelled, r.Metrics.ImmatureExecuted, r.Metrics.MatureExecutedBeds, r.Metrics.MatureCancelledBeds,
                r.Properties.Select(p => new CancellationPropertyData(Ref(p.Row.PropertyId, p.Row.PropertyCode, p.Row.PropertyName), MetricMapper.Map(p.Metrics.CancellationRate),
                    p.Row.MatureExecuted, p.Row.MatureCancelled, p.Row.ImmatureExecuted)).ToList());
            return Respond(http, clock, data, r.Quality, r.Metrics.CancellationRate.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getLeaseCancellations").WithTags(leasingTag);

        v1.MapGet("/analytics/occupancy/summary", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IOccupancyService occupancy, ILeasingService leasing, IClock clock, CancellationToken ct) =>
        {
            var (asOf, termType, filter) = Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await occupancy.OccupancyAsync(u.Id, asOf, filter, ct);
            RequireProperty(q, r.PropertiesInScope);

            // Preleasing (OCC-006) is for a future term: the requested academic year, or the next term of the type. No such term means no preleasing, not an error.
            var year = await leasing.ResolveYearAsync(q.AcademicYearId, termType, asOf, ct);
            if (q.AcademicYearId is not null && year is null) throw ApiException.NotFound();
            MetricResult? preleasing = null;
            var warnings = r.Warnings.ToList();
            if (year is not null)
            {
                var p = await occupancy.PreleasingAsync(u.Id, asOf, year.AcademicYearId, termType, filter, ct);
                preleasing = MetricMapper.Map(p.Preleasing);
                warnings.AddRange(p.Warnings);
            }
            var data = new OccupancySummaryData(asOf, MetricMapper.Map(r.Metrics), preleasing, year?.AcademicYearId, year is null ? null : termType, r.PropertiesInScope, r.PropertiesWithData,
                r.Properties.Select(p => new OccupancyPropertyData(Ref(p.PropertyId, p.PropertyCode, p.PropertyName), p.SnapshotDate, MetricMapper.Map(p.Metrics))).ToList());
            return Respond(http, clock, data, new AnalyticsQuality(r.Status, r.Freshness, warnings), r.Metrics.PhysicalOccupancy.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getOccupancySummary").WithTags(occupancyTag);

        v1.MapGet("/analytics/occupancy/trend", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IOccupancyService occupancy, IClock clock, CancellationToken ct) =>
        {
            var (_, _, filter) = Common(q, clock);
            var to = q.ToDate ?? q.AsOfDate ?? Today(clock);
            var from = q.FromDate ?? to.AddMonths(-11);
            if (from > to) throw ApiException.Invalid("fromDate must not be after toDate.");
            if (to.DayNumber - from.DayNumber > MaxTrendSpanDays) throw ApiException.Invalid($"The date range must not be longer than {MaxTrendSpanDays} days.");
            var u = await current.LoadAsync(ct);
            var r = await occupancy.TrendAsync(u.Id, to, from, to, filter, ct);
            RequireProperty(q, r.PropertiesInScope);
            var data = new OccupancyTrendData(from, to, "SNAPSHOT", r.PropertiesInScope, r.PropertiesWithData,
                r.Points.Select(p => new OccupancyTrendPointData(p.SnapshotDate, p.PropertiesWithData, MetricMapper.Map(p.Metrics))).ToList());
            return Respond(http, clock, data, new AnalyticsQuality(r.Status, r.Freshness, r.Warnings), r.Points.Count > 0, to, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getOccupancyTrend").WithTags(occupancyTag);

        // Building and floor-plan breakdown of one property (drill below the property). The property is required; an out-of-scope or unknown one is a 404 that reveals nothing.
        v1.MapGet("/analytics/occupancy/inventory-mix", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IOccupancyService occupancy, IInventoryMixStore mix, IClock clock, CancellationToken ct) =>
        {
            if (q.PropertyId is null) throw ApiException.Invalid("propertyId is required.");
            var (asOf, _, filter) = Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await occupancy.OccupancyAsync(u.Id, asOf, filter, ct);
            RequireProperty(q, r.PropertiesInScope);
            var rows = await mix.MixAsync(u.Id, clock.UtcNow, asOf, filter, ct);
            var p = r.Properties.First();
            var data = new InventoryMixData(asOf, Ref(p.PropertyId, p.PropertyCode, p.PropertyName), InventoryMixRules.Basis,
                rows.Select(x => new InventoryMixRowData(x.BuildingCode, x.BuildingName, x.FloorPlanCode, x.FloorPlanName, x.BedroomCount, x.Beds, x.RentableBeds, x.LeasedBeds)).ToList());
            return Respond(http, clock, data, new AnalyticsQuality(r.Status, r.Freshness, r.Warnings), rows.Count > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getInventoryMix").WithTags(occupancyTag);

        // Beds by region and floor plan over everything in scope (the regional view's sunburst).
        v1.MapGet("/analytics/occupancy/inventory-regions", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IOccupancyService occupancy, IInventoryMixStore mix, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await occupancy.OccupancyAsync(u.Id, asOf, filter, ct);
            var rows = await mix.RegionsAsync(u.Id, clock.UtcNow, filter, ct);
            var data = new InventoryRegionData(asOf, InventoryMixRules.RegionBasis, rows.Select(x => new InventoryRegionRowData(x.RegionName, x.FloorPlanName, x.Beds)).ToList());
            return Respond(http, clock, data, new AnalyticsQuality(r.Status, r.Freshness, r.Warnings), rows.Count > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getInventoryRegions").WithTags(occupancyTag);

        v1.MapGet("/analytics/occupancy/availability", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IOccupancyService occupancy, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await occupancy.OccupancyAsync(u.Id, asOf, filter, ct);
            RequireProperty(q, r.PropertiesInScope);
            // Most available beds first; a property with no snapshot has no value and goes last.
            var items = r.Properties.OrderByDescending(p => p.Metrics.AvailableBeds.Value ?? decimal.MinValue).ThenBy(p => p.PropertyCode, StringComparer.Ordinal)
                .Select(p => new AvailabilityRow(Ref(p.PropertyId, p.PropertyCode, p.PropertyName), p.SnapshotDate, MetricMapper.Map(p.Metrics.RentableBeds),
                    MetricMapper.Map(p.Metrics.LeasedOccupancy),
                    MetricMapper.Map(p.Metrics.AvailableBeds), MetricMapper.Map(p.Metrics.OfflineBeds))).ToList();
            var data = new AvailabilityData(asOf, MetricMapper.Map(r.Metrics.AvailableBeds), r.PropertiesInScope, r.PropertiesWithData, items);
            return Respond(http, clock, data, new AnalyticsQuality(r.Status, r.Freshness, r.Warnings), r.Metrics.AvailableBeds.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getAvailability").WithTags(occupancyTag);

        return v1;
    }

    private static DateOnly Today(IClock clock) => clock.Today;

    internal static (DateOnly AsOf, string TermType, OccupancyFilter Filter) Common(AnalyticsQuery q, IClock clock)
    {
        var termType = (q.TermType ?? DefaultTermType).Trim().ToUpperInvariant();
        if (!TermTypePattern().IsMatch(termType)) throw ApiException.Invalid("termType must be 2 to 20 letters or underscores, for example FALL.");
        return (q.AsOfDate ?? Today(clock), termType, new OccupancyFilter(q.RegionId, q.MarketId, q.CampusId, q.PropertyId));
    }

    /// <summary>The cohort period: the dates given, else the default number of days ending on the as-of date. It cannot reach past the as-of date.</summary>
    internal static (DateOnly From, DateOnly To) Cohort(AnalyticsQuery q, DateOnly asOf)
    {
        var to = q.ToDate ?? asOf;
        var from = q.FromDate ?? to.AddDays(-LeasingParameters.DefaultCohortDays);
        if (to > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (from > to) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (to.DayNumber - from.DayNumber > MaxCohortSpanDays) throw ApiException.Invalid($"The date range must not be longer than {MaxCohortSpanDays} days.");
        return (from, to);
    }

    internal static async Task<AcademicYearRef> RequireYearAsync(ILeasingService svc, AnalyticsQuery q, string termType, DateOnly asOf, CancellationToken ct)
        => await svc.ResolveYearAsync(q.AcademicYearId, termType, asOf, ct) ?? throw ApiException.NotFound();

    /// <summary>A property filter that matches nothing in the caller's scope looks exactly like an unknown property: 404, no detail.</summary>
    internal static void RequireProperty(AnalyticsQuery q, int propertiesInScope)
    {
        if (q.PropertyId is not null && propertiesInScope == 0) throw ApiException.NotFound();
    }

    private static PropertyRef Ref(Guid id, string code, string name) => new(id, code, name);

    internal static ScopeContext ScopeOf(OccupancyFilter f) => new(RegionIds: f.RegionId is { } r ? [r] : null, MarketIds: f.MarketId is { } m ? [m] : null, CampusIds: f.CampusId is { } c ? [c] : null,
        PropertyIds: f.PropertyId is { } p ? [p] : null);

    internal static IResult Respond<T>(HttpContext http, IClock clock, T data, AnalyticsQuality quality, bool hasValue, DateOnly asOf, OccupancyFilter f)
    {
        var freshness = quality.Freshness with { Status = MetricStatusResolver.ToDataStatus(quality.Status, hasValue) };
        var scope = ScopeOf(f);
        // Every dashboard leaves through here, so no card goes without a yardstick.
        if (data is DashboardData dashboard) data = (T)(object)Yardsticks.Fill(dashboard);
        return Results.Ok(AnalyticEnvelope.Of(http, clock, data, freshness, DateTime.SpecifyKind(asOf.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc), scope,
            MetricRegistry.Version, quality.Warnings.ToArray()));
    }
}
