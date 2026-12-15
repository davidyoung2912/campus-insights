using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Family move-in support, building notices and notification choices (FAM4). Every route needs <c>FAMILY.USE</c> and none names a person: "me" is the token, and the optional
/// relationship id (a public id) picks one of several. The move-in routes check the tab and page of the person's own relationship in the service; notification choices are open to every
/// family relationship but only for the categories that relationship may hear about. A checklist item is addressed by its code.
/// </summary>
public static class FamilyMoveInEndpoints
{
    public static RouteGroupBuilder MapFamilyMoveInEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Family";

        v1.MapGet("/family/move-in", async (HttpContext http, ICurrentUser current, IFamilyMoveInService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MoveInAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyMoveIn");

        v1.MapPost("/family/move-in/checklist/{itemCode}/done", async (string itemCode, HttpContext http, ICurrentUser current, IFamilyMoveInService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteAsync(await current.LoadAsync(ct), relationshipId, itemCode, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("completeFamilyChecklistItem");

        v1.MapGet("/family/notifications", async (HttpContext http, ICurrentUser current, IFamilyMoveInService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.NotificationsAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyNotifications");

        v1.MapPut("/family/notifications/{category}", async (string category, FamilyNotificationChangeRequest? request, HttpContext http, ICurrentUser current, IFamilyMoveInService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetNotificationAsync(await current.LoadAsync(ct), relationshipId, category.ToUpperInvariant(), request ?? new FamilyNotificationChangeRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("setFamilyNotification");
        return v1;
    }
}
