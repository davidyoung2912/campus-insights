using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Domain;

/// <summary>The kinds of card SL1 posts (plan section 6.5). Several events can make one kind.</summary>
public static class SlackCardKinds
{
    /// <summary>A direct message, a daily summary and a shared record (SL3). None of them is followed or has buttons that act.</summary>
    public const string Direct = "DIRECT";
    public const string Digest = "DIGEST";
    public const string Share = "SHARE";
    /// <summary>An update in a channel shared with another organisation (SL5). Never followed, and takes no action.</summary>
    public const string Connect = "CONNECT";
    public const string ExceptionRaised = "EXCEPTION_RAISED";
    public const string ExceptionOverdue = "EXCEPTION_OVERDUE";
    public const string Finding = "FINDING";
    public const string DataFeed = "DATA_FEED";
    public const string Handoff = "REVIEW_HANDOFF";
    public const string Announcement = "ANNOUNCEMENT";
    /// <summary>Early warning (C5). Posted once, like other work.</summary>
    public const string KnockOn = "KNOCK_ON";
    public const string HeadsUp = "HEADS_UP";
    /// <summary>Incident cards (C6). They go only to the incident's own channel.</summary>
    public const string IncidentDeclared = "INCIDENT_DECLARED";
    public const string ReportLate = "SITREP_DUE";
    public const string ResidentSafety = "RESIDENT_SAFETY";
    public const string StoodDown = "INCIDENT_STOOD_DOWN";
}

public static class SlackCategories
{
    public const string Exception = "EXCEPTION";
    public const string Finding = "FINDING";
    public const string Data = "DATA";
    /// <summary>Work handed over from a review. It has no state to follow, so its card is posted once.</summary>
    public const string Work = "WORK";
    /// <summary>A staff announcement somebody chose to post (C4). Posted once, to the announcements channel.</summary>
    public const string Announcement = "ANNOUNCEMENT";
    public const string Incident = "INCIDENT";
}

public static class SlackPurposes
{
    public const string Critical = "CRITICAL";
    public const string Triage = "TRIAGE";
    public const string Region = "REGION";
    public const string Property = "PROPERTY";
    public const string Data = "DATA";
    public const string Duty = "DUTY";
    public const string Announce = "ANNOUNCE";
    /// <summary>A temporary channel for one incident (C6).</summary>
    public const string Incident = "INCIDENT";
    /// <summary>A temporary channel for one property's turn season (SL4).</summary>
    public const string Turn = "TURN";
    /// <summary>A channel shared with a vendor or a university partner (SL5). Nothing internal is routed to it.</summary>
    public const string Connect = "CONNECT";
}

public static class SlackStatuses
{
    public const string Pending = "PENDING";
    public const string Sent = "SENT";
    public const string Failed = "FAILED";
    /// <summary>No answer came back. Slack cannot say whether it arrived, so it is not resent without a person.</summary>
    public const string Unconfirmed = "UNCONFIRMED";
}

/// <summary>An approved channel (SLK-021). Keys stay inside the data layer and these rules.</summary>
public sealed record SlackBinding(long Key, string PurposeCode, long? RegionKey, long? PropertyKey, IReadOnlySet<string> Categories, string? MinSeverity, DateTime? ExpiresAtUtc, bool Active, string? DutyCode = null, Guid? IncidentId = null, bool External = false);

/// <summary>An administrator's override for one event (SLK-020). No row means the catalogue's default.</summary>
public sealed record SlackPolicy(bool Enabled, string? MinSeverity);

/// <summary>
/// Everything a card may say (SLK-027). There is deliberately no title, summary, person or amount here: what is not passed in cannot leave the app.
/// </summary>
public sealed record SlackCardFacts(string Kind, string? PropertyCode, string? PropertyName, string? SeverityCode, Guid? SubjectId, DateTime AsOfUtc, int? Count = null);

public sealed record SlackCard(string FallbackText, string BlocksJson);

/// <summary>What the API answered. <see cref="TimedOut"/> means nothing came back.</summary>
public sealed record SlackReply(bool Ok, string? Ts = null, string? Error = null, int? RetryAfterSeconds = null, bool TimedOut = false);

/// <summary>What to do with an outbox row after a try. <see cref="Revoked"/> means the installation's token no longer works.</summary>
public sealed record SlackNext(string StatusCode, int AttemptCount, DateTime? NextAttemptAtUtc, string? ErrorCode, bool Revoked = false);

/// <summary>Who gets a card, what it says and what happens when sending it fails (collaboration SL1). Pure.</summary>
public static class SlackRules
{
    public const int TemplateVersion = 1;
    /// <summary>Waits after a failed try, in seconds. Untuned starting values; after the last one the card is FAILED.</summary>
    public static readonly IReadOnlyList<int> BackoffSeconds = [30, 120, 600, 1800];
    /// <summary>Untuned. Used when a rate limit gives no Retry-After.</summary>
    public const int DefaultRetryAfterSeconds = 30;
    /// <summary>Untuned. How long a card waits before trying a revoked token again.</summary>
    public const int RevokedWaitSeconds = 300;

    public static string? KindOf(string eventCode) => eventCode switch
    {
        "EXCEPTION_OWNER" or "EXCEPTION" => SlackCardKinds.ExceptionRaised,
        "EXCEPTION_OVERDUE" => SlackCardKinds.ExceptionOverdue,
        "MYCROFT_FINDING" => SlackCardKinds.Finding,
        "DATA_FEED" => SlackCardKinds.DataFeed,
        "REVIEW_HANDOFF" => SlackCardKinds.Handoff,
        "KNOCKON_RAISED" => SlackCardKinds.KnockOn,
        "HEADSUP_RAISED" => SlackCardKinds.HeadsUp,
        "ANNOUNCEMENT" or "ANNOUNCEMENT_CONFIRM" => SlackCardKinds.Announcement,
        "INCIDENT_DECLARED" => SlackCardKinds.IncidentDeclared,
        "SITREP_DUE" => SlackCardKinds.ReportLate,
        "RESIDENT_SAFETY" => SlackCardKinds.ResidentSafety,
        "INCIDENT_STOOD_DOWN" => SlackCardKinds.StoodDown,
        // Events from the other apps (SL3) keep their event code as the card kind.
        _ => AppEvents.Find(eventCode)?.Code,
    };

    public static string CategoryOf(string kind) => kind switch
    {
        SlackCardKinds.Finding => SlackCategories.Finding,
        SlackCardKinds.DataFeed => SlackCategories.Data,
        SlackCardKinds.Handoff or SlackCardKinds.KnockOn or SlackCardKinds.HeadsUp => SlackCategories.Work,
        SlackCardKinds.Announcement => SlackCategories.Announcement,
        SlackCardKinds.IncidentDeclared or SlackCardKinds.ReportLate or SlackCardKinds.ResidentSafety or SlackCardKinds.StoodDown => SlackCategories.Incident,
        _ => AppEvents.Find(kind) is null ? SlackCategories.Exception : SlackCategories.Work,
    };

    /// <summary>A person's own assignments and questions (SL3). The message says only that something is waiting, so even an in-app-only event sends no content.</summary>
    public static readonly IReadOnlySet<string> DirectEvents = new HashSet<string>(StringComparer.Ordinal)
    {
        "ACTION_ASSIGNED", "ACTION_HANDOFF", "ACTION_REQUEST", "THREAD_QUESTION", "DUTY_HANDOFF", "CASE_LEAD_OFFER", "EXCEPTION_OWNER",
    };

    /// <summary>Untuned: the hour (UTC) after which the daily summary is sent.</summary>
    public const int DigestHourUtc = 13;

    /// <summary>When a direct message may go: now, or when the person's quiet hours end.</summary>
    public static DateTime AfterQuiet(DateTime nowUtc, QuietHours? quiet)
    {
        if (quiet is not { } q || !NotificationRules.IsQuiet(q, nowUtc.Hour * 60 + nowUtc.Minute)) return nowUtc;
        var minute = nowUtc.Hour * 60 + nowUtc.Minute;
        return nowUtc.Date.AddMinutes(minute).AddMinutes(((q.EndMinute - minute) % 1440 + 1440) % 1440);
    }

    private static SlackCard Short(string headline, IReadOnlyList<string> lines, string url, DateTime nowUtc)
    {
        var blocks = new List<object> { new { type = "header", text = new { type = "plain_text", text = $"Campus One | {headline}" } } };
        if (lines.Count > 0) blocks.Add(new { type = "section", text = new { type = "mrkdwn", text = string.Join("\n", lines) } });
        blocks.Add(new { type = "context", elements = new object[] { new { type = "mrkdwn", text = $"As of {nowUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC. Details are in Campus One." } } });
        blocks.Add(new { type = "actions", elements = new object[] { new { type = "button", action_id = SlackActionIds.Open, text = new { type = "plain_text", text = "Open" }, url } } });
        return new SlackCard(headline, JsonSerializer.Serialize(blocks));
    }

    /// <summary>A direct message: the event's catalogue label, a reference and a link. No title, name or text of the record.</summary>
    public static SlackCard Direct(CommEventType type, Guid? subjectId, string? route, string baseUrl, DateTime nowUtc)
    {
        var reference = subjectId is { } id ? $"*Reference:* {id.ToString("N")[..8].ToUpperInvariant()}" : null;
        return Short($"{type.Label}.", reference is null ? [] : [reference], baseUrl.TrimEnd('/') + (route ?? "/work"), nowUtc);
    }

    /// <summary>The daily summary: how many of each kind are waiting.</summary>
    public static SlackCard Digest(IReadOnlyList<(string Label, int Count)> kinds, string baseUrl, DateTime nowUtc)
    {
        var total = kinds.Sum(k => k.Count);
        var lines = kinds.OrderByDescending(k => k.Count).ThenBy(k => k.Label, StringComparer.Ordinal)
            .Select(k => string.Create(CultureInfo.InvariantCulture, $"• {Escape(k.Label)}: {k.Count}")).ToList();
        return Short(string.Create(CultureInfo.InvariantCulture, $"Daily summary: {total} waiting."), lines, baseUrl.TrimEnd('/') + "/work", nowUtc);
    }

    /// <summary>One scale over the severity words used by exceptions and findings. No severity ranks lowest.</summary>
    public static int SeverityRank(string? code) => code switch
    {
        "CRITICAL" => 4,
        "HIGH" => 3,
        "MEDIUM" or "MODERATE" => 2,
        "LOW" => 1,
        _ => 0,
    };

    public static bool Allowed(SlackPolicy? policy, string? severity)
        => policy is null || (policy.Enabled && SeverityRank(severity) >= SeverityRank(policy.MinSeverity));

    private static bool Takes(SlackBinding b, string category, string? severity, DateTime nowUtc)
        => b.Active && !b.External && (b.ExpiresAtUtc is null || b.ExpiresAtUtc > nowUtc) && b.Categories.Contains(category) && SeverityRank(severity) >= SeverityRank(b.MinSeverity);

    /// <summary>
    /// The property's channel, else its region's, else triage. A critical finding also goes to the critical channel. Data problems go to the data channel.
    /// </summary>
    public static IReadOnlyList<SlackBinding> Choose(string kind, string? severity, long? propertyKey, long? regionKey, IReadOnlyList<SlackBinding> bindings, DateTime nowUtc, Guid? subjectId = null)
    {
        var category = CategoryOf(kind);
        var usable = bindings.Where(b => Takes(b, category, severity, nowUtc)).OrderBy(b => b.Key).ToList();
        if (category == SlackCategories.Announcement) return usable.Where(b => b.PurposeCode == SlackPurposes.Announce).Take(1).ToList();
        if (category == SlackCategories.Incident) return usable.Where(b => b.PurposeCode == SlackPurposes.Incident && b.IncidentId == subjectId).Take(1).ToList();
        if (category == SlackCategories.Data) return usable.Where(b => b.PurposeCode == SlackPurposes.Data).Take(1).ToList();

        // While a property has a turn channel, its turn events go there.
        if (AppEvents.Find(kind) is { Duty: "TURNS" } && usable.FirstOrDefault(b => b.PurposeCode == SlackPurposes.Turn && b.PropertyKey == propertyKey) is { } season)
            return [season];

        // Some app events belong to a team, not a place.
        if (AppEvents.Find(kind) is { DutyChannel: true } app && usable.FirstOrDefault(b => b.PurposeCode == SlackPurposes.Duty && b.DutyCode == app.Duty) is { } team)
            return [team];

        var home = (propertyKey is null ? null : usable.FirstOrDefault(b => b.PurposeCode == SlackPurposes.Property && b.PropertyKey == propertyKey))
            ?? (regionKey is null ? null : usable.FirstOrDefault(b => b.PurposeCode == SlackPurposes.Region && b.RegionKey == regionKey))
            ?? usable.FirstOrDefault(b => b.PurposeCode == SlackPurposes.Triage);
        var chosen = new List<SlackBinding>();
        if (home is not null) chosen.Add(home);
        if (kind == SlackCardKinds.Finding && severity == "CRITICAL" && usable.FirstOrDefault(b => b.PurposeCode == SlackPurposes.Critical) is { } critical) chosen.Add(critical);
        return chosen;
    }

    /// <summary>One card per kind, record and channel, however many people were told (SLK-024).</summary>
    public static string DedupText(string kind, Guid? subjectId, long bindingKey)
        => string.Create(CultureInfo.InvariantCulture, $"{kind}:{subjectId:N}:{bindingKey}");

    public static string Reference(string kind, Guid? subjectId)
    {
        if (kind == SlackCardKinds.Connect) return subjectId is { } publication ? SlackConnectRules.Reference(publication) : "PB";
        var prefix = CategoryOf(kind) switch { SlackCategories.Finding => "FN", SlackCategories.Data => "DF", SlackCategories.Work => "WK", SlackCategories.Announcement => "AN", SlackCategories.Incident => "INC", _ => "EX" };
        return subjectId is { } id ? $"{prefix}-{id.ToString("N")[..8].ToUpperInvariant()}" : prefix;
    }

    /// <summary>The in-app page the button opens. It asks for sign-in and checks access there.</summary>
    public static string Route(string kind, Guid? subjectId) => kind switch
    {
        SlackCardKinds.Finding when subjectId is { } id => $"/findings/{id:D}",
        SlackCardKinds.ExceptionRaised or SlackCardKinds.ExceptionOverdue when subjectId is { } id => $"/work/exceptions/{id:D}",
        SlackCardKinds.Announcement when subjectId is { } id => $"/work/announcements/{id:D}",
        SlackCardKinds.KnockOn or SlackCardKinds.HeadsUp => "/work/ahead",
        SlackCardKinds.IncidentDeclared or SlackCardKinds.ReportLate or SlackCardKinds.ResidentSafety or SlackCardKinds.StoodDown when subjectId is { } id => $"/work/incidents/{id:D}",
        _ => "/work",
    };

    private static string Headline(string kind) => kind switch
    {
        SlackCardKinds.ExceptionRaised => "An exception needs an owner's attention.",
        SlackCardKinds.ExceptionOverdue => "An exception missed its response time.",
        SlackCardKinds.Finding => "Mycroft has a finding.",
        SlackCardKinds.Handoff => "Work was handed over from a review.",
        SlackCardKinds.Announcement => "A staff announcement was published.",
        SlackCardKinds.KnockOn => "Something may affect your work.",
        SlackCardKinds.HeadsUp => "A heads-up was raised.",
        SlackCardKinds.IncidentDeclared => "An incident was declared.",
        SlackCardKinds.ReportLate => "A situation report is late.",
        SlackCardKinds.ResidentSafety => "An urgent resident report came in.",
        SlackCardKinds.StoodDown => "The incident was stood down.",
        _ => AppEvents.Find(kind)?.Headline ?? "A data feed needs attention.",
    };

    /// <summary>Slack's own escaping for text inside a block.</summary>
    internal static string Escape(string text) => text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");

    /// <summary>Block Kit JSON with a text fallback (SLK-022). <paramref name="baseUrl"/> makes the link absolute; empty keeps the in-app route.</summary>
    public static SlackCard Compose(SlackCardFacts facts, string baseUrl, bool allowActions = false, string stage = SlackStates.Open)
    {
        var headline = Headline(facts.Kind);
        var reference = Reference(facts.Kind, facts.SubjectId);
        var fields = new List<string>();
        if (facts.PropertyCode is { } code) fields.Add($"*Property:* {Escape(facts.PropertyName ?? code)} ({Escape(code)})");
        if (facts.SeverityCode is { } severity) fields.Add($"*Severity:* {Escape(severity)}");
        if (facts.Count is { } count) fields.Add(string.Create(CultureInfo.InvariantCulture, $"*Count:* {count}"));
        fields.Add($"*Reference:* {reference}");

        var url = baseUrl.TrimEnd('/') + Route(facts.Kind, facts.SubjectId);
        var buttons = new List<object>();
        if (allowActions && stage != SlackStates.Closed && facts.SubjectId is { } subject)
        {
            object Act(string id, string label) => new { type = "button", action_id = id, value = subject.ToString("D"), text = new { type = "plain_text", text = label } };
            if (CategoryOf(facts.Kind) == SlackCategories.Exception)
            {
                if (stage == SlackStates.Open) buttons.Add(Act(SlackActionIds.AcknowledgeException, "Acknowledge"));
                buttons.Add(Act(SlackActionIds.AssignToMe, "Assign to me"));
            }
            else if (CategoryOf(facts.Kind) == SlackCategories.Finding && stage == SlackStates.Open)
                buttons.Add(Act(SlackActionIds.AcknowledgeFinding, "Acknowledge"));
        }
        if (CategoryOf(facts.Kind) == SlackCategories.Finding && facts.SubjectId is not null)
            buttons.Add(new { type = "button", action_id = SlackActionIds.Evidence, text = new { type = "plain_text", text = "View evidence" }, url = url + "#evidence" });
        buttons.Add(new { type = "button", action_id = SlackActionIds.Open, text = new { type = "plain_text", text = "Open" }, url });
        if (stage != SlackStates.Open) fields.Add($"*Status:* {SlackStates.Label(stage)}");

        var blocks = new object[]
        {
            new { type = "header", text = new { type = "plain_text", text = $"Campus One | {headline}" } },
            new { type = "section", text = new { type = "mrkdwn", text = string.Join("\n", fields) } },
            new { type = "context", elements = new object[] { new { type = "mrkdwn", text = $"As of {facts.AsOfUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC. Details are in Campus One." } } },
            new { type = "actions", elements = buttons },
        };
        var place = facts.PropertyCode is null ? "" : $" {facts.PropertyCode}.";
        return new SlackCard($"{headline}{place} {reference}", JsonSerializer.Serialize(blocks));
    }

    /// <summary>What to do with a row that has had <paramref name="attemptCount"/> counted tries before this one (SLK-025, SLK-026).</summary>
    public static SlackNext Next(SlackReply reply, int attemptCount, DateTime nowUtc)
    {
        if (reply.TimedOut) return new SlackNext(SlackStatuses.Unconfirmed, attemptCount + 1, null, "timeout");
        if (reply.Ok) return new SlackNext(SlackStatuses.Sent, attemptCount + 1, null, null);
        switch (reply.Error)
        {
            // Waiting out a rate limit is not a failed try.
            case "ratelimited":
                return new SlackNext(SlackStatuses.Pending, attemptCount, nowUtc.AddSeconds(reply.RetryAfterSeconds ?? DefaultRetryAfterSeconds), reply.Error);
            case "token_revoked" or "invalid_auth" or "account_inactive":
                return new SlackNext(SlackStatuses.Pending, attemptCount, nowUtc.AddSeconds(RevokedWaitSeconds), reply.Error, Revoked: true);
            case "service_unavailable" or "internal_error" or "fatal_error":
                return attemptCount < BackoffSeconds.Count
                    ? new SlackNext(SlackStatuses.Pending, attemptCount + 1, nowUtc.AddSeconds(BackoffSeconds[attemptCount]), reply.Error)
                    : new SlackNext(SlackStatuses.Failed, attemptCount + 1, null, reply.Error);
            default:
                return new SlackNext(SlackStatuses.Failed, attemptCount + 1, null, reply.Error ?? "unknown_error");
        }
    }
}
