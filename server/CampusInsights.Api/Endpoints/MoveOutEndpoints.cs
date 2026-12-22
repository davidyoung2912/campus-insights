using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Move-out (Campus Living CL12). The <c>/living/move-out</c> routes need <c>LIVING.USE</c> and name no resident. The staff route lists units and times for one property in the
/// caller's scope and needs <c>OPERATIONS.READ</c>.
/// </summary>
public static class MoveOutEndpoints
{
    public static RouteGroupBuilder MapMoveOutEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/living/move-out").WithTags("Campus Living");

        static IResult Ok(HttpContext http, IClock clock, MoveOutData d) => Results.Ok(Envelope.Of(http, clock, d, DataStatuses.Illustrative));

        g.MapGet("", async (HttpContext http, ICurrentUser current, IMoveOutService svc, IClock clock, CancellationToken ct) =>
            Ok(http, clock, await svc.GetAsync(await current.LoadAsync(ct), ct))).RequirePermission(PermissionCodes.LivingUse).WithName("getLivingMoveOut");
        g.MapPut("/checks/{itemCode}", async (string itemCode, MoveOutCheckRequest body, HttpContext http, ICurrentUser current, IMoveOutService svc, IClock clock, CancellationToken ct) =>
            Ok(http, clock, await svc.CheckAsync(await current.LoadAsync(ct), itemCode, body, ct))).RequirePermission(PermissionCodes.LivingUse).WithName("setLivingMoveOutCheck");
        g.MapPut("/bookings/{kind}", async (string kind, MoveOutBookRequest body, HttpContext http, ICurrentUser current, IMoveOutService svc, IClock clock, CancellationToken ct) =>
            Ok(http, clock, await svc.BookAsync(await current.LoadAsync(ct), kind, body, ct))).RequirePermission(PermissionCodes.LivingUse).WithName("bookLivingMoveOut");
        g.MapPut("/forwarding", async (ForwardingRequest body, HttpContext http, ICurrentUser current, IMoveOutService svc, IClock clock, CancellationToken ct) =>
            Ok(http, clock, await svc.ForwardingAsync(await current.LoadAsync(ct), body, ct))).RequirePermission(PermissionCodes.LivingUse).WithName("setLivingForwardingAddress");
        g.MapPost("/pulse", async (MoveOutPulseRequest body, HttpContext http, ICurrentUser current, IMoveOutService svc, IClock clock, CancellationToken ct) =>
            Ok(http, clock, await svc.PulseAsync(await current.LoadAsync(ct), body, ct))).RequirePermission(PermissionCodes.LivingUse).WithName("answerLivingMoveOutPulse");
        g.MapPost("/demo-advance", async (HttpContext http, ICurrentUser current, IMoveOutService svc, IClock clock, CancellationToken ct) =>
            Ok(http, clock, await svc.DemoAdvanceAsync(await current.LoadAsync(ct), ct))).RequirePermission(PermissionCodes.LivingUse).WithName("advanceLivingMoveOutDemo");

        v1.MapGet("/turns/move-outs", async (Guid propertyId, HttpContext http, ICurrentUser current, IMoveOutService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ForPropertyAsync((await current.LoadAsync(ct)).Id, propertyId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.OperationsRead).WithName("getTurnMoveOuts").WithTags("Turns & Maintenance");

        return v1;
    }
}
