namespace CampusInsights.Api.Domain;

public static class NotificationCategories
{
    public const string Urgent = "URGENT";
    public const string Service = "SERVICE";
    public const string Action = "ACTION";
    public const string Community = "COMMUNITY";
    public const string Promotion = "PROMOTION";

    public static readonly IReadOnlyList<string> All = [Urgent, Service, Action, Community, Promotion];
}

public static class NotificationChannels
{
    public const string InApp = "IN_APP";
    public const string Push = "PUSH";
    public const string Sms = "SMS";
    public const string Email = "EMAIL";
    /// <summary>Staff only, simulated: a card goes to a channel, not to a person (collaboration SL1).</summary>
    public const string Slack = "SLACK";

    public static readonly IReadOnlyList<string> All = [InApp, Push, Sms, Email];

    /// <summary>In-app is the only channel that is real in the demonstration; the others are simulated (nothing is sent anywhere).</summary>
    public static bool IsSimulated(string channel) => channel != InApp;
}

public static class DeliveryOutcomes
{
    public const string Sent = "SENT";
    public const string HeldQuietHours = "HELD_QUIET_HOURS";
    public const string Muted = "MUTED";
    public const string Capped = "CAPPED";
}

public sealed record NotificationPref(string Category, string Channel, bool On);

/// <summary>Quiet hours as minutes after midnight, local time. Equal start and end means no quiet hours.</summary>
public sealed record QuietHours(int StartMinute, int EndMinute);

public sealed record PlanItem(Guid Id, string Category, DateOnly IssuedOn, int SendHour);

public sealed record PlannedDelivery(Guid Id, string Category, string Channel, string Outcome, DateOnly On, int Hour);

public sealed record CategoryInfo(string Code, string Label, string Description, int? WeeklyCap);

public sealed record ChannelInfo(string Code, string Label, bool Simulated);

/// <summary>
/// The discipline on how often and when a resident is told things (plan 4.6, from the strategy document's guardrails). Pure, so every rule is tested:
/// urgent cannot be muted and ignores quiet hours; in-app is always on (except promotion); promotion is off by default and capped at one a week; community has a weekly cap; quiet hours
/// default to 22:00 to 07:00; a person chooses push, SMS and email per category (all three simulated). Nothing is sent anywhere: a delivery log shows what would have been.
/// </summary>
public static class NotificationRules
{
    public const int PromotionWeeklyCap = 1;
    public const int CommunityWeeklyCap = 3;
    public const int DefaultQuietStart = 22 * 60;
    public const int DefaultQuietEnd = 7 * 60;

    public static readonly IReadOnlyList<CategoryInfo> Categories =
    [
        new(NotificationCategories.Urgent, "Urgent", "Safety and service interruptions. These always reach you, even in quiet hours.", null),
        new(NotificationCategories.Service, "Service", "Updates on repairs, packages and your deposit.", null),
        new(NotificationCategories.Action, "Things to do", "Requests and confirmations with a due date.", null),
        new(NotificationCategories.Community, "Community", "Events and building news. At most three a week reach your phone or email.", CommunityWeeklyCap),
        new(NotificationCategories.Promotion, "Offers", "Offers from the building. Off until you turn them on, and at most one a week.", PromotionWeeklyCap),
    ];

    public static readonly IReadOnlyList<ChannelInfo> Channels =
    [
        new(NotificationChannels.InApp, "In the app", false),
        new(NotificationChannels.Push, "Push", true),
        new(NotificationChannels.Sms, "Text message", true),
        new(NotificationChannels.Email, "Email", true),
    ];

    private static readonly IReadOnlySet<string> DefaultOn = new HashSet<string>
    {
        "URGENT:IN_APP", "URGENT:PUSH", "URGENT:SMS", "URGENT:EMAIL",
        "SERVICE:IN_APP", "SERVICE:PUSH",
        "ACTION:IN_APP", "ACTION:PUSH", "ACTION:EMAIL",
        "COMMUNITY:IN_APP",
    };

    public static QuietHours DefaultQuiet => new(DefaultQuietStart, DefaultQuietEnd);

    /// <summary>The settings before a resident has chosen any.</summary>
    public static IReadOnlyList<NotificationPref> Defaults() =>
        NotificationCategories.All.SelectMany(c => NotificationChannels.All.Select(ch => new NotificationPref(c, ch, DefaultOn.Contains($"{c}:{ch}")))).ToList();

    /// <summary>A setting a person cannot change: urgent on every channel, and in-app for everything but promotion.</summary>
    public static bool IsLocked(string category, string channel) =>
        category == NotificationCategories.Urgent || (channel == NotificationChannels.InApp && category != NotificationCategories.Promotion);

    /// <summary>Fills every category and channel (missing ones take the default) and forces the locked ones on, whatever was asked for.</summary>
    public static IReadOnlyList<NotificationPref> Normalize(IEnumerable<NotificationPref>? chosen)
    {
        var given = (chosen ?? []).GroupBy(p => $"{p.Category}:{p.Channel}").ToDictionary(g => g.Key, g => g.Last().On);
        return Defaults().Select(d => d with { On = IsLocked(d.Category, d.Channel) ? true : given.TryGetValue($"{d.Category}:{d.Channel}", out var on) ? on : d.On }).ToList();
    }

    /// <summary>A start or end is a minute of the day, 0 to 1439.</summary>
    public static bool IsValid(QuietHours q) => q.StartMinute is >= 0 and < 1440 && q.EndMinute is >= 0 and < 1440;

    /// <summary>Is the minute of the day inside quiet hours? The window may cross midnight (22:00 to 07:00).</summary>
    public static bool IsQuiet(QuietHours q, int minuteOfDay)
    {
        if (q.StartMinute == q.EndMinute) return false;
        return q.StartMinute < q.EndMinute ? minuteOfDay >= q.StartMinute && minuteOfDay < q.EndMinute : minuteOfDay >= q.StartMinute || minuteOfDay < q.EndMinute;
    }

    public static int? WeeklyCap(string category) => Categories.FirstOrDefault(c => c.Code == category)?.WeeklyCap;

    /// <summary>
    /// What would happen to one delivery on one channel. In-app is never held or capped (the inbox is the record); an outward channel is skipped when it is off, held in quiet hours unless urgent,
    /// and capped when the category's weekly limit on that channel has been reached.
    /// </summary>
    public static string Decide(string category, string channel, IReadOnlyList<NotificationPref> prefs, QuietHours quiet, int minuteOfDay, int sentThisWeek)
    {
        var on = prefs.FirstOrDefault(p => p.Category == category && p.Channel == channel)?.On ?? false;
        if (!on) return DeliveryOutcomes.Muted;
        if (channel == NotificationChannels.InApp) return DeliveryOutcomes.Sent;
        if (category != NotificationCategories.Urgent && IsQuiet(quiet, minuteOfDay)) return DeliveryOutcomes.HeldQuietHours;
        var cap = WeeklyCap(category);
        if (cap is not null && sentThisWeek >= cap) return DeliveryOutcomes.Capped;
        return DeliveryOutcomes.Sent;
    }

    /// <summary>
    /// The delivery log: for every item, in the order issued, what would have gone out on each channel. A weekly count is the number sent on that channel in the same category in the
    /// seven days up to and including the item's day.
    /// </summary>
    public static IReadOnlyList<PlannedDelivery> Plan(IEnumerable<PlanItem> items, IReadOnlyList<NotificationPref> prefs, QuietHours quiet)
    {
        var sent = new List<(string Category, string Channel, DateOnly On)>();
        var plan = new List<PlannedDelivery>();
        foreach (var item in items.OrderBy(i => i.IssuedOn).ThenBy(i => i.SendHour))
        {
            foreach (var channel in NotificationChannels.All)
            {
                var week = sent.Count(s => s.Category == item.Category && s.Channel == channel && item.IssuedOn.DayNumber - s.On.DayNumber is >= 0 and < 7);
                var outcome = Decide(item.Category, channel, prefs, quiet, item.SendHour * 60, week);
                if (outcome == DeliveryOutcomes.Sent) sent.Add((item.Category, channel, item.IssuedOn));
                plan.Add(new PlannedDelivery(item.Id, item.Category, channel, outcome, item.IssuedOn, item.SendHour));
            }
        }
        return plan;
    }
}
