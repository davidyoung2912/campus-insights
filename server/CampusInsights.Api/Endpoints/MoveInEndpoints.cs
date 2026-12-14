using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Living pre-arrival and move-in (plan CL8): the readiness checklist, the arrival slot and the photo inspection. Every route needs <c>LIVING.USE</c> and none names a resident: "me" is
/// the token. Items and areas are addressed by catalogue code, a slot by its public id.
/// </summary>
public static class MoveInEndpoints
{
    public static RouteGroupBuilder MapMoveInEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Living";
        var g = v1.MapGroup("/living").WithTags(tag);

        g.MapGet("/readiness", async (HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReadinessAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingReadiness");

        g.MapPost("/readiness/{itemCode}/act", async (string itemCode, ReadinessActRequest body, HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ActAsync(await current.LoadAsync(ct), itemCode, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("actOnLivingReadinessItem");

        g.MapGet("/arrival", async (HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ArrivalAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingArrival");

        g.MapPost("/arrival/booking", async (ArrivalBookRequest body, HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.BookAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("bookLivingArrival");

        g.MapDelete("/arrival/booking", async (HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CancelBookingAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("cancelLivingArrival");

        g.MapGet("/inspection", async (HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.InspectionAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingInspection");

        g.MapPut("/inspection/{areaCode}", async (string areaCode, InspectionSaveRequest body, HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SaveInspectionAsync(await current.LoadAsync(ct), areaCode, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("saveLivingInspectionArea");

        g.MapPost("/inspection/submit", async (HttpContext http, ICurrentUser current, IMoveInService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SubmitInspectionAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("submitLivingInspection");

        return v1;
    }
}
