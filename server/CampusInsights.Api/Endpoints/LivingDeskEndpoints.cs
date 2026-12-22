using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The front desk's pages (LVP4). Every route needs <c>LIVINGDESK.USE</c>; the property is the one assigned to the token's own account. Every write answers with the refreshed workspace.</summary>
public static class LivingDeskEndpoints
{
    public static RouteGroupBuilder MapLivingDeskEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/living/team/desk").WithTags("Campus Living");

        g.MapGet("/workspace", async (HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WorkspaceAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("getDeskWorkspace");
        g.MapPost("/lookup", async (DeskLookupRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.LookupAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("lookupDeskResident");
        g.MapPost("/packages", async (AddDeskPackageRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddPackageAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("addDeskPackage");
        g.MapPost("/packages/{packageId:guid}/release", async (Guid packageId, ReleaseDeskPackageRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReleasePackageAsync(await current.LoadAsync(ct), packageId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("releaseDeskPackage");
        g.MapPost("/package-issues/{issueId:guid}/resolve", async (Guid issueId, ResolveDeskPackageIssueRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ResolveIssueAsync(await current.LoadAsync(ct), issueId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("resolveDeskPackageIssue");
        g.MapPost("/guests/check", async (CheckDeskGuestRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CheckGuestAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("checkDeskGuest");
        g.MapPost("/questions", async (AddDeskQuestionRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddQuestionAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("addDeskQuestion");
        g.MapPost("/questions/{questionId:guid}/close", async (Guid questionId, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CloseQuestionAsync(await current.LoadAsync(ct), questionId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("closeDeskQuestion");
        g.MapPost("/requests/{requestId:guid}/comments", async (Guid requestId, AddDeskRequestCommentRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CommentRequestAsync(await current.LoadAsync(ct), requestId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("addDeskRequestComment");
        g.MapPost("/notice-flags", async (AddDeskNoticeFlagRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.FlagNoticeAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("addDeskNoticeFlag");
        g.MapPost("/bookings/{bookingId:guid}/arrive", async (Guid bookingId, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ArriveBookingAsync(await current.LoadAsync(ct), bookingId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("arriveDeskBooking");
        g.MapPost("/bookings/{bookingId:guid}/release", async (Guid bookingId, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReleaseBookingAsync(await current.LoadAsync(ct), bookingId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("releaseDeskBooking");
        g.MapPost("/callbacks", async (AddDeskCallbackRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddCallbackAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("addDeskCallback");
        g.MapPost("/callbacks/{callbackId:guid}/outcome", async (Guid callbackId, DeskCallbackOutcomeRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CallbackOutcomeAsync(await current.LoadAsync(ct), callbackId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("setDeskCallbackOutcome");
        g.MapPost("/handoffs", async (AddDeskHandoffRequest body, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddHandoffAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("addDeskHandoff");
        g.MapPost("/handoffs/{handoffId:guid}/acknowledge", async (Guid handoffId, HttpContext http, ICurrentUser current, IDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcknowledgeAsync(await current.LoadAsync(ct), handoffId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("acknowledgeDeskHandoff");
        return v1;
    }
}
