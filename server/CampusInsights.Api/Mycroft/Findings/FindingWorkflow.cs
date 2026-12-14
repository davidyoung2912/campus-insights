namespace CampusInsights.Api.Mycroft.Findings;

/// <summary>
/// What a person may do on a finding screen (M5), pure. Acknowledging already exists (M3). A comment is for anyone in the audience; an assignment is made by someone who owns or acts on the
/// finding and goes only to someone already in its audience, so assigning never widens who can see a number.
/// </summary>
public static class FindingWorkflow
{
    public const string Comment = "COMMENT";
    public const string Assignment = "ASSIGNMENT";
    public const int MaxTextChars = 500;

    /// <summary>The audience classes that can hand a finding to someone else.</summary>
    public static bool CanAssign(string? audienceClass) => audienceClass is AudienceRules.Owner or AudienceRules.Action or AudienceRules.Escalate;

    /// <summary>A reason the text cannot be saved, or null. Control characters are refused; the text is stored as typed (it is shown, never interpreted).</summary>
    public static string? TextProblem(string? text, bool required)
    {
        var t = text?.Trim() ?? "";
        if (t.Length == 0) return required ? "Write something first." : null;
        if (t.Length > MaxTextChars) return $"Keep it to {MaxTextChars} characters.";
        if (t.Any(c => char.IsControl(c) && c is not ('\n' or '\r' or '\t'))) return "That text contains characters that cannot be saved.";
        return null;
    }

    public static string Clean(string? text) => (text ?? "").Trim();

    /// <summary>Handing a finding to someone starts the work on it: an active, acknowledged or reopened finding becomes In progress; any other state is left alone.</summary>
    public static string StateAfterAssignment(string state) =>
        state is FindingStates.Active or FindingStates.Acknowledged or FindingStates.Reopened ? FindingStates.InProgress : state;
}
