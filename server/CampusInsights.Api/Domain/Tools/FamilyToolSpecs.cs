namespace CampusInsights.Api.Domain;

/// <summary>
/// The calculating tools of Campus Family (docs/tool-expansion-plan.md, TA3). The route serves five relationships, so an entry's personas are the relationship codes that get it, and the
/// route shows and runs only those of the person's own relationship. Pages are keys of the Family app. Every tool reads through the relationship's own page services, so what the
/// resident has not shared stays unshared, and each shared read is recorded for the resident as a page view is. Untuned starting values are the constants in the calculators.
/// </summary>
public static class FamilyToolSpecs
{
    public const string Guarantor = "GUARANTOR", Payer = "PAYER", Emergency = "EMERGENCY", Supporter = "SUPPORTER", Delegate = "DELEGATE";

    public const string TravelMinutes = "travelMinutes", BufferMinutes = "bufferMinutes";

    /// <summary>Spare minutes the leave-by planner adds when none are typed. Untuned.</summary>
    public const int DefaultBufferMinutes = 30;

    private static readonly string[] Money = [Guarantor, Payer];

    private static ToolSpec F(string code, string title, string summary, string[] roles, string[] pages, ToolInput[]? inputs = null, params string[] choices) =>
        new(code, title, summary, [], roles, pages, inputs ?? [], Choices: choices.Length == 0 ? null : choices);

    private static ToolInput Day(string key, string label, string hint) => new(key, label, ToolInputKinds.Date, 0m, 0m, hint);

    private static ToolInput Line(string key, string label, string? hint = null) => new(key, label, ToolInputKinds.Text, 0m, 0m, hint);

    private static ToolInput Whole(string key, string label, decimal min, decimal max, string? hint = null) => new(key, label, ToolInputKinds.Integer, min, max, hint);

    public static readonly IReadOnlyList<ToolSpec> All =
    [
        // Money.
        F("family-due-by", "Due by a date", "What falls due by a day you choose, overdue included.", Money, ["money", "pay"],
            [Day("by", "By", "Starts 14 days ahead.")]),
        F("family-amount-covers", "Which charges this amount covers", "The open charges an amount pays in full, earliest first.", Money, ["money", "pay"],
            [new("amount", "Amount", ToolInputKinds.Number, 0m, 1_000_000m, "In dollars.")]),
        F("family-autopay-check", "Autopay limit and authority check", "Your limit and end date against the open charges and your authority.", [Payer], ["autopay", "authority"]),
        F("family-year-paid", "Year paid summary", "What has been paid this year, by charge.", Money, ["money", "payments"]),
        F("family-payment-finder", "Payment reference finder", "Find one of your payments by reference, charge or amount.", [Payer], ["payments", "payment-help", "recovery"],
            [Line("find", "Reference, charge or amount", "It is not saved.")]),
        F("family-authority-runway", "Authority runway", "Days left on your authority and what falls due after it ends.", [Payer], ["money", "authority"]),
        F("family-dispute-draft", "Dispute draft", "A starting message about one of your payments.", [Payer], ["payments", "payment-help", "recovery"], null, "payment"),

        // Documents.
        F("family-do-by", "Do-by planner", "Your open tasks with the working days left to each.", [Guarantor], ["home", "documents"]),
        F("family-insurance-cover", "Insurance cover against lease dates", "Whether the policy on file runs as long as your guaranty.", [Guarantor], ["insurance", "documents"]),
        F("family-obligation-changes", "What changed in the obligation", "The current record beside the one before it.", [Guarantor], ["obligation", "obligation-changes"]),
        F("family-limit-charges", "Guaranty limit beside charges", "The recorded limit beside your open charges. Not a statement of liability.", [Guarantor], ["obligation", "money"]),
        F("family-receipt-pack", "Receipt pack", "Your signing, proof and payment references in one text.", [Guarantor], ["access-history", "documents", "money"]),

        // Move-in.
        F("family-leave-by", "Leave-by planner", "When to set off for the shared arrival time.", [Supporter, Delegate], ["journey", "arrival", "property-and-arrival-information"],
            [Whole(TravelMinutes, "Journey (minutes)", 0m, 1440m), Whole(BufferMinutes, "Spare (minutes)", 0m, 240m, "Starts at 30.")]),
        F("family-still-to-do", "Still to do", "Your open checklist items, tasks and charges before move-in.", [Guarantor], ["home", "move-in", "checklist"]),
        F("family-new-notices", "New notices since a date", "Building notices posted since a day you choose.", [Guarantor, Emergency], ["home", "move-in", "notices"],
            [Day("since", "Since", "Starts 14 days back.")]),

        // Supporter.
        F("family-countdown", "Countdown to tasks and access end", "Days to each task and to your last day of access.", [Supporter], ["home", "journey", "resources", "sharing"]),
        F("family-packing-trip", "Packing and trip list", "Arrival instructions, the shared time and your tasks as a list.", [Supporter], ["journey", "property-and-arrival-information"]),
        F("family-who-handles", "Who handles this", "Who to ask about a kind of question.", [Supporter], ["contact", "support-request-and-human-contact", "resources"],
            [new("about", "About", ToolInputKinds.Choice, 0m, 0m, Options:
            [
                new("MOVE_IN", "Move-in day"), new("PROPERTY", "The building and area"), new("MONEY", "Rent, charges or the lease"), new("REPAIR", "A repair"), new("ACCESS", "My access"),
            ])]),
        F("family-before-end", "Before my access ends", "What to finish and what stops on your last day.", [Supporter], ["sharing", "share-scope-and-expiry-dashboard"]),

        // Delegate.
        F("family-arrival-timeline", "Arrival timeline", "The appointment, tasks and pickups in date order.", [Delegate], ["home", "arrival"]),
        F("family-delay-check", "Delay check", "How late a new arrival time would be against the booked one.", [Delegate], ["changes", "arrival-delay-and-exception-coordination"],
            [Day("day", "Expected day", "Choose the day you now expect to arrive."), Line("time", "Expected time", "Such as 14:30.")]),
        F("family-pickup-card", "Pickup card", "What you may collect and until when. The code stays on the pickup page.", [Delegate], ["arrival", "authorized-item-or-key-pickup-verification"]),
        F("family-handover-note", "Handover note", "What you did and what is left, to pass back.", [Delegate], ["pass", "delegate-activity-receipt", "changes"]),

        // Anywhere.
        F("family-my-dates", "My dates", "The dates that belong to your relationship, in order.", [Guarantor, Payer, Supporter, Delegate], ["home", "me"]),
        F("family-what-can-see", "What can I see and until when", "What your relationship reaches and when it ends.", [Guarantor, Payer, Emergency, Supporter, Delegate], ["home", "me", "sharing", "pass"]),
        F("family-question-builder", "Question builder", "A starting question to copy into your help form.", [Guarantor, Payer, Supporter],
            ["home", "payment-help", "guaranty-help", "contact", "support-request-and-human-contact"], [Line("question", "Your question", "It is not saved or sent.")], "topic"),
        F("family-notification-summary", "Notification summary", "What you have chosen to hear and what would be sent.", [Guarantor, Payer, Emergency, Supporter, Delegate],
            ["me", "reminders", "contacts", "contact"]),
    ];
}
