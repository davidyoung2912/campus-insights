using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Crew performance (CRW6). The property side reads every company at the properties the person may see (<c>OPERATIONS.READ</c>); a vendor reads only their own company (<c>CREW.USE</c>,
/// and a manager role in the service). Neither route names a company: the property side comes from the person's scope, the vendor side from the token's own crew relationship.
/// </summary>
public static class CrewPerformanceEndpoints
{
    public static RouteGroupBuilder MapCrewPerformanceEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Crew";

        v1.MapGet("/analytics/crew/performance", async (HttpContext http, ICurrentUser current, ICrewPerformanceService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ScopeAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.OperationsRead).WithName("getCrewPerformance");

        v1.MapGet("/crew/performance", async (HttpContext http, ICurrentUser current, ICrewPerformanceService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.OwnAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("getOwnCrewPerformance");
        return v1;
    }
}
