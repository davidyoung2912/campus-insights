using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Capital projects (Phase 12). They need <c>FINANCE.READ</c> and <c>OPERATIONS.READ</c> and, beyond that, a grant of the project's own scope type: region, property or portfolio access never
/// reaches a project. A project outside the grant is a 404 that reveals nothing. Everything is as of <c>asOfDate</c>.
/// </summary>
public static class DevelopmentEndpoints
{
    private static readonly string[] Permissions = [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead];

    public static RouteGroupBuilder MapDevelopmentEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/development/projects", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IDevelopmentService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var data = new DevelopmentProjectsData(DevelopmentMapper.Map(r.Totals), DevelopmentMapper.Basis, DevelopmentParameters.AtRiskSlipDays, r.Projects.Select(x => DevelopmentMapper.Map(x)).ToList());
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, r.Projects.Count > 0, asOf, filter);
        }).RequirePermission(Permissions).WithName("listDevelopmentProjects").WithTags("Development Analytics");

        v1.MapGet("/development/projects/{projectId:guid}", async (Guid projectId, [AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IDevelopmentService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, filter, r) = await LoadAsync(q, current, svc, clock, ct);
            var project = r.Projects.FirstOrDefault(p => p.Project.ProjectId == projectId) ?? throw ApiException.NotFound();
            var data = new ProjectDetailData(DevelopmentMapper.Map(project), project.Milestones.Select(m => DevelopmentMapper.Map(m)).ToList(), DevelopmentMapper.Basis);
            return AnalyticsEndpoints.Respond(http, clock, data, r.Quality, true, asOf, filter);
        }).RequirePermission(Permissions).WithName("getDevelopmentProject").WithTags("Development Analytics");

        v1.MapGet("/dashboards/development", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IDevelopmentDashboardService dashboards, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var result = await dashboards.DevelopmentAsync(u.Id, asOf, filter, AnalyticsEndpoints.ScopeOf(filter), ct);
            AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission(Permissions).WithName("getDevelopmentDashboard").WithTags("Dashboards");

        return v1;
    }

    internal static async Task<(DateOnly AsOf, OccupancyFilter Filter, DevelopmentResult Result)> LoadAsync(AnalyticsQuery q, ICurrentUser current, IDevelopmentService svc, IClock clock, CancellationToken ct)
    {
        var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
        var u = await current.LoadAsync(ct);
        var r = await svc.DevelopmentAsync(u.Id, asOf, filter, ct);
        AnalyticsEndpoints.RequireProperty(q, r.ProjectsInScope);
        return (asOf, filter, r);
    }
}
