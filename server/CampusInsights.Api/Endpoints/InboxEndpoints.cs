using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The inbox, choices, cover, delivery activity and measures (collaboration C1c). Each person reaches only their own inbox, choices and cover; measures describe
/// the process and need RESPONSIBILITY.MANAGE.
/// </summary>
public static class InboxEndpoints
{
    public static RouteGroupBuilder MapInboxEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "Inbox";
        const string read = PermissionCodes.PortfolioRead;
        const string manage = PermissionCodes.ResponsibilityManage;

        async Task<IResult> Reply<T>(HttpContext http, ICurrentUser current, IClock clock, Func<UserRecord, Task<T>> run, CancellationToken ct)
            => Results.Ok(Envelope.Of(http, clock, await run(await current.LoadAsync(ct)), DataStatuses.Illustrative));

        v1.MapGet("/me/inbox", (HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.InboxAsync(u, ct), ct)).RequirePermission(read).WithName("getInbox").WithTags(tag);
        v1.MapGet("/me/inbox/summary", (string? kind, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SummaryAsync(u, kind, ct), ct)).RequirePermission(read).WithName("getInboxSummary").WithTags(tag);
        v1.MapPost("/me/inbox/snoozes", (SnoozeRequest body, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SnoozeAsync(u, body, ct), ct)).RequirePermission(read).WithName("snoozeInboxRow").WithTags(tag);
        v1.MapDelete("/me/inbox/snoozes/{subjectType}/{subjectId:guid}", (string subjectType, Guid subjectId, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.UnsnoozeAsync(u, subjectType, subjectId, ct), ct)).RequirePermission(read).WithName("unsnoozeInboxRow").WithTags(tag);
        v1.MapPost("/me/inbox/reminders", (RemindRequest body, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.RemindAsync(u, body, ct), ct)).RequirePermission(read).WithName("sendInboxReminder").WithTags(tag);
        v1.MapPost("/me/inbox/read", (ReadManyRequest body, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ReadManyAsync(u, body, ct), ct)).RequirePermission(read).WithName("markInboxRead").WithTags(tag);
        v1.MapGet("/communications/preferences", (HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SettingsAsync(u, ct), ct)).RequirePermission(read).WithName("getCommPreferences").WithTags(tag);
        v1.MapPut("/communications/preferences", (CommSettingsRequest body, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.SaveSettingsAsync(u, body, ct), ct)).RequirePermission(read).WithName("saveCommPreferences").WithTags(tag);
        v1.MapPost("/communications/mutes", (CommMuteRequest body, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.MuteAsync(u, body.SubjectType, body.SubjectId, true, ct), ct)).RequirePermission(read).WithName("muteSubject").WithTags(tag);
        v1.MapDelete("/communications/mutes/{subjectType}/{subjectId:guid}", (string subjectType, Guid subjectId, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.MuteAsync(u, subjectType, subjectId, false, ct), ct)).RequirePermission(read).WithName("unmuteSubject").WithTags(tag);
        v1.MapGet("/me/cover", (HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.CoverAsync(u, ct), ct)).RequirePermission(read).WithName("getCover").WithTags(tag);
        v1.MapPost("/me/cover", (CoverRequest body, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.AddCoverAsync(u, body, ct), ct)).RequirePermission(read).WithName("addCover").WithTags(tag);
        v1.MapDelete("/me/cover/{absenceId:guid}", (Guid absenceId, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.CancelCoverAsync(u, absenceId, ct), ct)).RequirePermission(read).WithName("cancelCover").WithTags(tag);
        v1.MapGet("/me/cover/{absenceId:guid}/summary", (Guid absenceId, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.CoveredAsync(u, absenceId, ct), ct)).RequirePermission(read).WithName("getCoverSummary").WithTags(tag);
        v1.MapGet("/communications/activity/{entityType}/{entityId:guid}", (string entityType, Guid entityId, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.ActivityAsync(u, entityType, entityId, ct), ct)).RequirePermission(read).WithName("getDeliveryActivity").WithTags(tag);
        v1.MapGet("/communications/measures", (int? days, HttpContext http, ICurrentUser cu, IInboxService s, IClock clock, CancellationToken ct)
            => Reply(http, cu, clock, u => s.MeasuresAsync(u, days, ct), ct)).RequirePermission(manage).WithName("getCommMeasures").WithTags(tag);

        return v1;
    }
}
