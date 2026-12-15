using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Connect obligations (CON4). The partner routes need <c>CONNECT.USE</c> and the agreement's own entitlement for the person's role; the staff routes need <c>PARTNER.READ</c> and
/// reach an agreement only through <c>app.fnAllowedAgreement</c>. Obligations are named by their business code, everything else by public id.
/// </summary>
public static class ConnectObligationEndpoints
{
    public static RouteGroupBuilder MapConnectObligationEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/connect/agreements/{agreementId:guid}/obligations", async (Guid agreementId, HttpContext http, ICurrentUser current, IConnectObligationService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RegisterAsync(await current.LoadAsync(ct), agreementId, relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("getConnectObligations");

        v1.MapPost("/connect/agreements/{agreementId:guid}/obligations/{obligationCode}/evidence", async (Guid agreementId, string obligationCode, SubmitConnectEvidenceRequest? request, HttpContext http, ICurrentUser current, IConnectObligationService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SubmitEvidenceAsync(await current.LoadAsync(ct), agreementId, relationshipId, obligationCode, request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("submitConnectEvidence");

        v1.MapGet("/connect/obligations", async (HttpContext http, ICurrentUser current, IConnectObligationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StaffAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("listConnectObligationsForReview");

        v1.MapPost("/connect/evidence/{evidenceId:guid}/accept", async (Guid evidenceId, HttpContext http, ICurrentUser current, IConnectObligationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcceptEvidenceAsync(await current.LoadAsync(ct), evidenceId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("acceptConnectEvidence");

        v1.MapPost("/connect/evidence/{evidenceId:guid}/return", async (Guid evidenceId, ReturnConnectEvidenceRequest? request, HttpContext http, ICurrentUser current, IConnectObligationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReturnEvidenceAsync(await current.LoadAsync(ct), evidenceId, request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("returnConnectEvidence");

        v1.MapPost("/connect/records", async (CreateConnectRecordRequest? request, HttpContext http, ICurrentUser current, IConnectObligationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CreateRecordAsync(await current.LoadAsync(ct), request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("createConnectRecord");

        v1.MapPost("/connect/records/{recordId:guid}/done", async (Guid recordId, HttpContext http, ICurrentUser current, IConnectObligationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CompleteRecordAsync(await current.LoadAsync(ct), recordId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("completeConnectRecord");
        return v1;
    }
}
