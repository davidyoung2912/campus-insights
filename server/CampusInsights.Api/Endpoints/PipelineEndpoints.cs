using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Occupancy readiness (<c>PORTFOLIO.READ</c>) and lead performance (<c>LEASING.READ</c>), Phase 12.5 part B. Scope is applied in the store, so an out-of-scope or unknown
/// <c>propertyId</c> is a 404 that reveals nothing. The period is <c>fromDate</c> to <c>toDate</c> (default: the last 90 days ending on <c>asOfDate</c>); open applications and expected
/// vacancy are as of <c>asOfDate</c>.
/// </summary>
public static class PipelineEndpoints
{
    public static RouteGroupBuilder MapPipelineEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/analytics/occupancy/readiness", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IPipelineService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var r = await svc.ReadinessAsync(u.Id, asOf, from, to, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var data = new OccupancyReadinessData(asOf, from, to, PipelineParameters.ExpectedVacancyHorizonDays, PipelineParameters.VacancyBasis, PipelineParameters.UtilizationBasis,
                PipelineMapper.Map(r.Metrics), r.ExpiringLeases, r.DueTurns, r.ReadyTurns, r.PropertiesInScope, r.PropertiesWithData, r.Properties.Select(x => PipelineMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.PropertiesWithData > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getOccupancyReadiness").WithTags("Occupancy Analytics");

        v1.MapGet("/analytics/leasing/lead-performance", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IPipelineService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var (from, to) = svc.ResolvePeriod(asOf, q.FromDate, q.ToDate);
            var u = await current.LoadAsync(ct);
            var r = await svc.LeadsAsync(u.Id, asOf, from, to, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, r.PropertiesInScope);
            var data = new LeadPerformanceData(asOf, from, to, PipelineParameters.ApplicationAgingDays, PipelineParameters.LeadWindowDays, PipelineParameters.LeadBasis, PipelineMapper.Map(r.Metrics),
                r.OpenApplications, r.AgingApplications, r.Responses, r.Percentiles.Median, r.Percentiles.P90, r.MatureProspects, r.ImmatureProspects, r.PropertiesInScope,
                r.PropertiesWithData, r.Properties.Select(x => PipelineMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.PropertiesWithData > 0, asOf, filter);
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getLeadPerformance").WithTags("Leasing Analytics");

        return v1;
    }
}
