namespace CampusInsights.Api.Domain;

/// <summary>
/// One composer over the broadcast stores (collaboration C4, BRD-01..04, 06). Staff announcements live in <c>app.Announcement</c>; resident and family ones are written to the
/// store those people already read when they are published. Pure.
/// </summary>
public static class AnnouncementRules
{
    public const string Staff = "STAFF";
    public const string Residents = "RESIDENTS";
    public const string Families = "FAMILIES";

    public const string Property = "PROPERTY";
    public const string Region = "REGION";
    public const string Company = "COMPANY";

    public const string Pending = "PENDING";
    public const string Published = "PUBLISHED";
    public const string Returned = "RETURNED";
    public const string Withdrawn = "WITHDRAWN";

    public static readonly IReadOnlyList<string> Audiences = [Staff, Residents, Families];
    public static readonly IReadOnlyList<string> Scopes = [Property, Region, Company];
    public static readonly IReadOnlyList<(string Code, string Label)> Sources = [("RULE", "A rule"), ("FEE", "A fee"), ("RATE", "A rate"), ("PLAYBOOK", "A playbook")];

    /// <summary>Starting values, untuned. Title and body match the resident announcement store.</summary>
    public const int MaxTitle = 80, MaxBody = 400, MaxSource = 120, MaxQuestion = 300, MaxAnswer = 600, MaxDays = 180;

    /// <summary>BRD-01: a second person approves anything company-wide or leaving the staff.</summary>
    public static bool NeedsApproval(string audience, string scope) => audience != Staff || scope == Company;

    /// <summary>BRD-06: only a staff announcement may reach Slack.</summary>
    public static bool MayPostToSlack(string audience) => audience == Staff;

    public static string? Problem(string? audience, string? scope, string? title, string? body, DateOnly effective, DateOnly expiry, DateOnly today,
        bool needsConfirm, bool postToSlack, string? dutyCode, string? sourceType, string? sourceText)
    {
        if (audience is null || !Audiences.Contains(audience)) return "Choose who it is for.";
        if (scope is null || !Scopes.Contains(scope)) return "Choose where it applies.";
        if (title?.Trim() is not { Length: > 0 and <= MaxTitle }) return $"Give it a title of up to {MaxTitle} characters.";
        if (body?.Trim() is not { Length: > 0 and <= MaxBody }) return $"Write the message in up to {MaxBody} characters.";
        if (expiry < effective || expiry < today) return "The end date must not be before the start date or today.";
        if (expiry.DayNumber - effective.DayNumber > MaxDays) return $"An announcement runs for at most {MaxDays} days.";
        if (audience != Staff && needsConfirm) return "Only staff can be asked to confirm.";
        if (postToSlack && !MayPostToSlack(audience)) return "A resident or family announcement is never posted to Slack.";
        if (dutyCode is not null && (audience != Staff || !ResponsibilityRules.IsDuty(dutyCode))) return "Choose a duty for a staff announcement only.";
        if (sourceType is null != string.IsNullOrWhiteSpace(sourceText)) return "Name both the kind of source and the record.";
        if (sourceType is not null && (!Sources.Any(s => s.Code == sourceType) || sourceText!.Trim().Length > MaxSource)) return "Choose a source from the list.";
        return null;
    }

    /// <summary>Coverage is shown by place, never by person (BRD-02).</summary>
    public static int Percent(int confirmed, int asked) => asked <= 0 ? 0 : (int)Math.Floor(confirmed * 100d / asked);
}
