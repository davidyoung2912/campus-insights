namespace CampusInsights.Api.Domain;

/// <summary>The community assistant's words and limits (LVP5). Every number is a starting value and untuned. Courses, templates and contacts are fictional.</summary>
public static class AssistantRules
{
    public const int MinNote = 3, MaxNote = 200, CodeMinutes = 10, EventDaysAhead = 30;
    /// <summary>The version of the inspection lists. A device draft made against an older version is refused.</summary>
    public const int ListVersion = 1;

    public static readonly IReadOnlyDictionary<string, string> ShiftRequestKinds = new Dictionary<string, string> { ["SWAP"] = "Ask to swap", ["ABSENCE"] = "Report an absence" };
    public static readonly IReadOnlyDictionary<string, string> Audiences = new Dictionary<string, string> { ["BUILDING"] = "Whole building", ["FLOOR_1"] = "Floor 1", ["FLOOR_2"] = "Floor 2" };
    public static readonly IReadOnlyDictionary<string, string> Places = new Dictionary<string, string> { ["LOBBY"] = "Lobby", ["LOUNGE"] = "Study lounge", ["LAUNDRY"] = "Laundry room", ["COURTYARD"] = "Courtyard", ["RESIDENCE"] = "Residence floor", ["OUTSIDE"] = "Outside the property" };
    public static readonly IReadOnlyDictionary<string, string> Urgencies = new Dictionary<string, string> { ["NOW"] = "Now", ["TODAY"] = "Today", ["WEEK"] = "This week" };

    public sealed record ConcernCategory(string Code, string Label, string RouteTo);
    public static readonly IReadOnlyList<ConcernCategory> Concerns =
    [
        new("SAFETY", "Safety", "On-call safety staff"),
        new("MEDICAL", "Medical", "Emergency services and on-call staff"),
        new("WELLBEING", "Wellbeing", "Trained wellbeing staff"),
        new("CONDUCT", "Conduct", "Resident experience manager"),
        new("FACILITIES", "Building problem", "Maintenance team"),
    ];
    public static ConcernCategory? Concern(string? code) => Concerns.FirstOrDefault(c => c.Code == code);

    public sealed record Area(string Code, string Label, IReadOnlyList<(string Code, string Label)> Items);
    public static readonly IReadOnlyList<Area> Areas =
    [
        new("LOBBY", "Lobby", [("DOOR", "Entry door closes and locks"), ("LIGHTS", "Lights work"), ("FLOOR", "Floor is clear and dry"), ("BOARD", "Notice board is current")]),
        new("LOUNGE", "Study lounge", [("LIGHTS", "Lights work"), ("FURNITURE", "Furniture is sound"), ("OUTLETS", "Outlets are undamaged"), ("CLEAN", "Room is clean")]),
        new("LAUNDRY", "Laundry room", [("MACHINES", "Machines have no fault signs"), ("LEAKS", "No leaks"), ("VENT", "Vents are clear"), ("CLEAN", "Room is clean")]),
        new("COURTYARD", "Courtyard", [("PATHS", "Paths are clear"), ("LIGHTS", "Lights work"), ("BINS", "Bins are not overflowing")]),
    ];
    public static Area? AreaOf(string? code) => Areas.FirstOrDefault(a => a.Code == code);

    public sealed record Template(string Code, string Title, string Body);
    public static readonly IReadOnlyList<Template> Templates =
    [
        new("QUIET_HOURS", "Quiet hours reminder", "Finals are under way. Please keep noise low from 10 PM to 8 AM. Ask the front desk if you need a quiet study space."),
        new("EVENT_REMINDER", "Event reminder", "There is a community event this week. See the Events page for the time, place and accessibility details."),
        new("ROOM_CLOSED", "Common room closed", "A common room is closed while it is set up or repaired. The building notice board shows which one."),
    ];
    public static Template? TemplateOf(string? code) => Templates.FirstOrDefault(t => t.Code == code);

    public sealed record EventStep(string Code, string Phase, string Label);
    public static readonly IReadOnlyList<EventStep> EventSteps =
    [
        new("ROOM", "Setup", "Room or space is unlocked and ready"),
        new("EQUIPMENT", "Setup", "Equipment is checked"),
        new("ACCESS", "Setup", "Step-free route and seating are in place"),
        new("OWNER", "On site", "Event owner is present or reachable"),
        new("CLEANUP", "Cleanup", "Space is cleaned and locked"),
    ];

    /// <summary>A course the assistant role needs. A certification cannot be satisfied by ticking an acknowledgement.</summary>
    public sealed record Course(string Code, string Label, bool Certification);
    public static readonly IReadOnlyList<Course> Courses =
    [
        new("ORIENTATION", "Staff orientation", false),
        new("PRIVACY", "Resident privacy", false),
        new("EVENT_SAFETY", "Event safety", false),
        new("FIRST_AID", "First aid certificate", true),
    ];
    public static Course? CourseOf(string? code) => Courses.FirstOrDefault(c => c.Code == code);

    public static string TrainingState(DateOnly? completed, DateOnly? expires, DateOnly today) =>
        completed is null ? "Not completed" : expires is { } e && e < today ? "Expired" : "Current";

    public static bool Overdue(DateOnly due, int dueMinute, DateOnly today, int minute) => due < today || due == today && dueMinute < minute;

    /// <summary>Every item of the area is answered once, as passed or failed, and nothing else is.</summary>
    public static bool Answers(Area area, IReadOnlyList<string> passed, IReadOnlyList<string> failed)
    {
        var all = passed.Concat(failed).ToList();
        return all.Count == area.Items.Count && all.Distinct(StringComparer.Ordinal).Count() == all.Count && all.All(a => area.Items.Any(i => i.Code == a));
    }

    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
    public static string CheckInCode(ReadOnlySpan<byte> random)
    {
        var chars = new char[6];
        for (var i = 0; i < chars.Length; i++) chars[i] = Alphabet[random[i % random.Length] % Alphabet.Length];
        return new string(chars);
    }
}
