using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Family guarantor record, history and cases (FAM9). Every route needs <c>FAMILY.USE</c> and none names a person: "me" is the token, and the optional relationship id (a public id)
/// picks one of several. Only the person's own guarantor relationship reaches them.
/// </summary>
public static class FamilyGuarantorEndpoints
{
    public static RouteGroupBuilder MapFamilyGuarantorEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Family";

        v1.MapGet("/family/guaranty", async (HttpContext http, ICurrentUser current, IFamilyGuarantorService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.GuarantyAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyGuaranty");

        v1.MapGet("/family/guaranty/history", async (HttpContext http, ICurrentUser current, IFamilyGuarantorService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.HistoryAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyGuarantyHistory");

        v1.MapGet("/family/guaranty/cases", async (HttpContext http, ICurrentUser current, IFamilyGuarantorService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CasesAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyGuarantyCases");

        v1.MapPost("/family/guaranty/cases", async (CreateFamilyCaseRequest? request, HttpContext http, ICurrentUser current, IFamilyGuarantorService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), relationshipId, request ?? new CreateFamilyCaseRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("askFamilyGuarantyCase");
        return v1;
    }
}
