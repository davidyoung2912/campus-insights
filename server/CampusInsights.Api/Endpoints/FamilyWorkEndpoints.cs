using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Family tasks and documents (FAM2). Every route needs <c>FAMILY.USE</c> and none names a person: "me" is the token, and the optional relationship id (a public id) picks one of
/// several. The Documents tab of the person's own relationship is checked in the service, so an authorized payer or an emergency contact gets 403.
/// </summary>
public static class FamilyWorkEndpoints
{
    public static RouteGroupBuilder MapFamilyWorkEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Family";

        v1.MapGet("/family/tasks", async (HttpContext http, ICurrentUser current, IFamilyWorkService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.TasksAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyTasks");

        v1.MapPost("/family/documents/{documentId:guid}/sign", async (Guid documentId, HttpContext http, ICurrentUser current, IFamilyWorkService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SignAsync(await current.LoadAsync(ct), relationshipId, documentId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("signFamilyDocument");

        v1.MapPost("/family/documents/{documentId:guid}/proof", async (Guid documentId, SubmitInsuranceProofRequest? request, HttpContext http, ICurrentUser current, IFamilyWorkService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SubmitProofAsync(await current.LoadAsync(ct), relationshipId, documentId, request ?? new SubmitInsuranceProofRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("submitFamilyInsuranceProof");
        return v1;
    }
}
