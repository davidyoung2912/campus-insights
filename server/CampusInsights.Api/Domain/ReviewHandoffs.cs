namespace CampusInsights.Api.Domain;

/// <summary>A record on one review that leaves work for someone else (industry expansion V2m; collaboration plan section 5).</summary>
/// <param name="Kind">The review record kind.</param>
/// <param name="Duty">Who is told: the holder of this duty at the property.</param>
/// <param name="Private">Kept in the app only, because it concerns one account's money.</param>
public sealed record ReviewHandoff(string Review, string Kind, string Duty, string Headline, bool Private = false)
{
    public string EventCode => Private ? ReviewHandoffs.PrivateEvent : ReviewHandoffs.Event;
}

public static class ReviewHandoffs
{
    public const string Event = "REVIEW_HANDOFF";
    public const string PrivateEvent = "REVIEW_HANDOFF_PRIVATE";
    public const string SubjectType = "REVIEW_RECORD";

    public static readonly IReadOnlyList<ReviewHandoff> All =
    [
        new("leads", "LEAD_FOLLOW_UP", "LEASING", "Leads are waiting for a follow-up"),
        new("renewals", "BED_RELEASE", "LEASING", "A bed is released to new leasing"),
        new("assurance", "BACKBILL", "COLLECTIONS", "A back-bill was asked for", Private: true),
        new("screening", "CHECK_ESCALATION", "LEASING", "An application check was escalated"),
        new("changes", "CANCELLATION_REQUEST", "LEASING", "A cancellation was recorded"),
        new("changes", "CANCEL_REQUEST", "LEASING", "A resident asked to cancel"),
        new("assignments", "ROOM_MOVE", "TURNS", "A room change was approved"),
        new("assignments", "ROOM_ASK", "LEASING", "A resident asked to change room"),
        new("deposits", "DEPOSIT_STATEMENT", "COLLECTIONS", "A deposit statement was built", Private: true),
        new("deposits", "DEPOSIT_DISPUTE", "COLLECTIONS", "A deposit is disputed", Private: true),
        new("payments", "METHOD_BLOCK", "COLLECTIONS", "A payment method was blocked", Private: true),
        new("addons", "ADDON_BILL", "COLLECTIONS", "An add-on was sent for billing", Private: true),
        new("addons", "ADDON_ASK", "FRONT_DESK", "A resident asked for an add-on"),
        new("shortstays", "TURN_CONFLICT", "TURNS", "A summer block runs into the turn"),
        new("movedays", "MOVE_ISSUE", "MAINTENANCE", "A move-in fault was raised"),
    ];

    public static ReviewHandoff? Find(string review, string kind) => All.FirstOrDefault(h => h.Review == review && h.Kind == kind);
}
