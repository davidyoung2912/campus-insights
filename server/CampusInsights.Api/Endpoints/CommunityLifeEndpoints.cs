using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Living community life (plan CL10b): events, announcements, the board, clubs, and the household's packing list and bill split. Every route needs <c>LIVING.USE</c> and none names a
/// resident: "me" is the token, the property and the household are the token's own. Events, posts, clubs and bills are addressed by public id; a packing item by its fixed code.
/// </summary>
public static class CommunityLifeEndpoints
{
    public static RouteGroupBuilder MapCommunityLifeEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Living";
        var g = v1.MapGroup("/living").WithTags(tag);

        g.MapGet("/community/events", async (HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.EventsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingEvents");
        g.MapPut("/community/interests", async (EventInterestsRequest body, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SetInterestsAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("setLivingEventInterests");

        g.MapPost("/community/events/{id:guid}/rsvp", async (RsvpRequest body, Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RsvpAsync(await current.LoadAsync(ct), id, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("rsvpLivingEvent");
        g.MapDelete("/community/events/{id:guid}/rsvp", async (Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CancelRsvpAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("cancelLivingRsvp");
        g.MapGet("/community/announcements", async (HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AnnouncementsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingAnnouncements");
        g.MapGet("/community/board", async (HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.BoardAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingBoard");
        g.MapPost("/community/board", async (NewPostRequest body, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AddPostAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("addLivingPost");
        g.MapPost("/community/board/{id:guid}/resolve", async (Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ResolvePostAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("resolveLivingPost");
        g.MapPost("/community/board/{id:guid}/report", async (ReportPostRequest body, Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReportPostAsync(await current.LoadAsync(ct), id, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("reportLivingPost");
        g.MapPost("/community/board/{id:guid}/demo-approve", async (Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DemoApprovePostAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("demoApproveLivingPost");
        g.MapGet("/community/clubs", async (HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ClubsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingClubs");
        g.MapPost("/community/clubs/{id:guid}/join", async (Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.JoinClubAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("joinLivingClub");
        g.MapDelete("/community/clubs/{id:guid}/join", async (Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.LeaveClubAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("leaveLivingClub");
        g.MapGet("/household/packing", async (HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.PackingAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingPacking");
        g.MapPost("/household/packing/{code}/claim", async (string code, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ClaimAsync(await current.LoadAsync(ct), code, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("claimLivingPackingItem");
        g.MapDelete("/household/packing/{code}/claim", async (string code, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReleaseAsync(await current.LoadAsync(ct), code, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("releaseLivingPackingItem");
        g.MapGet("/household/bills", async (HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.BillsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingBills");
        g.MapPost("/household/bills", async (NewBillRequest body, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AddBillAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("addLivingBill");
        g.MapDelete("/household/bills/{id:guid}", async (Guid id, HttpContext http, ICurrentUser current, ICommunityLifeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DeleteBillAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("deleteLivingBill");

        return v1;
    }
}
