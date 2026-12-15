using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>A staffed tour window a property keeps: a weekday (1 Monday to 7 Sunday), a start time and how many tours may start then.</summary>
public sealed record TourWindow(int Weekday, TimeSpan Start, int Capacity);
/// <summary>Booked tours already holding a place at one date and start time.</summary>
public sealed record TourTaken(DateOnly Date, TimeSpan Start, int Count);
public sealed record TourSlot(DateOnly Date, TimeSpan Start, int PlacesLeft);
public sealed record TourReminder(string When, string How);

/// <summary>
/// LSG4 staffed tours (pure, tested). A property keeps weekly tour windows; the times a prospect can book are worked out from them for the days ahead of the clock's date, less the tours already booked, so
/// the offer follows the demonstration date and never runs out of dates. A time is a property-local wall time with no zone, so the earliest day is a whole day away rather than a number of hours.
/// A booking is changed or cancelled by its reference together with the email address it was made with. Reminders are worked out from the booking and the follow-up choice: nothing is sent. A person
/// records whether a tour took place (ATTENDED or NO_SHOW); no screen sets that yet (LSG6). Self-guided tours are not built. <b>All limits are untuned</b> (docs/kpi-fixtures.md section 58).
/// </summary>
public static class LeasingTourRules
{
    public const int SlotMinutes = 30;
    /// <summary>Days ahead of today a tour may be booked, counting from <see cref="EarliestDaysAhead"/>.</summary>
    public const int HorizonDays = 14;
    public const int EarliestDaysAhead = 1;
    /// <summary>Bookings one email address may make in a day, across properties. Cancelled ones count, so a form cannot be used to churn places.</summary>
    public const int DailyBookingsPerEmail = 3;
    public const int MaxReschedules = 2;
    public const string ReminderNote = "These are the reminders that would be sent in the way you chose. Nothing is sent in this demonstration.";
    public const string Note = "A staffed tour is a visit with a person at the property. Times are local to the property and a place is held only until the tour. Self-guided tours are not part of this demonstration.";
    public const string FallbackNote = "Nothing suits? Ask a person about a visit and say when you are free.";

    public static readonly IReadOnlyList<string> Statuses = ["BOOKED", "CANCELLED", "ATTENDED", "NO_SHOW"];

    /// <summary>ISO weekday: Monday 1 to Sunday 7.</summary>
    public static int Weekday(DateOnly d) => d.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)d.DayOfWeek;

    /// <summary>The bookable times: each window on each day in range, less booked tours, only where a place is left, in date and time order.</summary>
    public static IReadOnlyList<TourSlot> Offer(IReadOnlyList<TourWindow> windows, IReadOnlyList<TourTaken> taken, DateOnly today)
    {
        var slots = new List<TourSlot>();
        for (var i = EarliestDaysAhead; i <= HorizonDays; i++)
        {
            var date = today.AddDays(i);
            foreach (var w in windows.Where(x => x.Weekday == Weekday(date)).OrderBy(x => x.Start))
            {
                var used = taken.Where(t => t.Date == date && t.Start == w.Start).Sum(t => t.Count);
                var left = w.Capacity - used;
                if (left > 0) slots.Add(new TourSlot(date, w.Start, left));
            }
        }
        return slots;
    }

    public static TourSlot? Find(IReadOnlyList<TourSlot> offer, DateOnly? date, TimeSpan? start) =>
        date is null || start is null ? null : offer.FirstOrDefault(s => s.Date == date && s.Start == start);

    /// <summary>"HH:mm" exactly, a time within one day. Anything else is null.</summary>
    public static TimeSpan? ParseTime(string? text) =>
        text is { Length: 5 } && TimeSpan.TryParseExact(text, @"hh\:mm", CultureInfo.InvariantCulture, out var t) && t < TimeSpan.FromDays(1) ? t : null;

    public static string TimeKey(TimeSpan t) => t.ToString(@"hh\:mm", CultureInfo.InvariantCulture);
    public static string TimeLabel(TimeSpan t) => new DateTime(2000, 1, 1).Add(t).ToString("h:mm tt", CultureInfo.InvariantCulture).ToLowerInvariant();
    public static string DayLabel(DateOnly d) => d.ToString("ddd d MMM", CultureInfo.InvariantCulture);

    /// <summary>Contact, follow-up and consent are the lead rules; a time must also be chosen.</summary>
    public static IReadOnlyDictionary<string, string[]> Check(DateOnly? slotDate, string? startTime, string? givenName, string? email, string? phone, string? followUp, bool consent, string? consentVersion)
    {
        var errors = new Dictionary<string, string[]>(LeasingLeadRules.Check(givenName, email, phone, followUp, null, consent, consentVersion));
        if (slotDate is null || ParseTime(startTime) is null) errors["slot"] = ["Choose a tour time."];
        return errors;
    }

    /// <summary>What would be sent and when, by the follow-up the person chose. None for NONE. The day-before note is dated; the second is two hours ahead when that is the same day.</summary>
    public static IReadOnlyList<TourReminder> Reminders(DateOnly date, TimeSpan start, string? followUp)
    {
        if (followUp is not ("EMAIL" or "PHONE")) return [];
        var how = followUp == "EMAIL" ? "by email" : "by phone";
        var list = new List<TourReminder> { new("The day before, " + DayLabel(date.AddDays(-1)), how) };
        if (start >= TimeSpan.FromHours(2)) list.Add(new TourReminder("Two hours before, at " + TimeLabel(start - TimeSpan.FromHours(2)) + " on " + DayLabel(date), how));
        return list;
    }

    /// <summary>A booking can be changed or cancelled only while it is BOOKED and its day has not come.</summary>
    public static bool CanChange(string status, DateOnly date, DateOnly today) => status == "BOOKED" && date > today;

    /// <summary>BOOKED on a day that has passed reads as PAST until a person records the outcome; it is never assumed to be a no-show.</summary>
    public static string StatusOn(string status, DateOnly date, DateOnly today) => status == "BOOKED" && date < today ? "PAST" : status;

    public static string StatusLabel(string status) => status switch
    {
        "BOOKED" => "Booked",
        "CANCELLED" => "Cancelled",
        "ATTENDED" => "Took place",
        "NO_SHOW" => "Not attended",
        "PAST" => "The time has passed. A person records whether it took place.",
        _ => status,
    };

    public static int ReschedulesLeft(int used) => Math.Max(0, MaxReschedules - used);
}
