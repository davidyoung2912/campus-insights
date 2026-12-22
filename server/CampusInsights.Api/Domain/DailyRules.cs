namespace CampusInsights.Api.Domain;

/// <summary>Starting values for the daily routine (Campus Living CL9). Untuned; listed in docs/kpi-fixtures.md section 44b.</summary>
public static class DailyParameters
{
    public const int MinDescription = 10, MaxDescription = 300, MaxNote = 200;
    public const int MaxGuestName = 30, MaxActiveGuestPasses = 3, GuestAdvanceDays = 14, MaxGuestNights = 2;
    /// <summary>A parcel waiting this many days is flagged "collect soon".</summary>
    public const int PackageHoldDays = 7;
    public const int AmenityAdvanceDays = 7, MaxUpcomingBookings = 3, NoShowReleaseMinutes = 15;
    /// <summary>The estimated repair window is the category's typical days after the request, for this many days.</summary>
    public const int EstimateSpreadDays = 2;
    public const int LedgerLookbackDays = 180, UpcomingChargeDays = 30;
    /// <summary>Two-way repair updates (LVP2): how short and how long a resident's note is, and how many one request may hold.</summary>
    public const int MinNote = 3, MaxRequestNote = 300, MaxNotesPerRequest = 10;
    public const int MinReason = 10;
    public const int MaxWaitlist = 3;
}

public sealed record RequestCategory(string Code, string Label, int TypicalDays);

public static class RequestStages
{
    public const string Received = "RECEIVED", Scheduled = "SCHEDULED", InProgress = "IN_PROGRESS", Done = "DONE";
    public static readonly IReadOnlyList<(string Code, string Label)> Order =
        [(Received, "Received"), (Scheduled, "Scheduled"), (InProgress, "In progress"), (Done, "Done")];

    public static string? Next(string status)
    {
        var i = -1;
        for (var k = 0; k < Order.Count; k++) if (Order[k].Code == status) i = k;
        return i < 0 || i == Order.Count - 1 ? null : Order[i + 1].Code;
    }

    public static bool Known(string status) => Order.Any(o => o.Code == status);
}

/// <summary>Report a problem, track it, rate it (plan CL9), pure. A resident request is kept apart from the property's own work-order counts (decision D9).</summary>
public static class RequestRules
{
    public static readonly IReadOnlyList<RequestCategory> Categories =
    [
        new("PLUMBING", "Plumbing or water", 2), new("ELECTRICAL", "Lights or power", 2), new("HEATING_COOLING", "Heating or cooling", 2), new("APPLIANCE", "Appliance", 3),
        new("INTERNET", "Internet or cable", 2), new("PEST", "Pests", 3), new("LOCK_KEY", "Lock or key", 1), new("OTHER", "Something else", 4),
    ];

    /// <summary>The category a defect found at inspection most likely belongs to (a starting point the resident can change).</summary>
    public static string CategoryForArea(string area) => area switch
    {
        "entry-door" => "LOCK_KEY", "bathroom" => "PLUMBING", "kitchen" or "appliances" => "APPLIANCE", "lights-power" => "ELECTRICAL", _ => "OTHER",
    };

    public static RequestCategory? Find(string? code) => Categories.FirstOrDefault(c => c.Code == code);

    /// <summary>Plain text only: no control characters, no web or email address (a request is not a place to paste contact details).</summary>
    public static bool PlainText(string text) =>
        !text.Any(char.IsControl) && !text.Contains('@') && !text.Contains("http", StringComparison.OrdinalIgnoreCase) && !text.Contains("www.", StringComparison.OrdinalIgnoreCase);

    public static (string Field, string Message)? Check(string? category, string? description, string? photo)
    {
        if (Find(category) is null) return ("category", "Pick what kind of problem it is.");
        var d = description?.Trim() ?? "";
        if (d.Length < DailyParameters.MinDescription) return ("description", $"Say what is wrong in at least {DailyParameters.MinDescription} characters.");
        if (d.Length > DailyParameters.MaxDescription) return ("description", $"Keep it to {DailyParameters.MaxDescription} characters.");
        if (!PlainText(d)) return ("description", "Use plain words, with no web or email addresses.");
        if (photo is not null && !InspectionCatalog.SamplePhotos.Any(p => p.Code == photo)) return ("photoCode", "Pick one of the sample photos.");
        return null;
    }

    /// <summary>The estimated window: the category's typical days after the request, for the spread. A guide, never a promise.</summary>
    public static (DateOnly From, DateOnly To) Window(DateOnly created, string category)
    {
        var days = Find(category)?.TypicalDays ?? 4;
        return (created.AddDays(days), created.AddDays(days + DailyParameters.EstimateSpreadDays));
    }

    public static bool CanRate(string status, int? rating) => status == RequestStages.Done && rating is null;

    public static (string Field, string Message)? CheckRating(int rating, string? note)
    {
        if (rating is < 1 or > 5) return ("rating", "Rate from 1 to 5.");
        var n = note?.Trim();
        if (n is { Length: > DailyParameters.MaxNote }) return ("note", $"Keep the note to {DailyParameters.MaxNote} characters.");
        if (n is not null && !PlainText(n)) return ("note", "Use plain words, with no web or email addresses.");
        return null;
    }

    /// <summary>A low rating asks for a private follow-up from the property team. It never gates or changes any public review invitation (decision D6).</summary>
    public static bool WantsFollowUp(int rating) => rating <= 2;
}

/// <summary>What a report says beyond its category (LVP2), and what a resident may add to it later.</summary>
public static class RequestDetailRules
{
    public const string Routine = "ROUTINE", InApp = "APP", Clarify = "CLARIFY", FollowUp = "FOLLOW_UP";
    public const string EmergencyNote = "In an emergency such as fire, a gas smell, flooding or anyone in danger, call emergency services first. This form is not an emergency line.";
    public static readonly IReadOnlyList<(string Code, string Label)> Urgencies = [(Routine, "Routine"), ("SOON", "Soon, within a day or two"), ("URGENT", "Urgent")];
    public static readonly IReadOnlyList<(string Code, string Label)> Locations =
        [("BEDROOM", "Bedroom"), ("BATHROOM", "Bathroom"), ("KITCHEN", "Kitchen"), ("LIVING", "Living area"), ("ENTRY", "Entry or front door"), ("OTHER", "Somewhere else")];
    public static readonly IReadOnlyList<(string Code, string Label)> Contacts = [(InApp, "In the app"), ("EMAIL", "By email"), ("PHONE", "By phone")];

    public static string? Label(IReadOnlyList<(string Code, string Label)> list, string? code) => list.FirstOrDefault(x => x.Code == code).Label;

    public static (string Field, string Message)? Check(string? urgency, string? location, string? contact)
    {
        if (urgency is not null && Label(Urgencies, urgency) is null) return ("urgency", "Pick how urgent it is.");
        if (location is not null && Label(Locations, location) is null) return ("location", "Pick where in your home it is.");
        if (contact is not null && Label(Contacts, contact) is null) return ("contact", "Pick how you would like to hear back.");
        return null;
    }

    /// <summary>A clarification only makes sense while the work is open; a follow-up may be asked at any stage.</summary>
    public static bool CanAdd(string kind, string status) => kind == FollowUp || (kind == Clarify && status != RequestStages.Done);

    public static (string Field, string Message)? CheckNote(string? kind, string? text)
    {
        if (kind is not (Clarify or FollowUp)) return ("kind", "Choose a clarification or a follow-up.");
        var t = text?.Trim() ?? "";
        if (t.Length < DailyParameters.MinNote) return ("text", "Write what you want the team to know.");
        if (t.Length > DailyParameters.MaxRequestNote) return ("text", $"Keep it to {DailyParameters.MaxRequestNote} characters.");
        return RequestRules.PlainText(t) ? null : ("text", "Use plain words, with no web or email addresses.");
    }

    public static (string Field, string Message)? CheckReason(string? reason)
    {
        var t = reason?.Trim() ?? "";
        if (t.Length < DailyParameters.MinReason) return ("reason", $"Say what is still wrong in at least {DailyParameters.MinReason} characters.");
        if (t.Length > DailyParameters.MaxNote) return ("reason", $"Keep it to {DailyParameters.MaxNote} characters.");
        return RequestRules.PlainText(t) ? null : ("reason", "Use plain words, with no web or email addresses.");
    }
}

/// <summary>Parcel problems (LVP2). The front desk works these from LVP4.</summary>
public static class PackageIssueRules
{
    public static readonly IReadOnlyList<(string Code, string Label)> Types = [("MISSING", "I cannot find it"), ("DAMAGED", "It arrived damaged"), ("MISDELIVERED", "It is not mine, or went to the wrong person")];

    public static (string Field, string Message)? Check(string? code, string? note)
    {
        if (Types.All(t => t.Code != code)) return ("code", "Pick what went wrong.");
        var n = note?.Trim();
        if (n is { Length: > DailyParameters.MaxNote }) return ("note", $"Keep the note to {DailyParameters.MaxNote} characters.");
        return n is null || RequestRules.PlainText(n) ? null : ("note", "Use plain words, with no web or email addresses.");
    }
}

public static class GuestRules
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string PassCode(ReadOnlySpan<byte> random)
    {
        var chars = new char[6];
        for (var i = 0; i < 6; i++) chars[i] = Alphabet[random[i % random.Length] % Alphabet.Length];
        return "GP-" + new string(chars);
    }

    /// <summary>A first name only: letters, spaces, hyphens and apostrophes.</summary>
    public static bool ValidName(string? name) =>
        name is { Length: >= 1 and <= DailyParameters.MaxGuestName } && name.Any(char.IsLetter) && name.All(c => char.IsLetter(c) || c is ' ' or '-' or '\'');

    public static (string Field, string Message)? Check(string? name, DateOnly visit, int nights, DateOnly today)
    {
        if (!ValidName(name?.Trim())) return ("guestName", "Give your guest's first name, letters only.");
        if (visit < today) return ("visitDate", "The visit cannot be in the past.");
        if (visit > today.AddDays(DailyParameters.GuestAdvanceDays)) return ("visitDate", $"A pass can be made up to {DailyParameters.GuestAdvanceDays} days ahead.");
        if (nights < 1 || nights > DailyParameters.MaxGuestNights) return ("nights", $"A pass covers 1 to {DailyParameters.MaxGuestNights} nights.");
        return null;
    }

    /// <summary>ACTIVE until the last night has passed, then EXPIRED; a cancelled pass stays CANCELLED.</summary>
    public static string Status(DateOnly visit, int nights, bool cancelled, DateOnly today) =>
        cancelled ? "CANCELLED" : visit.AddDays(nights - 1) < today ? "EXPIRED" : "ACTIVE";
}

public static class PackageRules
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    public static string PickupCode(ReadOnlySpan<byte> random)
    {
        var chars = new char[6];
        for (var i = 0; i < 6; i++) chars[i] = Alphabet[random[i % random.Length] % Alphabet.Length];
        return "PK-" + new string(chars);
    }

    public static int DaysWaiting(DateOnly received, DateOnly today) => Math.Max(0, today.DayNumber - received.DayNumber);
    public static bool CollectSoon(DateOnly received, DateOnly? pickedUp, DateOnly today) => pickedUp is null && DaysWaiting(received, today) >= DailyParameters.PackageHoldDays;
}

public static class AmenityRules
{
    /// <summary>The start minutes of the day's slots: from opening, one slot at a time, while a whole slot fits before closing.</summary>
    public static IReadOnlyList<int> SlotStarts(int open, int close, int slotMinutes)
    {
        var list = new List<int>();
        if (slotMinutes <= 0) return list;
        for (var m = open; m + slotMinutes <= close; m += slotMinutes) list.Add(m);
        return list;
    }

    /// <summary>A booking not checked in is released once the release time has passed. <paramref name="nowMinute"/> is the minute of the day now (demonstration: the server clock).</summary>
    public static bool Released(DateOnly date, int start, bool checkedIn, DateOnly today, int nowMinute) =>
        !checkedIn && (date < today || (date == today && nowMinute > start + DailyParameters.NoShowReleaseMinutes));

    public static string Status(bool cancelled, bool checkedIn, DateOnly date, int start, DateOnly today, int nowMinute) =>
        cancelled ? "CANCELLED" : checkedIn ? "CHECKED_IN" : Released(date, start, checkedIn, today, nowMinute) ? "RELEASED" : "BOOKED";

    public static int Remaining(int capacity, int taken) => Math.Max(0, capacity - taken);
}

public static class BalanceRules
{
    public static string TypeLabel(string type) => type switch { "RENT" => "Rent", "UTILITY" => "Utilities", "FEE" => "Fee", "DAMAGE" => "Damage charge", _ => "Charge" };

    public static decimal Open(decimal amount, decimal paid, decimal writtenOff) => Math.Max(0m, amount - paid - writtenOff);

    /// <summary>PAID, OVERDUE (open and past due), DUE (open and due today), or UPCOMING (open and not yet due).</summary>
    public static string Status(DateOnly due, decimal open, DateOnly today) => open <= 0 ? "PAID" : due < today ? "OVERDUE" : due == today ? "DUE" : "UPCOMING";

    /// <summary>A plain sentence for one line: what it is, when it was due, and what is left.</summary>
    public static string Explain(string type, DateOnly due, decimal amount, decimal paid, decimal writtenOff, string status)
    {
        var label = TypeLabel(type).ToLowerInvariant();
        var when = due.ToString("d MMM yyyy", System.Globalization.CultureInfo.InvariantCulture);
        var open = Open(amount, paid, writtenOff);
        return status switch
        {
            "PAID" => $"This {label} charge of {amount:0.00} due {when} is paid in full.",
            "UPCOMING" => $"This {label} charge of {amount:0.00} is due {when}. Nothing is owed yet.",
            "DUE" => $"This {label} charge of {amount:0.00} is due today. {open:0.00} is still open.",
            _ => $"This {label} charge of {amount:0.00} was due {when}. {open:0.00} is still open.",
        };
    }
}
