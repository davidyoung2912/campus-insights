using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Crew field execution (CRW3). Every route needs <c>CREW.USE</c> and none names a company or a person: they are the token's own crew relationship (an optional relationship public id
/// picks one of several). A job is addressed by its public id and a line by its own public id; a checklist item and a sample picture are fixed codes. Whether the person may work the job is
/// checked in the service, and every change returns the refreshed job.
/// </summary>
public static class CrewFieldEndpoints
{
    public static RouteGroupBuilder MapCrewFieldEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Crew";

        v1.MapGet("/crew/jobs/{jobId:guid}/field", async (Guid jobId, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.FieldAsync(await current.LoadAsync(ct), relationshipId, jobId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("getCrewField");

        v1.MapPost("/crew/jobs/{jobId:guid}/field/arrive", async (Guid jobId, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ArriveAsync(await current.LoadAsync(ct), relationshipId, jobId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("arriveCrewJob");

        v1.MapPut("/crew/jobs/{jobId:guid}/field/checklist/{itemCode}", async (Guid jobId, string itemCode, SetCrewCheckRequest? request, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetCheckAsync(await current.LoadAsync(ct), relationshipId, jobId, itemCode, request ?? new SetCrewCheckRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("setCrewCheck");

        v1.MapGet("/crew/jobs/{jobId:guid}/field/condition-checks", async (Guid jobId, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ConditionAsync(await current.LoadAsync(ct), relationshipId, jobId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("listCrewConditionChecks");

        v1.MapPost("/crew/jobs/{jobId:guid}/field/condition-checks", async (Guid jobId, CrewConditionCheckRequest? request, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RecordConditionAsync(await current.LoadAsync(ct), relationshipId, jobId, request ?? new CrewConditionCheckRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("recordCrewConditionCheck");

        v1.MapPost("/crew/jobs/{jobId:guid}/field/lines", async (Guid jobId, AddCrewLineRequest? request, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddLineAsync(await current.LoadAsync(ct), relationshipId, jobId, request ?? new AddCrewLineRequest(null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("addCrewLine");

        v1.MapDelete("/crew/jobs/{jobId:guid}/field/lines/{lineId:guid}", async (Guid jobId, Guid lineId, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RemoveLineAsync(await current.LoadAsync(ct), relationshipId, jobId, lineId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("removeCrewLine");

        v1.MapPost("/crew/jobs/{jobId:guid}/field/evidence", async (Guid jobId, AddCrewEvidenceRequest? request, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddEvidenceAsync(await current.LoadAsync(ct), relationshipId, jobId, request ?? new AddCrewEvidenceRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("addCrewEvidence");

        v1.MapPost("/crew/jobs/{jobId:guid}/field/exception", async (Guid jobId, CrewExceptionRequest? request, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.BlockAsync(await current.LoadAsync(ct), relationshipId, jobId, request ?? new CrewExceptionRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("blockCrewJob");

        v1.MapPost("/crew/jobs/{jobId:guid}/field/complete", async (Guid jobId, HttpContext http, ICurrentUser current, ICrewFieldService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteAsync(await current.LoadAsync(ct), relationshipId, jobId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.CrewUse).WithName("completeCrewJob");
        return v1;
    }
}
