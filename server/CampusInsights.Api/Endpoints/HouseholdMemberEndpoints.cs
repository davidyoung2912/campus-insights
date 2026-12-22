using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The roommate's pages (LVP3). Every route needs <c>HOUSEHOLD.USE</c> and none names a person: the household is the token's own. Every write answers with the refreshed workspace.</summary>
public static class HouseholdMemberEndpoints
{
    public static RouteGroupBuilder MapHouseholdMemberEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/living/household-member").WithTags("Campus Living");

        g.MapGet("/workspace", async (HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WorkspaceAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("getHouseholdWorkspace");
        g.MapPost("/tasks", async (AddHouseholdTaskRequest body, HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddTaskAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("addHouseholdTask");
        g.MapPost("/tasks/{taskId:guid}/done", async (Guid taskId, HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteTaskAsync(await current.LoadAsync(ct), taskId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("completeHouseholdTask");
        g.MapPost("/tasks/{taskId:guid}/notes", async (Guid taskId, AddHouseholdNoteRequest body, HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddNoteAsync(await current.LoadAsync(ct), taskId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("addHouseholdTaskNote");
        g.MapPut("/arrival", async (SaveHouseholdArrivalRequest body, HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SaveArrivalAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("saveHouseholdArrival");
        g.MapPut("/observations/{areaCode}", async (string areaCode, SaveHouseholdObservationRequest body, HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SaveObservationAsync(await current.LoadAsync(ct), areaCode, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("saveHouseholdObservation");
        g.MapPost("/bookings/{bookingId:guid}/reply", async (Guid bookingId, ReplyHouseholdBookingRequest body, HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReplyBookingAsync(await current.LoadAsync(ct), bookingId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("replyHouseholdBooking");
        g.MapPut("/card", async (SaveHouseholdCardRequest body, HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SaveCardAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("saveHouseholdCard");
        g.MapPost("/leave", async (HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.LeaveAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("leaveHousehold");
        g.MapPost("/return", async (HttpContext http, ICurrentUser current, IHouseholdService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReturnAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.HouseholdUse).WithName("returnToHousehold");
        return v1;
    }
}
