namespace CampusInsights.Api.Domain;

/// <summary>A record on one review that leaves work for someone else (industry expansion V2m; collaboration plan section 5).</summary>
/// <param name="Kind">The review record kind.</param>
/// <param name="Duty">Who is told: the holder of this duty at the property.</param>
/// <param name="Private">Kept in the app only, because it concerns one account's money, a deal or a fee dispute.</param>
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
        new("cash", "HEDGE_RENEWAL", "CLOSE", "A rate hedge renewal was started", Private: true),
        new("deals", "DILIGENCE_TASK", "PROJECT", "Deal diligence was assigned", Private: true),
        new("agreements", "DEDUCTION_DISPUTE", "PARTNER", "A management fee deduction is contested", Private: true),
        new("emergencies", "INCIDENT_ROOM", "SAFETY", "An incident checklist was opened"),
        new("emergencies", "BED_RELOCATION", "FRONT_DESK", "Residents were moved after an event"),
        new("energy", "CAPITAL_ASK", "PROJECT", "An energy project was sent to capital"),
        new("licences", "LICENCE_RENEWAL", "SAFETY", "A licence renewal was started"),
        new("licences", "TRAINING_ASSIGNED", "SAFETY", "Training was assigned"),
        new("condition", "TREATMENT", "MAINTENANCE", "A unit needs a treatment visit"),
        new("condition", "UNIT_HOLD", "LEASING", "A unit is held from assignment"),
        new("condition", "FURNITURE_ORDER", "VENDOR", "Furniture needs ordering"),
        new("openings", "UNIT_ACCEPTED", "TURNS", "A new unit was accepted for move-in"),
        new("fees", "LISTING_FIX", "LEASING", "A listing needs correcting"),
        new("requests", "REQUEST_ESCALATION", "FRONT_DESK", "A resident request was escalated"),
        new("requests", "REQUEST_WORK_ORDER", "MAINTENANCE", "A resident request needs a work order"),
        new("programmes", "EVENT_PLAN", "COMMUNITY", "A community event was planned"),
        new("reputation", "REVIEW_RESPONSE", "LEASING", "A public review needs a reply"),
        new("network", "PROVIDER_TICKET", "UTILITIES", "An internet provider ticket was opened"),
        new("access", "SITE_FAULT", "MAINTENANCE", "A door or camera fault was raised"),
        new("access", "KEY_CHARGE", "COLLECTIONS", "A key replacement charge was asked for", Private: true),
        new("controls", "CONTROL_FIX", "CLOSE", "A control fix is waiting for sign-off", Private: true),
        new("supplychain", "TURN_ORDER", "TURNS", "Turn materials were asked for"),
        new("campus", "EVENT_COVER", "SAFETY", "Cover is planned for a campus event"),
        new("campus", "PROPERTY_BRIEF", "FRONT_DESK", "A campus briefing was sent to the property"),
    ];

    public static ReviewHandoff? Find(string review, string kind) => All.FirstOrDefault(h => h.Review == review && h.Kind == kind);
}
