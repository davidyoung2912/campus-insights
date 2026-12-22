using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Living daily routine (plan CL9): balance, problems and repairs, parcels, guest passes and amenity booking. Every route needs <c>LIVING.USE</c> and none names a resident: "me" is
/// the token. A row is addressed by its public id.
/// </summary>
public static class DailyEndpoints
{
    public static RouteGroupBuilder MapDailyEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Living";
        var g = v1.MapGroup("/living").WithTags(tag);

        g.MapGet("/balance", async (HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.BalanceAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingBalance");

        g.MapGet("/requests", async (HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RequestsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingRequests");

        g.MapPost("/requests", async (NewRequestRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AddRequestAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("addLivingRequest");

        g.MapPost("/requests/{id:guid}/advance", async (Guid id, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AdvanceRequestAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("advanceLivingRequest");

        g.MapPost("/requests/{id:guid}/rate", async (Guid id, RateRequestRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RateRequestAsync(await current.LoadAsync(ct), id, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("rateLivingRequest");

        g.MapPost("/requests/{id:guid}/notes", async (Guid id, RequestNoteRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AddNoteAsync(await current.LoadAsync(ct), id, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("addLivingRequestNote");

        g.MapPost("/requests/{id:guid}/still-not-fixed", async (Guid id, StillNotFixedRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.StillNotFixedAsync(await current.LoadAsync(ct), id, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("reportLivingRequestNotFixed");

        g.MapPost("/packages/{id:guid}/issue", async (Guid id, PackageIssueRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReportPackageAsync(await current.LoadAsync(ct), id, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("reportLivingPackageIssue");

        g.MapPost("/amenities/waitlist", async (AmenityBookRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.JoinWaitlistAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("joinLivingAmenityWaitlist");

        g.MapDelete("/amenities/waitlist/{id:guid}", async (Guid id, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.LeaveWaitlistAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("leaveLivingAmenityWaitlist");

        g.MapGet("/packages", async (HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.PackagesAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingPackages");

        g.MapPost("/packages/{id:guid}/collect", async (Guid id, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CollectPackageAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("collectLivingPackage");

        g.MapGet("/guests", async (HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.GuestsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingGuests");

        g.MapPost("/guests", async (NewGuestRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AddGuestAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("addLivingGuest");

        g.MapDelete("/guests/{id:guid}", async (Guid id, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CancelGuestAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("cancelLivingGuest");

        g.MapGet("/amenities", async (HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AmenitiesAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingAmenities");

        g.MapPost("/amenities/bookings", async (AmenityBookRequest body, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.BookAmenityAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("bookLivingAmenity");

        g.MapDelete("/amenities/bookings/{id:guid}", async (Guid id, HttpContext http, ICurrentUser current, IDailyService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CancelBookingAsync(await current.LoadAsync(ct), id, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("cancelLivingAmenityBooking");

        return v1;
    }
}
