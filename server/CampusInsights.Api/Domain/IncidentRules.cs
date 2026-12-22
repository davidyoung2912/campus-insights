namespace CampusInsights.Api.Domain;

public static class IncidentStates
{
    public const string Open = "OPEN";
    public const string StoodDown = "STOOD_DOWN";
    public const string Closed = "CLOSED";
}

public static class IncidentRoles
{
    public const string Lead = "LEAD";
    public const string Operations = "OPERATIONS";
    public const string Communications = "COMMUNICATIONS";
    public const string Records = "RECORDS";

    /// <summary>INC-02. The duty is whose holder fills the role when the incident is declared; the lead starts with whoever declared it.</summary>
    public static readonly IReadOnlyList<(string Code, string Label, string? DutyCode)> All =
    [
        (Lead, "Lead", null), (Operations, "Operations", "MAINTENANCE"), (Communications, "Communications", "COMMUNITY"), (Records, "Records", "SAFETY"),
    ];

    public static bool IsRole(string? code) => All.Any(r => r.Code == code);
}

/// <summary>A first task from the playbook.</summary>
public sealed record PlaybookStep(string Code, string RoleCode, string Title);

/// <summary>
/// Incident command (collaboration C6, INC-01..07). Pure. The app is not an alarm system: nothing here pages anyone or contacts emergency services.
/// </summary>
public static class IncidentRules
{
    public const string Critical = "CRITICAL";
    public const string Serious = "SERIOUS";
    public const string Minor = "MINOR";

    public const string StatusDraft = "DRAFT";
    public const string StatusApproved = "APPROVED";

    /// <summary>Starting values, untuned.</summary>
    public const int MaxTitle = 80, MaxStatus = 160, MaxReport = 400, MaxLog = 300, MaxReview = 600, MaxTask = 120, MaxProperties = 16;

    public static readonly IReadOnlyList<(string Code, string Label)> Types =
    [
        ("STORM", "Storm"), ("FLOOD", "Flood"), ("FIRE", "Fire"), ("HEAT", "Heat"), ("WINTER", "Winter weather"), ("POWER", "Power"), ("LEAK", "Water leak"),
        ("OUTAGE", "Utility outage"), ("OTHER", "Other"),
    ];

    public static readonly IReadOnlyList<(string Code, string Label)> Severities = [(Critical, "Critical"), (Serious, "Serious"), (Minor, "Minor")];

    public static string TypeLabel(string code) => Types.FirstOrDefault(t => t.Code == code).Label ?? code;

    /// <summary>INC-03: the report rhythm. Untuned.</summary>
    public static int ReportMinutes(string severity) => severity switch { Critical => 120, Serious => 240, _ => 1440 };

    /// <summary>What people call the incident. Made from the public ID, never from a database key.</summary>
    public static string Reference(Guid id) => $"INC-{id.ToString("N")[..8].ToUpperInvariant()}";

    public static string? DeclareProblem(string? type, string? severity, string? title, int properties)
    {
        if (!Types.Any(t => t.Code == type)) return "Choose what kind of incident it is.";
        if (!Severities.Any(s => s.Code == severity)) return "Choose how serious it is.";
        if (title?.Trim() is not { Length: > 0 and <= MaxTitle }) return $"Say what is happening in up to {MaxTitle} characters.";
        return properties is > 0 and <= MaxProperties ? null : "Choose at least one property.";
    }

    public static string? ReportProblem(string? happening, string? doing, string? next) =>
        new[] { happening, doing, next }.All(p => p?.Trim() is { Length: > 0 and <= MaxReport }) ? null : $"Fill in all three parts, each up to {MaxReport} characters.";

    public static string? TextProblem(string? text, int max) => text?.Trim() is { Length: > 0 } t && t.Length <= max ? null : $"Write up to {max} characters.";

    public static string? ReviewProblem(string? wentWell, string? toChange, string? playbook, IReadOnlyList<string> followUps)
    {
        if (TextProblem(wentWell, MaxReview) is not null || TextProblem(toChange, MaxReview) is not null) return $"Say what went well and what to change, each up to {MaxReview} characters.";
        if (playbook?.Trim().Length > MaxReview) return $"Keep the playbook change to {MaxReview} characters.";
        return followUps.Count <= 10 && followUps.All(f => TextProblem(f, MaxTask) is null) ? null : $"Up to 10 follow-ups of {MaxTask} characters.";
    }

    /// <summary>INC-03: true once for each report that is late; a new report moves the due time on and clears the flag.</summary>
    public static bool ReportLate(string state, DateTime? dueUtc, DateTime? flaggedUtc, DateTime nowUtc) =>
        state == IncidentStates.Open && dueUtc is { } due && nowUtc >= due && (flaggedUtc is null || flaggedUtc < due);

    /// <summary>INC-02: only the holder (or the lead) offers a role, and only the person offered accepts it.</summary>
    public static bool MayOffer(long user, long holder, long lead) => user == holder || user == lead;

    public static bool MayAccept(long user, long? offeredTo) => offeredTo == user;

    /// <summary>INC-06: words shown outward need a second person.</summary>
    public static bool MayApproveStatus(long user, long? writtenBy, string? statusState) => statusState == StatusDraft && writtenBy != user;

    private static PlaybookStep S(string code, string role, string title) => new(code, role, title);

    private static readonly IReadOnlyList<PlaybookStep> Common =
    [
        S("EMERGENCY_SERVICES", IncidentRoles.Lead, "Confirm emergency services were called if anyone is in danger"),
        S("STATUS_LINE", IncidentRoles.Communications, "Write the status line and have it approved"),
        S("RECORD", IncidentRoles.Records, "Keep the log and note what was damaged"),
    ];

    /// <summary>INC-01: the first tasks by type. A change to a playbook is a code change (INC-07 records the proposal).</summary>
    public static IReadOnlyList<PlaybookStep> Playbook(string type) =>
    [
        .. Common,
        .. type switch
        {
            "STORM" or "FLOOD" => new[] { S("CHECK_GROUND_FLOOR", IncidentRoles.Operations, "Check ground floors, drains and roofs"), S("MOVE_PLAN", IncidentRoles.Operations, "List units that cannot be used tonight"), S("INSURER", IncidentRoles.Records, "Tell the insurer and keep the reference") },
            "FIRE" => [S("HEADCOUNT", IncidentRoles.Operations, "Confirm the building is clear with the fire officer"), S("REHOUSE", IncidentRoles.Operations, "Arrange rooms for residents who cannot return"), S("INSURER", IncidentRoles.Records, "Tell the insurer and keep the reference")],
            "HEAT" => [S("COOLING_ROOMS", IncidentRoles.Operations, "Open cooled common rooms"), S("COOLING_PLANT", IncidentRoles.Operations, "Check cooling plant and call the vendor")],
            "WINTER" => [S("PIPES", IncidentRoles.Operations, "Check heating and exposed pipes"), S("PATHS", IncidentRoles.Operations, "Treat paths and entrances")],
            "POWER" or "OUTAGE" => [S("UTILITY", IncidentRoles.Operations, "Report to the utility and get a restore time"), S("LIFTS", IncidentRoles.Operations, "Check lifts, doors and alarms")],
            "LEAK" => [S("ISOLATE", IncidentRoles.Operations, "Isolate the water and dry affected units"), S("AFFECTED", IncidentRoles.Operations, "List affected units")],
            _ => [S("ASSESS", IncidentRoles.Operations, "Assess the affected areas")],
        },
    ];
}
