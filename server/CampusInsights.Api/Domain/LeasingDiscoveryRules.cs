using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>A published fact about a property: a topic, a code, words, and a fee's amount and period where there is one.</summary>
public sealed record LeasingFact(string Topic, string Code, string Label, string Detail, decimal? Amount, string? Period, DateOnly ReviewedOn);

/// <summary>An approved answer about one property, built only from its facts of one topic and dated by the oldest of them.</summary>
public sealed record PropertyAnswer(string Topic, string Question, string Answer, DateOnly ReviewedOn);

/// <summary>
/// LSG9 (pure, tested): the facts a prospect filters and reads, a tour's party and access need, a saved place's label and note, and the optional marketing choice. A fee is shown with its period and
/// never added into a total; nothing here scores safety or ranks a neighbourhood. <b>The limits are untuned</b> (docs/kpi-fixtures.md section 67).
/// </summary>
public static class LeasingDiscoveryRules
{
    public const string Private = "PRIVATE", Shared = "SHARED";
    public const int MaxParty = 4;
    public const int LabelMaxLength = 40;
    public const int PlaceNoteMaxLength = 300;

    /// <summary>The fact codes a prospect may filter on.</summary>
    public static readonly IReadOnlyList<string> Features = ["PETS_ALLOWED", "STEP_FREE_ENTRY", "LIFT", "ADAPTED_UNITS"];

    public static readonly IReadOnlyDictionary<string, string> Topics = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["FEE"] = "Fees", ["DEPOSIT"] = "Deposit", ["UTILITY"] = "Utilities", ["PARKING"] = "Parking", ["TRANSIT"] = "Transit",
        ["PETS"] = "Pets", ["ACCESSIBILITY"] = "Accessibility", ["POLICY"] = "Policies", ["CONTACT"] = "How to reach the team",
    };

    private static readonly IReadOnlyDictionary<string, string> Questions = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["FEE"] = "What fees are there?", ["DEPOSIT"] = "Is there a deposit?", ["UTILITY"] = "Which utilities are included?", ["PARKING"] = "Can I park?", ["TRANSIT"] = "How do I get to campus?",
        ["PETS"] = "Are pets allowed?", ["ACCESSIBILITY"] = "What is accessible?", ["POLICY"] = "What are the house rules?", ["CONTACT"] = "How do I reach someone?",
    };

    public static readonly IReadOnlyDictionary<string, string> AccessNeeds = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["STEP_FREE"] = "Step-free route", ["HEARING"] = "Hearing support", ["VISUAL"] = "Visual support", ["OTHER"] = "Another need (the host will ask)",
    };

    public static readonly IReadOnlyList<string> PreferredTerms = ["FALL", "SPRING", "FLEXIBLE"];

    public const string RetentionNote = "Deleting removes your saved places, their notes, your contact choice and your marketing choice. Interest forms, tour bookings and any application are records of what you asked for and stay; ask a person about removing them.";

    public static string TopicLabel(string topic) => Topics.TryGetValue(topic, out var l) ? l : topic;

    /// <summary>One answer per topic that has facts, in the order of <see cref="Topics"/>. A topic without a fact has no answer: nothing is assumed.</summary>
    public static IReadOnlyList<PropertyAnswer> Answers(IReadOnlyList<LeasingFact> facts) =>
        Topics.Keys.Select(topic => (topic, rows: facts.Where(f => f.Topic == topic).ToList())).Where(x => x.rows.Count > 0)
            .Select(x => new PropertyAnswer(x.topic, Questions[x.topic], string.Join(" ", x.rows.Select(Sentence)), x.rows.Min(r => r.ReviewedOn))).ToList();

    private static string Sentence(LeasingFact f)
    {
        var money = f.Amount is { } a ? " ($" + a.ToString("0.##", CultureInfo.InvariantCulture) + (f.Period == "MONTHLY" ? " a month" : " once") + ")" : "";
        return f.Label + money + ": " + f.Detail;
    }

    /// <summary>The lease lengths in months a plan offers, shortest first.</summary>
    public static IReadOnlyList<int> LeaseMonths(bool five, bool ten, bool twelve)
    {
        var list = new List<int>();
        if (five) list.Add(5);
        if (ten) list.Add(10);
        if (twelve) list.Add(12);
        return list;
    }

    /// <summary>A party of one to <see cref="MaxParty"/> and at most one access need from the list.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckParty(int? partySize, string? accessNeed)
    {
        var errors = new Dictionary<string, string[]>();
        if (partySize is < 1 or > MaxParty) errors["partySize"] = [$"A tour takes 1 to {MaxParty} people."];
        if (!string.IsNullOrEmpty(accessNeed) && !AccessNeeds.ContainsKey(accessNeed)) errors["accessNeed"] = ["Choose an access need from the list, or none."];
        return errors;
    }

    /// <summary>A short label and a note a person keeps for themselves: plain characters only.</summary>
    public static IReadOnlyDictionary<string, string[]> CheckPlaceNote(string? label, string? note)
    {
        var errors = new Dictionary<string, string[]>();
        if (label is not null && (label.Trim().Length > LabelMaxLength || label.Any(char.IsControl))) errors["label"] = [$"Use at most {LabelMaxLength} plain characters."];
        if (note is not null && (note.Trim().Length > PlaceNoteMaxLength || note.Any(c => char.IsControl(c) && c is not ('\n' or '\r')))) errors["note"] = [$"Use at most {PlaceNoteMaxLength} plain characters."];
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> CheckPreferences(string? preferredTerm)
    {
        var errors = new Dictionary<string, string[]>();
        if (!string.IsNullOrEmpty(preferredTerm) && !PreferredTerms.Contains(preferredTerm)) errors["preferredTerm"] = ["Choose Fall, Spring, flexible or nothing."];
        return errors;
    }
}
