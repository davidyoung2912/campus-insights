namespace CampusInsights.Api.Domain;

/// <summary>
/// Resident-controlled sharing (FAM6, docs/campus-family-personas-plan.md). Pure rules: which topics a resident may share with a family supporter or a move-in delegate, how long an access
/// may last and when it has ended. A relationship is not permission: with no topic granted the other person sees only public information.
/// </summary>
public static class FamilySharingRules
{
    public const string Supporter = "SUPPORTER", Delegate = "DELEGATE";
    public const string MoveInStatus = "MOVE_IN_STATUS", MoveInLogistics = "MOVE_IN_LOGISTICS", MoveInTasks = "MOVE_IN_TASKS", MoveInPickup = "MOVE_IN_PICKUP";

    /// <summary>What an access log entry names when the person opened the list of what is shared with them.</summary>
    public const string ScopeViewed = "SCOPE";

    /// <summary>The longest an access may be given for, in days. Starting values, untuned.</summary>
    public const int SupporterMaxDays = 180, DelegateMaxDays = 90;

    public const int MinPurposeLength = 5, MaxPurposeLength = 200;

    public sealed record Topic(string Code, string Label, string Explanation, IReadOnlyList<string> Roles);

    public static readonly IReadOnlyList<Topic> Topics =
    [
        new(MoveInStatus, "Move-in progress", "Whether an arrival time is booked and how far your move-in checklist has got. No item names.", [Supporter, Delegate]),
        new(MoveInLogistics, "Arrival appointment", "The day, time and place of your booked move-in slot.", [Supporter, Delegate]),
        new(MoveInTasks, "Tasks you give them", "Move-in tasks you assign to this person, and whether they are done.", [Supporter, Delegate]),
        new(MoveInPickup, "Key or item pickup", "A one-time task code for collecting what you name. It opens no door.", [Delegate]),
    ];

    public static bool IsShareRole(string? code) => code is Supporter or Delegate;

    public static IReadOnlyList<Topic> TopicsFor(string code) => Topics.Where(t => t.Roles.Contains(code)).ToList();

    public static int MaxDays(string code) => code == Delegate ? DelegateMaxDays : SupporterMaxDays;

    /// <summary>The instant access ends: the start of the day after the last day chosen.</summary>
    public static DateTime? EndUtcFor(DateOnly? lastDay) => lastDay?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

    public static DateOnly? LastDayFor(DateTime? endUtc) => endUtc is { } e ? DateOnly.FromDateTime(e.AddTicks(-1)) : null;

    /// <summary>ACTIVE, EXPIRED (its end has passed, or it was to end at move-in and move-in day is over) or ENDED (stopped by someone).</summary>
    public static string Status(string stored, DateTime? endUtc, bool endsAtMoveIn, DateOnly moveInDate, DateOnly today, DateTime nowUtc)
    {
        if (stored == "REVOKED") return "ENDED";
        if (stored == "EXPIRED" || (endUtc is { } e && e <= nowUtc) || (endsAtMoveIn && today > moveInDate)) return "EXPIRED";
        return "ACTIVE";
    }

    /// <summary>
    /// The problems with what a resident asks to share, by field. <paramref name="accessToday"/> is the real date (access expiry is real time); <paramref name="businessToday"/> is the date
    /// the move-in is measured against.
    /// </summary>
    public static IReadOnlyDictionary<string, string[]> Check(
        string? relationshipCode, IReadOnlyList<string>? topics, string? purpose, DateOnly? lastDay, bool endsAtMoveIn, DateOnly accessToday, DateOnly businessToday, DateOnly moveInDate)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsShareRole(relationshipCode))
        {
            errors["relationshipCode"] = ["Choose a family supporter or a move-in delegate."];
            return errors;
        }
        var allowed = TopicsFor(relationshipCode!).Select(t => t.Code).ToHashSet(StringComparer.Ordinal);
        if (topics is null) errors["topics"] = ["Choose what to share. An empty list shares nothing private."];
        else if (topics.Any(t => !allowed.Contains(t))) errors["topics"] = ["One of these cannot be shared with this person."];
        var p = purpose?.Trim() ?? "";
        if (p.Length < MinPurposeLength || p.Length > MaxPurposeLength) errors["purpose"] = [$"Say why, in {MinPurposeLength} to {MaxPurposeLength} characters."];
        if (endsAtMoveIn)
        {
            if (relationshipCode != Delegate) errors["endsAtMoveIn"] = ["Only a move-in delegate's access can end at move-in."];
            else if (businessToday > moveInDate) errors["endsAtMoveIn"] = ["Your move-in day has passed. Choose an end date."];
            else if (lastDay is not null) errors["lastDay"] = ["Choose an end date or move-in, not both."];
        }
        else if (lastDay is not { } d) errors["lastDay"] = ["Choose the last day of their access."];
        else if (d < accessToday) errors["lastDay"] = ["The last day cannot be in the past."];
        else if (d > accessToday.AddDays(MaxDays(relationshipCode!))) errors["lastDay"] = [$"Choose a day within {MaxDays(relationshipCode!)} days."];
        return errors;
    }
}
