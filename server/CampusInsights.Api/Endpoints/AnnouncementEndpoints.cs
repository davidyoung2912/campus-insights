using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>Announcements (collaboration C4c). Writing is for Campus Insights staff; Living and Leasing staff read, confirm and ask in their own apps.</summary>
public static class AnnouncementEndpoints
{
    public static RouteGroupBuilder MapAnnouncementEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Announcements";
        const string read = PermissionCodes.PortfolioRead;
        const string write = PermissionCodes.ActionsWrite;

        v1.MapGet("/announcements", async (HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(read).WithName("listAnnouncements").WithTags(tag);

        v1.MapPost("/announcements", async (AnnouncementRequest body, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.CreateAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(write).WithName("createAnnouncement").WithTags(tag);

        v1.MapGet("/announcements/{announcementId:guid}", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(read).WithName("getAnnouncement").WithTags(tag);

        v1.MapPost("/announcements/{announcementId:guid}/decision", async (Guid announcementId, AnnouncementDecisionRequest body, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.DecideAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, body, ct))))
            .RequirePermission(write).WithName("decideAnnouncement").WithTags(tag);

        v1.MapPost("/announcements/{announcementId:guid}/remind", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.RemindAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(write).WithName("remindAnnouncement").WithTags(tag);

        v1.MapPost("/announcements/{announcementId:guid}/withdraw", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.WithdrawAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(write).WithName("withdrawAnnouncement").WithTags(tag);

        v1.MapPut("/announcements/{announcementId:guid}/questions/{questionId:guid}/answer", async (Guid announcementId, Guid questionId, AnnouncementAnswerRequest body, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AnswerAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, questionId, body, ct))))
            .RequirePermission(write).WithName("answerAnnouncementQuestion").WithTags(tag);

        v1.MapPost("/announcements/{announcementId:guid}/confirm", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ConfirmAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(read).WithName("confirmAnnouncement").WithTags(tag);

        v1.MapPost("/announcements/{announcementId:guid}/questions", async (Guid announcementId, AnnouncementQuestionRequest body, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, body, ct))))
            .RequirePermission(read).WithName("askAnnouncement").WithTags(tag);

        // Each staff app has its own routes: one audience to an endpoint.
        v1.MapGet("/living/team/announcements", async (HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("listLivingAnnouncements").WithTags(tag);

        v1.MapGet("/living/team/announcements/{announcementId:guid}", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("getLivingAnnouncement").WithTags(tag);

        v1.MapPost("/living/team/announcements/{announcementId:guid}/confirm", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ConfirmAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("confirmLivingAnnouncement").WithTags(tag);

        v1.MapPost("/living/team/announcements/{announcementId:guid}/questions", async (Guid announcementId, AnnouncementQuestionRequest body, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, body, ct))))
            .RequirePermission(PermissionCodes.LivingTeamUse).WithName("askLivingAnnouncement").WithTags(tag);

        v1.MapGet("/leasing/team/announcements", async (HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("listLeasingAnnouncements").WithTags(tag);

        v1.MapGet("/leasing/team/announcements/{announcementId:guid}", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("getLeasingAnnouncement").WithTags(tag);

        v1.MapPost("/leasing/team/announcements/{announcementId:guid}/confirm", async (Guid announcementId, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ConfirmAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("confirmLeasingAnnouncement").WithTags(tag);

        v1.MapPost("/leasing/team/announcements/{announcementId:guid}/questions", async (Guid announcementId, AnnouncementQuestionRequest body, HttpContext http, ICurrentUser current, IAccessService access, IAnnouncementService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.AskAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), announcementId, body, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("askLeasingAnnouncement").WithTags(tag);
        return v1;
    }
}
