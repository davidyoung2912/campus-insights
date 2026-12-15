using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Family invitations (FAM1). The two invitee routes are anonymous and rate limited: the token in the address is the only thing that opens one invitation, and it names no person.
/// The staff routes (offer, support view, revoke) need ADMIN.ACCESS, so they are the platform administrator's, audited, and shown in the Access screen.
/// </summary>
public static class FamilyInvitationEndpoints
{
    public static RouteGroupBuilder MapFamilyInvitationEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Family";

        v1.MapGet("/family/invitations/{token}", async (string token, HttpContext http, IFamilyInvitationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PreviewAsync(token, ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("getFamilyInvitation");

        v1.MapPost("/family/invitations/{token}/accept", async (string token, AcceptFamilyInvitationRequest? request, HttpContext http, IFamilyInvitationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcceptAsync(token, request ?? new AcceptFamilyInvitationRequest(null, null, null, false), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("acceptFamilyInvitation");

        v1.MapGet("/family/invitations", async (HttpContext http, ICurrentUser current, IFamilyInvitationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.AdminAccess).WithName("listFamilyInvitations");

        v1.MapPost("/family/invitations", async (CreateFamilyInvitationRequest? request, HttpContext http, ICurrentUser current, IFamilyInvitationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CreateAsync(await current.LoadAsync(ct), request ?? new CreateFamilyInvitationRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.AdminAccess).WithName("createFamilyInvitation");

        v1.MapPost("/family/invitations/{invitationId:guid}/revoke", async (Guid invitationId, ICurrentUser current, IFamilyInvitationService svc, CancellationToken ct) =>
            {
                await svc.RevokeAsync(await current.LoadAsync(ct), invitationId, ct);
                return Results.NoContent();
            })
            .WithTags(tag).RequirePermission(PermissionCodes.AdminAccess).WithName("revokeFamilyInvitation");
        return v1;
    }
}
