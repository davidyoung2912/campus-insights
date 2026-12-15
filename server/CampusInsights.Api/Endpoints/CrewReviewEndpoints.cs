using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Crew completion review (CRW4), the property's side. Reading the queue needs <c>OPERATIONS.READ</c>; deciding also needs <c>TURNS.WORK</c>. A job is addressed by its public id and the
/// properties a person sees come from their own scope in SQL. Every decision returns the refreshed queue.
/// </summary>
public static class CrewReviewEndpoints
{
    public static RouteGroupBuilder MapCrewReviewEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Crew";

        v1.MapGet("/facilities/crew-reviews", async (HttpContext http, ICurrentUser current, ICrewReviewService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.QueueAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.OperationsRead).WithName("getCrewReviews");

        v1.MapPost("/facilities/crew-reviews/{jobId:guid}/decision", async (Guid jobId, CrewReviewDecisionRequest? request, HttpContext http, ICurrentUser current, ICrewReviewService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), jobId, request ?? new CrewReviewDecisionRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.OperationsRead, PermissionCodes.TurnsWork).WithName("decideCrewReview");
        return v1;
    }
}
