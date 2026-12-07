using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Operations views for the data administrator. Today: the request metrics that make up the demo's liveness view.</summary>
public static class OpsEndpoints
{
    public static RouteGroupBuilder MapOpsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/ops/request-metrics", (HttpContext http, RequestMetrics metrics, IClock clock)
            => Results.Ok(Envelope.Of(http, clock, metrics.Snapshot())))
            .RequirePermission(PermissionCodes.AdminData).WithName("getRequestMetrics").WithTags("Administration & Data Operations");
        return v1;
    }
}
