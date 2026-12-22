namespace CampusInsights.Api.Domain;

/// <summary>Meetings that carry themselves (collaboration C8, MTG-01 to MTG-06).</summary>
public static class MeetingRules
{
    public const string Facilitator = "FACILITATOR";
    public const string Attendee = "ATTENDEE";

    public const string Proposed = "PROPOSED";
    public const string Accepted = "ACCEPTED";
    public const string Dropped = "DROPPED";
    public const string Done = "DONE";

    public const string Manual = "MANUAL";
    public const string Case = "CASE";
    public const string Escalation = "ESCALATION";
    public const string Overdue = "OVERDUE";
    public const string Change = "CHANGE";
    public const string Decision = "DECISION";

    // Starting values, untuned.
    public const int MaxAttendees = 12;
    public const int MaxSuggestions = 10;
    public const int MaxTopics = 30;
    public const int MaxTitle = 160;
    /// <summary>How far back a change counts when the meeting has never been held.</summary>
    public const int ChangeDays = 14;

    public static bool ValidState(string? state) => state is Accepted or Dropped or Done or Proposed;

    public sealed record Suggestion(string SourceCode, Guid SubjectId, string Title, string Route);

    /// <summary>Drops what was already accepted or dropped, keeps one line a subject, and caps the list. The order given is the order of importance.</summary>
    public static IReadOnlyList<Suggestion> Suggest(IEnumerable<Suggestion> found, IReadOnlySet<Guid> known) =>
        found.Where(s => !known.Contains(s.SubjectId)).DistinctBy(s => s.SubjectId).Take(MaxSuggestions).ToList();
}
