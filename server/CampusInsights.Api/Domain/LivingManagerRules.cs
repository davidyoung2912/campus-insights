namespace CampusInsights.Api.Domain;

/// <summary>The community manager's words and limits (LVP6). Every number is a starting value and untuned.</summary>
public static class LivingManagerRules
{
    public const int MinTitle = 3, MaxEventTitle = 60, MaxEntryTitle = 80, MinDetail = 10, MaxDetail = 200, MaxPlace = 40, MaxOwner = 60;
    public const int MinReply = 3, MaxReply = 300, MinQuestion = 10, MaxQuestion = 120;
    public const int EventDaysAhead = 90, MaxEventDaysOut = 180, MinDuration = 15, MaxDuration = 720, MaxCapacity = 1000, MaxClosureDays = 60;
    public const int PatternDays = 90, LowRating = 2, OverdueRecoveryDays = 7, ReviewSoonDays = 30, LifecycleWindowDays = 30;

    public static readonly IReadOnlyDictionary<string, string> EventKinds = new Dictionary<string, string> { ["SOCIAL"] = "Social", ["STUDY"] = "Study", ["WELLNESS"] = "Wellness", ["CULTURE"] = "Culture", ["FOOD"] = "Food" };
    public static readonly IReadOnlyDictionary<string, string> ClosureReasons = new Dictionary<string, string> { ["REPAIR"] = "Closed for a repair", ["CLEANING"] = "Closed for cleaning", ["SETUP"] = "Held for an event", ["SAFETY"] = "Closed for safety" };
    public static readonly IReadOnlyDictionary<string, string> ShiftDecisions = new Dictionary<string, string> { ["APPROVED"] = "Approved", ["DECLINED"] = "Declined" };
    public static readonly IReadOnlyDictionary<string, string> FindingOwners = new Dictionary<string, string> { ["MAINTENANCE"] = "Maintenance team", ["DESK"] = "Front desk", ["ASSISTANT"] = "Community assistant" };

    /// <summary>A milestone contact counted from a lease date. Nothing is sent: the plan says who would be due, and when a rule is held back.</summary>
    public sealed record LifecycleRule(string Code, string Label, bool FromStart, int DaysBefore, string Suppression);
    public static readonly IReadOnlyList<LifecycleRule> Lifecycle =
    [
        new("WELCOME", "Move-in welcome", true, 14, "Not sent while the rule is paused."),
        new("RENEWAL", "Renewal reminder", false, 120, "Not sent to a resident who has already answered their renewal offer."),
        new("MOVEOUT", "Move-out checklist", false, 45, "Not sent while the rule is paused."),
    ];
    public static LifecycleRule? Rule(string? code) => Lifecycle.FirstOrDefault(r => r.Code == code);

    /// <summary>The day a resident falls due for a rule, inside the window from today.</summary>
    public static bool Due(LifecycleRule rule, DateOnly leaseStart, DateOnly leaseEnd, DateOnly today)
    {
        var on = (rule.FromStart ? leaseStart : leaseEnd).AddDays(-rule.DaysBefore);
        return on >= today && on <= today.AddDays(LifecycleWindowDays);
    }

    /// <summary>A share as whole percent, from counts. No denominator means no value, never zero.</summary>
    public static int? Percent(int part, int whole) => whole == 0 ? null : (int)Math.Round(100m * part / whole, MidpointRounding.AwayFromZero);
}
