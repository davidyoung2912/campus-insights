using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The applicant workspace (LSG10). Every route needs <c>LEASING.USE</c> and an <c>APPLICANT</c> relationship, and none names a person: "me" is the token. A document is addressed by its public id.
/// The report routes stand in for the identity service, the property's document review and the application system, and work only on the caller's own application.
/// </summary>
public static class LeasingApplicationEndpoints
{
    public static RouteGroupBuilder MapLeasingApplicationEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";
        var own = v1.MapGroup("/leasing/me/application-workspace").AddEndpointFilter<LeasingApplicantFilter>();

        own.MapGet("", async (HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("getApplicantWorkspace");

        own.MapPut("/details", async (ApplicationDetailsRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SaveDetailsAsync(await current.LoadAsync(ct), request ?? new ApplicationDetailsRequest(null, null, null, null, false), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("saveApplicationDetails");

        own.MapPost("/identity/start", async (HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StartIdentityAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("startApplicantIdentityCheck");

        own.MapPost("/identity/report", async (IdentityReportRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReportIdentityAsync(await current.LoadAsync(ct), request ?? new IdentityReportRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportApplicantIdentity");

        own.MapPost("/documents", async (ApplicationDocumentRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddDocumentAsync(await current.LoadAsync(ct), request ?? new ApplicationDocumentRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("sendApplicationDocument");

        own.MapPost("/documents/{documentId:guid}/report", async (Guid documentId, DocumentReviewRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReviewDocumentAsync(await current.LoadAsync(ct), documentId, request ?? new DocumentReviewRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportApplicationDocument");

        own.MapPost("/submit", async (HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SubmitAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("sendLeasingApplication");

        own.MapPost("/report", async (ApplicationStatusRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReportStatusAsync(await current.LoadAsync(ct), request ?? new ApplicationStatusRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportApplicationStatus");

        own.MapPost("/questions", async (ApplicationQuestionRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), request ?? new ApplicationQuestionRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("askAboutApplication");

        own.MapPost("/parties", async (PartyInviteRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.InviteAsync(await current.LoadAsync(ct), request ?? new PartyInviteRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("inviteApplicationParty");

        own.MapPost("/parties/{partyId:guid}/revoke", async (Guid partyId, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RemovePartyAsync(await current.LoadAsync(ct), partyId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("removeApplicationParty");

        own.MapPost("/fees/{feeCode}/pay", async (string feeCode, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PayAsync(await current.LoadAsync(ct), feeCode, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("payApplicationFee");

        own.MapPost("/signature/report", async (SignatureReportRequest? request, HttpContext http, ICurrentUser current, ILeasingApplicationService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SignAsync(await current.LoadAsync(ct), request ?? new SignatureReportRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingUse).WithName("reportApplicantSignature");

        return v1;
    }
}

/// <summary>Only an applicant has an application workspace: a verified prospect, a co-applicant and a supporter are refused. It runs before the permission filter, which still refuses every other audience.</summary>
public sealed class LeasingApplicantFilter(ICurrentUser current, IConstituentStore store, IClock clock) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var ct = context.HttpContext.RequestAborted;
        var user = await current.LoadAsync(ct);
        var rows = await store.ActiveAsync(user.Id, "leasing", clock.UtcNow, ct);
        if (!rows.Any(r => r.RelationshipCode == "APPLICANT")) throw ApiException.Forbidden();
        return await next(context);
    }
}
