using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The KPI page. Any signed-in person may read a measure's definition; its figures need the same permission as the dashboard that shows them, checked in <see cref="IKpiService"/>. An
/// unknown measure, and an out-of-scope or unknown property, are a 404 that reveals nothing.
/// </summary>
public static class KpiEndpoints
{
    public static RouteGroupBuilder MapKpiEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/kpis/{metricCode}", async (string metricCode, [AsParameters] AnalyticsQuery q, HttpContext http, IAccessService access, ICurrentUser current, IKpiService kpis, IClock clock, CancellationToken ct) =>
        {
            if (!MetricRegistry.TryGet(metricCode, out var definition) || definition is null) throw ApiException.NotFound();
            var (asOf, termType, filter) = AnalyticsEndpoints.Common(q, clock);
            var have = await access.PermissionsAsync(ct);
            var user = await current.LoadAsync(ct);
            var result = await kpis.DetailAsync(user.Id, have, definition, new KpiRequest(asOf, termType, q.AcademicYearId, filter), ct);
            if (result.PropertiesInScope is { } inScope) AnalyticsEndpoints.RequireProperty(q, inScope);
            return AnalyticsEndpoints.Respond(http, clock, result.Data, result.Quality, result.HasValue, asOf, filter);
        }).RequirePermission().WithName("getKpiDetail").WithTags("Metrics");

        return v1;
    }
}
