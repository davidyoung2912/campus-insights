using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The tour coordinator's day (LSG14), under <c>/leasing/team/tour-day</c>. All need <c>LEASINGTEAM.TOURS</c>, held by the tour coordinator role only, and every record is limited to the person's assigned
/// properties in SQL. A tour and an exception are addressed by public id, and every write answers with the refreshed day. <c>/leasing/me/self-guided</c> is the prospect's own check.
/// </summary>
public static class LeasingTourDayEndpoints
{
    public static RouteGroupBuilder MapLeasingTourDayEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";

        v1.MapGet("/leasing/team/tour-day", async (DateOnly? date, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DayAsync(await current.LoadAsync(ct), date, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("getLeasingTourDay");

        v1.MapPost("/leasing/team/tour-day/tours/{bookingId:guid}/check-in", async (Guid bookingId, TourCheckInRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CheckInAsync(await current.LoadAsync(ct), bookingId, request ?? new TourCheckInRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("checkInLeasingTour");

        v1.MapPost("/leasing/team/tour-day/walk-ins", async (TourWalkInRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WalkInAsync(await current.LoadAsync(ct), request ?? new TourWalkInRequest(null, null, null, null, null, null, false), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("addLeasingTourWalkIn");

        v1.MapPost("/leasing/team/tour-day/tours/{bookingId:guid}/host", async (Guid bookingId, TourHostRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.HostAsync(await current.LoadAsync(ct), bookingId, request ?? new TourHostRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("assignLeasingTourHost");

        v1.MapPost("/leasing/team/tour-day/tours/{bookingId:guid}/outcome", async (Guid bookingId, TourOutcomeRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.OutcomeAsync(await current.LoadAsync(ct), bookingId, request ?? new TourOutcomeRequest(null, null, null, null, null, false, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("recordLeasingTourDayOutcome");

        v1.MapPost("/leasing/team/tour-day/tours/{bookingId:guid}/credential", async (Guid bookingId, TourCredentialRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CredentialAsync(await current.LoadAsync(ct), bookingId, request ?? new TourCredentialRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("changeLeasingTourCredential");

        v1.MapPut("/leasing/team/tour-day/readiness", async (TourReadinessRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReadinessAsync(await current.LoadAsync(ct), request ?? new TourReadinessRequest(null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("saveLeasingTourReadiness");

        v1.MapPost("/leasing/team/tour-day/tours/{bookingId:guid}/messages", async (Guid bookingId, TourMessageRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MessageAsync(await current.LoadAsync(ct), bookingId, request ?? new TourMessageRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("recordLeasingTourMessage");

        v1.MapPost("/leasing/team/tour-day/tours/{bookingId:guid}/move", async (Guid bookingId, TourMoveRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MoveAsync(await current.LoadAsync(ct), bookingId, request ?? new TourMoveRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("moveLeasingTourDayBooking");

        v1.MapPost("/leasing/team/tour-day/tours/{bookingId:guid}/exceptions", async (Guid bookingId, TourExceptionRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ExceptionAsync(await current.LoadAsync(ct), bookingId, request ?? new TourExceptionRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("raiseLeasingTourException");

        v1.MapPost("/leasing/team/tour-day/exceptions/{exceptionId:guid}/close", async (Guid exceptionId, TourExceptionCloseRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CloseExceptionAsync(await current.LoadAsync(ct), exceptionId, request ?? new TourExceptionCloseRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("closeLeasingTourException");

        v1.MapPost("/leasing/team/tour-day/closeout", async (TourCloseoutRequest? request, HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CloseDayAsync(await current.LoadAsync(ct), request ?? new TourCloseoutRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamTours).WithName("closeLeasingTourDay");

        var own = v1.MapGroup("").AddEndpointFilter<LeasingOwnProspectFilter>();
        own.MapGet("/leasing/me/self-guided", async (HttpContext http, ICurrentUser current, ILeasingTourDayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SelfGuidedAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getLeasingSelfGuided");
        return v1;
    }
}
