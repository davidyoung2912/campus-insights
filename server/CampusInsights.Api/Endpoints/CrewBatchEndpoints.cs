using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Crew turn crews (CRW5). The vendor routes need <c>CREW.USE</c> and name no company or person: they are the token's own crew relationship (an optional relationship public id picks one of
/// several). A batch and a turn are addressed by public id and every change returns the refreshed list. The property team's read needs <c>OPERATIONS.READ</c> and the properties come from their own scope in SQL.
/// </summary>
public static class CrewBatchEndpoints
{
    public static RouteGroupBuilder MapCrewBatchEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Crew";

        v1.MapGet("/crew/batches", async (HttpContext http, ICurrentUser current, ICrewBatchService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.BatchesAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("getCrewBatches");

        v1.MapPost("/crew/batches", async (CreateCrewBatchRequest? request, HttpContext http, ICurrentUser current, ICrewBatchService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PlanAsync(await current.LoadAsync(ct), relationshipId, request ?? new CreateCrewBatchRequest(null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("planCrewBatch");

        v1.MapPut("/crew/batches/{batchId:guid}/units/{turnId:guid}", async (Guid batchId, Guid turnId, SetCrewBatchUnitRequest? request, HttpContext http, ICurrentUser current, ICrewBatchService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetUnitAsync(await current.LoadAsync(ct), relationshipId, batchId, turnId, request ?? new SetCrewBatchUnitRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("setCrewBatchUnit");

        v1.MapGet("/facilities/crew-batches", async (HttpContext http, ICurrentUser current, ICrewBatchService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PropertyAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.OperationsRead).WithName("getCrewBatchesForProperty");
        return v1;
    }
}
