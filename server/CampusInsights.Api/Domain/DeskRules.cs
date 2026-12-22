namespace CampusInsights.Api.Domain;

/// <summary>The front desk's words and limits (LVP4). Every number is a starting value and untuned. The contacts are fictional.</summary>
public static class DeskRules
{
    public const int MinSummary = 3, MaxSummary = 100, MinHandoff = 10, MaxHandoff = 300, MinFlag = 10, MaxFlag = 200, MinReply = 3, MaxReply = 300;
    public const int MinSearch = 2, MaxSearchResults = 5, MinimumGroup = 5;
    public const string UnitHint = "Unit number or preferred name";

    public static readonly IReadOnlyDictionary<string, string> Carriers = new Dictionary<string, string> { ["PARCEL"] = "Parcel service", ["LARGE_BOX"] = "Large box", ["ENVELOPE"] = "Envelope" };
    public static readonly IReadOnlyDictionary<string, string> Methods = new Dictionary<string, string> { ["APP"] = "In the app", ["EMAIL"] = "Email", ["PHONE"] = "Phone" };
    public static readonly IReadOnlyDictionary<string, string> Urgencies = new Dictionary<string, string> { ["ROUTINE"] = "Routine", ["URGENT"] = "Urgent" };
    public static readonly IReadOnlyDictionary<string, string> Windows = new Dictionary<string, string> { ["ANY"] = "Any time", ["MORNING"] = "Morning", ["AFTERNOON"] = "Afternoon", ["EVENING"] = "Evening" };
    public static readonly IReadOnlyDictionary<string, string> Outcomes = new Dictionary<string, string> { ["ATTEMPTED"] = "Attempted", ["COMPLETED"] = "Completed", ["ESCALATED"] = "Escalated" };
    public static readonly IReadOnlyDictionary<string, string> Priorities = new Dictionary<string, string> { ["NORMAL"] = "Normal", ["HIGH"] = "High" };
    public static readonly IReadOnlyDictionary<string, string> FlagKinds = new Dictionary<string, string> { ["MISSING"] = "A notice is missing", ["CONTRADICTORY"] = "A notice contradicts another" };

    /// <summary>A question category: the approved answer the desk may give, who it routes to, and whether any detail may be written down.</summary>
    public sealed record Category(string Code, string Label, string Answer, string RouteTo, bool Sensitive);

    public static readonly IReadOnlyList<Category> Categories =
    [
        new("BILLING", "Billing", "The desk cannot see or discuss balances. Residents see their own balance in the app, and the billing team answers questions about it.", "Billing team", true),
        new("MAINTENANCE", "Maintenance", "Report it on the Fix page so it can be tracked. For water, gas, smoke or no heat, use the after-hours directory now.", "Maintenance team", false),
        new("PACKAGES", "Packages", "Parcels are held at the desk. Bring the pickup code shown in the app.", "Front desk", false),
        new("AMENITIES", "Amenities", "Rooms are booked in the app. Arrive within the window or the booking is released.", "Community manager", false),
        new("LEASING", "Leasing", "Leasing questions go to the leasing team, who answer from the resident's own lease.", "Leasing team", false),
        new("SAFETY", "Safety", "If anyone is in danger, call emergency services first. Do not write details here.", "Trained safety staff", true),
        new("UNIVERSITY", "University resources", "Point the resident to the university's own service. The desk does not advise on university matters.", "University services", false),
    ];
    public static Category? CategoryOf(string? code) => Categories.FirstOrDefault(c => c.Code == code);

    public static readonly IReadOnlyList<string> GuestGuidance =
    [
        "Guests stay up to two nights, with a pass the resident makes in the app.",
        "Check the pass code. Never give out a resident's room or phone number.",
        "Public areas are the lobby, the study lounge and the courtyard. Residents meet their guests there.",
        "The desk does not issue keys or access credentials.",
    ];

    /// <summary>One route for one kind of problem. Hours are minutes of the day; 0 to 1440 is always.</summary>
    public sealed record Route(string Kind, string Title, string Contact, string Scope, string Steps, int OpenMinute, int CloseMinute);

    public static readonly IReadOnlyList<Route> Directory =
    [
        new("EMERGENCY", "Fire, medical or danger", "Call 911", "Anything where someone may be hurt or property is at immediate risk.", "Call first, then tell the on-call manager.", 0, 1440),
        new("ON_CALL", "Urgent maintenance", "On-call line 555-0100", "No water, no heat, a leak, or a door that will not lock.", "Call the on-call line. Record a handoff afterwards.", 0, 1440),
        new("ON_CALL", "Lockouts", "On-call line 555-0101", "A resident locked out of their home.", "Verify the resident with the desk lookup, then call.", 1020, 1440),
        new("ROUTINE", "Office and leasing", "Office 555-0110", "Leasing, billing and general questions.", "Take a callback request if the office is closed.", 540, 1020),
        new("ROUTINE", "Front desk", "Desk 555-0111", "Parcels, guests and amenities. The app is not monitored continuously.", "Leave a callback request outside these hours.", 480, 1320),
    ];
    public static bool OpenAt(Route r, int minute) => minute >= r.OpenMinute && minute < r.CloseMinute;

    public static string ResidentState(DateOnly leaseStart, DateOnly leaseEnd, DateOnly today) =>
        today < leaseStart ? "Arriving" : today > leaseEnd ? "Lease ended" : "Current resident";

    public static bool ValidReference(string? text) => text is { Length: >= 4 and <= 20 } && text.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');

    /// <summary>A count small enough to point at a person is not shown.</summary>
    public static string CohortCount(int n) => n == 0 ? "0" : n < MinimumGroup ? $"Fewer than {MinimumGroup}" : n.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
