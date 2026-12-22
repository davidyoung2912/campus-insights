namespace CampusInsights.Api.Domain;

/// <summary>
/// The move-in delegate's pages and the emergency contact's Contacts pages (FAM8, docs/campus-family-personas-plan.md). Pure rules: pickup task codes, arrival delays, the person's own
/// contact number and notice choices. A pickup code opens nothing: a named staff member hands the item over. Nothing is sent. Starting values are untuned.
/// </summary>
public static class FamilyDelegateRules
{
    /// <summary>How long a pickup code can be used, in days. A starting value, untuned.</summary>
    public const int PickupDays = 14;

    /// <summary>How far ahead a new arrival time may be, in days. A starting value, untuned.</summary>
    public const int MaxDelayDays = 14;

    /// <summary>How long a shown verification code lasts, and how many wrong tries it takes. Starting values, untuned.</summary>
    public const int CodeMinutes = 10, MaxCodeAttempts = 5;

    public const string PickupOpen = "OPEN", PickupReleased = "RELEASED", PickupExpired = "EXPIRED";

    public static readonly IReadOnlyList<(string Code, string Label)> PickupItems = [("ROOM_KEY", "Room key"), ("PARCEL", "A parcel"), ("WELCOME_PACK", "Welcome pack")];

    public static readonly IReadOnlyList<(string Code, string Label)> DelayReasons =
        [("TRAFFIC", "Traffic"), ("TRANSPORT", "Flight, train or coach delay"), ("WEATHER", "Weather"), ("OTHER", "Something else")];

    public static string ItemLabel(string code) => PickupItems.FirstOrDefault(i => i.Code == code).Label ?? code;

    public static string ReasonLabel(string code) => DelayReasons.FirstOrDefault(r => r.Code == code).Label ?? code;

    public static string PickupCode(ReadOnlySpan<byte> random) => "PU-" + ArrivalRules.PassCode(random)[3..];

    /// <summary>A code as typed at the desk, ready to compare.</summary>
    public static string Normalize(string? code) => (code ?? "").Trim().ToUpperInvariant();

    public static string PickupState(string stored, DateTime expiresUtc, DateTime nowUtc) =>
        stored == PickupReleased ? PickupReleased : expiresUtc <= nowUtc ? PickupExpired : PickupOpen;

    /// <summary>The pass's own reference, stable for one access. It is not a key or a resident's pass code.</summary>
    public static string PassReference(Guid relationshipId) => "DP-" + relationshipId.ToString("N")[..6].ToUpperInvariant();

    public static IReadOnlyDictionary<string, string[]> CheckDelay(string? reasonCode, DateOnly? date, int? minute, DateOnly today)
    {
        var e = new Dictionary<string, string[]>();
        if (DelayReasons.All(r => r.Code != reasonCode)) e["reasonCode"] = ["Choose a reason."];
        if (date is not { } d) e["expectedDate"] = ["Choose the day you now expect to arrive."];
        else if (d < today) e["expectedDate"] = ["The day cannot be in the past."];
        else if (d > today.AddDays(MaxDelayDays)) e["expectedDate"] = [$"Choose a day within {MaxDelayDays} days."];
        if (minute is not (>= 0 and < 1440)) e["expectedMinute"] = ["Choose the time you now expect to arrive."];
        return e;
    }

    public static IReadOnlyDictionary<string, string[]> CheckPhone(string? phone)
    {
        var e = new Dictionary<string, string[]>();
        var p = phone?.Trim() ?? "";
        var digits = p.Count(char.IsAsciiDigit);
        if (p.Length > 20 || digits is < 7 or > 15 || p.Any(c => !char.IsAsciiDigit(c) && c is not ('+' or ' ' or '-' or '(' or ')')))
            e["phone"] = ["Enter a phone number of 7 to 15 digits."];
        return e;
    }

    /// <summary>What this relationship may choose about. An emergency contact hears about emergencies only, and emergencies are never turned off.</summary>
    public static IReadOnlyList<FamilySupporterRules.Category> Categories(string relationshipCode)
    {
        var emergency = new FamilySupporterRules.Category(FamilyMoveInRules.Emergency, "Emergencies", "Official emergency notices for the property. These are always sent and cannot be turned off.");
        return relationshipCode == FamilySharingRules.Delegate
            ?
            [
                emergency,
                new(FamilySupporterRules.Service, "Building service notices", "Routine notices such as water or lift work."),
                new(FamilySupporterRules.Tasks, "Reminders about your tasks", "Tasks the resident gave you that are due soon or overdue."),
            ]
            : [emergency];
    }

    public static IReadOnlyDictionary<string, string[]> CheckNotice(string relationshipCode, string category, bool? enabled, string? channel)
    {
        var e = new Dictionary<string, string[]>();
        if (Categories(relationshipCode).All(c => c.Code != category)) e["category"] = ["That is not a notification you can choose about."];
        else if (category == FamilyMoveInRules.Emergency && enabled == false) e["category"] = ["Emergency notices cannot be turned off."];
        if (enabled is null) e["enabled"] = ["Say whether to turn this on or off."];
        if (FamilySupporterRules.Channels.All(c => c.Code != channel)) e["channel"] = ["Choose email, text message or app notification."];
        return e;
    }
}
