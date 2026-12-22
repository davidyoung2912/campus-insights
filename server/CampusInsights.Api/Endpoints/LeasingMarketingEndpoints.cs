using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The marketing manager's pages (LSG16), under <c>/leasing/team/marketing</c>. All need <c>LEASINGTEAM.MARKETING</c>, held by the marketing role only, and every record is limited to the person's assigned
/// properties in SQL. Records are addressed by public id and every write answers with the refreshed workspace. The one anonymous route serves a published campaign landing page.
/// </summary>
public static class LeasingMarketingEndpoints
{
    public static RouteGroupBuilder MapLeasingMarketingEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Campus Leasing";

        v1.MapGet("/leasing/public/landing/{code}", async (string code, HttpContext http, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.LandingAsync(code, ct), DataStatuses.Illustrative)))
            .AllowAnonymous().RequireRateLimiting(AuthEndpoints.BrowseLimiter).WithTags(tag).WithName("getLeasingLandingPage");

        v1.MapGet("/leasing/team/marketing", async (HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.WorkspaceAsync(await current.LoadAsync(ct), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("getLeasingMarketing");

        v1.MapPost("/leasing/team/marketing/content", async (LeasingContentRequest? request, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddContentAsync(await current.LoadAsync(ct), request ?? new LeasingContentRequest(null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("addLeasingContentVersion");

        v1.MapPost("/leasing/team/marketing/content/{versionId:guid}/{step}", async (Guid versionId, string step, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ContentStepAsync(await current.LoadAsync(ct), versionId, step, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("stepLeasingContentVersion");

        v1.MapPost("/leasing/team/marketing/campaigns", async (LeasingCampaignRequest? request, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddCampaignAsync(await current.LoadAsync(ct), request ?? new LeasingCampaignRequest(null, null, null, null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("addLeasingCampaign");

        v1.MapPost("/leasing/team/marketing/sources", async (LeasingSourceMapRequest? request, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.MapSourceAsync(await current.LoadAsync(ct), request ?? new LeasingSourceMapRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("mapLeasingSourceCode");

        v1.MapPost("/leasing/team/marketing/campaigns/{campaignId:guid}/landing", async (Guid campaignId, LeasingLandingRequest? request, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddLandingAsync(await current.LoadAsync(ct), campaignId, request ?? new LeasingLandingRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("addLeasingLandingPage");

        v1.MapPost("/leasing/team/marketing/landing/{pageId:guid}/{step}", async (Guid pageId, string step, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.LandingStepAsync(await current.LoadAsync(ct), pageId, step, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("stepLeasingLandingPage");

        v1.MapPost("/leasing/team/marketing/campaigns/{campaignId:guid}/experiments", async (Guid campaignId, LeasingExperimentRequest? request, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.AddExperimentAsync(await current.LoadAsync(ct), campaignId, request ?? new LeasingExperimentRequest(null, null, null, null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("addLeasingExperiment");

        v1.MapPost("/leasing/team/marketing/experiments/{experimentId:guid}/{step}", async (Guid experimentId, string step, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ExperimentStepAsync(await current.LoadAsync(ct), experimentId, step, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("stepLeasingExperiment");

        v1.MapPost("/leasing/team/marketing/feedback/{feedbackId:guid}/reply", async (Guid feedbackId, LeasingFeedbackReplyRequest? request, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.ReplyAsync(await current.LoadAsync(ct), feedbackId, request?.Reply, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("replyLeasingFeedback");

        v1.MapPost("/leasing/team/marketing/campaigns/{campaignId:guid}/send", async (Guid campaignId, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.SendAsync(await current.LoadAsync(ct), campaignId, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("sendLeasingPromotionSimulated");

        v1.MapPost("/leasing/team/marketing/packs", async (LeasingPackRequest? request, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.DraftPackAsync(await current.LoadAsync(ct), request ?? new LeasingPackRequest(null, null), ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("draftLeasingMarketingPack");

        v1.MapPost("/leasing/team/marketing/packs/{packId:guid}/{step}", async (Guid packId, string step, HttpContext http, ICurrentUser current, ILeasingMarketingService svc, IClock clock, CancellationToken ct) =>
                Results.Ok(Envelope.Of(http, clock, await svc.PackStepAsync(await current.LoadAsync(ct), packId, step, ct), DataStatuses.Illustrative)))
            .WithTags(tag).RequirePermission(PermissionCodes.LeasingTeamMarketing).WithName("stepLeasingMarketingPack");
        return v1;
    }
}
