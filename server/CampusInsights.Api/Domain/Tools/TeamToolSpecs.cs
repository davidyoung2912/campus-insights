using P = CampusInsights.Api.Auth.PermissionCodes;

namespace CampusInsights.Api.Domain;

/// <summary>
/// The calculating tools of the roommate and of the Campus Living team (docs/tool-expansion-plan.md, TA2). A team entry carries the one permission its role holds, because the team
/// route serves three roles; a roommate's entry carries none, the route's own permission being enough. A page is the last word of an address (a landing page is its tab's word; the
/// front page is "home"). Every tool reads through the person's own page service. Untuned starting values are the constants here and in the calculators.
/// </summary>
public static class TeamToolSpecs
{
    private static ToolSpec Spec(string? permission, string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) =>
        new(code, title, summary, permission is null ? [] : [permission], [], pages, inputs ?? [], Choices: choices.Length == 0 ? null : choices);

    private static ToolSpec H(string code, string title, string summary, string[] pages) => Spec(null, code, title, summary, pages);
    private static ToolSpec D(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) => Spec(P.LivingDeskUse, code, title, summary, pages, inputs, choices);
    private static ToolSpec A(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) => Spec(P.LivingAssistantUse, code, title, summary, pages, inputs, choices);
    /// <summary>A manager's tool always offers the property, as a manager may hold more than one.</summary>
    private static ToolSpec M(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) =>
        Spec(P.LivingManageUse, code, title, summary, pages, inputs, ["property", .. choices]);

    private static ToolInput Line(string key, string label, string? hint = null) => new(key, label, ToolInputKinds.Text, 0m, 0m, hint);

    private static ToolInput Pick(string key, string label, IEnumerable<(string Value, string Label)> options) =>
        new(key, label, ToolInputKinds.Choice, 0m, 0m, Options: options.Select(o => new ToolOption(o.Value, o.Label)).ToList());

    public static readonly IReadOnlyList<ToolSpec> Household =
    [
        H("house-task-load", "Task load", "Open shared tasks for each person. Private tasks are left out.", ["home", "together", "household"]),
        H("house-shared-calendar", "Shared calendar", "Shared bookings, arrivals and task dates from today, in order.", ["home", "together", "shared-amenity-and-space-reservations", "arrival"]),
        H("house-arrival-overlap", "Arrival overlap", "Days on which more than one person plans to arrive.", ["arrival"]),
        H("house-missing-areas", "Areas not yet recorded", "Rooms you have not recorded a condition for.", ["arrival", "room-condition-contribution"]),
        H("house-copy-guide", "Copy the guide", "The building guide as text, with the date it was reviewed.", ["household-information-and-utility-guide", "arrival"]),
        H("house-leaving", "What leaving removes", "What you would stop seeing if you left the household.", ["privacy", "household-exit-and-access-review", "household"]),
    ];

    public static readonly IReadOnlyList<ToolSpec> Team =
    [
        D("desk-shift-priorities", "Shift priorities", "What is waiting at the desk, high priority first.", ["home", "desk"]),
        D("desk-overdue-shelf", "Overdue shelf list", "Parcels held past the hold period, by shelf. No names.", ["packages"]),
        D("desk-guest-rule", "Guest rule check", "Whether a stay of a given length is within the guest rule.", ["packages", "visitor-and-guest-guidance"],
            [new("nights", "Nights", ToolInputKinds.Integer, 1m, 30m, "Starts at 1.")]),
        D("desk-no-show", "No-show release", "Today's room bookings with nobody checked in after the start.", ["packages", "amenity-check-in-and-room-use"]),
        D("desk-route-question", "Route this question", "The approved answer and who a kind of question goes to.", ["desk", "routine-question-triage"],
            [Pick("category", "Kind of question", DeskRules.Categories.Select(c => (c.Code, c.Label)))]),
        D("desk-outage-script", "Outage script", "What to say and who to call while something is down.", ["building-notice-and-outage-board", "after-hours-support-directory"],
            [Line("what", "What is down", "A few words, such as lift or hot water. It is not saved.")]),
        D("desk-callback-windows", "Callback windows", "Open callbacks by the time of day asked for.", ["requests", "resident-contact-request-and-callback-tracking"]),
        D("desk-handoff-draft", "Desk handoff draft", "A starting note for the next shift from what is still open.", ["log", "desk"]),

        A("assistant-hours", "My hours and rest gaps", "Scheduled hours in the next 14 days and short gaps between shifts.", ["home", "shift", "shift-schedule-and-on-duty-status"]),
        A("assistant-next-duty", "Next duty and escalation", "The next task due and who to tell if it cannot be done.", ["home", "shift", "assigned-duty-task-center"]),
        A("assistant-event-readiness", "Event readiness and turnout", "Checklist steps left and places taken for upcoming events.", ["events", "qr-event-check-in-and-attendance-summary"]),
        A("assistant-announcement-check", "Announcement check", "Points to look at in a notice before you ask for approval.", ["approved-resident-announcements", "events"],
            [Line("body", "Notice wording", "It is not saved or sent.")]),
        A("assistant-repeat-failures", "Repeat inspection failures", "Checks that failed in more than one inspection.", ["field"]),
        A("assistant-concern-route", "Where a concern goes", "Who a kind of concern goes to.", ["field", "structured-concern-intake-and-escalation"],
            [Pick("category", "Kind of concern", AssistantRules.Concerns.Select(c => (c.Code, c.Label)))]),
        A("assistant-training", "Training expiry and offboarding", "Courses that are missing or near expiry, and what ends with your appointment.", ["handoff", "training-and-role-eligibility-gate", "term-end-offboarding-and-access-expiry"]),
        A("assistant-handoff-draft", "Assistant handoff draft", "A starting note for your supervisor from what is still open.", ["handoff"]),

        M("manager-directory-due", "Directory reviews due", "Directory entries whose review date has arrived or is near.", ["content"]),
        M("manager-calendar-clashes", "Calendar and comms clashes", "Events that overlap, and days that carry more than one.", ["content", "community-calendar-and-campaign-publisher", "property-communications-planner"]),
        M("manager-touchpoint-preview", "Touchpoint preview", "Each lifecycle contact, who is due and when it is held back.", ["lifecycle-touchpoint-planner"]),
        M("manager-closure-impact", "Closure impact", "Bookings and waitlist on a shared space before you close it.", ["service"], null, "amenity"),
        M("manager-recovery-ageing", "Recovery ageing", "Open recovery cases by how long they have waited.", ["home", "service", "resident-service-recovery-queue"]),
        M("manager-pattern-compare", "Pattern compare", "Recurring issues and the findings not yet handed on.", ["resident-issue-pattern-review", "mycroft-service-findings-handoff"]),
        M("manager-pulse-response", "Pulse response", "Response to each pulse question, with a small-group warning.", ["community", "performance"]),
        M("manager-duty-load", "Duty load", "Staff tasks by state, overdue ones and shift requests waiting.", ["community", "community-staff-task-and-event-assignment"]),
        M("manager-you-said", "You said, we did draft", "A starting draft from a completed action.", ["resident-facing-you-said-we-did-updates", "community"],
            [Line("said", "What residents said", "A few words. It is not saved.")], "action"),
        M("manager-measure-working", "Measure working", "How one performance measure is worked out.", ["performance"], null, "measure"),

        Spec(P.LivingTeamUse, "team-open-items", "Open items briefing", "What needs you, what you are waiting for and what is coming up.", ["home", "handoff", "log"]),
        Spec(P.LivingTeamUse, "team-unconfirmed", "Unconfirmed announcements", "Announcements you were asked to confirm and have not.", ["home"]),
    ];
}
