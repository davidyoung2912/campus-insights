using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Phase 27 C6: the outcome watch on an action. Reading needs PORTFOLIO.READ and the action to be in scope (else 404); starting a watch and giving feedback need ACTIONS.WRITE, and a watch also LEASING.READ.
/// </summary>
public static class OutcomeEndpoints
{
    public static RouteGroupBuilder MapOutcomeEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Exceptions & Actions";

        v1.MapGet("/actions/{actionId:guid}/outcome", async (Guid actionId, HttpContext http, ICurrentUser current, IOutcomeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), actionId, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getActionOutcome").WithTags(tag);

        v1.MapPost("/actions/{actionId:guid}/outcome", async (Guid actionId, OutcomeWatchRequest body, HttpContext http, ICurrentUser current, IAccessService access, IOutcomeService svc, IClock clock, CancellationToken ct) =>
        {
            var result = await svc.WatchAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), actionId, body, ct);
            return Results.Created($"/api/v1/actions/{actionId}/outcome", Envelope.Of(http, clock, result, DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ActionsWrite).WithName("startActionOutcomeWatch").WithTags(tag);

        v1.MapPost("/actions/{actionId:guid}/outcome/feedback", async (Guid actionId, OutcomeFeedbackRequest body, HttpContext http, ICurrentUser current, IOutcomeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.FeedbackAsync(await current.LoadAsync(ct), actionId, body, ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.ActionsWrite).WithName("giveActionOutcomeFeedback").WithTags(tag);

        return v1;
    }
}
