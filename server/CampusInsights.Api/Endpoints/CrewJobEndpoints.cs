using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Crew work queue (CRW2). Every route needs <c>CREW.USE</c> and none names a company or a person: they are the token's own crew relationship (an optional relationship public id
/// picks one of several). A job is addressed by its public id; whether the person may see or change it is checked in the service, and every change returns the refreshed queue.
/// </summary>
public static class CrewJobEndpoints
{
    public static RouteGroupBuilder MapCrewJobEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Crew";

        v1.MapGet("/crew/jobs", async (HttpContext http, ICurrentUser current, ICrewJobService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.JobsAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("getCrewJobs");

        v1.MapPost("/crew/jobs/{jobId:guid}/accept", async (Guid jobId, HttpContext http, ICurrentUser current, ICrewJobService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcceptAsync(await current.LoadAsync(ct), relationshipId, jobId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("acceptCrewJob");

        v1.MapPost("/crew/jobs/{jobId:guid}/decline", async (Guid jobId, DeclineCrewJobRequest? request, HttpContext http, ICurrentUser current, ICrewJobService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DeclineAsync(await current.LoadAsync(ct), relationshipId, jobId, request ?? new DeclineCrewJobRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("declineCrewJob");

        v1.MapPost("/crew/jobs/{jobId:guid}/assign", async (Guid jobId, AssignCrewJobRequest? request, HttpContext http, ICurrentUser current, ICrewJobService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AssignAsync(await current.LoadAsync(ct), relationshipId, jobId, request ?? new AssignCrewJobRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("assignCrewJob");

        v1.MapPost("/crew/jobs/{jobId:guid}/questions", async (Guid jobId, AskCrewJobRequest? request, HttpContext http, ICurrentUser current, ICrewJobService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), relationshipId, jobId, request ?? new AskCrewJobRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("askCrewJob");
        return v1;
    }
}
