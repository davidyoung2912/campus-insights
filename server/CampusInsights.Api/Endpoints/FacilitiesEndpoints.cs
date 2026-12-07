using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Facilities and marketing analytics and their dashboards (Phase 10). Facilities need <c>OPERATIONS.READ</c> and marketing <c>LEASING.READ</c>; scope is applied in the stores, so an
/// out-of-scope or unknown <c>propertyId</c> is a 404 that reveals nothing. The period is <c>fromDate</c> to <c>toDate</c> (default: the last 90 days ending on <c>asOfDate</c>); open work
/// orders and open turns are as of <c>asOfDate</c>. Work orders are counted, never listed, and no resident or vendor is named.
/// </summary>
public static class FacilitiesEndpoints
{
    public static RouteGroupBuilder MapFacilitiesEndpoints(this RouteGroupBuilder v1)
    {
        const string facilitiesTag = "Facilities Analytics";

        v1.MapGet("/analytics/facilities/work-orders", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFacilitiesService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, from, to, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var m = r.Metrics;
            var data = new WorkOrdersData(asOf, from, to, MetricMapper.Map(m.OpenWorkOrders, m.BacklogAge, m.SlaCompliance, m.ResolutionTime), FacilitiesMapper.Map(r.Ages), r.OnHold, r.OverdueOpen,
                FacilitiesMapper.SlaBasis, r.Priorities.Select(x => FacilitiesMapper.Map(x)).ToList(), r.PropertiesInScope, r.PropertiesWithData, r.Properties.Select(x => FacilitiesMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.PropertiesWithData > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.OperationsRead).WithName("getWorkOrderBacklog").WithTags(facilitiesTag);

        v1.MapGet("/analytics/facilities/turns", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFacilitiesService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, from, to, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var m = r.Metrics;
            var data = new TurnsData(asOf, from, to, MetricMapper.Map(m.TurnCycleTime, m.TurnCostPerUnit, m.ReadyByDateRate), r.Percentiles.Median, r.Percentiles.P90, r.Exposure.OpenTurns,
                r.Exposure.OverdueTurns, r.PropertiesInScope, r.PropertiesWithData, r.Properties.Select(x => FacilitiesMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, m.TurnCycleTime.HasValue || r.Exposure.OpenTurns > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.OperationsRead).WithName("getUnitTurns").WithTags(facilitiesTag);

        v1.MapGet("/analytics/facilities/availability-exposure", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFacilitiesService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var e = r.Exposure;
            var data = new ExposureData(asOf, FacilitiesParameters.ExposureHorizonDays, MetricMapper.Map(r.Metrics.FutureAvailabilityExposure), e.OpenTurns, e.OpenTurnBeds, e.OverdueTurns, e.OverdueBeds,
                e.DueSoonTurns, e.DueSoonBeds, r.PropertiesInScope, r.PropertiesWithData,
                r.Properties.OrderByDescending(p => p.OverdueOpenTurns + p.DueSoonTurns).ThenBy(p => p.Property.PropertyCode, StringComparer.Ordinal)
                    .Select(p => new ExposurePropertyData(FacilitiesMapper.Ref(p.Property), p.OverdueOpenTurns, p.DueSoonTurns)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.PropertiesWithData > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.OperationsRead).WithName("getAvailabilityExposure").WithTags(facilitiesTag);

        v1.MapGet("/analytics/marketing/channels", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IMarketingService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var r = await svc.ChannelsAsync(u.Id, asOf, from, to, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var m = r.Metrics;
            var data = new MarketingChannelsData(asOf, from, to, r.CurrencyCode, MarketingParameters.AttributionBasis, FacilitiesMapper.MarketingMap(m), m.Prospects, m.InquiryEvents, m.Applications, m.Leases,
                r.Channels.Select(x => FacilitiesMapper.Map(x)).ToList(), r.PropertiesInScope, r.PropertiesWithData);
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, m.Spend.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getMarketingChannels").WithTags("Marketing Analytics");

        v1.MapGet("/dashboards/facilities", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IFacilitiesService svc, IFacilitiesDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.FacilitiesAsync(u.Id, asOf, from, to, filter, AnalyticsEndpoints.ScopeOf(filter), ct);
            AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.OperationsRead).WithName("getFacilitiesDashboard").WithTags("Dashboards");

        v1.MapGet("/dashboards/marketing", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IMarketingService svc, IFacilitiesDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.MarketingAsync(u.Id, asOf, from, to, filter, AnalyticsEndpoints.ScopeOf(filter), ct);
            AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getMarketingDashboard").WithTags("Dashboards");

        return v1;
    }

    internal static async Task<(DateOnly AsOf, DateOnly From, DateOnly To, OccupancyFilter Filter, FacilitiesResult Result)> LoadAsync(AnalyticsQuery q, ICurrentUser current, IFacilitiesService svc,
        IClock clock, CancellationToken ct)
    {
        var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
        var u = await current.LoadAsync(ct);
        var r = await svc.FacilitiesAsync(u.Id, asOf, from, to, filter, ct);
        AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
        return (asOf, from, to, filter, r);
    }
}
