using CampusInsights.Api.Domain;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Partner KPI packs, issue log and commitments (Phase 16 part E5). All need <c>PARTNER.READ</c> and the agreement's own grant; approving a pack also needs <c>REPORTS.APPROVE</c>.</summary>
public static class PartnerWorkEndpoints
{
    public static RouteGroupBuilder MapPartnerWorkEndpoints(this RouteGroupBuilder v1)
    {
        const string read = PermissionCodes.PartnerRead;
        const string tag = "Partnerships";

        v1.MapGet("/partnerships/{agreementId:guid}/packs", async (Guid agreementId, HttpContext http, ICurrentUser cu, IPartnerWorkService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.PacksAsync(await cu.LoadAsync(ct), agreementId, ct)))).RequirePermission(read).WithName("listPartnerPacks").WithTags(tag);
        v1.MapPost("/partnerships/{agreementId:guid}/packs", async (Guid agreementId, PartnerPackRequest body, HttpContext http, ICurrentUser cu, IPartnerWorkService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.GeneratePackAsync(await cu.LoadAsync(ct), agreementId, body, ct)))).RequirePermission(read).WithName("generatePartnerPack").WithTags(tag);
        v1.MapPost("/partnerships/{agreementId:guid}/packs/{packId:guid}/approve", async (Guid agreementId, Guid packId, HttpContext http, ICurrentUser cu, IPartnerWorkService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ApprovePackAsync(await cu.LoadAsync(ct), agreementId, packId, ct)))).RequirePermission(read, PermissionCodes.ReportsApprove).WithName("approvePartnerPack").WithTags(tag);

        v1.MapGet("/partnerships/{agreementId:guid}/issues", async (Guid agreementId, HttpContext http, ICurrentUser cu, IPartnerWorkService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.IssuesAsync(await cu.LoadAsync(ct), agreementId, ct)))).RequirePermission(read).WithName("listPartnerIssues").WithTags(tag);
        v1.MapPost("/partnerships/{agreementId:guid}/issues", async (Guid agreementId, PartnerIssueRequest body, HttpContext http, ICurrentUser cu, IPartnerWorkService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.CreateIssueAsync(await cu.LoadAsync(ct), agreementId, body, ct)))).RequirePermission(read).WithName("createPartnerIssue").WithTags(tag);
        v1.MapPost("/partnerships/{agreementId:guid}/issues/{issueId:guid}/resolve", async (Guid agreementId, Guid issueId, PartnerIssueResolveRequest body, HttpContext http, ICurrentUser cu, IPartnerWorkService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.ResolveIssueAsync(await cu.LoadAsync(ct), agreementId, issueId, body, ct)))).RequirePermission(read).WithName("resolvePartnerIssue").WithTags(tag);

        v1.MapGet("/partnerships/{agreementId:guid}/commitments", async (Guid agreementId, HttpContext http, ICurrentUser cu, IPartnerWorkService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.CommitmentsAsync(await cu.LoadAsync(ct), agreementId, ct)))).RequirePermission(read).WithName("listPartnerCommitments").WithTags(tag);
        v1.MapGet("/partnerships/{agreementId:guid}/outcomes", async (Guid agreementId, HttpContext http, ICurrentUser cu, IAccessService access, IPartnerOutcomeService s, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await s.OutcomesAsync(await cu.LoadAsync(ct), agreementId, (await access.PermissionsAsync(ct)).Contains(PermissionCodes.FinanceRead), ct))))
            .RequirePermission(read).WithName("getPartnerOutcomes").WithTags(tag);
        return v1;
    }
}
