namespace CampusInsights.Api.Domain;

/// <summary>The roommate's side of a household (LVP3): fixed lists, limits and the checks on what a member types. The limits are starting values, untuned.</summary>
public static class RoommateRules
{
    public const int TitleMin = 3, TitleMax = 80, NoteMin = 3, NoteMax = 300, ObservationMax = 200, IntroMax = 200;
    public const int MaxOpenTasks = 20, MaxNotesPerTask = 30, ArrivalDaysAhead = 120;

    public static readonly IReadOnlyDictionary<string, string> Windows = new Dictionary<string, string>
    {
        ["MORNING"] = "Morning", ["AFTERNOON"] = "Afternoon", ["EVENING"] = "Evening",
    };

    public static readonly IReadOnlyDictionary<string, string> Areas = new Dictionary<string, string>
    {
        ["BEDROOM"] = "Bedroom", ["BATHROOM"] = "Bathroom", ["KITCHEN"] = "Kitchen", ["LIVING_AREA"] = "Living area", ["ENTRY"] = "Entrance",
    };

    /// <summary>Sample photos only: nothing is uploaded.</summary>
    public static readonly IReadOnlyDictionary<string, string> Photos = new Dictionary<string, string>
    {
        ["SAMPLE_WALL"] = "Sample: wall mark", ["SAMPLE_FLOOR"] = "Sample: floor scratch", ["SAMPLE_APPLIANCE"] = "Sample: appliance",
    };

    private static bool Length(string? text, int min, int max) => text?.Trim().Length is { } n && n >= min && n <= max;

    public static bool TitleOk(string? title) => Length(title, TitleMin, TitleMax);
    public static bool NoteOk(string? note) => Length(note, NoteMin, NoteMax);
    public static bool IntroOk(string? intro) => (intro?.Trim().Length ?? 0) <= IntroMax;
    public static bool DueOk(DateOnly? due, DateOnly today) => due is null || (due >= today && due <= today.AddDays(365));
    public static bool ArrivalOk(DateOnly date, DateOnly today) => date >= today && date <= today.AddDays(ArrivalDaysAhead);

    /// <summary>A defect needs a few words; an area that is fine does not.</summary>
    public static bool ObservationOk(string? condition, string? note) =>
        (condition == "OK" && (note?.Trim().Length ?? 0) <= ObservationMax) || (condition == "DEFECT" && Length(note, NoteMin, ObservationMax));
}
