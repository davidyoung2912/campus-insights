using static CampusInsights.Api.Domain.ToolCatalog;

namespace CampusInsights.Api.Domain;

/// <summary>
/// The Campus Living resident's calculating tools (docs/tool-expansion-plan.md, TA1). The route's own permission decides access, so an entry carries none. A page is the last word of a
/// Living address (a landing page is its tab's word; the front page is "home"). Every tool reads through the resident's own services, so it can show nothing the resident cannot see.
/// </summary>
public static class LivingToolSpecs
{
    public const string TravelMinutes = "travel", BufferMinutes = "buffer";
    /// <summary>Starting minutes set aside on top of the journey. Untuned.</summary>
    public const int DefaultBufferMinutes = 30;

    private static ToolSpec L(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) =>
        T(code, title, summary, [], [], pages, inputs ?? [], choices: choices.Length == 0 ? null : choices);

    private static ToolInput Day(string key, string label, string hint) => new(key, label, ToolInputKinds.Date, 0m, 0m, hint);

    private static ToolInput Line(string key, string label, string? hint = null) => new(key, label, ToolInputKinds.Text, 0m, 0m, hint);

    private static ToolInput Pick(string key, string label, params (string Value, string Label)[] options) =>
        new(key, label, ToolInputKinds.Choice, 0m, 0m, Options: options.Select(o => new ToolOption(o.Value, o.Label)).ToList());

    public static readonly IReadOnlyList<ToolSpec> All =
    [
        // Home, updates, getting ready, inspection and paying.
        L("living-my-week", "My week", "What falls due, what is booked, events, guests and parcels in the next 7 days.", ["home"]),
        L("living-key-dates", "My key dates", "Lease, move-in, renewal and move-out dates with the days to each.", ["home", "me", "countdown"]),
        L("living-do-first", "Do this first", "What is waiting for you, most pressing first.", ["home", "updates", "get-ready", "settle-in"]),
        L("living-copy-notice", "Copy this notice", "A notice or update as text, with its dates.", ["updates"], null, "notice"),
        L("living-ready-per-day", "What blocks ready", "Required items still open, and how many a day that is until move-in.", ["get-ready", "documents", "insurance", "countdown"]),
        L("living-leave-by", "Leave-by planner", "When to set off for your move-in time.", ["arrival", "fast-pass", "parking"],
        [
            new(TravelMinutes, "Journey, minutes", ToolInputKinds.Integer, 0m, 1440m),
            new(BufferMinutes, "Spare time, minutes", ToolInputKinds.Integer, 0m, 240m, "Starts at 30."),
        ]),
        L("living-arrival-sheet", "Arrival sheet", "Your move-in day on one page of text. No pass code is in it.", ["arrival", "fast-pass", "parking", "countdown"]),
        L("living-unclaimed-packing", "Unclaimed packing items", "Shared items nobody has said they will bring.", ["packing", "roommates"]),
        L("living-coverage-check", "Coverage check", "Rooms not answered, and defects with no note or photo.", ["inspect"]),
        L("living-due-by", "Due by a date", "What you owe that falls due by a day you pick.", ["pay"], [Day("by", "Due by", "Starts at 14 days from today.")]),
        L("living-explain-charge", "Explain this charge", "One charge in words: what was billed, paid and left.", ["pay"], null, "charge"),
        L("living-month-budget", "Month-by-month budget", "What is open on the charges raised so far, by month due.", ["pay"]),

        // Fixing, the building and the community.
        L("living-suggest-category", "Category and urgency", "A starting category and urgency for a problem, from your own words.", ["fix"],
            [Line("what", "What is wrong", "A few words. It is not saved.")]),
        L("living-visit-window", "Visit window and next steps", "How long a request has been open, its estimate and what you can still do.", ["fix", "track", "rate"], null, "request"),
        L("living-repair-summary", "Repair summary", "Your requests with their dates and states as text.", ["track", "rate"]),
        L("living-collect-by", "Collect-by days", "When each waiting parcel is due to be collected.", ["building"]),
        L("living-guest-allowance", "Guest allowance", "Whether you can add a guest pass for a day.", ["guests"], [Day("visit", "Visit on", "Starts at today.")]),
        L("living-free-amenity", "Find a free time", "Open times for a shared room or amenity on a day.", ["amenities"], [Day("day", "On", "Starts at today.")], "amenity"),
        L("living-clash-check", "Clash check", "Events, bookings and move times of yours that overlap.", ["events", "amenities", "arrival", "checklist"]),
        L("living-calendar-file", "Calendar file", "Your events and bookings as calendar file text to save.", ["events", "amenities", "home"]),
        L("living-agreement-gaps", "Agreement gaps", "Topics the roommate agreement leaves out, and who has not confirmed it.", ["roommates"]),
        L("living-my-chores", "My chores", "Your chores this week, done and still to do.", ["chores"]),
        L("living-split-preview", "Split preview", "What an amount comes to for each person in your home.", ["bills"],
            [new("amount", "Amount", ToolInputKinds.Number, 0.01m, CommunityLifeParameters.MaxBillAmount)]),
        L("living-settle-up", "Settle-up message", "A short message for each payment to or from you. No names are in it.", ["bills"]),
        L("living-post-check", "Post check", "Whether a board post would be accepted, before you send it.", ["board"],
        [
            Pick("category", "Kind of post", CommunityLifeRules.BoardCategories.Select(c => (c.Code, c.Label)).ToArray()),
            Line("title", "Title"),
            Line("body", "Post", "It is not saved or sent."),
        ]),

        // Renewing, moving out, privacy and anywhere.
        L("living-stay-or-go", "Stay or go costs", "Your rent now, the rent if you stay and what the new term adds up to.", ["offer"]),
        L("living-compare-options", "Compare my options", "Each option's monthly rent and term total.", ["offer", "compare"]),
        L("living-who-answered", "Who has not answered", "Who in your home has yet to answer the renewal. No answers are shown.", ["group"]),
        L("living-deposit-risk", "Deposit at risk", "What is held, on hold or still open on your own checklist. Not the final charge.", ["checklist", "deposit", "wrap-up"]),
        L("living-find-slot", "Find a move-out time", "The next open inspection and key return times.", ["checklist"]),
        L("living-deduction-check", "Deduction against move-in", "A deduction beside what you recorded when you moved in.", ["deposit"], null, "deduction"),
        L("living-wrap-up", "Wrap-up sheet", "Move-out steps done and still open, as text.", ["checklist", "wrap-up", "forwarding", "final-bills", "farewell"]),
        L("living-who-can-see", "Who can see what", "Family and others with access, what they see and until when.", ["family", "privacy", "me"]),
        L("living-record-finder", "Record finder", "Find your notices, requests, charges, events and bookings by a word.", ["me", "records", "updates"],
            [Line("find", "Find", "A word or two. It is not saved.")]),
        L("living-quiet-check", "Quiet-hours check", "Whether a message at a given hour would be held until morning.", ["notifications"],
            [new("hour", "Hour of day, 0 to 23", ToolInputKinds.Integer, 0m, 23m, "Starts at 22.")]),
        L("living-can-change", "Can I still change this", "The rule and deadline for a booking, event, guest pass or move time.", ["home", "events", "amenities", "guests", "arrival", "checklist", "bills"], null, "item"),
        L("living-copy-page", "Copy this page", "A page's main list as text, without codes or roommates' details.", ["pay", "track", "events", "amenities", "updates"],
            [Pick("page", "Page", ("balance", "Balance"), ("requests", "Requests"), ("events", "Events"), ("bookings", "Amenity bookings"), ("updates", "Updates"))]),
        L("living-which-page", "Who and which page", "Where to go for a question, and who answers it.", ["home", "me", "contacts", "words"],
            [Pick("topic", "About", ("emergency", "Danger or an emergency"), ("repair", "Something broken"), ("lockout", "Keys or a lock-out"), ("parcel", "A parcel"), ("money", "A charge or payment"),
                ("roommate", "A roommate"), ("guest", "A guest"), ("renewal", "Staying or leaving"), ("deposit", "My deposit"), ("privacy", "Who sees my information"))]),
    ];
}
