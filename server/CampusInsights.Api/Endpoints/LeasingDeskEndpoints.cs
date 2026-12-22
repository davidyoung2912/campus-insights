using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The leasing consultant's work (LSG13), under <c>/leasing/team/*</c>. All need <c>LEASINGTEAM.LEADS</c>, held by the consultant role only, and every record is limited to the person's assigned
/// properties in SQL. A lead, a tour and a hand-off are addressed by public id.
/// </summary>
public static class LeasingDeskEndpoints
{
    public static RouteGroupBuilder MapLeasingDeskEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";

        v1.MapGet("/leasing/team/leads", async (HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.InboxAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("listLeasingDeskLeads");

        v1.MapGet("/leasing/team/leads/{leadId:guid}", async (Guid leadId, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CardAsync(await current.LoadAsync(ct), leadId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("getLeasingDeskLead");

        v1.MapPost("/leasing/team/leads/{leadId:guid}/owner", async (Guid leadId, DeskOwnerRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.OwnerAsync(await current.LoadAsync(ct), leadId, request ?? new DeskOwnerRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("setLeasingDeskOwner");

        v1.MapPost("/leasing/team/leads/{leadId:guid}/match", async (Guid leadId, DeskMatchRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MatchAsync(await current.LoadAsync(ct), leadId, request ?? new DeskMatchRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("reviewLeasingDeskMatch");

        v1.MapPost("/leasing/team/leads/{leadId:guid}/interactions", async (Guid leadId, DeskInteractionRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.InteractionAsync(await current.LoadAsync(ct), leadId, request ?? new DeskInteractionRequest(null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("recordLeasingDeskContact");

        v1.MapPut("/leasing/team/leads/{leadId:guid}/next-step", async (Guid leadId, DeskNextStepRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.NextStepAsync(await current.LoadAsync(ct), leadId, request ?? new DeskNextStepRequest(null, null, 0), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("setLeasingDeskNextStep");

        v1.MapPost("/leasing/team/leads/{leadId:guid}/next-step/done", async (Guid leadId, DeskStepDoneRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StepDoneAsync(await current.LoadAsync(ct), leadId, request ?? new DeskStepDoneRequest(null, 0), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("finishLeasingDeskNextStep");

        v1.MapGet("/leasing/team/leads/{leadId:guid}/share-card", async (Guid leadId, string? planCode, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ShareCardAsync(await current.LoadAsync(ct), leadId, planCode, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("getLeasingDeskShareCard");

        v1.MapPost("/leasing/team/leads/{leadId:guid}/share-card", async (Guid leadId, DeskShareRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ShareAsync(await current.LoadAsync(ct), leadId, request ?? new DeskShareRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("shareLeasingDeskCard");

        v1.MapGet("/leasing/team/tours", async (HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ToursAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("listLeasingDeskTours");

        v1.MapPost("/leasing/team/leads/{leadId:guid}/tours", async (Guid leadId, DeskBookTourRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.BookTourAsync(await current.LoadAsync(ct), leadId, request ?? new DeskBookTourRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("bookLeasingDeskTour");

        v1.MapPost("/leasing/team/tours/{bookingId:guid}/change", async (Guid bookingId, DeskTourChangeRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ChangeTourAsync(await current.LoadAsync(ct), bookingId, request ?? new DeskTourChangeRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("changeLeasingDeskTour");

        v1.MapGet("/leasing/team/escalations", async (HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.EscalationsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("listLeasingDeskEscalations");

        v1.MapPost("/leasing/team/escalations/{escalationId:guid}/handle", async (Guid escalationId, DeskHandleRequest? request, HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.HandleAsync(await current.LoadAsync(ct), escalationId, request ?? new DeskHandleRequest(null, false), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("handleLeasingDeskEscalation");

        v1.MapGet("/leasing/team/activity", async (HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ActivityAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("getLeasingDeskActivity");

        v1.MapGet("/leasing/team/quality", async (HttpContext http, ICurrentUser current, ILeasingDeskService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.QualityAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamLeads).WithName("getLeasingDeskQuality");
        return v1;
    }
}
