using P = CampusInsights.Api.Auth.PermissionCodes;

namespace CampusInsights.Api.Domain;

/// <summary>
/// The calculating tools of the Campus Leasing team (docs/tool-expansion-plan.md, TA5): consultant, tour coordinator, leasing manager and marketing manager. Each entry carries the one
/// permission its role holds, because the team route serves all four. A page is the last word of an address (a landing page is its tab's word; the front page is "home"). Every tool reads
/// through the pages' own services, scoped to the person, so it shows nothing a page would not. Untuned starting values are the constants in the calculators.
/// </summary>
public static class LeasingTeamToolSpecs
{
    public const string LeadKey = "lead", PropertyKey = "property", DayKey = "day", CampaignKey = "campaign", ToCampaignKey = "to";

    private static ToolSpec Spec(string permission, string code, string title, string summary, string[] pages, ToolInput[]? inputs, string[] choices) =>
        new(code, title, summary, [permission], [], pages, inputs ?? [], Choices: choices.Length == 0 ? null : choices);

    private static ToolSpec D(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) => Spec(P.LeasingTeamLeads, code, title, summary, pages, inputs, choices);
    private static ToolSpec V(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) => Spec(P.LeasingTeamTours, code, title, summary, pages, inputs, choices);
    private static ToolSpec M(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) => Spec(P.LeasingTeamManage, code, title, summary, pages, inputs, choices);
    private static ToolSpec K(string code, string title, string summary, string[] pages, ToolInput[]? inputs = null, params string[] choices) => Spec(P.LeasingTeamMarketing, code, title, summary, pages, inputs, choices);

    private static ToolInput Whole(string key, string label, decimal min, decimal max, string? hint = null) => new(key, label, ToolInputKinds.Integer, min, max, hint);
    private static ToolInput Amount(string key, string label, string? hint = null) => new(key, label, ToolInputKinds.Number, 0m, 1_000_000m, hint);
    private static ToolInput Line(string key, string label, string? hint = null) => new(key, label, ToolInputKinds.Text, 0m, 0m, hint);
    private static ToolInput Pick(string key, string label, IEnumerable<(string Value, string Label)> options) =>
        new(key, label, ToolInputKinds.Choice, 0m, 0m, Options: [.. options.Select(o => new ToolOption(o.Value, o.Label))]);

    public static readonly IReadOnlyList<ToolSpec> All =
    [
        // Desk (consultant).
        D("leasing-desk-response-clock", "Response clock", "Leads with no reply yet and the hours each has waited.", ["home", "leads", "followup", "omnichannel-interaction-timeline"]),
        D("leasing-desk-call-brief", "Lead call brief", "What to know before you call one lead.", ["leads", "contact-preference-and-context-card", "followup"], null, LeadKey),
        D("leasing-desk-consent", "Channel and consent check", "How a lead may be contacted, and what they agreed to.", ["contact-preference-and-context-card", "leads", "omnichannel-interaction-timeline"], null, LeadKey),
        D("leasing-desk-price-answer", "Price answer card", "A price answer for one lead, with the date each figure was checked.", ["desk", "followup", "human-escalation-from-leasing-concierge"], null, LeadKey, "plan"),
        D("leasing-desk-alternatives", "Open alternatives when full", "Other published properties with open beds.", ["desk", "followup"], null, PropertyKey),
        D("leasing-desk-next-dates", "Next-step dates", "Next steps overdue and due, soonest first.", ["followup", "prospect-specific-next-step-plan", "leads"]),
        D("leasing-desk-duplicates", "Possible duplicates side by side", "Pairs of leads that may be the same person, still to decide.", ["leads", "lead-de-duplication-and-ownership"]),
        D("leasing-desk-week", "My week", "What you saved in the last 7 days, and your quality measures.", ["quality", "consultant-coaching-and-quality-view", "home"]),

        // Tour day (tour coordinator).
        V("leasing-day-run-sheet", "Run sheet by host", "A day's tours under each host, as text to copy.", ["home", "today", "tour-operations-closeout"], null, DayKey),
        V("leasing-day-load", "Capacity and host load", "Places offered and booked at each time, and tours per host.", ["today", "access", "no-show-and-reschedule-workflow"], null, DayKey),
        V("leasing-day-route-timer", "Route timer", "How long a property's route takes at the minutes you type.", ["property-specific-tour-route", "today"],
            [Whole("stop", "Minutes at each stop", 1m, 60m, "Starts at 4."), Whole("walk", "Walking minutes in all", 0m, 120m, "Starts at 10.")], PropertyKey),
        V("leasing-day-talking-points", "Talking points", "Route stops and points, with the ones to check live flagged.", ["tour-talking-points-and-verified-feature-notes", "property-specific-tour-route", "today"], null, PropertyKey),
        V("leasing-day-blockers", "Closeout blockers", "What still stands between each property and a closed day.", ["closeout", "tour-operations-closeout", "outcomes"], null, DayKey),
        V("leasing-day-credentials", "Credentials to check", "Self-guided credentials issued for a day and their state.", ["access", "tour-access-and-entry-event-monitor"], null, DayKey),
        V("leasing-day-rebook", "No-show rebook list", "Visitors who missed a tour and may be offered another.", ["outcomes", "no-show-and-reschedule-workflow", "closeout"], null, DayKey),

        // Manager.
        M("leasing-lead-back-solver", "Funnel back-solver", "Leads and applications a lease target needs at the property's rates.", ["funnel", "stage-conversion-and-leakage-analysis", "inventory-coverage-and-demand-fit"],
            [Whole("leases", "Leases wanted", 1m, 5000m, "Starts at 20.")], PropertyKey),
        M("leasing-lead-response-bands", "Conversion by response time", "Application rate of leads by how long the first reply took.", ["team", "funnel", "stage-conversion-and-leakage-analysis"], null, PropertyKey),
        M("leasing-lead-tour-capacity", "Tour capacity needed", "Tours an application target needs against the places offered.", ["team", "leasing-staffing-and-tour-capacity-planner", "recovery"],
            [Whole("applications", "Applications wanted", 1m, 5000m, "Starts at 20.")], PropertyKey),
        M("leasing-lead-guardrail", "Offer guardrail check", "An offer you type against the approved policy.", ["offers"],
            [Amount("amount", "Amount per bed", "In dollars."), Whole("cap", "Beds it may cover", 0m, 5000m)], PropertyKey),
        M("leasing-lead-target-gap", "Target gap", "How far a measure is from a target, and the step needed each week.", ["recovery", "recovery-plan-and-outcome-tracking", "funnel"],
            [Pick("measure", "Measure", LeasingManagerRules.Measures.Select(m => (m.Code, m.Label))), Amount("target", "Target (percent)"), Whole("weeks", "Weeks left", 1m, 52m)], PropertyKey),
        M("leasing-lead-overdue", "Overdue milestones and checks", "Recovery plan milestones and reviews that are past their date.", ["home", "recovery", "recovery-plan-and-outcome-tracking"]),
        M("leasing-lead-peers", "Property against peers", "One property's measures beside the middle of your others.", ["offers", "property-and-peer-cohort-benchmarking", "recovery"], null, PropertyKey),

        // Marketing.
        K("leasing-mkt-pacing", "Spend pacing", "Spend against the plan to date for each campaign.", ["home", "spend", "campaigns"]),
        K("leasing-mkt-cost-per", "Cost per lead, tour and application", "Each campaign's spend divided by what arrived with its code.", ["spend", "marketing-attribution-and-executive-pack", "campaigns"]),
        K("leasing-mkt-budget-move", "Budget move what-if", "Leads at today's cost if money moved between two campaigns.", ["spend", "campaigns"],
            [Amount("move", "Amount to move", "In dollars.")], CampaignKey, ToCampaignKey),
        K("leasing-mkt-sample", "Experiment sample check", "Views still needed before an experiment can be read.", ["campaigns", "creative-and-message-experiment-manager"]),
        K("leasing-mkt-link", "Tracking link", "A campaign's link with its code, to copy.", ["campaigns", "referral-and-university-channel-toolkit", "content"], null, CampaignKey),
        K("leasing-mkt-clashes", "Calendar clashes", "Campaigns for one property that run at the same time.", ["campaigns", "campaign-calendar-and-cross-property-coordination"]),
        K("leasing-mkt-listing-fixes", "Listing fix list", "Listing problems, the blocking ones first.", ["content", "property-listing-quality-monitor", "home"]),
        K("leasing-mkt-copy-check", "Copy checker", "Points to fix in words before they go on a listing or page.", ["content", "campaign-landing-page-builder"],
            [Line("body", "Words to check", "It is not saved or sent.")]),
        K("leasing-mkt-reach", "Audience reach", "Who a promotional message could reach after consent and limits.", ["audience", "audience-and-message-preference-rules", "campaigns"]),
    ];
}
