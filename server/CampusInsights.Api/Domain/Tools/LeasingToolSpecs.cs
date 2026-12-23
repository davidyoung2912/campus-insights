namespace CampusInsights.Api.Domain;

/// <summary>
/// The calculating tools of Campus Leasing for a visitor and for the people looking for a home (docs/tool-expansion-plan.md, TA4). The signed-in route serves five relationships, so an
/// entry's personas are the relationship codes that get it. The visitor's anonymous route holds only the entries of <see cref="Visitor"/>, which read the public pages' data and nothing
/// about a person. Pages are keys of the Leasing app. Every tool reads through the pages' own services, so it shows nothing a page would not.
/// </summary>
public static class LeasingToolSpecs
{
    public const string Verified = "VERIFIED", Applicant = "APPLICANT", CoApplicant = "CO_APPLICANT", Guarantor = "GUARANTOR", Supporter = "SUPPORTER";

    public const string MonthsKey = "months", PeopleKey = "people", BillsKey = "bills", BudgetKey = "budget", FamilyKey = "family";

    private static readonly string[] Everyone = [Verified, Applicant, CoApplicant, Guarantor, Supporter];
    private static readonly string[] Browsers = [Verified, Applicant, Supporter];
    private static readonly string[] Own = [Verified, Applicant];
    private static readonly string[] Parties = [Applicant, CoApplicant, Guarantor];

    private static ToolSpec L(string code, string title, string summary, string[] roles, string[] pages, ToolInput[]? inputs = null, params string[] choices) =>
        new(code, title, summary, [], roles, pages, inputs ?? [], Choices: choices.Length == 0 ? null : choices);

    private static ToolInput Whole(string key, string label, decimal min, decimal max, string? hint = null) => new(key, label, ToolInputKinds.Integer, min, max, hint);

    private static ToolInput Amount(string key, string label, string? hint = null) => new(key, label, ToolInputKinds.Number, 0m, 100_000m, hint);

    private static ToolInput Line(string key, string label, string? hint = null) => new(key, label, ToolInputKinds.Text, 0m, 0m, hint);

    private static ToolInput Pick(string key, string label, params (string Value, string Label)[] options) =>
        new(key, label, ToolInputKinds.Choice, 0m, 0m, Options: [.. options.Select(o => new ToolOption(o.Value, o.Label))]);

    private static readonly ToolInput Parking = Pick("parking", "Parking", ("NO", "Not needed"), ("YES", "Include the permit"));
    private static readonly ToolInput Pet = Pick("pet", "Pet", ("NO", "No pet"), ("YES", "Include the pet fee"));
    private static ToolInput Months() => Whole(MonthsKey, "Lease length (months)", 1m, 24m, "Starts at the longest the plan offers.");

    /// <summary>The entries a visitor gets too: public figures and typed values only.</summary>
    private static readonly ToolSpec[] Public =
    [
        // Search, plans and compare.
        L("lease-cost", "Lease cost estimate", "Rent and published fees for one plan over its lease.", Everyone, ["home", "property", "pricing", "costs"], [Months(), Parking, Pet], "property", "plan"),
        L("lease-plan-costs", "Total cost of up to three plans", "Plans side by side, over the same number of months.", Browsers, ["pricing", "compare", "costs"], [Months()], "plan1", "plan2", "plan3"),
        L("lease-roommate-split", "Roommate split", "Each person's rent and share of the bills you type.", Browsers, ["property", "pricing", "compare"],
            [Whole(PeopleKey, "People sharing", 1m, 8m, "Starts at the beds in the plan."), Amount(BillsKey, "Shared bills a month", "What you expect, in dollars.")], "property", "plan"),
        L("lease-budget", "Plans within a budget", "Published rents at or under a monthly amount, to shortlist.", Browsers, ["home", "pricing", "compare"], [Amount(BudgetKey, "Monthly budget", "Rent per bed, in dollars.")]),
        L("lease-term-compare", "Lease length compare", "What each lease length a plan offers comes to.", Browsers, ["property", "pricing"], null, "property", "plan"),
        L("lease-walk", "Walk and transit ranking", "Properties by the published minutes to a kind of place.", Browsers, ["home", "compare"], null, "kind"),
        L("lease-must-haves", "Must-have matcher", "Which properties list everything you need.", Browsers, ["home", "compare"], null, "must1", "must2", "must3"),
        L("lease-figure-dates", "Figure dates", "When each published figure was last checked, and a question to ask.", Browsers, ["property", "pricing", "ask"], null, "property"),
        L("lease-question-sheet", "Question sheet", "What the listing does not settle, to ask a person.", Browsers, ["property", "tour", "ask", "person"], null, "property"),
        // Tour.
        L("lease-slot-finder", "Tour slot finder", "Open tour times that fit your day and time of day.", Browsers, ["tour"],
            [Pick("day", "Day", ("ANY", "Any day"), ("Monday", "Monday"), ("Tuesday", "Tuesday"), ("Wednesday", "Wednesday"), ("Thursday", "Thursday"), ("Friday", "Friday"), ("Saturday", "Saturday"), ("Sunday", "Sunday")),
             Pick("half", "Time of day", ("ANY", "Any time"), ("AM", "Morning"), ("PM", "Afternoon"))], "property"),
    ];

    private static readonly ToolSpec[] SignedIn =
    [
        L("lease-share-preview", "What a supporter will see", "What a new share would and would not show.", Own, ["share"]),
        L("lease-tour-day", "Tour day sheet", "Your next tour with arrival and parking, and room for notes.", Own, ["tour", "apply"]),

        // Application.
        L("lease-next-step", "My next step", "The one thing to do now.", [Verified, Applicant, CoApplicant, Guarantor], ["apply", "application", "personalized-application-checklist"]),
        L("lease-document-gaps", "Document gaps", "Documents still to send or replace.", Parties, ["application", "secure-document-submission-and-tracking", "missing-information-and-correction-loop"]),
        L("lease-waiting-on", "Waiting on whom", "Open steps by who holds them.", Parties, ["application", "application-status-timeline"]),
        L("lease-movein-money", "Move-in money timeline", "Fees, deposit and first rent in the order they come.", [Applicant], ["payment-and-fee-task-handoff", "application"]),
        L("lease-party-progress", "Party progress and nudge", "Where each invited person stands, and a note to send them.", [Applicant], ["co-applicant-and-guarantor-invitation", "application"]),
        L("lease-terms", "Terms glossary", "A leasing term or step in plain words.", Parties, ["plain-language-terms-and-fee-explanation", "application"], null, "term"),
        L("lease-status-summary", "Status summary", "Where the application stands, as text to copy.", Parties, ["application", "application-status-timeline"]),

        // Supporter.
        L("lease-family-split", "Family budget split", "What the family puts in and what is left to the student.", [Supporter], ["shared", "costs"],
            [Amount(FamilyKey, "Family pays a month", "In dollars."), Months()], "place"),
        L("lease-once-monthly", "Once-only against monthly", "A property's one-off fees beside its monthly ones.", [Supporter], ["shared", "costs"], null, "place"),
        L("lease-trip", "Trip planner", "The shared tour with arrival, parking and your party.", [Supporter], ["shared", "coordinated-tour-party-and-logistics", "move-in-travel-and-logistics-guide"]),
        L("lease-callback-draft", "Callback draft", "A short note for your callback request.", [Supporter], ["costs", "leasing-team-contact-and-callback-request"],
            [Pick("topic", "About", [.. LeasingSupportRules.Topics.Select(t => (t.Key, t.Value))]), Line("question", "Your question", "It is not saved or sent.")], "place"),
    ];

    /// <summary>What a signed-in person's route serves; each entry names who gets it.</summary>
    public static readonly IReadOnlyList<ToolSpec> All = [.. Public, .. SignedIn];

    /// <summary>What the anonymous route serves.</summary>
    public static readonly IReadOnlyList<ToolSpec> Visitor = Public;
}
