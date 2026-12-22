using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The co-applicant's and guarantor's own workspace (LSG11) and the invitation they accept. The workspace routes need <c>LEASING.USE</c> and a <c>CO_APPLICANT</c> or <c>GUARANTOR</c> relationship,
/// and none names a person. The two invitation routes are anonymous and rate limited: the token in the address opens exactly one invitation.
/// </summary>
public static class LeasingPartyEndpoints
{
    public static RouteGroupBuilder MapLeasingPartyEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";
        var party = v1.MapGroup("/leasing/me/party-workspace").AddEndpointFilter<LeasingPartyFilter>();

        party.MapGet("", async (HttpContext http, ICurrentUser current, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getPartyWorkspace");

        party.MapPost("/identity/start", async (HttpContext http, ICurrentUser current, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StartIdentityAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("startPartyIdentityCheck");

        party.MapPost("/identity/report", async (IdentityReportRequest? request, HttpContext http, ICurrentUser current, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReportIdentityAsync(await current.LoadAsync(ct), request ?? new IdentityReportRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportPartyIdentity");

        party.MapPut("/details", async (PartyDetailsRequest? request, HttpContext http, ICurrentUser current, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SaveDetailsAsync(await current.LoadAsync(ct), request ?? new PartyDetailsRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("savePartyDetails");

        party.MapPost("/documents", async (ApplicationDocumentRequest? request, HttpContext http, ICurrentUser current, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddDocumentAsync(await current.LoadAsync(ct), request ?? new ApplicationDocumentRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("sendPartyDocument");

        party.MapPost("/documents/{documentId:guid}/report", async (Guid documentId, DocumentReviewRequest? request, HttpContext http, ICurrentUser current, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReviewDocumentAsync(await current.LoadAsync(ct), documentId, request ?? new DocumentReviewRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportPartyDocument");

        party.MapPost("/signature/report", async (SignatureReportRequest? request, HttpContext http, ICurrentUser current, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SignAsync(await current.LoadAsync(ct), request ?? new SignatureReportRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportPartySignature");

        v1.MapGet("/leasing/invitations/{token}", async (string token, HttpContext http, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PreviewAsync(token, ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("getLeasingInvitation");

        v1.MapPost("/leasing/invitations/{token}/accept", async (string token, AcceptPartyInvitationRequest? request, HttpContext http, ILeasingPartyService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AcceptAsync(token, request ?? new AcceptPartyInvitationRequest(null, null, false), ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.LoginLimiter).WithTags(tag).WithName("acceptLeasingInvitation");
        return v1;
    }
}

/// <summary>Only an invited co-applicant or guarantor has a party workspace: the applicant and every other relationship are refused.</summary>
public sealed class LeasingPartyFilter(ICurrentUser current, IConstituentStore store, IClock clock) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var ct = context.HttpContext.RequestAborted;
        var user = await current.LoadAsync(ct);
        var rows = await store.ActiveAsync(user.Id, "leasing", clock.UtcNow, ct);
        if (!rows.Any(r => r.RelationshipCode is "CO_APPLICANT" or "GUARANTOR")) throw ApiException.Forbidden();
        return await next(context);
    }
}
