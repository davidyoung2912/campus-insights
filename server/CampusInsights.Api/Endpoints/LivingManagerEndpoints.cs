using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The community manager's pages (LVP6). Every route needs <c>LIVINGMANAGE.USE</c>. The optional <c>propertyId</c> picks one of the manager's own properties; any other is not found.
/// Every write answers with the refreshed workspace.
/// </summary>
public static class LivingManagerEndpoints
{
    public static RouteGroupBuilder MapLivingManagerEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/living/team/manager").WithTags("Campus Living");

        g.MapGet("/workspace", async (Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WorkspaceAsync(await current.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("getLivingManagerWorkspace");
        g.MapPost("/directory", async (AddLivingManagerEntryRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddEntryAsync(await current.LoadAsync(ct), propertyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("addLivingManagerEntry");
        g.MapPost("/directory/{entryId:guid}/approve", async (Guid entryId, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ApproveEntryAsync(await current.LoadAsync(ct), propertyId, entryId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("approveLivingManagerEntry");
        g.MapPost("/events", async (AddLivingManagerEventRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddEventAsync(await current.LoadAsync(ct), propertyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("addLivingManagerEvent");
        g.MapPost("/events/{eventId:guid}/cancel", async (Guid eventId, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CancelEventAsync(await current.LoadAsync(ct), propertyId, eventId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("cancelLivingManagerEvent");
        g.MapPost("/closures", async (AddLivingManagerClosureRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddClosureAsync(await current.LoadAsync(ct), propertyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("addLivingManagerClosure");
        g.MapPost("/closures/{closureId:guid}/end", async (Guid closureId, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.EndClosureAsync(await current.LoadAsync(ct), propertyId, closureId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("endLivingManagerClosure");
        g.MapPost("/recovery/{caseId:guid}/reply", async (Guid caseId, ReplyLivingManagerRecoveryRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReplyRecoveryAsync(await current.LoadAsync(ct), propertyId, caseId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("replyLivingManagerRecovery");
        g.MapPost("/callbacks/{callbackId:guid}/complete", async (Guid callbackId, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteCallbackAsync(await current.LoadAsync(ct), propertyId, callbackId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("completeLivingManagerCallback");
        g.MapPost("/pulses", async (AddLivingManagerPulseRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddPulseAsync(await current.LoadAsync(ct), propertyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("addLivingManagerPulse");
        g.MapPost("/duties", async (AddLivingManagerDutyRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddDutyAsync(await current.LoadAsync(ct), propertyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("addLivingManagerDuty");
        g.MapPost("/shift-requests/{shiftId:guid}/decision", async (Guid shiftId, DecideLivingManagerShiftRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DecideShiftAsync(await current.LoadAsync(ct), propertyId, shiftId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("decideLivingManagerShiftRequest");
        g.MapPost("/handoffs/{handoffId:guid}/acknowledge", async (Guid handoffId, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeHandoffAsync(await current.LoadAsync(ct), propertyId, handoffId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("acknowledgeLivingManagerHandoff");
        g.MapPost("/announcements/{announcementId:guid}/decision", async (Guid announcementId, DecideLivingManagerAnnouncementRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DecideAnnouncementAsync(await current.LoadAsync(ct), propertyId, announcementId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("decideLivingManagerAnnouncement");
        g.MapPut("/lifecycle/{ruleCode}", async (string ruleCode, SetLivingManagerLifecycleRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetRuleAsync(await current.LoadAsync(ct), propertyId, ruleCode, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("setLivingManagerLifecycleRule");
        g.MapPost("/findings/{findingCode}/handoff", async (string findingCode, HandLivingManagerFindingRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.HandFindingAsync(await current.LoadAsync(ct), propertyId, findingCode, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("handLivingManagerFinding");
        g.MapPost("/updates", async (AddLivingManagerUpdateRequest body, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddUpdateAsync(await current.LoadAsync(ct), propertyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("addLivingManagerUpdate");
        g.MapPost("/updates/{updateId:guid}/publish", async (Guid updateId, Guid? propertyId, HttpContext http, ICurrentUser current, ILivingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PublishUpdateAsync(await current.LoadAsync(ct), propertyId, updateId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("publishLivingManagerUpdate");
        g.MapGet("/export", async (Guid? propertyId, ICurrentUser current, ILivingManagerService svc, HttpContext http, CancellationToken ct) =>
            {
                var file = await svc.ExportAsync(await current.LoadAsync(ct), propertyId, ct);
                http.Response.Headers.CacheControl = "no-store";
                return Results.File(file.Bytes, "text/csv; charset=utf-8", file.FileName);
            })
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("downloadLivingManagerMeasures");
        return v1;
    }
}
