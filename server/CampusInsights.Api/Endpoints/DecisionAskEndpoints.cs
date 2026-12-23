using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Decision requests and committee votes (collaboration C8). Staff only; the service decides what each person on a request may do. Nothing here is offered in Slack.</summary>
public static class DecisionAskEndpoints
{
    public static RouteGroupBuilder MapDecisionAskEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Decision requests";

        v1.MapGet("/decision-requests", async (HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listDecisionRequests").WithTags(tag);

        v1.MapGet("/decision-requests/calibration", async (HttpContext http, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CalibrationAsync(ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getDecisionCalibration").WithTags(tag);

        v1.MapGet("/decision-requests/{requestId:guid}", async (Guid requestId, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), requestId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getDecisionRequest").WithTags(tag);

        v1.MapPost("/decision-requests", async (DecisionAskRequest body, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("askForDecision").WithTags(tag);

        v1.MapPut("/decision-requests/{requestId:guid}/view", async (Guid requestId, DecisionRespondRequest body, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RespondAsync(await current.LoadAsync(ct), requestId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("giveDecisionView").WithTags(tag);

        v1.MapPost("/decision-requests/{requestId:guid}/return", async (Guid requestId, DecisionTextRequest body, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReturnAsync(await current.LoadAsync(ct), requestId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("returnDecisionRequest").WithTags(tag);

        v1.MapPost("/decision-requests/{requestId:guid}/answer", async (Guid requestId, DecisionTextRequest body, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AnswerAsync(await current.LoadAsync(ct), requestId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("answerDecisionRequest").WithTags(tag);

        v1.MapPost("/decision-requests/{requestId:guid}/decide", async (Guid requestId, DecisionChooseRequest body, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), requestId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("decideDecisionRequest").WithTags(tag);

        v1.MapPost("/decision-requests/{requestId:guid}/withdraw", async (Guid requestId, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.WithdrawAsync(await current.LoadAsync(ct), requestId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("withdrawDecisionRequest").WithTags(tag);

        v1.MapPost("/decision-requests/{requestId:guid}/review", async (Guid requestId, DecisionReviewRequest body, HttpContext http, ICurrentUser current, IDecisionAskService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReviewAsync(await current.LoadAsync(ct), requestId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("reviewDecisionRequest").WithTags(tag);
        return v1;
    }
}
