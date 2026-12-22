using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface ITouchpointService
{
    /// <summary>The resident's touchpoints, filtered by <paramref name="kind"/> (optional) and <paramref name="view"/> (all, needs-you, open or done), needs-you first.</summary>
    Task<TouchpointListData> ListAsync(UserRecord user, string? kind, string? view, CancellationToken ct);
    Task<TouchpointSummaryData> SummaryAsync(UserRecord user, CancellationToken ct);
    Task<TouchpointDetailData> GetAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<TouchpointDetailData> RespondAsync(UserRecord user, Guid id, TouchpointRespondRequest request, CancellationToken ct);
    Task<NotificationPrefsData> PrefsAsync(UserRecord user, CancellationToken ct);
    Task<NotificationPrefsData> SavePrefsAsync(UserRecord user, NotificationPrefsRequest request, CancellationToken ct);
    Task<DeliveryLogData> DeliveryLogAsync(UserRecord user, CancellationToken ct);
}

/// <summary>
/// Touchpoints for the signed-in resident (plan section 4.6). The store resolves "me" from the token, so a resident can reach only their own items and another resident's id answers
/// exactly like an unknown one. Every change checks the lifecycle, writes an event row in the same transaction and an audit event; acknowledging needs explicit confirmation of the
/// version that was shown, and silence is never treated as agreement.
/// </summary>
public sealed class TouchpointService(ITouchpointStore store, IClock clock, IAuditLog audit) : ITouchpointService
{
    public const string DeliveryNote = "Nothing is sent anywhere in this demonstration. This is what would have gone out under your current choices.";
    private const string ChannelInApp = NotificationChannels.InApp;

    public async Task<TouchpointListData> ListAsync(UserRecord user, string? kind, string? view, CancellationToken ct)
    {
        if (kind is not null && !TouchpointKinds.All.Contains(kind)) throw ApiException.Invalid("Unknown kind.", Errors("kind", "Use NOTICE, STATUS_UPDATE, REQUEST, ACKNOWLEDGEMENT or PULSE."));
        var v = (view ?? "all").ToLowerInvariant();
        if (v is not ("all" or "needs-you" or "open" or "done")) throw ApiException.Invalid("Unknown view.", Errors("view", "Use all, needs-you, open or done."));
        var today = clock.Today;
        var rows = await store.ListAsync(user.Id, today, ct);
        var counts = new TouchpointCountsData(rows.Count, rows.Count(r => TouchpointLifecycle.NeedsYou(r.KindCode, r.StatusCode)), rows.Count(r => TouchpointLifecycle.IsUnseen(r.StatusCode)),
            rows.Count(r => TouchpointStatuses.IsOpen(r.StatusCode)), rows.Count(r => !TouchpointStatuses.IsOpen(r.StatusCode)));
        var picked = rows
            .Where(r => kind is null || r.KindCode == kind)
            .Where(r => v switch
            {
                "needs-you" => TouchpointLifecycle.NeedsYou(r.KindCode, r.StatusCode),
                "open" => TouchpointStatuses.IsOpen(r.StatusCode),
                "done" => !TouchpointStatuses.IsOpen(r.StatusCode),
                _ => true,
            });
        return new TouchpointListData(Order(picked, today).Select(r => Item(r, today)).ToList(), counts);
    }

    public async Task<TouchpointSummaryData> SummaryAsync(UserRecord user, CancellationToken ct)
    {
        var today = clock.Today;
        var rows = await store.ListAsync(user.Id, today, ct);
        var needs = rows.Where(r => TouchpointLifecycle.NeedsYou(r.KindCode, r.StatusCode)).ToList();
        return new TouchpointSummaryData(needs.Count, rows.Count(r => TouchpointLifecycle.IsUnseen(r.StatusCode)), Order(needs, today).Take(3).Select(r => Item(r, today)).ToList());
    }

    public async Task<TouchpointDetailData> GetAsync(UserRecord user, Guid id, CancellationToken ct) => Detail(await Load(user, id, ct), clock.Today);

    public async Task<TouchpointDetailData> RespondAsync(UserRecord user, Guid id, TouchpointRespondRequest request, CancellationToken ct)
    {
        var action = (request.Action ?? "").Trim().ToUpperInvariant();
        if (!TouchpointActions.Resident.Contains(action)) throw ApiException.Invalid("Unknown action.", Errors("action", "Use SEE, ACKNOWLEDGE, DISPUTE, COMPLETE, DECLINE, EXTEND, ANSWER, SKIP or DISMISS."));
        var current = await Load(user, id, ct);
        var row = current.Row;
        var step = TouchpointLifecycle.Next(row.KindCode, row.StatusCode, action);
        if (step is null)
        {
            // Opening an item twice is not a problem: it is already seen (or past that).
            if (action == TouchpointActions.See && row.StatusCode != TouchpointStatuses.Created && row.StatusCode != TouchpointStatuses.Delivered) return Detail(current, clock.Today);
            throw ApiException.Conflict("This item cannot be changed that way now.");
        }

        string? text = null;
        int? rating = null;
        var extendDays = 0;
        switch (action)
        {
            case TouchpointActions.Acknowledge:
                var problem = TouchpointLifecycle.CheckAcknowledge(row.AckVersion ?? "", request.AckVersion, request.Confirmed);
                if (problem is not null) throw request.Confirmed == true ? ApiException.Conflict(problem) : ApiException.Invalid(problem, Errors("confirmed", problem));
                break;
            case TouchpointActions.Dispute or TouchpointActions.Decline:
                text = TouchpointLifecycle.CleanReason(request.Reason)
                    ?? throw ApiException.Invalid("A reason is needed.", Errors("reason", $"Give a reason of {TouchpointParameters.ReasonMinLength} to {TouchpointParameters.ReasonMaxLength} characters."));
                break;
            case TouchpointActions.Answer:
                rating = request.Rating is >= 1 and <= 5 ? request.Rating : throw ApiException.Invalid("A rating from 1 to 5 is needed.", Errors("rating", "Use a whole number from 1 to 5."));
                break;
            case TouchpointActions.Extend:
                if (!TouchpointLifecycle.Allowed(row.KindCode, row.StatusCode, row.ExtensionCount, row.DueOn is not null).Contains(TouchpointActions.Extend))
                    throw ApiException.Conflict("More time was already given, or this item has no due date.");
                extendDays = TouchpointParameters.ExtensionDays;
                break;
        }

        var change = new TouchpointChange(row.StatusCode, step.To, step.EventCode, ChannelInApp, TouchpointActors.Resident, text, rating, extendDays);
        if (!await store.ApplyAsync(user.Id, id, change, clock.UtcNow, ct)) throw ApiException.Conflict("This item changed while you were looking at it. Open it again.");
        // The audit note carries no free text: the reason a resident gave stays in their own record.
        await audit.WriteAsync(user.ExternalSubject, $"LIVING_TOUCHPOINT_{action}", "LIVING_TOUCHPOINT", id, AuditOutcome.Success,
            new { kind = row.KindCode, template = row.TemplateCode, from = row.StatusCode, to = step.To, ackVersion = row.AckVersion, reasonLength = text?.Length }, ct);
        return Detail(await Load(user, id, ct), clock.Today);
    }

    public async Task<NotificationPrefsData> PrefsAsync(UserRecord user, CancellationToken ct)
    {
        var (prefs, quiet) = await ReadPrefs(user, ct);
        return PrefsData(prefs, quiet);
    }

    public async Task<NotificationPrefsData> SavePrefsAsync(UserRecord user, NotificationPrefsRequest request, CancellationToken ct)
    {
        var quiet = new QuietHours(request.QuietStartMinute, request.QuietEndMinute);
        if (!NotificationRules.IsValid(quiet)) throw ApiException.Invalid("Quiet hours are not valid.", Errors("quietStartMinute", "Use a minute of the day from 0 to 1439."));
        var asked = request.Preferences ?? [];
        foreach (var p in asked)
            if (!NotificationCategories.All.Contains(p.Category) || !NotificationChannels.All.Contains(p.Channel))
                throw ApiException.Invalid("Unknown category or channel.", Errors("preferences", "Use the categories and channels the server lists."));
        // Locked settings (urgent, and in-app) are forced on whatever was sent: a resident cannot mute urgent notices.
        var prefs = NotificationRules.Normalize(asked.Select(p => new NotificationPref(p.Category, p.Channel, p.On)));
        if (!await store.SavePrefsAsync(user.Id, prefs, quiet, clock.UtcNow, ct)) throw ApiException.Forbidden("This account is not a Campus Living resident.");
        await audit.WriteAsync(user.ExternalSubject, "LIVING_NOTIFICATION_PREFS", "LIVING_NOTIFICATION_PREFS", null, AuditOutcome.Success, new { on = prefs.Count(p => p.On), quiet = $"{quiet.StartMinute}-{quiet.EndMinute}" }, ct);
        return PrefsData(prefs, quiet);
    }

    public async Task<DeliveryLogData> DeliveryLogAsync(UserRecord user, CancellationToken ct)
    {
        var (prefs, quiet) = await ReadPrefs(user, ct);
        var rows = (await store.ListAsync(user.Id, clock.Today, ct)).Where(r => r.StatusCode != TouchpointStatuses.Withdrawn).ToList();
        var titles = rows.ToDictionary(r => r.PublicId, r => r.TitleText);
        var plan = NotificationRules.Plan(rows.Select(r => new PlanItem(r.PublicId, r.CategoryCode, r.IssuedOn, TouchpointCatalog.Find(r.TemplateCode)?.SendHour ?? 9)), prefs, quiet);
        var entries = plan.OrderByDescending(p => p.On).ThenByDescending(p => p.Hour)
            .Select(p => new DeliveryEntryData(p.Id, titles[p.Id], p.Category, p.Channel, p.Outcome, NotificationChannels.IsSimulated(p.Channel), p.On, p.Hour)).ToList();
        return new DeliveryLogData(entries, DeliveryNote);
    }

    private async Task<(IReadOnlyList<NotificationPref> Prefs, QuietHours Quiet)> ReadPrefs(UserRecord user, CancellationToken ct)
    {
        var stored = await store.PrefsAsync(user.Id, ct);
        return (NotificationRules.Normalize(stored.Prefs), stored.Quiet ?? NotificationRules.DefaultQuiet);
    }

    private static NotificationPrefsData PrefsData(IReadOnlyList<NotificationPref> prefs, QuietHours quiet) => new(
        prefs.Select(p => new NotificationPrefItemData(p.Category, p.Channel, p.On, NotificationRules.IsLocked(p.Category, p.Channel))).ToList(), quiet.StartMinute, quiet.EndMinute,
        NotificationRules.Categories.Select(c => new NotificationCategoryData(c.Code, c.Label, c.Description, c.WeeklyCap)).ToList(),
        NotificationRules.Channels.Select(c => new NotificationChannelData(c.Code, c.Label, c.Simulated)).ToList());

    private async Task<TouchpointDetailRow> Load(UserRecord user, Guid id, CancellationToken ct) =>
        await store.GetAsync(user.Id, id, clock.Today, ct) ?? throw ApiException.NotFound();

    /// <summary>Things waiting on the resident first, soonest due first (no due date last), then everything else newest first.</summary>
    private static IEnumerable<TouchpointRow> Order(IEnumerable<TouchpointRow> rows, DateOnly today) => rows
        .OrderBy(r => TouchpointLifecycle.NeedsYou(r.KindCode, r.StatusCode) ? 0 : 1)
        .ThenBy(r => TouchpointLifecycle.NeedsYou(r.KindCode, r.StatusCode) ? (r.DueOn ?? DateOnly.MaxValue).DayNumber : 0)
        .ThenByDescending(r => r.IssuedOn);

    private static TouchpointItemData Item(TouchpointRow r, DateOnly today) => new(
        r.PublicId, r.TemplateCode, r.KindCode, r.CategoryCode, r.StageCode, r.TitleText, r.BodyText, r.StatusCode, r.IssuedOn, r.DueOn,
        r.DueOn is null ? null : r.DueOn.Value.DayNumber - today.DayNumber, TouchpointLifecycle.NeedsYou(r.KindCode, r.StatusCode), TouchpointLifecycle.IsUnseen(r.StatusCode),
        TouchpointLifecycle.Allowed(r.KindCode, r.StatusCode, r.ExtensionCount, r.DueOn is not null),
        r.IssuerText, r.RelevantUntil, r.RelevantUntil < today, r.ReplacedById, r.ReplacedByTitle);

    private static TouchpointDetailData Detail(TouchpointDetailRow d, DateOnly today)
    {
        var ack = d.Row.AckCode is null ? null : AckCatalog.Find(d.Row.AckCode, d.Row.AckVersion ?? "");
        return new TouchpointDetailData(Item(d.Row, today), ack is null ? null : new TouchpointAckData(ack.Code, ack.Version, ack.Title, ack.Text), d.Row.ResponseText, d.Row.ResponseRating,
            d.Events.Select(e => new TouchpointEventData(e.EventCode, e.OccurredAtUtc, e.ChannelCode, e.ActorKindCode)).ToList());
    }

    private static Dictionary<string, string[]> Errors(string field, string message) => new() { [field] = [message] };
}
