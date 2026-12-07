using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Ownership reporting and the legal obligation register (Phase 12 part 4). They need <c>INVESTOR.READ</c> or <c>LEGAL.READ</c> and a grant of the vehicle's own scope type: region, property or
/// portfolio access never reaches a vehicle. A vehicle outside the grant is a 404 that reveals nothing. Everything is as of <c>asOfDate</c>; no other filter applies, so a filter is ignored.
/// </summary>
public static class InvestorEndpoints
{
    private static readonly OccupancyFilter NoFilter = new();

    public static RouteGroupBuilder MapInvestorEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/analytics/investor/vehicles", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IInvestorService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.InvestorAsync(u.Id, asOf, ct);
            var data = new InvestorVehiclesData(asOf, InvestorLegalMapper.Map(r.Totals), InvestorLegalMapper.InvestorBasis, r.Vehicles.Select(v => InvestorLegalMapper.Map(v)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Vehicles.Count > 0, asOf, NoFilter);
        }).RequirePermission(PermissionCodes.InvestorRead).WithName("listInvestorVehicles").WithTags("Investor Analytics");

        v1.MapGet("/analytics/investor/vehicles/{vehicleId:guid}", async (Guid vehicleId, [AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IInvestorService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.InvestorAsync(u.Id, asOf, ct);
            var v = r.Vehicles.FirstOrDefault(x => x.Vehicle.VehicleId == vehicleId) ?? throw ApiException.NotFound();
            return AnalyticsEndpoints.Respond(http, clock, InvestorLegalMapper.Map(v), r.Quality, v.Vehicle.HasPosition, asOf, NoFilter);
        }).RequirePermission(PermissionCodes.InvestorRead).WithName("getInvestorVehicle").WithTags("Investor Analytics");

        v1.MapGet("/dashboards/investor", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IInvestorDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.InvestorAsync(u.Id, asOf, AnalyticsEndpoints.ScopeOf(NoFilter), ct);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, NoFilter);
        }).RequirePermission(PermissionCodes.InvestorRead).WithName("getInvestorDashboard").WithTags("Dashboards");

        v1.MapGet("/analytics/legal/obligations", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILegalService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.LegalAsync(u.Id, asOf, ct);
            var data = new LegalRegisterData(asOf, InvestorLegalMapper.Map(r.Totals), InvestorLegalMapper.LegalBasis, r.Vehicles.Select(v => InvestorLegalMapper.Map(v)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Vehicles.Count > 0, asOf, NoFilter);
        }).RequirePermission(PermissionCodes.LegalRead).WithName("listLegalObligations").WithTags("Legal Analytics");

        v1.MapGet("/analytics/legal/obligations/{vehicleId:guid}", async (Guid vehicleId, [AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILegalService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.LegalAsync(u.Id, asOf, ct);
            var v = r.Vehicles.FirstOrDefault(x => x.Vehicle.VehicleId == vehicleId) ?? throw ApiException.NotFound();
            return AnalyticsEndpoints.Respond(http, clock, InvestorLegalMapper.Map(v), r.Quality, true, asOf, NoFilter);
        }).RequirePermission(PermissionCodes.LegalRead).WithName("getLegalVehicleObligations").WithTags("Legal Analytics");

        v1.MapGet("/dashboards/legal", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILegalDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.LegalAsync(u.Id, asOf, AnalyticsEndpoints.ScopeOf(NoFilter), ct);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, NoFilter);
        }).RequirePermission(PermissionCodes.LegalRead).WithName("getLegalDashboard").WithTags("Dashboards");

        return v1;
    }
}
