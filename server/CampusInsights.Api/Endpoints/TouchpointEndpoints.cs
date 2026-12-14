using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Living touchpoints: the notices, status updates, requests, acknowledgements and pulses a resident receives, how they answer them, and how they want to be told (plan section 4.6).
/// Every route needs <c>LIVING.USE</c>. The only identifier is a touchpoint's public id, and it is resolved against the signed-in resident's own items, so another resident's id answers 404.
/// </summary>
public static class TouchpointEndpoints
{
    public static RouteGroupBuilder MapTouchpointEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Living";
        var g = v1.MapGroup("/living").WithTags(tag);

        g.MapGet("/touchpoints", async (string? kind, string? view, HttpContext http, ICurrentUser current, ITouchpointService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), kind, view, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("listLivingTouchpoints");

        g.MapGet("/touchpoints/summary", async (HttpContext http, ICurrentUser current, ITouchpointService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SummaryAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingTouchpointSummary");

        g.MapGet("/touchpoints/{touchpointId:guid}", async (Guid touchpointId, HttpContext http, ICurrentUser current, ITouchpointService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), touchpointId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingTouchpoint");

        g.MapPost("/touchpoints/{touchpointId:guid}/respond", async (Guid touchpointId, TouchpointRespondRequest body, HttpContext http, ICurrentUser current, ITouchpointService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RespondAsync(await current.LoadAsync(ct), touchpointId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("respondToLivingTouchpoint");

        g.MapGet("/notification-preferences", async (HttpContext http, ICurrentUser current, ITouchpointService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.PrefsAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingNotificationPreferences");

        g.MapPut("/notification-preferences", async (NotificationPrefsRequest body, HttpContext http, ICurrentUser current, ITouchpointService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SavePrefsAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("saveLivingNotificationPreferences");

        g.MapGet("/delivery-log", async (HttpContext http, ICurrentUser current, ITouchpointService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DeliveryLogAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingDeliveryLog");

        return v1;
    }
}
