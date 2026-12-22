namespace CampusInsights.Api.Domain;

/// <summary>The facts the self-guided check looks at for one booking.</summary>
public sealed record SelfGuidedFacts(bool SiteApproved, string Status, DateOnly SlotDate, TimeSpan Start, bool EmailVerified, string? AccessNeed, int PartySize, bool ReadyThatDay);
public sealed record EligibilityCheck(string Code, string Label, bool Passed, string Detail);

/// <summary>What one booked tour is flagged for on the roster.</summary>
public sealed record RosterFacts(Guid Id, DateOnly Date, TimeSpan Start, string Status, string? HostName, int? Capacity, int BookedAtSlot, int Reschedules);

/// <summary>
/// LSG14 rules for the tour coordinator's day (pure, tested): flags on the roster, check-in, who may be given a self-guided credential, the state of a credential, which messages may be recorded and
/// whether a day can be closed. Times are property-local with no zone, so a credential's state is by day. Nothing is sent and no door is opened.
/// <b>All limits are untuned</b> (docs/kpi-fixtures.md section 72).
/// </summary>
public static class LeasingTourDayRules
{
    public const int DaysBack = 7, DaysAhead = LeasingTourRules.HorizonDays;
    public const int SelfGuidedMaxParty = 2;
    /// <summary>A credential is issued only for a tour today or this many days ahead.</summary>
    public const int IssueDaysAhead = 1;
    public const int RescheduleOfferLimit = 2;
    public const int NoteMaxLength = 300;
    public static readonly TimeSpan SelfGuidedFrom = TimeSpan.FromHours(9), SelfGuidedTo = TimeSpan.FromHours(17);

    public const string CredentialNote = "Simulated. Only the last four digits are kept, nothing opens a door, and a person can always give a staffed tour instead.";
    public const string EventNote = "Unknown. With no entry event from the provider, it cannot be said whether the visitor went in.";

    public static readonly IReadOnlyDictionary<string, string> Readiness = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["CLEAN"] = "Clean and tidy", ["ACCESS"] = "Doors, keys and lift work", ["UTILITIES"] = "Lights, heat and water work", ["DISPLAY"] = "Display materials in place", ["NOTICES"] = "No out-of-service notice on the route",
    };
    public static readonly IReadOnlyDictionary<string, string> Interests = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["HIGH"] = "Very interested", ["SOME"] = "Somewhat interested", ["UNSURE"] = "Not sure yet", ["NOT_NOW"] = "Not at this time",
    };
    public static readonly IReadOnlyDictionary<string, string> NoShowReasons = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["UNKNOWN"] = "Not known", ["SCHEDULE"] = "A schedule clash", ["TRANSPORT"] = "Could not get there", ["NOT_INTERESTED"] = "No longer interested",
    };
    public static readonly IReadOnlyDictionary<string, string> ExceptionReasons = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["LATE_HOST"] = "Host running late", ["LOCKED_SPACE"] = "A space is locked", ["VISITOR_CONCERN"] = "Visitor concern", ["PROPERTY_ISSUE"] = "Property issue", ["ACCESS_DENIED"] = "Access denied",
    };
    public static readonly IReadOnlyDictionary<string, string> MessageKinds = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["REMINDER"] = "Reminder", ["MEETING_POINT"] = "Where to meet", ["ROUTE_CHANGE"] = "Route change", ["CANCELLED"] = "Cancellation notice", ["RESCHEDULE_OFFER"] = "Offer of a new time",
    };

    /// <summary>Flags for one date's tours, by booking. A cancelled tour is not flagged.</summary>
    public static IReadOnlyDictionary<Guid, IReadOnlyList<string>> Flags(IReadOnlyList<RosterFacts> day)
    {
        var live = day.Where(t => t.Status != "CANCELLED").ToList();
        return day.ToDictionary(t => t.Id, t =>
        {
            var flags = new List<string>();
            if (t.Status == "CANCELLED") return (IReadOnlyList<string>)flags;
            if (string.IsNullOrEmpty(t.HostName)) flags.Add("No host assigned");
            if (t.Capacity is { } cap && t.BookedAtSlot > cap) flags.Add("More tours than the time allows");
            if (t.HostName is { Length: > 0 } && live.Any(o => o.Id != t.Id && o.Date == t.Date && o.Start == t.Start && o.HostName == t.HostName)) flags.Add("Host has two tours at this time");
            if (t.Reschedules > 0) flags.Add("Time changed");
            return flags;
        });
    }

    /// <summary>A confirmation code is the first eight characters of the booking reference, or the whole of it.</summary>
    public static bool CodeMatches(Guid reference, string? code)
    {
        var text = (code ?? "").Trim().Replace("-", "");
        return text.Length >= 8 && reference.ToString("N").StartsWith(text, StringComparison.OrdinalIgnoreCase);
    }

    public static bool CanCheckIn(string status, DateOnly date, DateOnly today, bool arrived) => status == "BOOKED" && date == today && !arrived;
    public static bool CanRecord(string status, DateOnly date, DateOnly today) => status == "BOOKED" && date <= today;
    public static bool CanMove(string status) => status is "NO_SHOW" or "CANCELLED";

    public static IReadOnlyList<EligibilityCheck> Eligibility(SelfGuidedFacts f, DateOnly today) =>
    [
        new("SITE", "The property offers self-guided tours", f.SiteApproved, f.SiteApproved ? "Approved for this property." : "This property offers staffed tours only."),
        new("TOUR", "A tour is booked for today or tomorrow", f.Status == "BOOKED" && f.SlotDate >= today && f.SlotDate <= today.AddDays(IssueDaysAhead), "A credential is issued only just before the visit."),
        new("VERIFIED", "The visitor's email address is verified", f.EmailVerified, f.EmailVerified ? "Verified." : "Verify the email address, or take a staffed tour."),
        new("HOURS", "Within self-guided hours", f.Start >= SelfGuidedFrom && f.Start < SelfGuidedTo, "9:00 am to 5:00 pm, property time."),
        new("PARTY", $"A party of {SelfGuidedMaxParty} or fewer", f.PartySize <= SelfGuidedMaxParty, "A larger party takes a staffed tour."),
        new("NEEDS", "No access need that needs a person", string.IsNullOrEmpty(f.AccessNeed), "Anyone who recorded an access need is offered a staffed tour."),
        new("READY", "The property is checked as ready that day", f.ReadyThatDay, "Staff complete the readiness check for the day."),
    ];

    public static string CredentialState(bool revoked, string bookingStatus, DateOnly date, DateOnly today) =>
        revoked ? "REVOKED" : bookingStatus != "BOOKED" || date < today ? "EXPIRED" : date > today ? "UPCOMING" : "ACTIVE";

    public static string CredentialLabel(string state) => state switch { "REVOKED" => "Cancelled", "EXPIRED" => "Window passed", "UPCOMING" => "Not yet valid", _ => "Valid today" };

    /// <summary>The message kinds that may be recorded now. None when the person asked for no follow-up.</summary>
    public static IReadOnlyList<string> AllowedMessages(string status, DateOnly date, DateOnly today, string followUp, IReadOnlyList<(string Kind, DateTime AtUtc)> sent, int offersToPerson, DateTime nowUtc)
    {
        if (followUp is not ("EMAIL" or "PHONE")) return [];
        IEnumerable<string> kinds = status switch
        {
            "BOOKED" when date >= today => ["REMINDER", "MEETING_POINT", "ROUTE_CHANGE"],
            "CANCELLED" => ["CANCELLED", "RESCHEDULE_OFFER"],
            "NO_SHOW" => ["RESCHEDULE_OFFER"],
            _ => [],
        };
        return kinds.Where(k => !sent.Any(s => s.Kind == k && s.AtUtc > nowUtc.AddHours(-24)) && (k != "RESCHEDULE_OFFER" || offersToPerson < RescheduleOfferLimit)).ToList();
    }

    /// <summary>A day can be closed once, on or after it, when every booked tour has an outcome.</summary>
    public static bool CanClose(DateOnly date, DateOnly today, int unrecorded, bool closed) => !closed && date <= today && unrecorded == 0;

    public static bool TextFits(string? text) => text is null || text.Trim().Length <= NoteMaxLength;
}
