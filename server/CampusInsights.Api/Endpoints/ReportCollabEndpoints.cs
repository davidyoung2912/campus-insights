using CampusInsights.Api.Domain;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Report recipients and delivery, and meeting packs (Phase 16 part E). A report's owner (<c>REPORTS.EXPORT</c>) asks for recipients; an access administrator (<c>ADMIN.ACCESS</c>) approves them;
/// the owner or an administrator removes one. Packs are the owner's own.
/// </summary>
public static class ReportCollabEndpoints
{
    private const string Tag = "Report Delivery & Meetings";

    public static RouteGroupBuilder MapReportCollabEndpoints(this RouteGroupBuilder v1)
    {
        const string admin = PermissionCodes.AdminAccess;

        async Task<bool> IsAdmin(HttpContext http, CancellationToken ct) =>
            (await http.RequestServices.GetRequiredService<IAccessService>().PermissionsAsync(ct)).Contains(admin);

        v1.MapGet("/reports/{reportId:guid}/recipients", async (Guid reportId, HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RecipientsAsync(await current.LoadAsync(ct), await IsAdmin(http, ct), reportId, ct))))
            .RequirePermission().WithName("listReportRecipients").WithTags(Tag);

        v1.MapPost("/reports/{reportId:guid}/recipients", async (Guid reportId, RecipientAddRequest body, HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AddRecipientAsync(await current.LoadAsync(ct), reportId, body, ct))))
            .RequirePermission(PermissionCodes.ReportsExport).WithName("addReportRecipient").WithTags(Tag);

        v1.MapGet("/report-recipients/candidates", async (HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CandidatesAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(PermissionCodes.ReportsExport).WithName("listReportRecipientCandidates").WithTags(Tag);

        v1.MapGet("/reports/{reportId:guid}/deliveries", async (Guid reportId, HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DeliveriesAsync(await current.LoadAsync(ct), reportId, ct))))
            .RequirePermission(PermissionCodes.ReportsExport).WithName("listReportDeliveries").WithTags(Tag);

        v1.MapGet("/report-recipients/pending", async (HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.PendingAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(admin).WithName("listPendingReportRecipients").WithTags(Tag);

        v1.MapPost("/report-recipients/{recipientId:guid}/approve", async (Guid recipientId, HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ApproveRecipientAsync(await current.LoadAsync(ct), recipientId, ct))))
            .RequirePermission(admin).WithName("approveReportRecipient").WithTags(Tag);

        v1.MapDelete("/report-recipients/{recipientId:guid}", async (Guid recipientId, HttpContext http, ICurrentUser current, IReportCollabService svc, CancellationToken ct) =>
        {
            await svc.RemoveRecipientAsync(await current.LoadAsync(ct), await IsAdmin(http, ct), recipientId, ct);
            return Results.NoContent();
        }).RequirePermission().WithName("removeReportRecipient").WithTags(Tag);

        v1.MapGet("/meeting-packs", async (HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.PacksAsync(await current.LoadAsync(ct), ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listMeetingPacks").WithTags(Tag);

        v1.MapPost("/meeting-packs", async (MeetingPackRequest body, HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Created("/api/v1/meeting-packs", Envelope.Of(http, clock, await svc.CreatePackAsync(await current.LoadAsync(ct), body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("createMeetingPack").WithTags(Tag);

        v1.MapPut("/meeting-packs/{packId:guid}", async (Guid packId, MeetingPackRequest body, HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.UpdatePackAsync(await current.LoadAsync(ct), packId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("updateMeetingPack").WithTags(Tag);

        v1.MapPost("/meeting-packs/{packId:guid}/held", async (Guid packId, MeetingHeldRequest body, HttpContext http, ICurrentUser current, IReportCollabService svc, IMeetingService meetings, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var packs = await svc.RecordHeldAsync(user, packId, body, ct);
            // Carries unfinished topics and sends the minutes (MTG-04, 06).
            await meetings.AfterHeldAsync(user, packId, body, ct);
            return Results.Ok(Envelope.Of(http, clock, packs));
        })
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("recordMeetingHeld").WithTags(Tag);

        v1.MapPut("/meeting-packs/{packId:guid}/covered", async (Guid packId, AgendaCoveredRequest body, HttpContext http, ICurrentUser current, IReportCollabService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SetCoveredAsync(await current.LoadAsync(ct), packId, body, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("setMeetingAgendaCovered").WithTags(Tag);

        return v1;
    }
}
