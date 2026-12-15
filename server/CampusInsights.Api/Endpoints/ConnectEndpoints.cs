using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Campus Connect agreements and entitlements (CON1). <c>/connect/agreements</c> needs <c>CONNECT.USE</c> and names no organization: it is the person's own connect relationship.
/// The directory, status and review routes need <c>ADMIN.ACCESS</c> (the platform administrator), are audited, and take public ids only.
/// </summary>
public static class ConnectEndpoints
{
    public static RouteGroupBuilder MapConnectEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/connect/agreements", async (HttpContext http, ICurrentUser current, IConnectService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.OwnAsync(await current.LoadAsync(ct), relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("getConnectAgreements");

        v1.MapGet("/connect/agreements/{agreementId:guid}/summary", async (Guid agreementId, HttpContext http, ICurrentUser current, IConnectService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SummaryAsync(await current.LoadAsync(ct), agreementId, relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("getConnectPropertySummary");

        v1.MapGet("/connect/agreements/{agreementId:guid}/scorecard", async (Guid agreementId, HttpContext http, ICurrentUser current, IConnectReportingService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ScorecardAsync(await current.LoadAsync(ct), agreementId, relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("getConnectScorecard");

        v1.MapGet("/connect/agreements/{agreementId:guid}/packages", async (Guid agreementId, HttpContext http, ICurrentUser current, IConnectReportingService svc, IClock clock, Guid? relationshipId, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PackagesAsync(await current.LoadAsync(ct), agreementId, relationshipId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.ConnectUse).WithName("listConnectPackages");

        // Campus staff: PARTNER.READ plus the agreement's own grant (app.fnAllowedAgreement). Approving also needs REPORTS.APPROVE and someone other than the author.
        v1.MapGet("/connect/packages", async (HttpContext http, ICurrentUser current, IConnectReportingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.StaffAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("listConnectPackagesForReview");

        v1.MapPost("/connect/packages", async (CreateConnectPackageRequest? request, HttpContext http, ICurrentUser current, IConnectReportingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CreateAsync(await current.LoadAsync(ct), request ?? new CreateConnectPackageRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("createConnectPackage");

        v1.MapPost("/connect/packages/{packageId:guid}/submit", async (Guid packageId, HttpContext http, ICurrentUser current, IConnectReportingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SubmitAsync(await current.LoadAsync(ct), packageId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead).WithName("submitConnectPackage");

        v1.MapPost("/connect/packages/{packageId:guid}/approve", async (Guid packageId, DecideConnectPackageRequest? request, HttpContext http, ICurrentUser current, IConnectReportingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), packageId, true, request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead, PermissionCodes.ReportsApprove).WithName("approveConnectPackage");

        v1.MapPost("/connect/packages/{packageId:guid}/reject", async (Guid packageId, DecideConnectPackageRequest? request, HttpContext http, ICurrentUser current, IConnectReportingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), packageId, false, request, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.PartnerRead, PermissionCodes.ReportsApprove).WithName("rejectConnectPackage");

        v1.MapGet("/admin/connect/agreements", async (HttpContext http, IConnectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DirectoryAsync(ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.AdminAccess).WithName("listConnectAgreements");

        v1.MapPost("/admin/connect/agreements/{agreementId:guid}/status", async (Guid agreementId, SetConnectStatusRequest? request, HttpContext http, ICurrentUser current, IConnectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SetStatusAsync(await current.LoadAsync(ct), agreementId, request ?? new SetConnectStatusRequest(null), ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.AdminAccess).WithName("setConnectAgreementStatus");

        v1.MapPost("/admin/connect/agreements/{agreementId:guid}/review", async (Guid agreementId, HttpContext http, ICurrentUser current, IConnectService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RecordReviewAsync(await current.LoadAsync(ct), agreementId, ct), DataStatuses.Illustrative)))
            .WithTags("Campus Connect").RequirePermission(PermissionCodes.AdminAccess).WithName("recordConnectAgreementReview");
        return v1.MapConnectObligationEndpoints().MapConnectRelayEndpoints().MapConnectRoomEndpoints();
    }
}
