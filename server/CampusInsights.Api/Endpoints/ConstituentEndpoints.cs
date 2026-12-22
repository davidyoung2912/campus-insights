using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The Campus apps (CE4): the signed-in person's own relationship in Campus Family, Crew, Leasing or Connect. Each route needs its app's own permission, held only by that app's access
/// domain, and none names a person: "me" is implied by the token. The optional relationship id (a public id) chooses among several the person holds; one they do not hold is a 404.
/// </summary>
public static class ConstituentEndpoints
{
    public static RouteGroupBuilder MapConstituentEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus apps";

        v1.MapGet("/family/me", (HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, Guid? relationshipId, CancellationToken ct) => Me(http, current, svc, clock, "family", relationshipId, ct))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyMe");
        v1.MapGet("/crew/me", (HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, Guid? relationshipId, CancellationToken ct) => Me(http, current, svc, clock, "crew", relationshipId, ct))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("getCrewMe");
        v1.MapGet("/leasing/me", (HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, Guid? relationshipId, CancellationToken ct) => Me(http, current, svc, clock, "leasing", relationshipId, ct))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getLeasingMe");
        // Campus Leasing's own staff (LSG8): the same answer, behind the team's permission and access domain.
        v1.MapGet("/leasing/team/me", (HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, Guid? relationshipId, CancellationToken ct) => Me(http, current, svc, clock, "leasing", relationshipId, ct))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamUse).WithName("getLeasingTeamMe");
        // Campus Living's other personas (LVP1): a roommate and the community's own staff, each behind their own permission and access domain.
        v1.MapGet("/living/household-member/me", (HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, Guid? relationshipId, CancellationToken ct) => Me(http, current, svc, clock, "living", relationshipId, ct))
            .WithTags(tag).RequirePermission(PermissionCodes.HouseholdUse).WithName("getLivingHouseholdMemberMe");
        v1.MapGet("/living/team/me", (HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, Guid? relationshipId, CancellationToken ct) => Me(http, current, svc, clock, "living", relationshipId, ct))
            .WithTags(tag).RequirePermission(PermissionCodes.LivingTeamUse).WithName("getLivingTeamMe");
        v1.MapGet("/connect/me", (HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, Guid? relationshipId, CancellationToken ct) => Me(http, current, svc, clock, "connect", relationshipId, ct))
            .WithTags(tag).RequirePermission(PermissionCodes.ConnectUse).WithName("getConnectMe");
        return v1;
    }

    private static async Task<IResult> Me(HttpContext http, ICurrentUser current, IConstituentService svc, IClock clock, string product, Guid? relationshipId, CancellationToken ct) =>
        Results.Ok(Envelope.Of(http, clock, await svc.MeAsync(await current.LoadAsync(ct), product, relationshipId, ct), DataStatuses.Illustrative));
}
