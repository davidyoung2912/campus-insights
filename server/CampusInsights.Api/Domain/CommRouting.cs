namespace CampusInsights.Api.Domain;

/// <summary>Someone an event is meant for, with everything routing needs to know about them. The key stays inside the data layer and these rules.</summary>
public sealed record CommRecipient
{
    public long UserKey { get; init; }
    /// <summary>Re-checked when the message is made (HUB-05): the person is active and may still see the subject.</summary>
    public bool CanSee { get; init; } = true;
    /// <summary>They muted this record or place.</summary>
    public bool Muted { get; init; }
    /// <summary>Who covers them today, and whether that person already sees the place.</summary>
    public long? CoverUserKey { get; init; }
    public bool CoverCanSee { get; init; }
    /// <summary>Chosen channel modes by channel code; a missing channel takes the default.</summary>
    public IReadOnlyDictionary<string, string> Modes { get; init; } = new Dictionary<string, string>();
    public QuietHours? Quiet { get; init; }
    /// <summary>They have linked a Slack account, so a direct message can reach them (SL3).</summary>
    public bool SlackLinked { get; init; }
}

public sealed record CommDelivery(long UserKey, string Channel, string Outcome, bool Simulated, string ReasonCode, long? CoveringForUserKey = null);

/// <summary>Switched-off events, channels and apps (HUB-08), as "EVENT:code", "CHANNEL:code" or "APP:code".</summary>
public sealed record CommSwitches(IReadOnlySet<string> Off)
{
    public static readonly CommSwitches None = new(new HashSet<string>());
}

public static class CommModes
{
    public const string AsItHappens = "NOW";
    public const string Daily = "DAILY";
    public const string Off = "OFF";

    public static readonly IReadOnlyList<string> All = [AsItHappens, Daily, Off];
}

public static class CommReasons
{
    public const string Addressed = "ADDRESSED";
    public const string Cover = "COVER";
    public const string CoveredElsewhere = "COVERED_BY_OTHER";
    public const string NoAccess = "NO_ACCESS";
    public const string Actor = "OWN_ACTION";
    public const string Muted = "MUTED";
    public const string Preference = "PREFERENCE";
    public const string SwitchedOff = "SWITCHED_OFF";
    public const string Quiet = "QUIET_HOURS";
    public const string Digest = "DAILY_SUMMARY";
}

public static class CommOutcomes
{
    public const string Suppressed = "SUPPRESSED";
    public const string Queued = "QUEUED_DIGEST";
}

/// <summary>
/// Who hears an event and how (HUB-03, ATT-03, ATT-04). Pure: the same inputs give the same list, in the same order, with a reason on every row.
/// The app list is the record: preferences and quiet hours never remove it, and a NOW item cannot be muted or switched off there. Outward channels are simulated.
/// Only one loud channel: a person who gets a NOW item in the app is not also emailed or texted it.
/// </summary>
public static class CommRouting
{
    /// <summary>Outward staff channels in the order they are offered. Slack joins in SL1.</summary>
    private static readonly string[] Outward = [NotificationChannels.Email];

    public static IReadOnlyList<CommDelivery> Route(CommEventType type, IEnumerable<CommRecipient> recipients, long? actorUserKey, CommSwitches switches, int minuteOfDay)
    {
        var now = type.AttentionCode == Attention.Now;
        var eventOff = switches.Off.Contains($"EVENT:{type.Code}") || switches.Off.Contains($"APP:{type.SourceApp}");
        var deliveries = new List<CommDelivery>();
        var reached = new HashSet<long>();

        // People addressed come first, so someone both addressed and covering is told once, as themselves.
        var people = recipients.GroupBy(r => r.UserKey).Select(g => g.First()).OrderBy(r => r.UserKey).ToList();
        var addressed = people.Select(p => p.UserKey).ToHashSet();

        foreach (var person in people)
        {
            if (person.UserKey == actorUserKey) continue;
            if (!person.CanSee)
            {
                deliveries.Add(new CommDelivery(person.UserKey, NotificationChannels.InApp, CommOutcomes.Suppressed, false, CommReasons.NoAccess));
                continue;
            }

            var target = person.UserKey;
            long? coveringFor = null;
            if (person.CoverUserKey is { } cover && person.CoverCanSee && type.AttentionCode != Attention.Info && cover != actorUserKey)
            {
                deliveries.Add(new CommDelivery(person.UserKey, NotificationChannels.InApp, CommOutcomes.Suppressed, false, CommReasons.CoveredElsewhere));
                if (addressed.Contains(cover) || !reached.Add(cover)) continue;
                target = cover;
                coveringFor = person.UserKey;
            }
            else reached.Add(target);

            var reason = coveringFor is null ? CommReasons.Addressed : CommReasons.Cover;
            var off = eventOff || switches.Off.Contains($"CHANNEL:{NotificationChannels.InApp}");
            var muted = coveringFor is null && person.Muted;
            var inAppHeld = !now && (off || muted);
            deliveries.Add(new CommDelivery(target, NotificationChannels.InApp, inAppHeld ? CommOutcomes.Suppressed : DeliveryOutcomes.Sent, false,
                inAppHeld ? (off ? CommReasons.SwitchedOff : CommReasons.Muted) : reason, coveringFor));

            // The cover person's own settings are not read here: the app list is enough for covered work.
            if (coveringFor is not null) continue;

            foreach (var channel in Outward)
            {
                var mode = person.Modes.GetValueOrDefault(channel, CommModes.Off);
                if (mode == CommModes.Off) continue;
                var (outcome, why) =
                    eventOff || switches.Off.Contains($"CHANNEL:{channel}") ? (CommOutcomes.Suppressed, CommReasons.SwitchedOff)
                    : person.Muted ? (CommOutcomes.Suppressed, CommReasons.Muted)
                    : mode == CommModes.Daily ? (CommOutcomes.Queued, CommReasons.Digest)
                    : now && !inAppHeld ? (CommOutcomes.Suppressed, CommReasons.Preference)
                    : person.Quiet is { } q && NotificationRules.IsQuiet(q, minuteOfDay) ? (DeliveryOutcomes.HeldQuietHours, CommReasons.Quiet)
                    : (DeliveryOutcomes.Sent, CommReasons.Addressed);
                deliveries.Add(new CommDelivery(target, channel, outcome, true, why));
            }

            // Slack is on by default for a person's own assignments and questions, once they have linked (SL3).
            if (!person.SlackLinked || !SlackRules.DirectEvents.Contains(type.Code)) continue;
            var choice = person.Modes.GetValueOrDefault(NotificationChannels.Slack, CommModes.AsItHappens);
            if (choice == CommModes.Off) continue;
            var (slackOutcome, slackWhy) =
                eventOff || switches.Off.Contains($"CHANNEL:{NotificationChannels.Slack}") ? (CommOutcomes.Suppressed, CommReasons.SwitchedOff)
                : person.Muted && !now ? (CommOutcomes.Suppressed, CommReasons.Muted)
                : choice == CommModes.Daily ? (CommOutcomes.Queued, CommReasons.Digest)
                : !now && person.Quiet is { } rest && NotificationRules.IsQuiet(rest, minuteOfDay) ? (DeliveryOutcomes.HeldQuietHours, CommReasons.Quiet)
                : (DeliveryOutcomes.Sent, CommReasons.Addressed);
            deliveries.Add(new CommDelivery(target, NotificationChannels.Slack, slackOutcome, true, slackWhy));
        }
        return deliveries;
    }
}
