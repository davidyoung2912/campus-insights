using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The community assistant's pages (LVP5). Every staff route needs <c>LIVINGASSIST.USE</c>; the property and the appointment are the token's own. Every write answers with the refreshed workspace.
/// The one resident route records that resident's own event check-in.
/// </summary>
public static class LivingAssistantEndpoints
{
    public static RouteGroupBuilder MapLivingAssistantEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/living/team/assistant").WithTags("Campus Living");

        g.MapGet("/workspace", async (HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WorkspaceAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("getAssistantWorkspace");
        g.MapPost("/shifts/{shiftId:guid}/acknowledge", async (Guid shiftId, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeShiftAsync(await current.LoadAsync(ct), shiftId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("acknowledgeAssistantShift");
        g.MapPost("/shifts/{shiftId:guid}/requests", async (Guid shiftId, AssistantShiftRequestRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RequestShiftAsync(await current.LoadAsync(ct), shiftId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("requestAssistantShiftChange");
        g.MapPost("/duties/{dutyId:guid}/steps/{stepId:guid}/done", async (Guid dutyId, Guid stepId, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DoneStepAsync(await current.LoadAsync(ct), dutyId, stepId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("completeAssistantDutyStep");
        g.MapPost("/duties/{dutyId:guid}/complete", async (Guid dutyId, CompleteAssistantDutyRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteDutyAsync(await current.LoadAsync(ct), dutyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("completeAssistantDuty");
        g.MapPost("/duties/{dutyId:guid}/escalate", async (Guid dutyId, EscalateAssistantDutyRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.EscalateDutyAsync(await current.LoadAsync(ct), dutyId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("escalateAssistantDuty");
        g.MapPut("/events/{eventId:guid}/steps/{stepCode}", async (Guid eventId, string stepCode, SetAssistantEventStepRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetEventStepAsync(await current.LoadAsync(ct), eventId, stepCode, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("setAssistantEventStep");
        g.MapPost("/events/{eventId:guid}/code", async (Guid eventId, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.NewCodeAsync(await current.LoadAsync(ct), eventId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("newAssistantCheckInCode");
        g.MapPost("/inspections", async (AddAssistantInspectionRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddInspectionAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("addAssistantInspection");
        g.MapPost("/announcements", async (AddAssistantAnnouncementRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddAnnouncementAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("addAssistantAnnouncement");
        g.MapPost("/concerns", async (AddAssistantConcernRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddConcernAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("addAssistantConcern");
        g.MapPost("/handoffs", async (AddAssistantHandoffRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddHandoffAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("addAssistantHandoff");
        g.MapPost("/handoffs/{handoffId:guid}/acknowledge", async (Guid handoffId, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeHandoffAsync(await current.LoadAsync(ct), handoffId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingAssistantUse).WithName("acknowledgeAssistantHandoff");

        v1.MapPost("/living/community/events/{eventId:guid}/check-in", async (Guid eventId, EventCheckInRequest body, HttpContext http, ICurrentUser current, IAssistantService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CheckInAsync(await current.LoadAsync(ct), eventId, body, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Living").RequirePermission(PermissionCodes.LivingUse).WithName("checkInLivingEvent");
        return v1;
    }
}
