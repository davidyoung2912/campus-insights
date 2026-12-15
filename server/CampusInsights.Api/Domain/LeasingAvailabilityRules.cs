namespace CampusInsights.Api.Domain;

/// <summary>
/// LSG2 availability rules for Campus Leasing (pure, tested). A floor plan's open beds are its rentable beds less the beds on executed, uncancelled leases for the next Fall term, as of the clock's date,
/// so it is an <b>estimate</b>: a property count and the leases signed so far, never a held bed. Counts are shown only when the latest property count is recent enough to trust; a floor plan with no
/// beds on record has no answer (never "0 open"). Rent is the published rate card on its own, labelled as before fees, deposits, utilities and offers, and is never added to anything to make an
/// "all-in" price. A revenue assumption (occupancy target, concession budget, market comparison, pace) is never read here. <b>The two limits below are untuned</b> (docs/kpi-fixtures.md section 56).
/// </summary>
public static class LeasingAvailabilityRules
{
    /// <summary>At most this many open beds in a floor plan reads as "A few".</summary>
    public const int FewBedsMax = 3;
    /// <summary>The property count is monthly, so one older than this many days is no longer recent.</summary>
    public const int RecentDays = 35;

    public const string Open = "OPEN", Few = "FEW", None = "NONE", Unknown = "UNKNOWN";
    public const string Recent = "RECENT", Older = "OLDER", NoCount = "NO_COUNT";

    public const string RateBasis = "Monthly rent per bed from the published rate card. It is before fees, deposits, utilities and any offers, so it is not a total cost. A person confirms the price before you apply.";

    /// <summary>How trustworthy the latest property count is: RECENT within <see cref="RecentDays"/> days, OLDER after that, NO_COUNT when there is none (or one dated after today).</summary>
    public static string Confidence(DateOnly? count, DateOnly today)
    {
        if (count is null || count.Value > today) return NoCount;
        return today.DayNumber - count.Value.DayNumber <= RecentDays ? Recent : Older;
    }

    public static string ConfidenceLabel(string confidence) => confidence switch
    {
        Recent => "Estimate from a recent count",
        Older => "Estimate from an older count, so it may be out of date",
        _ => "No recent count, so availability is unknown",
    };

    /// <summary>Open beds for one floor plan: null (unknown) with no beds on record or no usable count, else rentable less signed, never below zero.</summary>
    public static int? OpenBeds(int rentableBeds, int signedBeds, string confidence) =>
        rentableBeds <= 0 || confidence == NoCount ? null : Math.Max(0, rentableBeds - Math.Max(0, signedBeds));

    public static string Status(int? openBeds) => openBeds switch { null => Unknown, <= 0 => None, <= FewBedsMax => Few, _ => Open };

    public static string StatusLabel(string status) => status switch
    {
        Open => "Beds open", Few => "A few beds open", None => "No beds open", _ => "Availability unknown",
    };

    /// <summary>A property reads as its best-known floor plan, but a plan with no answer stops "none" from being claimed for the property.</summary>
    public static string PropertyStatus(IEnumerable<string> planStatuses)
    {
        var s = planStatuses.ToList();
        if (s.Contains(Open)) return Open;
        if (s.Contains(Few)) return Few;
        if (s.Count == 0 || s.Contains(Unknown)) return Unknown;
        return None;
    }

    /// <summary>"WAITLIST" when nothing is known to be open (so a person is asked to confirm or to add a name), else "ASK".</summary>
    public static string Action(string propertyStatus) => propertyStatus is Open or Few ? "ASK" : "WAITLIST";

    /// <summary>A rate is shown only when it is positive and in force on or before today; otherwise the price is on request.</summary>
    public static bool RateShown(decimal? rate, DateOnly? from, DateOnly today) => rate is > 0 && from is { } f && f <= today;
}
