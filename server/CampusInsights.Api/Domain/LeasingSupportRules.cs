using System.Globalization;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>One line of a cost estimate: what it is, the published amount and how it was counted.</summary>
public sealed record CostLine(string Label, decimal Amount, string Basis);

/// <summary>
/// LSG12 (pure, tested): what a prospect may share with a family supporter and for how long, the supporter's party, callback and notification choices, the family hand-over, and an estimate made from
/// published values only. An estimate is labelled, never a quote and never a judgement about affordability; a deposit is shown beside it, never inside it. <b>The limits are untuned</b>
/// (docs/kpi-fixtures.md section 70).
/// </summary>
public static class LeasingSupportRules
{
    public const int DefaultShareDays = 14;
    public const int MaxShareDays = 60;
    public const int MaxActiveShares = 3;
    public const int MaxSharedPlaces = 5;
    public const int NoteMaxLength = 500;
    public const int CallbackNoteMaxLength = 300;
    public const int CallbacksPerDay = 3;

    public const string Active = "ACTIVE", Expired = "EXPIRED", Revoked = "REVOKED";
    public const string NotConfirmed = "NOT_CONFIRMED", ConfirmedWaiting = "CONFIRMED_WAITING", Ready = "READY";

    public static readonly IReadOnlyDictionary<string, string> Arrivals = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["DRIVING"] = "Driving", ["TRANSIT"] = "Public transport", ["FLYING"] = "Flying in", ["UNSURE"] = "Not sure yet",
    };

    public static readonly IReadOnlyDictionary<string, string> Topics = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["VISIT"] = "Planning a visit", ["COSTS"] = "Costs and fees", ["PARKING"] = "Parking and travel", ["MOVE_IN"] = "Moving in", ["GUARANTOR"] = "Guarantor process", ["OTHER"] = "Something else",
    };

    public static readonly IReadOnlyDictionary<string, string> Categories = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["TOUR_REMINDERS"] = "Reminders for a tour shared with you", ["SHARE_CHANGES"] = "When something is shared with you", ["PUBLIC_UPDATES"] = "Public news about shared places",
    };

    public static readonly IReadOnlyList<string> DefaultCategories = ["TOUR_REMINDERS", "SHARE_CHANGES"];

    public static readonly IReadOnlyDictionary<string, string> Channels = new Dictionary<string, string>(StringComparer.Ordinal) { ["EMAIL"] = "Email", ["IN_APP"] = "In the app" };

    public static string Status(DateTime expiresAtUtc, DateTime? revokedAtUtc, DateTime nowUtc) => revokedAtUtc is not null ? Revoked : expiresAtUtc <= nowUtc ? Expired : Active;

    public static string StatusLabel(string status) => status switch { Active => "Shared", Expired => "Expired", _ => "Stopped" };

    private static bool Plain(string text) => !text.Any(c => char.IsControl(c) && c is not ('\n' or '\r'));

    public static IReadOnlyDictionary<string, string[]> CheckShare(string? email, int? days, int places, bool hasTour, string? tourNotes)
    {
        var errors = new Dictionary<string, string[]>();
        if (!LeasingLeadRules.LooksLikeEmail(email)) errors["supporterEmail"] = ["Enter the email address of the person's supporter account."];
        if (days is < 1 or > MaxShareDays) errors["days"] = [$"Choose from 1 to {MaxShareDays} days."];
        if (places > MaxSharedPlaces) errors["propertyIds"] = [$"Share at most {MaxSharedPlaces} places."];
        else if (places == 0 && !hasTour) errors["propertyIds"] = ["Choose at least one place or a tour to share."];
        if (CheckNotes(tourNotes) is { } problem) errors["tourNotes"] = [problem];
        return errors;
    }

    public static string? CheckNotes(string? notes) =>
        notes is not null && (notes.Trim().Length > NoteMaxLength || !Plain(notes)) ? $"Use at most {NoteMaxLength} plain characters." : null;

    public static IReadOnlyDictionary<string, string[]> CheckParty(int? attendees, string? arrival, string? accessNeed)
    {
        var errors = new Dictionary<string, string[]>();
        if (attendees is null or < 1 or > LeasingDiscoveryRules.MaxParty) errors["attendees"] = [$"Choose 1 to {LeasingDiscoveryRules.MaxParty} people."];
        if (!string.IsNullOrEmpty(arrival) && !Arrivals.ContainsKey(arrival)) errors["arrival"] = ["Choose how you will arrive from the list, or none."];
        if (!string.IsNullOrEmpty(accessNeed) && !LeasingDiscoveryRules.AccessNeeds.ContainsKey(accessNeed)) errors["accessNeed"] = ["Choose an access need from the list, or none."];
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> CheckCallback(string? topic, string? note, string? preference, string? phone)
    {
        var errors = new Dictionary<string, string[]>();
        if (topic is null || !Topics.ContainsKey(topic)) errors["topic"] = ["Choose what it is about."];
        if (note is not null && (note.Trim().Length > CallbackNoteMaxLength || !Plain(note) || note.Contains('@'))) errors["note"] = [$"Use at most {CallbackNoteMaxLength} plain characters, with no email address."];
        if (preference is not ("EMAIL" or "PHONE")) errors["preference"] = ["Choose email or phone."];
        else if (preference == "PHONE" && !LeasingLeadRules.LooksLikePhone(phone)) errors["phone"] = ["Enter a phone number, seven to fifteen digits."];
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> CheckPreferences(IReadOnlyList<string>? categories, string? channel)
    {
        var errors = new Dictionary<string, string[]>();
        if (categories is null || categories.Any(c => !Categories.ContainsKey(c))) errors["categories"] = ["Choose from the list, or none."];
        if (channel is null || !Channels.ContainsKey(channel)) errors["channel"] = ["Choose email or in the app."];
        return errors;
    }

    /// <summary>A separate Campus Family invitation needs a confirmed relationship and a signed lease; nothing here creates a Family account.</summary>
    public static (string Status, string Label, string Note) Family(bool confirmed, bool leaseSigned) =>
        !confirmed ? (NotConfirmed, "Not confirmed", "The student has not confirmed a family relationship. A shared link never gives Campus Family access.")
        : !leaseSigned ? (ConfirmedWaiting, "Confirmed, waiting for a lease", "The relationship is confirmed. A Campus Family invitation can follow only after a lease exists, and it is separate from this account.")
        : (Ready, "Ready for a Campus Family invitation", "A separate Campus Family invitation would be sent after the student becomes a resident. Campus Family shows only what the resident then permits. Nothing is sent in this demonstration.");

    public static string FamilyReference(Guid shareId) => "SIM-FAM-" + shareId.ToString("N")[..8].ToUpperInvariant();

    /// <summary>Rent for the months, the one-time fees and any chosen monthly extras for the same months. The deposit is not part of it.</summary>
    public static (IReadOnlyList<CostLine> Lines, decimal Total) Estimate(decimal monthlyRate, int months, IReadOnlyList<(string Label, decimal Amount)> oneTime, IReadOnlyList<(string Label, decimal Amount)> monthly)
    {
        var lines = new List<CostLine> { new("Rent", monthlyRate * months, Times(monthlyRate, months)) };
        lines.AddRange(oneTime.Select(f => new CostLine(f.Label, f.Amount, "Paid once")));
        lines.AddRange(monthly.Select(f => new CostLine(f.Label, f.Amount * months, Times(f.Amount, months))));
        return (lines, lines.Sum(l => l.Amount));
    }

    /// <summary>The estimate from a property's published facts: every one-time fee, and the parking or pet fee where asked for.</summary>
    public static (IReadOnlyList<CostLine> Lines, decimal Total) Published(IReadOnlyList<LeasingFactData> facts, decimal monthlyRate, int months, bool parking, bool pet) =>
        Estimate(monthlyRate, months,
            [.. facts.Where(f => f.Topic == "FEE" && f.Period == "ONCE" && f.Amount is not null).Select(f => (f.Label, f.Amount!.Value))],
            [.. facts.Where(f => f.Amount is not null && f.Period == "MONTHLY" && ((parking && f.Code == "PARKING_PERMIT") || (pet && f.Code == "PETS_ALLOWED"))).Select(f => (f.Label, f.Amount!.Value))]);

    /// <summary>Utilities the estimate leaves out because they are billed apart.</summary>
    public static IReadOnlyList<string> BilledSeparately(IReadOnlyList<LeasingFactData> facts) =>
        [.. facts.Where(f => f.Topic == "UTILITY" && f.Detail.StartsWith("Billed", StringComparison.Ordinal)).Select(f => f.Label + ": " + f.Detail)];

    private static string Times(decimal amount, int months) => "$" + amount.ToString("0.##", CultureInfo.InvariantCulture) + " a month for " + months.ToString(CultureInfo.InvariantCulture) + " months";
}
