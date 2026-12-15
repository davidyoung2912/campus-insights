using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Connect links and relayed emergency notices (CON5). Residents (<c>LIVING.USE</c>) and family members (<c>FAMILY.USE</c>) read what is shared for their own property; no route takes a
/// property or person. Campus staff (<c>PARTNER.READ</c>) add, approve and withdraw links and relay or clear notices through <c>app.fnAllowedAgreement</c>; approving a link also needs
/// <c>REPORTS.APPROVE</c> and someone other than the person who added it. Links and notices are addressed by public id.
/// </summary>
public static class ConnectRelayEndpoints
{
    public static RouteGroupBuilder MapConnectRelayEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/living/connect", async (HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ForResidentAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Living").RequirePermission(PermissionCodes.LivingUse).WithName("getLivingConnect");

        v1.MapGet("/family/connect", async (HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ForFamilyAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Family").RequirePermission(PermissionCodes.FamilyUse).WithName("getFamilyConnect");

        v1.MapGet("/connect/relay", async (HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StaffAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("getConnectRelayForStaff");

        v1.MapPost("/connect/links", async (CreateConnectLinkRequest? request, HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CreateLinkAsync(await current.LoadAsync(ct), request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("createConnectLink");

        v1.MapPost("/connect/links/{linkId:guid}/approve", async (Guid linkId, HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DecideLinkAsync(await current.LoadAsync(ct), linkId, true, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead, PermissionCodes.ReportsApprove).WithName("approveConnectLink");

        v1.MapPost("/connect/links/{linkId:guid}/withdraw", async (Guid linkId, HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DecideLinkAsync(await current.LoadAsync(ct), linkId, false, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("withdrawConnectLink");

        v1.MapPost("/connect/notices", async (RelayConnectNoticeRequest? request, HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RelayNoticeAsync(await current.LoadAsync(ct), request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("relayConnectNotice");

        v1.MapPost("/connect/notices/{noticeId:guid}/clear", async (Guid noticeId, HttpContext http, ICurrentUser current, IConnectRelayService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ClearNoticeAsync(await current.LoadAsync(ct), noticeId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("clearConnectNotice");
        return v1;
    }
}
