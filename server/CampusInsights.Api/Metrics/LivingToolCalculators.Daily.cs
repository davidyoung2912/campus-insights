using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Fixing, the building and the community.</summary>
public static partial class ToolCalculators
{
    /// <summary>Words that send the person to emergency services before anything else. Deliberately broad: a false alarm costs a sentence. Untuned.</summary>
    private static readonly string[] SafetyWords =
        ["fire", "smoke", "gas", "carbon monoxide", "spark", "burning", "electric shock", "flood", "burst", "break in", "break-in", "broke in", "weapon", "hurt", "injur", "bleeding", "not breathing", "unconscious"];

    /// <summary>The first category with a word in the text wins. A starting point the person can change. Untuned.</summary>
    private static readonly (string Category, string[] Words)[] CategoryWords =
    [
        ("LOCK_KEY", ["lock", "key", "fob", "locked out", "door code"]),
        ("PEST", ["mouse", "mice", "rat", "roach", "cockroach", "ant ", "ants", "bug", "pest", "wasp"]),
        ("INTERNET", ["internet", "wifi", "wi-fi", "network", "router", "cable"]),
        ("HEATING_COOLING", ["heat", "cold", "hot in", "thermostat", "air con", "a/c", "radiator", "cooling"]),
        ("PLUMBING", ["water", "leak", "tap", "faucet", "toilet", "shower", "drain", "sink", "pipe", "flood"]),
        ("APPLIANCE", ["fridge", "freezer", "oven", "stove", "hob", "microwave", "washer", "dryer", "dishwasher"]),
        ("ELECTRICAL", ["light", "power", "socket", "outlet", "bulb", "breaker", "electric", "spark"]),
    ];

    private static readonly string[] SoonWords = ["no heat", "no water", "no power", "leak", "broken lock", "locked out", "overflow", "not working"];

    public static ToolResultData LivingSuggestCategory(string? what)
    {
        const string basis = "Fixed words matched against what you typed. It is a starting point, not an assessment, and nothing is saved.";
        var text = what?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(text)) return Living("living-suggest-category", [], [], basis, "Say what is wrong to get a starting category.");
        var safety = SafetyWords.FirstOrDefault(w => text.Contains(w, StringComparison.Ordinal));
        var code = CategoryWords.Where(c => c.Words.Any(w => text.Contains(w, StringComparison.Ordinal))).Select(c => c.Category).FirstOrDefault() ?? "OTHER";
        var category = RequestRules.Find(code)!;
        var urgency = safety is not null ? "URGENT" : SoonWords.Any(w => text.Contains(w, StringComparison.Ordinal)) ? "SOON" : RequestDetailRules.Routine;
        List<string> working = [$"Category: {category.Label}", $"Urgency: {RequestDetailRules.Label(RequestDetailRules.Urgencies, urgency)}", $"Typical time for this category: about {category.TypicalDays} days."];
        if (safety is not null) working.Insert(0, RequestDetailRules.EmergencyNote);
        return Living("living-suggest-category", [], working, basis,
            safety is not null ? RequestDetailRules.EmergencyNote : $"{category.Label}, {RequestDetailRules.Label(RequestDetailRules.Urgencies, urgency)?.ToLowerInvariant()}. You choose in the form.");
    }

    public static ToolResultData LivingVisitWindow(DateOnly today, RequestsData requests, string? wanted)
    {
        var (r, chooser) = Choose("request", "Request", requests.Items, x => x.Id.ToString("N"), x => $"{x.CategoryLabel}, {Day(x.Created)}", wanted);
        const string basis = "Your request as it stands. The window is an estimate, not a promise.";
        if (r is null) return Living("living-visit-window", [], [], basis, "You have no requests.", chooser: chooser);
        List<string> working = [$"Estimated between {Day(r.WindowFrom)} and {Day(r.WindowTo)}."];
        if (r.UpdatedOn is { } u) working.Add($"Last updated {Day(u)}.");
        if (r.CanClarify) working.Add("You can add a note.");
        if (r.CanReopen) working.Add("You can say it is still not fixed.");
        if (r.CanRate) working.Add("You can rate the repair.");
        var done = r.Status == RequestStages.Done;
        return Living("living-visit-window",
        [
            Fact("open", "Days since you reported it", "DAYS", today.DayNumber - r.Created.DayNumber),
            Fact("past", "Days past the estimate", "DAYS", done ? null : Math.Max(0, today.DayNumber - r.WindowTo.DayNumber)),
        ], working, basis, done ? "Marked done." : today > r.WindowTo ? "The estimated window has passed." : $"Estimated {Day(r.WindowFrom)} to {Day(r.WindowTo)}.", chooser: chooser);
    }

    public static ToolResultData LivingRepairSummary(RequestsData requests)
    {
        var items = requests.Items.OrderBy(r => r.Status == RequestStages.Done).ThenBy(r => r.Created).ToList();
        var lines = items.Select(r => $"- {r.CategoryLabel}, reported {Day(r.Created)}, {r.Steps.FirstOrDefault(s => s.Code == r.Status)?.Label ?? r.Status}: {r.Description}").ToList();
        return Living("living-repair-summary",
        [
            Fact("open", "Open", "COUNT", items.Count(r => r.Status != RequestStages.Done)),
            Fact("done", "Done", "COUNT", items.Count(r => r.Status == RequestStages.Done)),
        ], [], "Your own requests.", items.Count == 0 ? "You have no requests." : null, items.Count == 0 ? null : Lines(["My repair requests"], lines));
    }

    public static ToolResultData LivingCollectBy(DateOnly today, PackagesData parcels)
    {
        var waiting = parcels.Items.Where(p => p.PickedUp is null).OrderBy(p => p.Received).ToList();
        var by = waiting.Select(p => (p.Carrier, Date: p.Received.AddDays(DailyParameters.PackageHoldDays))).ToList();
        return Living("living-collect-by",
        [
            Fact("waiting", "Parcels waiting", "COUNT", waiting.Count),
            Fact("soonest", "Days to the soonest collect-by", "DAYS", by.Count == 0 ? null : Math.Max(0, by[0].Date.DayNumber - today.DayNumber)),
        ], by.Select(p => $"{p.Carrier}: by {Day(p.Date)}, {Away(p.Date, today)}").ToList(), $"A parcel is due for collection {DailyParameters.PackageHoldDays} days after it arrives.");
    }

    public static ToolResultData LivingGuestAllowance(GuestsData guests, DateOnly? visit)
    {
        var day = visit ?? guests.Today;
        var onDay = guests.Items.Count(g => g.Status == "ACTIVE" && g.VisitDate <= day && g.VisitDate.AddDays(Math.Max(0, g.Nights - 1)) >= day);
        var free = Math.Max(0, guests.MaxActive - guests.Active);
        var reason = day < guests.Today ? "That day has passed."
            : day > guests.Today.AddDays(guests.AdvanceDays) ? $"Passes can be made up to {guests.AdvanceDays} days ahead."
            : free == 0 ? $"You already hold {guests.MaxActive} passes."
            : null;
        return Living("living-guest-allowance",
        [
            Fact("free", "Passes you can still add", "COUNT", free),
            Fact("onDay", $"Guests already on {Day(day)}", "COUNT", onDay),
            Fact("nights", "Most nights a pass", "COUNT", guests.MaxNights),
        ], [], "Your guest passes and the building's limits.", reason ?? $"You can add a pass for {Day(day)}.");
    }

    public static ToolResultData LivingFreeAmenity(AmenitiesData amenities, DateOnly? day, string? wanted)
    {
        var date = day ?? amenities.Today;
        var (a, chooser) = Choose("amenity", "Amenity", amenities.Amenities, x => x.Code, x => x.Label, wanted);
        const string basis = "Times with a place left, from the booking page.";
        if (a is null) return Living("living-free-amenity", [], [], basis, "There is nothing to book here.", chooser: chooser);
        var slots = a.Days.FirstOrDefault(d => d.Date == date)?.Slots;
        var free = slots?.Where(s => s.Remaining > 0 && !s.Past && !s.Mine).ToList();
        return Living("living-free-amenity", [Fact("free", "Open times", "COUNT", free?.Count)],
            free?.Select(s => $"{Clock(s.StartMinute)} to {Clock(s.EndMinute)}, {s.Remaining} left").ToList() ?? [], basis,
            free is null ? $"Bookings are not open for {Day(date)}." : free.Count == 0 ? $"Nothing is open on {Day(date)}. A full time has a waitlist." : $"First open: {Clock(free[0].StartMinute)} on {Day(date)}.",
            chooser: chooser);
    }

    /// <summary>Pairs on the same day whose times overlap. Touching ends do not.</summary>
    public static ToolResultData LivingClashCheck(IReadOnlyList<TimedLine> items)
    {
        var ordered = items.OrderBy(i => i.Date).ThenBy(i => i.StartMinute).ToList();
        List<string> clashes = [];
        for (var i = 0; i < ordered.Count; i++)
            for (var j = i + 1; j < ordered.Count && ordered[j].Date == ordered[i].Date && ordered[j].StartMinute < ordered[i].EndMinute; j++)
                clashes.Add($"{Day(ordered[i].Date)}: {ordered[i].Label} ({Clock(ordered[i].StartMinute)}) overlaps {ordered[j].Label} ({Clock(ordered[j].StartMinute)})");
        return Living("living-clash-check",
        [
            Fact("checked", "Things with a time", "COUNT", ordered.Count),
            Fact("clashes", "Overlaps", "COUNT", ordered.Count == 0 ? null : clashes.Count),
        ], clashes, "Events you are going to, amenity bookings, your move-in time and move-out bookings.",
            ordered.Count == 0 ? "You have nothing with a time ahead." : clashes.Count == 0 ? "Nothing overlaps." : null);
    }

    private static string Ics(string text) => text.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\r", "").Replace("\n", "\\n");

    /// <summary>iCalendar text with local times (no zone), for the person to save as a .ics file.</summary>
    public static ToolResultData LivingCalendarFile(IReadOnlyList<TimedLine> items, DateTime stampUtc)
    {
        const string basis = "Events you are going to, amenity bookings, your move-in time and move-out bookings, as iCalendar text.";
        if (items.Count == 0) return Living("living-calendar-file", [Fact("entries", "Entries", "COUNT", 0)], [], basis, "You have nothing to add to a calendar.");
        static string At(DateOnly d, int minute) => d.ToDateTime(TimeOnly.MinValue).AddMinutes(minute).ToString("yyyyMMdd'T'HHmmss", System.Globalization.CultureInfo.InvariantCulture);
        List<string> lines = ["BEGIN:VCALENDAR", "VERSION:2.0", "PRODID:-//Campus Living//Demonstration//EN"];
        var n = 0;
        foreach (var i in items.OrderBy(i => i.Date).ThenBy(i => i.StartMinute))
        {
            lines.AddRange(["BEGIN:VEVENT", $"UID:living-{++n}-{At(i.Date, i.StartMinute)}", $"DTSTAMP:{stampUtc:yyyyMMdd'T'HHmmss'Z'}",
                $"DTSTART:{At(i.Date, i.StartMinute)}", $"DTEND:{At(i.Date, i.EndMinute)}", $"SUMMARY:{Ics(i.Label)}", "END:VEVENT"]);
        }
        lines.Add("END:VCALENDAR");
        return Living("living-calendar-file", [Fact("entries", "Entries", "COUNT", items.Count)], [], basis, "Copy the text and save it as a file ending .ics.", Lines(lines));
    }

    public static ToolResultData LivingAgreementGaps(HouseholdAgreementData agreement)
    {
        const string basis = "The roommate agreement as it stands. Nobody's own answers are shown.";
        if (!agreement.HasHousehold) return Living("living-agreement-gaps", [Fact("gaps", "Topics left out", "COUNT", null)], [], basis, "You have no shared home.");
        var gaps = agreement.Topics.Where(t => agreement.Choices.All(c => c.Topic != t.Code)).ToList();
        var waiting = agreement.People.Count(p => !p.Confirmed);
        return Living("living-agreement-gaps",
        [
            Fact("gaps", "Topics left out", "COUNT", gaps.Count),
            Fact("waiting", "People yet to confirm", "COUNT", agreement.Version is null ? null : waiting),
        ], gaps.Select(t => $"Not covered: {t.Label}").ToList(), basis, agreement.Version is null ? "There is no agreement yet." : gaps.Count == 0 && waiting == 0 ? "Every topic is covered and everyone has confirmed." : null);
    }

    public static ToolResultData LivingMyChores(ChoresData chores)
    {
        var mine = chores.Chores.Where(c => c.Mine).ToList();
        return Living("living-my-chores",
        [
            Fact("todo", "Yours still to do", "COUNT", chores.HasHousehold ? mine.Count(c => !c.Done) : null),
            Fact("done", "Yours done", "COUNT", chores.HasHousehold ? mine.Count(c => c.Done) : null),
        ], mine.Select(c => $"{c.Label}: {(c.Done ? "done" : "to do")}").ToList(), $"The rota for {Day(chores.WeekStart)} to {Day(chores.WeekEnd)}.",
            chores.HasHousehold ? null : "You have no shared home.");
    }

    public static ToolResultData LivingSplitPreview(BillsData bills, decimal? amount)
    {
        var members = bills.HasHousehold ? bills.People.Count : 0;
        var shares = members > 0 && amount is > 0m ? CommunityLifeRules.Shares(CommunityLifeRules.ToCents(amount.Value), members, bills.Items.Count) : null;
        return Living("living-split-preview",
        [
            Fact("people", "People sharing", "COUNT", members > 0 ? members : null),
            Fact("each", "Smallest share", "CURRENCY", shares?.Min() / 100m),
            Fact("largest", "Largest share", "CURRENCY", shares?.Max() / 100m),
        ], [], "The amount split as the bill page splits it, in cents that add to the whole.",
            members == 0 ? "You have no shared home." : amount is null ? "Type an amount." : null, hypothetical: true);
    }

    public static ToolResultData LivingSettleUp(BillsData bills)
    {
        var mine = bills.Settle.Where(t => t.FromMe || t.ToMe).ToList();
        var messages = mine.Select(t => t.FromMe
            ? $"Hi, by my figures I owe you {Money(t.Amount)} from our shared bills. I will send it to you directly."
            : $"Hi, by my figures you owe me {Money(t.Amount)} from our shared bills. Could you send it when you can?").ToList();
        return Living("living-settle-up",
        [
            Fact("iOwe", "You owe", "CURRENCY", bills.HasHousehold ? mine.Where(t => t.FromMe).Sum(t => t.Amount) : null),
            Fact("owed", "Owed to you", "CURRENCY", bills.HasHousehold ? mine.Where(t => t.ToMe).Sum(t => t.Amount) : null),
        ], mine.Select(t => $"{t.From} to {t.To}: {Money(t.Amount)}").ToList(), "The settle-up on the bill page. Nothing is collected or paid here.",
            !bills.HasHousehold ? "You have no shared home." : mine.Count == 0 ? "You are square." : null, messages.Count == 0 ? null : string.Join("\n\n", messages));
    }

    public static ToolResultData LivingPostCheck(BoardData board, string? category, string? title, string? body)
    {
        var problem = CommunityLifeRules.CheckPost(category, title, body);
        var full = board.OpenMine >= board.MaxOpen;
        return Living("living-post-check", [Fact("open", "Your open posts", "COUNT", board.OpenMine)],
            problem is { } p ? [p.Message] : [], "The board's own rules. The property team still checks every post before it appears.",
            full ? $"You already have {board.MaxOpen} open posts. Resolve one first." : problem is { } q ? q.Message : "This post would be accepted for checking.");
    }
}
