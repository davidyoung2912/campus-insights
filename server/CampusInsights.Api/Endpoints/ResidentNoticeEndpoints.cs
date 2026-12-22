using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Resident notices (collaboration C6): one route set for Campus Insights staff and one for the Living team.</summary>
public static class ResidentNoticeEndpoints
{
    public static RouteGroupBuilder MapResidentNoticeEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Resident notices";

        v1.MapGet("/resident-notices", async (HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(PermissionCodes.ResidentCommsRead).WithName("listResidentNotices").WithTags(tag);

        v1.MapPost("/resident-notices", async (ResidentNoticeRequest body, HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CreateAsync(await current.LoadAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.ResidentCommsSend).WithName("writeResidentNotice").WithTags(tag);

        v1.MapPost("/resident-notices/{noticeId:guid}/decision", async (Guid noticeId, ResidentNoticeDecisionRequest body, HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), noticeId, body, ct))))
            .RequirePermission(PermissionCodes.ResidentCommsSend).WithName("decideResidentNotice").WithTags(tag);

        v1.MapPost("/resident-notices/{noticeId:guid}/withdraw", async (Guid noticeId, HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.WithdrawAsync(await current.LoadAsync(ct), noticeId, ct))))
            .RequirePermission(PermissionCodes.ResidentCommsSend).WithName("withdrawResidentNotice").WithTags(tag);

        v1.MapGet("/living/team/notices", async (HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("listResidentNoticesTeam").WithTags(tag);

        v1.MapPost("/living/team/notices", async (ResidentNoticeRequest body, HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CreateAsync(await current.LoadAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("writeResidentNoticeTeam").WithTags(tag);

        v1.MapPost("/living/team/notices/{noticeId:guid}/decision", async (Guid noticeId, ResidentNoticeDecisionRequest body, HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), noticeId, body, ct))))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("decideResidentNoticeTeam").WithTags(tag);

        v1.MapPost("/living/team/notices/{noticeId:guid}/withdraw", async (Guid noticeId, HttpContext http, ICurrentUser current, IResidentNoticeService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.WithdrawAsync(await current.LoadAsync(ct), noticeId, ct))))
            .RequirePermission(PermissionCodes.LivingManageUse).WithName("withdrawResidentNoticeTeam").WithTags(tag);

        return v1;
    }
}
