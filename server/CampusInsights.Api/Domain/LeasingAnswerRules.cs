using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>One approved answer: a question a prospect often asks and the words a person at the company agreed to say. Text is fixed; it is never produced on the spot.</summary>
public sealed record ApprovedAnswer(string Code, string Topic, string Question, string Answer, string? NextPage);

/// <summary>
/// LSG3 approved answers and the hand-off to a person (pure, tested). Answers are a fixed catalogue with a version: the product says only these words, and every one avoids a promise about a bed,
/// a price, a discount or a lease term (a gate test scans them for such words). A question the catalogue does not answer goes to a person through a fixed topic and a short note, with the same consent
/// and simulated bot check as a lead. The place where a Hudson-derived prospect assistant will sit is named (<see cref="AssistantSlot"/>) and stays off: it is a follow-up request. <b>The limits are untuned</b>
/// (docs/kpi-fixtures.md section 57). The wording is a demonstration text and needs a human read before real use.
/// </summary>
public static class LeasingAnswerRules
{
    public const string Version = "LSG-ANSWERS-1";
    public const int NoteMaxLength = 300;
    /// <summary>Questions one email address may send a person in a day, across properties.</summary>
    public const int DailyQuestionsPerEmail = 5;

    public static readonly IReadOnlyDictionary<string, string> Topics = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["FLOOR_PLANS"] = "Floor plans and rooms", ["AMENITIES"] = "Amenities", ["RENT"] = "Rent and fees", ["AVAILABILITY"] = "Availability and the waitlist", ["TOURS"] = "Tours",
        ["APPLYING"] = "Applying", ["LEASE"] = "Lease terms", ["ACCESSIBILITY"] = "Accessibility", ["OTHER"] = "Something else",
    };

    /// <summary>The slot for a Hudson-derived prospect assistant. Not built: it needs its own request, a check against these answers and a human read of its wording.</summary>
    public const string AssistantSlot = "A prospect assistant may one day answer in your own words. It is not part of this demonstration, so every answer below is fixed text and a person can always take over.";

    public static readonly IReadOnlyList<ApprovedAnswer> Answers =
    [
        new("FLOORPLAN_TYPES", "FLOOR_PLANS", "What kinds of rooms and floor plans are there?", "Each property lists its floor plans by name, with the number of bedrooms and bathrooms and the beds in each unit. Open a property to see them. Photos and room sizes are not part of this demonstration.", "property"),
        new("FLOORPLAN_FURNITURE", "FLOOR_PLANS", "Is a room furnished?", "Some properties list furnished options as an amenity. Check the property's amenities, and ask a person what is in a particular room before you decide.", "property"),
        new("AMENITIES_LIST", "AMENITIES", "What does a property offer?", "A property shows the amenities it has from a fixed list, such as study rooms, laundry or a shuttle. A property shows only what it has, and an amenity can change. Ask a person to confirm one that matters to you.", "search"),
        new("AMENITIES_FILTER", "AMENITIES", "Can I look for a place with a particular amenity?", "Yes. On Find a place, tick the amenities you must have and only properties that list them stay on the page.", "search"),
        new("RENT_HOW_SHOWN", "RENT", "How is rent shown?", "Where a published rate is in force, a floor plan shows it per bed per month with the date it rests on. It is the rate alone: it is not a total and it leaves out fees, deposits, utilities and any offer. Where there is no published rate it says price on request.", "property"),
        new("RENT_TOTAL", "RENT", "What will I pay in total?", "This page does not work out a total. A person can tell you what a place costs and what is and is not included. Leave your details and ask.", null),
        new("AVAIL_HOW", "AVAILABILITY", "How do I know if a bed is open?", "A property shows an estimate of open beds with the date of the count it comes from and how recent that is. It is an estimate, changes often and holds no bed for you. A person confirms what is open.", "property"),
        new("AVAIL_UNKNOWN", "AVAILABILITY", "What if it says availability is unknown?", "It means there is no recent count to rest on, not that nothing is open. Ask a person, or ask about the waitlist.", null),
        new("TOURS_STAFFED", "TOURS", "Can I visit?", "Where a property offers staffed tours, open the Tour tab, choose the property and a time, and leave your details. You get a reference to move or cancel the booking. If no time suits, or the property shows none, ask a person about a visit.", "tour"),
        new("TOURS_SELF", "TOURS", "Can I tour on my own?", "Self-guided tours are planned only for properties that can support them safely, with a person always available instead. They are not part of this demonstration.", "tour"),
        new("APPLY_HOW", "APPLYING", "How do I apply?", "Applying is a hand-off to the application, which is not part of this demonstration yet. Screening, the lease and payment stay with their own systems. Leave your interest and a person can explain the steps.", "apply"),
        new("APPLY_PROSPECT", "APPLYING", "Does leaving my interest apply for me?", "No. Leaving your interest only lets a person reply in the way you chose. It creates no application, no account and no hold on a bed.", null),
        new("LEASE_TERMS", "LEASE", "What are the lease terms?", "Lease terms, dates and conditions are set out in the lease itself, which a person provides. This page does not state them and cannot change them.", null),
        new("ACCESS_HOW", "ACCESSIBILITY", "What if I need an accessible room or a reasonable adjustment?", "Please ask a person. They can tell you what a property offers and who to speak to. Say what you need in a short note, without medical detail.", null),
    ];

    public static ApprovedAnswer? Find(string? code) => Answers.FirstOrDefault(a => a.Code == code);
    public static string TopicLabel(string topic) => Topics.TryGetValue(topic, out var l) ? l : topic;
    public static bool IsTopic(string? topic) => topic is not null && Topics.ContainsKey(topic);

    /// <summary>Words a promise would use. Approved answers never contain them (checked by a test), so the product never promises a bed, a price, a discount or a term.</summary>
    public static readonly IReadOnlyList<string> PromiseWords = ["guarantee", "guaranteed", "discount", "free rent", "special offer", "reserved for you", "we promise", "will be available", "locked in", "no fees"];

    private static readonly Regex Email = new(@"[^@\s]+@[^@\s]+\.[^@\s]{2,}", RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Problems with a hand-off, by field. Contact, follow-up and consent are the lead rules; the topic must be on the list; the note is optional, at most <see cref="NoteMaxLength"/> characters, free of control
    /// characters and of an email address (a person's contact belongs in the contact fields, where it is handled as such).
    /// </summary>
    public static IReadOnlyDictionary<string, string[]> Check(string? topic, string? note, string? givenName, string? email, string? phone, string? followUp, bool consent, string? consentVersion)
    {
        var errors = new Dictionary<string, string[]>(LeasingLeadRules.Check(givenName, email, phone, followUp, null, consent, consentVersion));
        if (!IsTopic(topic)) errors["topic"] = ["Choose what your question is about."];
        var trimmed = note?.Trim() ?? "";
        if (trimmed.Length > NoteMaxLength) errors["note"] = [$"Use at most {NoteMaxLength} characters."];
        else if (trimmed.Any(c => char.IsControl(c) && c is not '\n' and not '\r' and not '\t')) errors["note"] = ["Use plain words only."];
        else if (Email.IsMatch(trimmed)) errors["note"] = ["Leave contact details out of the note. Use the email field above."];
        return errors;
    }
}
