using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Connect evidence room, comments and audit (CON6). The partner routes need <c>CONNECT.USE</c> and the agreement's own EVIDENCE_ROOM entitlement for the person's role; the staff
/// routes need <c>PARTNER.READ</c> and reach an agreement only through <c>app.fnAllowedAgreement</c>. Everything is addressed by public id.
/// </summary>
public static class ConnectRoomEndpoints
{
    public static RouteGroupBuilder MapConnectRoomEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/connect/agreements/{agreementId:guid}/evidence-room", async (Guid agreementId, HttpContext http, ICurrentUser current, IConnectRoomService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RoomAsync(await current.LoadAsync(ct), agreementId, relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("getConnectEvidenceRoom");

        v1.MapPost("/connect/agreements/{agreementId:guid}/packages/{packageId:guid}/comments", async (Guid agreementId, Guid packageId, AddConnectCommentRequest? request, HttpContext http, ICurrentUser current, IConnectRoomService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CommentAsync(await current.LoadAsync(ct), agreementId, relationshipId, packageId, request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("addConnectComment");

        v1.MapGet("/connect/audit", async (HttpContext http, ICurrentUser current, IConnectRoomService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AuditAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("getConnectAudit");

        v1.MapPost("/connect/comments/{commentId:guid}/reply", async (Guid commentId, ReplyConnectCommentRequest? request, HttpContext http, ICurrentUser current, IConnectRoomService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReplyAsync(await current.LoadAsync(ct), commentId, request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("replyConnectComment");
        return v1;
    }
}
