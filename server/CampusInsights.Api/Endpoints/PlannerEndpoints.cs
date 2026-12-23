using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Planners that propose (industry expansion V6c). Each planner has its own read and accept permissions, checked by the service; property scope applies.
/// </summary>
public static class PlannerEndpoints
{
    public static RouteGroupBuilder MapPlannerEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Planners";

        v1.MapGet("/planners", async (HttpContext http, ICurrentUser cu, IAccessService access, IPlannerService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ListAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission().WithName("listPlanners").WithTags(tag);

        v1.MapPost("/planners/{plannerCode}/propose", async (string plannerCode, PlanRequest body, HttpContext http, ICurrentUser cu, IAccessService access, IPlannerService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ProposeAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), plannerCode, body, ct), DataStatuses.Illustrative)))
            .RequirePermission().WithName("proposePlan").WithTags(tag);

        v1.MapPost("/planners/{plannerCode}/accept", async (string plannerCode, PlanAcceptRequest body, HttpContext http, ICurrentUser cu, IAccessService access, IPlannerService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.AcceptAsync(await cu.LoadAsync(ct), await access.PermissionsAsync(ct), plannerCode, body, ct))))
            .RequirePermission().WithName("acceptPlan").WithTags(tag);

        return v1;
    }
}
