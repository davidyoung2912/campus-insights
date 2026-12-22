using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Family charges and the simulated payment hand-off (FAM3). Every route needs <c>FAMILY.USE</c> and none names a person: "me" is the token, and the optional relationship id (a public
/// id) picks one of several. The Money tab of the person's own relationship is checked in the service, so an emergency contact gets 403. The amount is never in a request.
/// </summary>
public static class FamilyMoneyEndpoints
{
    public static RouteGroupBuilder MapFamilyMoneyEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Family";

        v1.MapGet("/family/charges", async (HttpContext http, ICurrentUser current, IFamilyMoneyService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ChargesAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyCharges");

        v1.MapPost("/family/charges/{chargeId:guid}/pay", async (Guid chargeId, PayFamilyChargeRequest? request, HttpContext http, ICurrentUser current, IFamilyMoneyService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PayAsync(await current.LoadAsync(ct), relationshipId, chargeId, request?.Outcome, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.FamilyUse).WithName("payFamilyCharge");
        return v1;
    }
}
