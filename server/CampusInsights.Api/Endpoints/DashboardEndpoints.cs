using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Page-level composite dashboards for the leasing analyst, the regional manager and the property detail. They take the same query as the analytics endpoints and follow the
/// same rules: public GUIDs only, an out-of-scope or unknown property is a 404 that reveals nothing, and the default as-of date is today. Each page is built by one
/// call to <see cref="IDashboardService"/>, which composes the leasing and occupancy services.
/// </summary>
public static class DashboardEndpoints
{
    public static RouteGroupBuilder MapDashboardEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Dashboards";

        v1.MapGet("/dashboards/leasing", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, (u, r) => dashboards.LeasingAsync(u, r, ct), requireProperty: false))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getLeasingDashboard").WithTags(tag);

        v1.MapGet("/dashboards/regional", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, (u, r) => dashboards.RegionalAsync(u, r, ct), requireProperty: false))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getRegionalDashboard").WithTags(tag);

        v1.MapGet("/dashboards/property", ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, (u, r) => dashboards.PropertyAsync(u, r, ct), requireProperty: true))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getPropertyDashboard").WithTags(tag);

        return v1;
    }

    private static async Task<IResult> Run([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService leasing, IClock clock, CancellationToken ct,
        Func<long, DashboardRequest, Task<DashboardResult>> build, bool requireProperty)
    {
        if (requireProperty && q.PropertyId is null) throw ApiException.Invalid("propertyId is required.");
        var (asOf, termType, filter) = AnalyticsEndpoints.Common(q, clock);
        var cohort = AnalyticsEndpoints.Cohort(q, asOf);
        var user = await current.LoadAsync(ct);
        var year = await AnalyticsEndpoints.RequireYearAsync(leasing, q, termType, asOf, ct);
        var request = new DashboardRequest(asOf, year, termType, filter, cohort, AnalyticsEndpoints.ScopeOf(filter));
        var result = await build(user.Id, request);
        AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
        return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
    }
}
