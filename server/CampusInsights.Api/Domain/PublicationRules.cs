using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>Publishing outward to a vendor, a university partner or an owner (collaboration C9, EXT and CNV-12). Pure rules; a problem method returns the problem, or null.</summary>
public static class PublicationRules
{
    public const string CrewJob = "CREW_JOB", ConnectPackage = "CONNECT_PACKAGE", Owner = "OWNER";
    public static readonly IReadOnlyList<string> Kinds = [CrewJob, ConnectPackage, Owner];

    /// <summary>Starting values, untuned.</summary>
    public const int MaxText = 1000;
    public const int MaxTitle = 160;
    public const int MaxNote = 500;
    public const int MaxVendorWaiting = 3;
    public const int ReplyWorkingDays = 2;
    public const int ListLimit = 50;

    public const string Withdrawn = "(withdrawn)";

    /// <summary>What a publication may say. Vendors and partners never exchange contacts or links; an owner publication carries a title.</summary>
    public static Dictionary<string, string[]> Problems(string? kind, string? title, string? text, DateOnly? replyBy, bool hasSnapshot, DateOnly today)
    {
        var errors = new Dictionary<string, string[]>();
        if (kind is null || !Kinds.Contains(kind)) errors["kind"] = ["Choose who this is for."];
        var body = (text ?? "").Trim();
        if (body.Length == 0) errors["text"] = ["Write what they should read."];
        else if (body.Length > MaxText) errors["text"] = [$"Keep it to {MaxText} characters."];
        else if (HoldsContactOrLink(body)) errors["text"] = ["Leave out email addresses, phone numbers and links."];
        var head = (title ?? "").Trim();
        if (kind == Owner)
        {
            if (head.Length is 0 or > MaxTitle) errors["title"] = [$"Give a title of at most {MaxTitle} characters."];
        }
        else
        {
            if (head.Length > 0) errors["title"] = ["Only an owner publication has a title."];
            if (hasSnapshot) errors["snapshotId"] = ["Only an owner publication carries a snapshot."];
        }
        if (replyBy < today) errors["replyBy"] = ["That date has passed."];
        return errors;
    }

    public static bool HoldsContactOrLink(string text) =>
        CrewJobRules.HoldsContact(text) || text.Contains("://", StringComparison.Ordinal) || text.Contains("www.", StringComparison.OrdinalIgnoreCase);

    public static string? NoteProblem(string? text)
    {
        var t = (text ?? "").Trim();
        return t.Length == 0 ? "Write something first."
            : t.Length > MaxNote ? $"Keep it to {MaxNote} characters."
            : HoldsContactOrLink(t) ? "Leave out email addresses, phone numbers and links." : null;
    }

    /// <summary>EXT-04: nothing new is published once a job is closed or the vendor company is not active.</summary>
    public static string? CrewClosed(string jobState, bool companyActive) =>
        !companyActive ? "The vendor company is not active."
        : jobState is CrewJobRules.Declined or CrewJobRules.Expired ? "This job is closed." : null;

    /// <summary>EXT-04: nothing new is published once the agreement's access is not in force, or before the package is approved.</summary>
    public static string? ConnectClosed(string agreementState, string packageStatus) =>
        !ConnectPackageRules.PartnerMaySee(packageStatus) ? "The partner cannot see this package."
        : ConnectRules.InForce(agreementState) ? null : ConnectRules.Reason(agreementState) ?? "Access under this agreement is not in force.";

    /// <summary>EXT-05: when Campus's reply to their message is due, counting working days only.</summary>
    public static DateTime ReplyDue(DateTime theirMessageUtc) =>
        ResponseTargets.AddWorkingHours(theirMessageUtc, ReplyWorkingDays * (ResponseTargets.DayEndHour - ResponseTargets.DayStartHour), everyDay: false);

    /// <summary>What the other side is told about the reply they are waiting for; null when nothing waits.</summary>
    public static string? ReplyNote(DateTime? oldestWaitingUtc, DateTime nowUtc)
    {
        if (oldestWaitingUtc is not { } since) return null;
        var due = ReplyDue(since);
        var day = due.ToString("d MMM", CultureInfo.InvariantCulture);
        return nowUtc > due ? $"Campus's reply was due on {day}." : $"Campus aims to reply by {day}.";
    }

    /// <summary>The oldest of their messages written after the last Campus one; null when Campus spoke last.</summary>
    public static DateTime? OldestWaiting(IEnumerable<(bool FromStaff, DateTime AtUtc)> oldestFirst)
    {
        DateTime? waiting = null;
        foreach (var (fromStaff, at) in oldestFirst)
            waiting = fromStaff ? null : waiting ?? at;
        return waiting;
    }

    /// <summary>CNV-12: a vendor may have several questions waiting, as a partner may, and no more.</summary>
    public static string? VendorAskProblem(IEnumerable<(bool FromStaff, DateTime AtUtc)> oldestFirst)
    {
        var waiting = 0;
        foreach (var (fromStaff, _) in oldestFirst) waiting = fromStaff ? 0 : waiting + 1;
        return waiting >= MaxVendorWaiting ? $"{MaxVendorWaiting} of your questions are still waiting for a reply. Wait for the property team to answer before asking another." : null;
    }

    /// <summary>The text the other side reads: a withdrawn publication says only that, and a date asked for is said in words.</summary>
    public static string Shown(string text, DateOnly? replyBy, bool withdrawn) =>
        withdrawn ? Withdrawn : replyBy is { } d ? $"{text} Please reply by {d.ToString("d MMM", CultureInfo.InvariantCulture)}." : text;
}
