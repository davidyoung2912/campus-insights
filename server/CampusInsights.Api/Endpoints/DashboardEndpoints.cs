using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Page-level composite dashboards for the leasing analyst, the regional manager, the property detail and (Phase 8) the executive and COO cockpits, plus (Phase 26) the platform briefing. They take the same query as the analytics endpoints and follow the
/// same rules: public GUIDs only, an out-of-scope or unknown property is a 404 that reveals nothing, and the default as-of date is today. Each page is built by one
/// call to <see cref="IDashboardService"/>, which composes the leasing and occupancy services.
/// </summary>
public static class DashboardEndpoints
{
    public static RouteGroupBuilder MapDashboardEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Dashboards";

        v1.MapGet("/dashboards/leasing", ([AsParameters] AnalyticsQuery q, int? trendMonths, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, (u, r) => dashboards.LeasingAsync(u.Id, r, ct), requireProperty: false, trendMonths: trendMonths))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getLeasingDashboard").WithTags(tag);

        v1.MapGet("/dashboards/regional", ([AsParameters] AnalyticsQuery q, int? trendMonths, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, (u, r) => dashboards.RegionalAsync(u.Id, r, ct), requireProperty: false, trendMonths: trendMonths))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getRegionalDashboard").WithTags(tag);

        v1.MapGet("/dashboards/property", ([AsParameters] AnalyticsQuery q, int? trendMonths, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, (u, r) => dashboards.PropertyAsync(u.Id, r, ct), requireProperty: true, trendMonths: trendMonths))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getPropertyDashboard").WithTags(tag);

        v1.MapGet("/dashboards/executive", ([AsParameters] AnalyticsQuery q, int? trendMonths, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IActionService actions, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, async (u, r) => await dashboards.ExecutiveAsync(u.Id, r, await Extras(actions, u, r, ct), ct), requireProperty: false, trendMonths: trendMonths))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getExecutiveDashboard").WithTags(tag);

        v1.MapGet("/dashboards/operations", ([AsParameters] AnalyticsQuery q, int? trendMonths, HttpContext http, ICurrentUser current, ILeasingService leasing, IDashboardService dashboards, IActionService actions, IClock clock, CancellationToken ct)
            => Run(q, http, current, leasing, clock, ct, async (u, r) => await dashboards.OperationsAsync(u.Id, r, await Extras(actions, u, r, ct), ct), requireProperty: false, trendMonths: trendMonths))
            .RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead).WithName("getOperationsDashboard").WithTags(tag);

        // The platform briefing takes no scope filters. The access parts are read only for someone who may administer access.
        v1.MapGet("/dashboards/platform", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IAccessService access, IDataOpsService dataOps, IAccessAdminService accessAdmin, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, _) = AnalyticsEndpoints.Common(q, clock);
            var user = await current.LoadAsync(ct);
            AccessReviewData? review = null;
            int? toDecide = null;
            if ((await access.PermissionsAsync(ct)).Contains(PermissionCodes.AdminAccess))
            {
                review = await accessAdmin.ReviewListAsync(user, ct);
                toDecide = (await accessAdmin.ListAsync(user, true, ct)).Items.Count(d => d.CanDecide);
            }
            var data = PlatformDashboardBuilder.Build(await dataOps.HealthAsync(ct), review, toDecide, AnalyticsEndpoints.ScopeOf(new OccupancyFilter()), asOf);
            return Results.Ok(Envelope.Of(http, clock, data));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getPlatformDashboard").WithTags(tag);

        return v1;
    }

    /// <summary>The caller's open exceptions and the unfinished actions in their scope, for the cockpit queues. Scope is applied by the action service; the region filter narrows both views like the other widgets.</summary>
    private static async Task<DashboardExtras> Extras(IActionService actions, UserRecord user, DashboardRequest r, CancellationToken ct)
    {
        var exceptions = await actions.ListExceptionsAsync(user, new ExceptionFilter(r.Filter.RegionId, r.Filter.PropertyId, Lifecycle.Open, null), null, DashboardParameters.CockpitListLimit, ct);
        // The action list has one status filter, so the scope list is read once (the service's largest page) and finished actions are dropped here.
        var all = await actions.ListActionsAsync(user, new ActionFilter(r.Filter.PropertyId, null, null, AssignedToMe: false), null, ActionService.MaxPageSize, ct);
        var live = all.Items.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).ToList();
        var summaries = live.Take(DashboardParameters.CockpitListLimit)
            .Select(a => new ActionSummary(a.ActionId, a.Title, a.PriorityCode, a.StatusCode, a.DueDate, a.AssignedToName, a.PropertyId, a.PropertyName, a.IsOverdue)).ToList();
        return new DashboardExtras(exceptions.Items, (int)(exceptions.Page.TotalCount ?? exceptions.Items.Count), summaries, live.Count);
    }

    private static async Task<IResult> Run([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILeasingService leasing, IClock clock, CancellationToken ct,
        Func<UserRecord, DashboardRequest, Task<DashboardResult>> build, bool requireProperty, int? trendMonths = null)
    {
        var months = trendMonths ?? DashboardParameters.TrendMonths;
        if (!DashboardParameters.TrendMonthChoices.Contains(months)) throw ApiException.Invalid("trendMonths must be " + string.Join(" or ", DashboardParameters.TrendMonthChoices) + ".");
        if (requireProperty && q.PropertyId is null) throw ApiException.Invalid("propertyId is required.");
        var (asOf, termType, filter) = AnalyticsEndpoints.Common(q, clock);
        var cohort = AnalyticsEndpoints.Cohort(q, asOf);
        var user = await current.LoadAsync(ct);
        var year = await AnalyticsEndpoints.RequireYearAsync(leasing, q, termType, asOf, ct);
        var request = new DashboardRequest(asOf, year, termType, filter, cohort, AnalyticsEndpoints.ScopeOf(filter), months);
        var result = await build(user, request);
        AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
        return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
    }
}
