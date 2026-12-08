using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Resident collections (expansion plan R2). All need <c>COLLECTIONS.WORK</c>; deciding a write-off also needs <c>COLLECTIONS.APPROVE</c> and a second person.</summary>
public static class ResidentCollectionsEndpoints
{
    public static RouteGroupBuilder MapResidentCollectionsEndpoints(this RouteGroupBuilder v1)
    {
        const string work = PermissionCodes.CollectionsWork;
        const string tag = "Collections";

        v1.MapGet("/collections", async (Guid propertyId, HttpContext http, ICurrentUser cu, IResidentCollectionsService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.GetAsync(await cu.LoadAsync(ct), propertyId, ct), DataStatuses.Illustrative))).RequirePermission(work).WithName("getResidentCollections").WithTags(tag);
        v1.MapPut("/collections/accounts/{accountId:guid}/case", async (Guid accountId, CollectionCaseRequest body, HttpContext http, ICurrentUser cu, IResidentCollectionsService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.SetCaseAsync(await cu.LoadAsync(ct), accountId, body, ct)))).RequirePermission(work).WithName("setCollectionCase").WithTags(tag);
        v1.MapPost("/collections/accounts/{accountId:guid}/write-offs", async (Guid accountId, WriteOffRequestBody body, HttpContext http, ICurrentUser cu, IResidentCollectionsService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.RequestWriteOffAsync(await cu.LoadAsync(ct), accountId, body, ct)))).RequirePermission(work).WithName("requestWriteOff").WithTags(tag);
        v1.MapPost("/collections/write-offs/{writeOffId:guid}/decide", async (Guid writeOffId, DecisionRequest body, HttpContext http, ICurrentUser cu, IResidentCollectionsService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.DecideWriteOffAsync(await cu.LoadAsync(ct), writeOffId, body, ct)))).RequirePermission(work, PermissionCodes.CollectionsApprove).WithName("decideWriteOff").WithTags(tag);
        return v1;
    }
}
