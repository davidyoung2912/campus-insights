using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Resident-controlled sharing (FAM6). The resident's routes are under <c>/living/family</c> and need <c>LIVING.USE</c>; a supporter or delegate's are under <c>/family/sharing</c> and need
/// <c>FAMILY.USE</c>. No route names a person: "me" is the token, and the ids are a relationship's or an invitation's public id.
/// </summary>
public static class FamilySharingEndpoints
{
    public static RouteGroupBuilder MapFamilySharingEndpoints(this RouteGroupBuilder v1)
    {
        const string living = "Campus Living", family = "Campus Family";

        v1.MapGet("/living/family", async (HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ResidentViewAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("getLivingFamilyAccess");

        v1.MapPost("/living/family/invitations", async (CreateFamilyShareRequest? request, HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.InviteAsync(await current.LoadAsync(ct), request ?? new CreateFamilyShareRequest(null, null, null, null, null, false), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("createLivingFamilyInvitation");

        v1.MapPost("/living/family/invitations/{invitationId:guid}/withdraw", async (Guid invitationId, HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WithdrawAsync(await current.LoadAsync(ct), invitationId, ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("withdrawLivingFamilyInvitation");

        v1.MapPut("/living/family/{relationshipId:guid}", async (Guid relationshipId, UpdateFamilyShareRequest? request, HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.UpdateAsync(await current.LoadAsync(ct), relationshipId, request ?? new UpdateFamilyShareRequest(null, null, null, false), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("updateLivingFamilyShare");

        v1.MapPost("/living/family/{relationshipId:guid}/revoke", async (Guid relationshipId, HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RevokeAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("revokeLivingFamilyShare");

        v1.MapPost("/living/family/{relationshipId:guid}/tasks", async (Guid relationshipId, AssignFamilyTaskRequest? request, HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AssignTaskAsync(await current.LoadAsync(ct), relationshipId, request ?? new AssignFamilyTaskRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("assignLivingFamilyTask");

        v1.MapPost("/living/family/tasks/{taskId:guid}/withdraw", async (Guid taskId, HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WithdrawTaskAsync(await current.LoadAsync(ct), taskId, ct), DataStatuses.Illustrative)))
            .WithTags(living).RequirePermission(PermissionCodes.LivingUse).WithName("withdrawLivingFamilyTask");

        v1.MapGet("/family/sharing", async (HttpContext http, ICurrentUser current, IFamilySharingService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ScopeAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilySharing");

        v1.MapPost("/family/sharing/leave", async (ICurrentUser current, IFamilySharingService svc, Guid? relationshipId, CancellationToken ct) =>
            {
                await svc.LeaveAsync(await current.LoadAsync(ct), relationshipId, ct);
                return Results.NoContent();
            })
            .WithTags(family).RequirePermission(PermissionCodes.FamilyUse).WithName("leaveFamilySharing");
        return v1;
    }
}
