using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The leasing manager's pages (LSG15), under <c>/leasing/team/manage</c>. All need <c>LEASINGTEAM.MANAGE</c>, held by the leasing manager role only, and every record is limited to the person's assigned
/// properties in SQL. A finding, a plan and a brief are addressed by public id, and every write answers with the refreshed recovery read.
/// </summary>
public static class LeasingManagerEndpoints
{
    public static RouteGroupBuilder MapLeasingManagerEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";

        v1.MapGet("/leasing/team/manage/measures", async (Guid? propertyId, int? extraPlaces, HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MeasuresAsync(await current.LoadAsync(ct), propertyId, extraPlaces, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("getLeasingManagerMeasures");

        v1.MapGet("/leasing/team/manage/recovery", async (HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.RecoveryAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("getLeasingManagerRecovery");

        v1.MapPost("/leasing/team/manage/findings/{findingId:guid}/review", async (Guid findingId, LeasingFindingReviewRequest? request, HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReviewFindingAsync(await current.LoadAsync(ct), findingId, request ?? new LeasingFindingReviewRequest(null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("reviewLeasingFinding");

        v1.MapPost("/leasing/team/manage/plans", async (LeasingPlanRequest? request, HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddPlanAsync(await current.LoadAsync(ct), request ?? new LeasingPlanRequest(null, null, null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("addLeasingRecoveryPlan");

        v1.MapPost("/leasing/team/manage/plans/{planId:guid}/milestones/{milestoneId:guid}", async (Guid planId, Guid milestoneId, LeasingMilestoneDoneRequest? request, HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MilestoneAsync(await current.LoadAsync(ct), planId, milestoneId, request?.Done ?? false, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("setLeasingRecoveryMilestone");

        v1.MapPost("/leasing/team/manage/plans/{planId:guid}/checks", async (Guid planId, LeasingPlanCheckRequest? request, HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CheckAsync(await current.LoadAsync(ct), planId, request?.Note, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("addLeasingRecoveryCheck");

        v1.MapPost("/leasing/team/manage/plans/{planId:guid}/status", async (Guid planId, LeasingPlanStatusRequest? request, HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.CloseAsync(await current.LoadAsync(ct), planId, request?.Status, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("closeLeasingRecoveryPlan");

        v1.MapPost("/leasing/team/manage/briefs", async (HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DraftBriefAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("draftLeasingBrief");

        v1.MapPost("/leasing/team/manage/briefs/{briefId:guid}/approve", async (Guid briefId, HttpContext http, ICurrentUser current, ILeasingManagerService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ApproveBriefAsync(await current.LoadAsync(ct), briefId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamManage).WithName("approveLeasingBrief");
        return v1;
    }
}
