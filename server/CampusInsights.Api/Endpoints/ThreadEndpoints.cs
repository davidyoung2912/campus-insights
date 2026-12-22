using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Staff conversations on records (collaboration C2b, C2d). The same routes exist once for each staff audience, because an endpoint belongs to one audience;
/// the store keeps each audience to its own records and the service checks the record on every call.
/// </summary>
public static class ThreadEndpoints
{
    private const string Tag = "Conversations";

    public static RouteGroupBuilder MapThreadEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/threads", async (string? subjectType, Guid subjectId, string? mark, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), subjectType, subjectId, mark, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getThread").WithTags(Tag);

        v1.MapPost("/threads/messages", async (ThreadPostRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PostAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("addThreadMessage").WithTags(Tag);

        v1.MapPut("/threads/messages/{messageId:guid}", async (Guid messageId, ThreadEditRequest body, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.EditAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, body, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("editThreadMessage").WithTags(Tag);

        v1.MapDelete("/threads/messages/{messageId:guid}", async (Guid messageId, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.WithdrawAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("withdrawThreadMessage").WithTags(Tag);

        v1.MapPut("/threads/messages/{messageId:guid}/reactions/{code}", async (Guid messageId, string code, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.ReactAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, code, true, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("addThreadReaction").WithTags(Tag);

        v1.MapDelete("/threads/messages/{messageId:guid}/reactions/{code}", async (Guid messageId, string code, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.ReactAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, code, false, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("removeThreadReaction").WithTags(Tag);

        v1.MapPut("/threads/stands", async (ThreadStandsRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StandsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("setThreadStands").WithTags(Tag);

        v1.MapPut("/threads/read", async (ThreadReadRequest body, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.MarkReadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("markThreadRead").WithTags(Tag);

        v1.MapGet("/living/team/threads", async (string? subjectType, Guid subjectId, string? mark, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), subjectType, subjectId, mark, ct))))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("getLivingTeamThread").WithTags(Tag);

        v1.MapPost("/living/team/threads/messages", async (ThreadPostRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PostAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("addLivingTeamThreadMessage").WithTags(Tag);

        v1.MapPut("/living/team/threads/messages/{messageId:guid}", async (Guid messageId, ThreadEditRequest body, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.EditAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, body, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LivingDeskUse).WithName("editLivingTeamThreadMessage").WithTags(Tag);

        v1.MapDelete("/living/team/threads/messages/{messageId:guid}", async (Guid messageId, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.WithdrawAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LivingDeskUse).WithName("withdrawLivingTeamThreadMessage").WithTags(Tag);

        v1.MapPut("/living/team/threads/messages/{messageId:guid}/reactions/{code}", async (Guid messageId, string code, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.ReactAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, code, true, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LivingDeskUse).WithName("addLivingTeamThreadReaction").WithTags(Tag);

        v1.MapDelete("/living/team/threads/messages/{messageId:guid}/reactions/{code}", async (Guid messageId, string code, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.ReactAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, code, false, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LivingDeskUse).WithName("removeLivingTeamThreadReaction").WithTags(Tag);

        v1.MapPut("/living/team/threads/stands", async (ThreadStandsRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StandsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("setLivingTeamThreadStands").WithTags(Tag);

        v1.MapPut("/living/team/threads/read", async (ThreadReadRequest body, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.MarkReadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LivingDeskUse).WithName("markLivingTeamThreadRead").WithTags(Tag);

        v1.MapGet("/leasing/team/threads", async (string? subjectType, Guid subjectId, string? mark, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.ReadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), subjectType, subjectId, mark, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("getLeasingTeamThread").WithTags(Tag);

        v1.MapPost("/leasing/team/threads/messages", async (ThreadPostRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PostAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("addLeasingTeamThreadMessage").WithTags(Tag);

        v1.MapPut("/leasing/team/threads/messages/{messageId:guid}", async (Guid messageId, ThreadEditRequest body, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.EditAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, body, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LeasingTeamUse).WithName("editLeasingTeamThreadMessage").WithTags(Tag);

        v1.MapDelete("/leasing/team/threads/messages/{messageId:guid}", async (Guid messageId, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.WithdrawAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LeasingTeamUse).WithName("withdrawLeasingTeamThreadMessage").WithTags(Tag);

        v1.MapPut("/leasing/team/threads/messages/{messageId:guid}/reactions/{code}", async (Guid messageId, string code, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.ReactAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, code, true, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LeasingTeamUse).WithName("addLeasingTeamThreadReaction").WithTags(Tag);

        v1.MapDelete("/leasing/team/threads/messages/{messageId:guid}/reactions/{code}", async (Guid messageId, string code, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.ReactAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), messageId, code, false, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LeasingTeamUse).WithName("removeLeasingTeamThreadReaction").WithTags(Tag);

        v1.MapPut("/leasing/team/threads/stands", async (ThreadStandsRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.StandsAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("setLeasingTeamThreadStands").WithTags(Tag);

        v1.MapPut("/leasing/team/threads/read", async (ThreadReadRequest body, ICurrentUser current, IAccessService access, IThreadService svc, CancellationToken ct) =>
        {
            await svc.MarkReadAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.LeasingTeamUse).WithName("markLeasingTeamThreadRead").WithTags(Tag);

        v1.MapGet("/threads/marks", async (Guid propertyId, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.MarksAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), propertyId, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listThreadMarks").WithTags(Tag);

        v1.MapPost("/threads/presence", async (ThreadPresenceRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PresenceAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("hereThreadPresence").WithTags(Tag);

        v1.MapPost("/living/team/threads/presence", async (ThreadPresenceRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PresenceAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LivingDeskUse).WithName("hereLivingTeamThreadPresence").WithTags(Tag);

        v1.MapPost("/leasing/team/threads/presence", async (ThreadPresenceRequest body, HttpContext http, ICurrentUser current, IAccessService access, IThreadService svc, IClock clock, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await svc.PresenceAsync(await current.LoadAsync(ct), await access.PermissionsAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.LeasingTeamUse).WithName("hereLeasingTeamThreadPresence").WithTags(Tag);

        return v1;
    }
}
