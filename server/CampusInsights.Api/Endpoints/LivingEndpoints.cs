using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Living: the resident's own record. Every route needs <c>LIVING.USE</c>, held only by the RESIDENT access domain, and none names a resident: "me" is implied by the token
/// and resolved on the server (plan section 4.4).
/// </summary>
public static class LivingEndpoints
{
    public static RouteGroupBuilder MapLivingEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Living";
        var g = v1.MapGroup("/living").WithTags(tag);

        g.MapGet("/me", async (HttpContext http, ICurrentUser current, ILivingService living, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await living.MeAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingMe");

        g.MapPost("/me/phase-seen", async (HttpContext http, ICurrentUser current, ILivingService living, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await living.MarkPhaseSeenAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("markLivingPhaseSeen");

        g.MapPost("/demo/next-phase", async (HttpContext http, ICurrentUser current, ILivingService living, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await living.NextPhaseAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("advanceLivingDemoPhase");

        return v1;
    }
}
