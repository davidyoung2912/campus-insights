using CampusInsights.Api.Domain;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Access administration (Phase 16 part D). Anyone who can read the portfolio asks for temporary access for a colleague; <c>ADMIN.ACCESS</c> approves it, reviews grants and reads the
/// access domains. Ending or cancelling is allowed to the people the store names.
/// </summary>
public static class AccessEndpoints
{
    private const string Tag = "Access";

    public static RouteGroupBuilder MapAccessEndpoints(this RouteGroupBuilder v1)
    {
        const string admin = PermissionCodes.AdminAccess;

        async Task<bool> IsAdmin(HttpContext http, CancellationToken ct) =>
            (await http.RequestServices.GetRequiredService<IAccessService>().PermissionsAsync(ct)).Contains(admin);

        v1.MapGet("/access/delegations", async (HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await IsAdmin(http, ct), ct))))
            .RequirePermission().WithName("listAccessDelegations").WithTags(Tag);

        v1.MapPost("/access/delegations", async (DelegationCreateRequest body, HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
        {
            var created = await svc.RequestAsync(await current.LoadAsync(ct), body, ct);
            return Results.Created($"/api/v1/access/delegations/{created.DelegationId}", Envelope.Of(http, clock, created));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("requestAccessDelegation").WithTags(Tag);

        v1.MapGet("/access/people", async (HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.PeopleAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listAccessPeople").WithTags(Tag);

        v1.MapPost("/access/delegations/{delegationId:guid}/approve", async (Guid delegationId, DelegationDecisionRequest? body, HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), delegationId, true, body, ct))))
            .RequirePermission(admin).WithName("approveAccessDelegation").WithTags(Tag);

        v1.MapPost("/access/delegations/{delegationId:guid}/reject", async (Guid delegationId, DelegationDecisionRequest? body, HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), delegationId, false, body, ct))))
            .RequirePermission(admin).WithName("rejectAccessDelegation").WithTags(Tag);

        v1.MapPost("/access/delegations/{delegationId:guid}/cancel", async (Guid delegationId, HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CancelAsync(await current.LoadAsync(ct), delegationId, ct))))
            .RequirePermission().WithName("cancelAccessDelegation").WithTags(Tag);

        v1.MapPost("/access/delegations/{delegationId:guid}/revoke", async (Guid delegationId, HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RevokeAsync(await current.LoadAsync(ct), await IsAdmin(http, ct), delegationId, ct))))
            .RequirePermission().WithName("revokeAccessDelegation").WithTags(Tag);

        v1.MapGet("/access/review", async (HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReviewListAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(admin).WithName("getAccessReview").WithTags(Tag);

        v1.MapPost("/access/review", async (AccessReviewRequest body, HttpContext http, ICurrentUser current, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReviewAsync(await current.LoadAsync(ct), body, ct))))
            .RequirePermission(admin).WithName("recordAccessReview").WithTags(Tag);

        v1.MapGet("/access/domains", async (HttpContext http, IAccessAdminService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DomainsAsync(ct))))
            .RequirePermission(admin).WithName("listAccessDomains").WithTags(Tag);

        return v1;
    }
}
