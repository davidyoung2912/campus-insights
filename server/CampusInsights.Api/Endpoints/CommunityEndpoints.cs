using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Living household pages (plan CL10): introductions, the household agreement and the chore rota. Every route needs <c>LIVING.USE</c> and none names a resident or a roommate:
/// the household is the token's own. A chore is addressed by its fixed code.
/// </summary>
public static class CommunityEndpoints
{
    public static RouteGroupBuilder MapCommunityEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Living";
        var g = v1.MapGroup("/living/household").WithTags(tag);

        g.MapGet("", async (HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.HouseholdAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingHousehold");
        g.MapPut("/me", async (SaveSharingRequest body, HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SaveSharingAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("saveLivingSharing");
        g.MapGet("/agreement", async (HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AgreementAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingAgreement");
        g.MapPost("/agreement", async (ProposeAgreementRequest body, HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ProposeAsync(await current.LoadAsync(ct), body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("proposeLivingAgreement");
        g.MapPost("/agreement/confirm", async (HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ConfirmAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("confirmLivingAgreement");
        g.MapPost("/agreement/demo-confirm", async (HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DemoConfirmAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("demoConfirmLivingAgreement");
        g.MapGet("/chores", async (HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ChoresAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("getLivingChores");
        g.MapPost("/chores/{code}/done", async (string code, HttpContext http, ICurrentUser current, ICommunityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.MarkChoreDoneAsync(await current.LoadAsync(ct), code, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.LivingUse).WithName("markLivingChoreDone");

        return v1;
    }
}
