namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Connect resource and calendar links and relayed emergency notices (CON5, docs/campus-ecosystem-plan.md section 9). Pure rules. A link reaches Campus Living and Campus Family
/// only after Campus staff add it and a second person approves it, and only while the agreement's access is in force and permits RESOURCE_LINKS. An emergency notice is a relay: the
/// designated system (the university's alert system, the city, or property operations) stays the originator, and the relay always carries its source, the time it was issued, the time
/// it was relayed and a freshness label worked out on read. A relayed notice is never a service notice and is never worded by this product. Starting values are named constants and untuned.
/// </summary>
public static class ConnectRelayRules
{
    public const int Version = 1;

    public const int LinkTitleMax = 80, UrlMax = 300;

    /// <summary>A relayed notice is "current" for this many hours after it was relayed. A starting value, untuned.</summary>
    public const int CurrentHours = 6;

    /// <summary>A relayed notice older than this many hours since it was issued is not accepted, and one past its end time is not shown. A starting value, untuned.</summary>
    public const int MaxLifetimeHours = 72;

    /// <summary>How far ahead of the clock an issue time may be, for clocks that differ a little.</summary>
    public const int ClockSkewMinutes = 5;

    public const string Resource = "RESOURCE", Calendar = "CALENDAR";
    public const string Draft = "DRAFT", Approved = "APPROVED", Withdrawn = "WITHDRAWN";
    public const string NoticeActive = "ACTIVE", NoticeCleared = "CLEARED";
    public const string Current = "CURRENT", Earlier = "EARLIER";

    public static readonly IReadOnlyList<string> LinkKinds = [Resource, Calendar];
    public static readonly IReadOnlyList<string> NoticeCategories = ["CLOSURE", "WEATHER", "SAFETY", "OUTAGE"];
    public static readonly IReadOnlyList<string> Sources = ["UNIVERSITY_ALERT", "CITY_ALERT", "PROPERTY_OPS"];

    public static string KindTitle(string code) => code switch { Resource => "Resource", Calendar => "Calendar", _ => code };

    public static string StatusTitle(string code) => code switch { Draft => "Waiting for approval", Approved => "Approved", Withdrawn => "Withdrawn", _ => code };

    public static string CategoryTitle(string code) => code switch
    {
        "CLOSURE" => "Closure", "WEATHER" => "Severe weather", "SAFETY" => "Safety alert", "OUTAGE" => "Utility outage", _ => code,
    };

    public static string SourceTitle(string code) => code switch
    {
        "UNIVERSITY_ALERT" => "The university's alert system", "CITY_ALERT" => "The city's emergency service", "PROPERTY_OPS" => "Property operations", _ => code,
    };

    public static string? KindProblem(string? kind) => kind is not null && LinkKinds.Contains(kind) ? null : "Choose a resource or a calendar.";

    public static string? TitleProblem(string? title)
    {
        var t = title?.Trim();
        if (string.IsNullOrEmpty(t)) return "Give it a title.";
        if (t.Length > LinkTitleMax) return $"The title can be at most {LinkTitleMax} characters.";
        return t.Any(ch => char.IsControl(ch) || ch is '<' or '>') ? "The title can use plain letters, numbers and punctuation only." : null;
    }

    /// <summary>
    /// A link must be a plain https address of a named site: no sign-in details in it, no other port, no raw IP address, no spaces. This is a check of shape, not of the page behind it;
    /// the second person's approval is the check of the page.
    /// </summary>
    public static string? UrlProblem(string? url)
    {
        var t = url?.Trim();
        if (string.IsNullOrEmpty(t)) return "Give the address of the page.";
        if (t.Length > UrlMax) return $"The address can be at most {UrlMax} characters.";
        if (t.Any(ch => char.IsWhiteSpace(ch) || char.IsControl(ch))) return "An address has no spaces.";
        if (!Uri.TryCreate(t, UriKind.Absolute, out var u)) return "That is not a full web address.";
        if (u.Scheme != Uri.UriSchemeHttps) return "Only secure (https) addresses are allowed.";
        if (!string.IsNullOrEmpty(u.UserInfo)) return "An address cannot carry a sign-in name or password.";
        if (!u.IsDefaultPort) return "An address cannot name another port.";
        if (u.HostNameType != UriHostNameType.Dns || !u.Host.Contains('.')) return "Use the name of a site, not an IP address.";
        return null;
    }

    /// <summary>The site name shown beside a link so a person sees where it goes. Lower case, without a leading "www.". Empty when the address is not valid.</summary>
    public static string HostOf(string? url)
    {
        if (!Uri.TryCreate(url?.Trim(), UriKind.Absolute, out var u)) return "";
        var h = u.Host.ToLowerInvariant();
        return h.StartsWith("www.", StringComparison.Ordinal) ? h[4..] : h;
    }

    /// <summary>Whether a link is shown to residents and family: approved only.</summary>
    public static bool LinkShown(string status) => status == Approved;

    /// <summary>The second person rule: the one who approves is not the one who added it. Null when allowed.</summary>
    public static string? ApprovalProblem(string status, long creatorKey, long approverKey)
    {
        if (status != Draft) return "Only a link waiting for approval can be approved.";
        return creatorKey == approverKey ? "A link is approved by someone other than the person who added it." : null;
    }

    public static string? CategoryProblem(string? category) => category is not null && NoticeCategories.Contains(category) ? null : "Choose the kind of notice.";

    public static string? SourceProblem(string? source) => source is not null && Sources.Contains(source) ? null : "Choose the system the notice came from.";

    /// <summary>The note adds a short plain sentence of the source's own wording. At most 200 characters, with no email address or link (a resident reads it).</summary>
    public static string? NoteProblem(string? note)
    {
        var t = note?.Trim();
        return string.IsNullOrEmpty(t) ? "Give the source's own short wording." : ConnectObligationRules.NoteProblem(t);
    }

    /// <summary>The issue time is the source's own. It cannot be in the future (beyond a small skew) and not older than the longest life of a notice.</summary>
    public static string? IssuedProblem(DateTime issuedUtc, DateTime nowUtc)
    {
        if (issuedUtc > nowUtc.AddMinutes(ClockSkewMinutes)) return "The issue time cannot be in the future.";
        return issuedUtc < nowUtc.AddHours(-MaxLifetimeHours) ? $"A notice older than {MaxLifetimeHours} hours is not relayed." : null;
    }

    /// <summary>An end time must be after the issue time and within the longest life of a notice. A relay with no end time ends at the longest life.</summary>
    public static string? EndsProblem(DateTime issuedUtc, DateTime? endsUtc)
    {
        if (endsUtc is not { } e) return null;
        if (e <= issuedUtc) return "The end time must be after the issue time.";
        return e > issuedUtc.AddHours(MaxLifetimeHours) ? $"A notice can run for at most {MaxLifetimeHours} hours." : null;
    }

    public static DateTime EffectiveEnd(DateTime issuedUtc, DateTime? endsUtc) => endsUtc ?? issuedUtc.AddHours(MaxLifetimeHours);

    /// <summary>A notice is shown while it is active, has been issued and has not passed its end.</summary>
    public static bool NoticeShown(string status, DateTime issuedUtc, DateTime? endsUtc, DateTime nowUtc) =>
        status == NoticeActive && issuedUtc <= nowUtc && EffectiveEnd(issuedUtc, endsUtc) > nowUtc;

    /// <summary>CURRENT when relayed within <see cref="CurrentHours"/> hours, otherwise EARLIER ("check the source for the latest").</summary>
    public static string Freshness(DateTime relayedUtc, DateTime nowUtc) => (nowUtc - relayedUtc).TotalHours <= CurrentHours ? Current : Earlier;

    public static string FreshnessLabel(string freshness) => freshness == Current ? "Relayed recently" : "Relayed earlier. Check the source for the latest.";

    /// <summary>An emergency contact in Campus Family hears about emergencies only, so sees notices but not links. Everyone else sees both.</summary>
    public static bool FamilyLinksShown(string relationshipCode) => relationshipCode != "EMERGENCY";
}
