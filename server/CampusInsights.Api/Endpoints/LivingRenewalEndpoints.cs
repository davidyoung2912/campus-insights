using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The renewal phase (Campus Living CL11). The <c>/living/renewal</c> routes need <c>LIVING.USE</c> and name no resident: the offer and household are the token's own. The staff
/// route returns counts for the caller's scope only and needs <c>LEASING.READ</c>.
/// </summary>
public static class LivingRenewalEndpoints
{
    public static RouteGroupBuilder MapLivingRenewalEndpoints(this RouteGroupBuilder v1)
    {
        var g = v1.MapGroup("/living/renewal").WithTags("Campus Living");

        g.MapGet("/offer", async (HttpContext http, ICurrentUser current, ILivingRenewalService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.OfferAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingRenewalOffer");
        g.MapPost("/decision", async (RenewalDecisionRequest body, HttpContext http, ICurrentUser current, ILivingRenewalService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("decideLivingRenewal");
        g.MapGet("/group", async (HttpContext http, ICurrentUser current, ILivingRenewalService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.GroupAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingRenewalGroup");

        v1.MapGet("/analytics/renewals/intentions", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, ILivingRenewalService svc, IClock clock, CancellationToken ct) =>
        {
            var (_, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var (inScope, data) = await svc.IntentionsAsync(u.Id, filter, ct);
            AnalyticsEndpoints.RequireProperty(q, inScope);
            return Results.Ok(Envelope.Of(http, clock, data, DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.LeasingRead).WithName("getRenewalIntentions").WithTags("Renewal Analytics");

        return v1;
    }
}
