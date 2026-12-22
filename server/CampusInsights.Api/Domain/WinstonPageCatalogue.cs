using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>
/// One page Winston knows about (Winston everywhere, X0). <c>Route</c> is the client route pattern (a guard test keeps it in step with the route table), <c>Permissions</c> are
/// all required to be offered the page's help, <c>Snapshot</c> names the dashboard <c>page_snapshot</c> can read for this page (or null), <c>Starters</c> are questions the
/// offline assistant can serve, and <c>Guide</c> is the fixed help corpus <c>how_do_i</c> quotes. Everything here is product text, never user data.
/// </summary>
public sealed record WinstonPage(string Key, string Title, string Route, string[] Permissions, string? Snapshot, string[] Starters, string[] Guide);

/// <summary>
/// The server catalogue of pages (pure, versioned like <c>WorkspaceCatalog</c>). The client sends a page key; <see cref="WinstonPageRules.Check"/> rejects one that is not here.
/// Role differences are about emphasis only: what Winston reads is always the person's own permission.
/// </summary>
public static class WinstonPageCatalogue
{
    public const int Version = 1;

    private static readonly string[] None = [];
    private static readonly string[] Portfolio = [PermissionCodes.PortfolioRead];

    private static WinstonPage P(string key, string title, string route, string[] permissions, string? snapshot, string[] starters, string[] guide) => new(key, title, route, permissions, snapshot, starters, guide);

    public static readonly IReadOnlyList<WinstonPage> All =
    [
        P("home", "Home", "/", None, null,
            ["What needs me today?", "What is leased occupancy overall?", "Summarise my open exceptions"],
            ["Home shows what needs you, then your quick tasks, then your figures and widgets.", "Use Edit under Quick tasks to pin and order your own.", "Use Arrange my widgets to add, hide, resize and reorder; the arrangement is kept for you."]),
        P("alerts", "Alerts", "/alerts", None, null,
            ["What needs me today?", "How do I use this?"],
            ["Winston's briefing lists what needs you, with the rule that raised each item.", "Later snoozes an item for 1 or 7 days, or mutes that kind; critical items cannot be muted.", "Notifications are messages addressed to you; mark one read once you have seen it."]),
        P("kpi", "KPI", "/kpi/:metricCode", None, null,
            ["What needs me today?", "How do I use this?"],
            ["The status says how the measure stands against its yardstick: an approved target, a standard, the budget or last year.", "Properties are listed worst first.", "Exceptions raised on this measure and the actions on them are at the foot of the page."]),
        P("performance", "Performance", "/performance", Portfolio, "performance",
            ["What am I looking at here?", "Which properties have the lowest leased occupancy?", "What does leased occupancy mean?"],
            ["Start with the ranking to see who is ahead and who is behind.", "Open a property from the ranking to see its leasing and occupancy detail.", "Switch a chart between the views offered; only views that read honestly for the data are listed."]),
        P("property", "Property", "/performance/properties/:propertyId", Portfolio, null,
            ["How does this property compare with other properties?", "How does this property compare with similar properties?", "Why did leased occupancy change in the last 30 days?"],
            ["Each card names its period and when its data was last refreshed.", "The inventory sunburst shows beds by building and floor plan.", "Open the property structure for lifecycle, sites, targets and records."]),
        P("property-structure", "Property structure", "/performance/properties/:propertyId/structure", Portfolio, null,
            ["How do I add a note here?", "What does total physical inventory mean?"],
            ["Beds across sites should add up to the property capacity; a warning appears when they do not.", "Annual targets are proposed by one person and approved by someone else.", "Contacts and document records hold references only, never content."]),
        P("finance", "Finance", "/finance", [PermissionCodes.FinanceRead], "finance",
            ["What am I looking at here?", "Why is NOI off?", "Which properties are furthest below NOI budget?"],
            ["The NOI bridge reconciles to the total in each category.", "A provisional result rests on an unclosed month or an unmapped account.", "Open a property to see its own profit and loss."]),
        P("finance-property", "Finance property", "/finance/properties/:propertyId", [PermissionCodes.FinanceRead], null,
            ["What is net operating income?", "Why is NOI off?"],
            ["Accounts roll up into classes through a dated mapping; an unmapped account makes the result provisional.", "Compare the period with the prior period or budget using the controls at the top."]),
        P("facilities", "Facilities", "/facilities", [PermissionCodes.OperationsRead], "facilities",
            ["What am I looking at here?", "What does turn cycle days mean?"],
            ["Work orders are counted here, not listed.", "Backlog age tells you how long open work has waited; older work is the first to review.", "Completions are counted by the date the work finished."]),
        P("procurement", "Procurement", "/procurement", [PermissionCodes.FinanceRead], "procurement",
            ["How do I read vendor spend?"],
            ["Vendor spend is the actual cost of completed work orders.", "Open a vendor or a property from the table to see the detail."]),
        P("marketing", "Marketing", "/marketing", [PermissionCodes.LeasingRead], "marketing",
            ["What am I looking at here?", "What does cost per lease mean?"],
            ["Marketing is first-source attribution: the first channel a prospect came through gets the credit.", "Compare channels by leases, not leads alone."]),
        P("asset", "Asset", "/asset", [PermissionCodes.FinanceRead], "asset",
            ["How do I read the watchlist?"],
            ["The watchlist is a rule over finance results; open an asset to see why it is listed."]),
        P("development", "Development", "/development", [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead], "development",
            ["What does forecast at completion mean?"],
            ["A project is reached only through a project grant.", "Forecast at completion is a floor, not a promise."]),
        P("partnerships", "Partnerships", "/partnerships", [PermissionCodes.PartnerRead], "partnerships",
            ["How do I raise an issue with a partner?"],
            ["An obligation counts as complete only with its evidence.", "Delivery is shown per currency and never added across currencies."]),
        P("investor", "Investor", "/investor", [PermissionCodes.InvestorRead], null,
            ["How do I read capital and distributions?"],
            ["Amounts are per vehicle and never added across currencies.", "A vehicle with no snapshot has no value, not zero."]),
        P("legal", "Legal", "/legal", [PermissionCodes.LegalRead], null,
            ["What does the obligation register show?"],
            ["The register holds dates, owners and statuses only, never document content."]),
        P("pricing", "Pricing", "/pricing", [PermissionCodes.LeasingRead], null,
            ["How do I propose a rate change?"],
            ["Rates are compared with surveyed rents and with how fast each floor plan is signing.", "A rate change is proposed by one person and decided by someone else.", "A concession past its bed cap is flagged."]),
        P("collections", "Collections", "/collections", [PermissionCodes.CollectionsWork], null,
            ["How do I record a payment promise?"],
            ["Accounts are codes and units, never names.", "Each account sits in the age bucket of its oldest open charge.", "A write-off needs a second person."]),
        P("resident-comms", "Resident communications", "/resident-comms", [PermissionCodes.ResidentCommsRead], null,
            ["How do I send a notice to residents?"],
            ["Residents are account and unit codes, never names.", "Staff pick a template; the words a resident reads are fixed.", "A send to more than three residents needs a second person.", "An acknowledgement the resident disputes stays open until staff answer."]),
        P("turns", "Turn board", "/turns", [PermissionCodes.OperationsRead], null,
            ["How do I move a unit to the next stage?"],
            ["Late and at-risk units come first in each stage.", "At risk means the stages left do not fit before the move-in date."]),
        P("maintenance", "Maintenance", "/maintenance", [PermissionCodes.OperationsRead], null,
            ["How do I triage a work order?"],
            ["Triage changes priority, status and vendor.", "Equipment is on watch when it is in poor condition or past its expected life."]),
        P("crew-review", "Crew review", "/crew-review", [PermissionCodes.OperationsRead], null,
            ["How do I review a vendor's finished job?"],
            ["Open a job from Waiting for review, then accept it, send it back or reject it.", "Sending back or rejecting needs a reason from a fixed list.", "A job can be sent back only twice.", "No worker or resident is named, and a decision never changes the work order."]),
        P("approvals", "Approvals", "/work/approvals", None, null,
            ["How do I use this list?"],
            ["The list holds only what you may decide.", "Open an item to decide it on its own page."]),
        P("reviews", "Reviews", "/reviews", None, null,
            ["How do I use this list?"],
            ["Each review looks into one area: contracts, utilities, market, campaigns, capital, close, staffing or risk.", "Only the reviews your role may open are listed."]),
        P("review", "Review", "/reviews/:reviewCode", None, null,
            ["How do I decide a request here?", "How do I use this?"],
            ["Headline figures, then lists with the actions you may take, then charts.", "A request is decided by someone other than the person who asked.", "Choose a property in the context bar to narrow the review."]),
        P("team", "Team page", "/me/team", [PermissionCodes.PortfolioRead], null,
            ["How do I see my team's open work?"],
            ["Overdue and open actions, recent decisions and notes for a property or a region."]),
        P("decisions", "Decision register", "/me/decisions", [PermissionCodes.PortfolioRead], null,
            ["How do I note a decision?"],
            ["Decisions noted by people and meetings, and requests approved or rejected on the reviews."]),
        P("page-collections", "Collections", "/me/collections", None, null,
            ["How do I share a set of pages?"],
            ["A collection holds links, never data, so each reader sees only what their own access allows."]),
        P("following", "Following", "/me/following", [PermissionCodes.PortfolioRead], null,
            ["How do I follow a property?"],
            ["You are told only when something you follow changes materially."]),
        P("weekly", "Weekly review", "/me/weekly", [PermissionCodes.PortfolioRead], null,
            ["How do I run a weekly review?"],
            ["Where the properties stand, what is overdue, what got done and what was decided."]),
        P("export-centre", "Export centre", "/me/exports", None, null,
            ["How do I take an action plan with me?"],
            ["Report files, the action register, a calendar of dates and the printable packs."]),
        P("report-builder", "Report builder", "/me/report-builder", [PermissionCodes.PortfolioRead], null,
            ["How do I build a report?"],
            ["Choose measures, grouping and comparison from the approved list."]),
        P("packs", "Printable packs", "/me/packs", None, null,
            ["How do I make a board pack?"],
            ["Choose a pack, add your commentary, then print or save as PDF."]),
        P("compare", "Compare", "/me/compare", None, null,
            ["How do I compare two properties?"],
            ["Pin up to four properties from their pages; the tray follows you."]),
        P("snapshots", "Snapshots", "/me/snapshots", [PermissionCodes.ReportsExport], null,
            ["How do I keep a snapshot?"],
            ["A snapshot keeps one table as it was on the day.", "A second person approves it, and the figures never change."]),
        P("work", "Work", "/work", None, null,
            ["What needs me today?", "Summarise my open exceptions", "What actions are overdue?"],
            ["Actions, exceptions and notifications live here.", "Create an action from an exception to give it an owner and a due date.", "Open an item to comment or change its status."]),
        P("work-action", "Action", "/work/actions/:actionId", None, null,
            ["What needs me today?", "How do I change an action's status?"],
            ["Change the status or due date from the action page.", "Comments are kept with the action and visible to people who can see it."]),
        P("work-exception", "Exception", "/work/exceptions/:exceptionId", None, null,
            ["Summarise my open exceptions", "How do I create an action from an exception?"],
            ["Create an action from the exception so it has an owner and a due date.", "An exception states the rule that raised it, not a cause."]),
        P("work-case", "Case", "/work/cases/:caseId", None, null,
            ["What needs me today?", "What actions are overdue?"],
            ["A case says where one problem stands, whose turn it is and the next date.", "Add a blocker to say what it is waiting on; the person named is told."]),
        P("analysis", "Analysis", "/analysis", None, null,
            ["What is the occupancy forecast?", "How sure is the forecast?"],
            ["The baseline is a pattern from past months, not a published forecast.", "A published version is immutable; a new version supersedes it.", "A saved scenario keeps its inputs only and is recomputed when opened."]),
        P("assistant", "Ask Winston", "/me/winston", None, null,
            ["What can you do?", "What is leased occupancy overall?"],
            ["Ask a bounded question about approved metrics; every answer names its sources.", "Winston cannot change anything."]),
        P("data-health", "Data health", "/me/data-health", [PermissionCodes.AdminData], null,
            ["How do I read data health?"],
            ["A failed or stale dataset marks every dashboard that reads it."]),
        P("finding", "Finding", "/findings/:findingId", [PermissionCodes.MycroftRead], null,
            ["What is this finding?", "Why was this raised?", "How serious is it?"],
            ["A finding is a business condition Mycroft found, kept with its evidence. A notification is only one delivery about it.", "Acknowledge says you have seen it; Assign hands it to a colleague who can already see it; Comment is visible to the same people.", "Open as action prepares a New action for you to review and save. A finding recovers only after its monitor's clear readings, so one good reading does not close it."]),
        P("mycroft", "Mycroft", "/mycroft", [PermissionCodes.AdminData], null,
            ["How do I read the Mycroft overview?"],
            ["Mycroft watches changes to a fixed list of tables. Capture, the registered sources and every worker's heartbeat are shown here; a paused capture means changes are made but not yet seen."]),
        P("mycroft-events", "Mycroft events", "/mycroft/events", [PermissionCodes.AdminData], null,
            ["What is a quarantined change?"],
            ["Each accepted event is one change to a watched table. A change that does not match the registry is set aside rather than guessed at."]),
        P("mycroft-findings", "Mycroft findings", "/mycroft/findings", [PermissionCodes.AdminData], null,
            ["What does a qualified finding mean?"],
            ["A finding is a business condition with its evidence; a notification is one delivery about it. Findings present at go-live are kept but never notified. A finding recovers only after the clear readings its monitor asks for."]),
        P("mycroft-activity", "Mycroft activity", "/mycroft/activity", [PermissionCodes.AdminData], null,
            ["What has Mycroft done today?"],
            ["The timeline lists what Mycroft did, newest first: changes it captured, checks it ran, findings it opened or recovered, bell items it sent, Simulator runs and administrator changes. Filter by kind or widen the window."]),
        P("mycroft-simulator", "Mycroft Simulator", "/mycroft/simulator", [PermissionCodes.AdminData], null,
            ["How do I run a scenario?"],
            ["A scenario changes demonstration data through a fixed procedure so the effect can be watched end to end. Each card says what will change, who should hear and what to watch. Recover undoes the effect so the finding recovers."]),
        P("mycroft-configuration", "Mycroft configuration", "/mycroft/configuration", [PermissionCodes.AdminData], null,
            ["What can I change in Mycroft?"],
            ["Stage switches pause the capture, planner, evaluator or delivery stage without stopping Mycroft; each change is audited and takes effect in seconds. The other settings are in the server configuration and need a restart. The page shows where each value comes from."]),
        P("mycroft-delivery", "Mycroft delivery", "/mycroft/delivery", [PermissionCodes.AdminData], null,
            ["Did the findings reach people?"],
            ["Delivery counts what was sent by channel and state, lists failures and shows what each person was sent. The bell and Alerts always show a finding on the next refresh; a live hint only makes it quicker."]),
        P("mycroft-rule", "Mycroft monitor", "/mycroft/rules/:ruleCode", [PermissionCodes.AdminData], null,
            ["What does this monitor check?"],
            ["A monitor's versions show its thresholds and who is told, as stored. They are starting values and are not tuned. The captured sources listed are the only changes that make the monitor check again."]),
        P("mycroft-finding", "Mycroft finding", "/mycroft/findings/:findingId", [PermissionCodes.AdminData], null,
            ["Who was told about this finding?"],
            ["The administrator's view of a finding lists everyone it was addressed to, whether they acknowledged it, and every delivery with its result. A person sees only their own view."]),
        P("winston-admin", "Winston setup", "/winston", [PermissionCodes.AdminData], null,
            ["How is Winston set up?"],
            ["This page shows how Winston answers (with the language model or offline), where the key comes from, its approved tools, use cases and limits. Its switches can be changed here, are audited and take effect in seconds. It also shows the briefing's outcomes and what the evaluation set checks."]),
        P("search", "Search", "/search", None, null,
            ["How do I find a property?"],
            ["Search finds pages, properties and records you may see."]),
        P("meetings", "Meetings", "/me/meetings", None, null,
            ["How do I build a meeting pack?"],
            ["A meeting pack is an agenda of in-app views with a cadence; recording a meeting rolls the next date."]),
        P("access", "Access", "/me/access", [PermissionCodes.AdminAccess], null,
            ["How do I review access?"],
            ["Delegation lasts at most 30 days and is decided by someone other than the delegator and the delegate."]),
        P("governance", "Governance", "/me/governance", None, null,
            ["What does certified mean?"],
            ["Governance lists assumptions, freshness classes, integrations and notices."]),
        P("responsibilities", "Responsibilities", "/me/responsibilities", [PermissionCodes.PortfolioRead], null,
            ["Who handles an exception?"],
            ["Each duty at a property has a person and a backup, taken from the property, then its region, then the organization.", "Being named never gives access; only people who can already see the place can be named."]),
        P("notices", "Notices and cover", "/me/notices", [PermissionCodes.PortfolioRead], null,
            ["How do I set cover while I am away?"],
            ["The app list is always on; email is simulated and recorded, never sent.", "A cover person must already see your properties."]),
        P("slack", "Slack (simulated)", "/me/slack", [PermissionCodes.PortfolioRead], null,
            ["What would have been posted to Slack?"],
            ["Nothing is sent to Slack; the screen shows what would have been.", "A card names a property, a severity and a reference, never a person or an amount.", "Connect your pretend account to acknowledge or take an item from a card. It acts as you, with your own access."]),
        P("slack-channels", "Slack channels and health", "/me/slack/channels", [PermissionCodes.AdminAccess], null,
            ["Why did a card not arrive?"],
            ["Only bound channels can receive a card.", "A send with no answer is not repeated by itself."]),
        P("glossary", "Glossary", "/me/glossary", None, null,
            ["What does leased occupancy mean?", "What does net operating income mean?"],
            ["The glossary lists every metric with its definition and formula."]),
        P("me", "Me", "/me", None, null,
            ["How do I arrange my Home widgets?"],
            ["Settings has text size and themes; the arrangement of Home is under Your workspace."]),
        P("settings", "Settings", "/me/settings", None, null,
            ["How do I change the text size?"],
            ["Text size, theme and motion are per device."]),
        P("reports", "Reports", "/me/reports", [PermissionCodes.ReportsExport], null,
            ["How do I find my reports?"],
            ["A report is exported on the server and never shows more than you can see.", "Partner and investor reports need approval by someone other than the author."]),
        P("welcome", "Welcome", "/welcome", None, null,
            ["What can you do?"],
            ["The introduction lists what your role can reach."]),
    ];

    private static readonly Dictionary<string, WinstonPage> ByKey = All.ToDictionary(p => p.Key, StringComparer.Ordinal);

    public static bool TryGet(string key, out WinstonPage? page) => ByKey.TryGetValue(key, out page);

    public static IReadOnlyList<string> Keys => All.Select(p => p.Key).ToList();

    /// <summary>Pages that <c>page_snapshot</c> can read.</summary>
    public static IReadOnlyList<string> SnapshotKeys => All.Where(p => p.Snapshot is not null).Select(p => p.Snapshot!).Distinct().ToList();

    /// <summary>The pages a person holding these permissions is offered help for: every permission of a page must be held.</summary>
    public static IReadOnlyList<WinstonPage> For(IReadOnlySet<string> permissions) => All.Where(p => p.Permissions.All(permissions.Contains)).ToList();
}

public static class WinstonPageRules
{
    public const int MaxKeyChars = 40;

    /// <summary>The page, or a plain message for a 422. A null or empty key means no page context. A page the person may not use is refused the same way as an unknown one.</summary>
    public static (WinstonPage? Page, string? Problem) Check(string? pageCode, IReadOnlySet<string> permissions)
    {
        var key = pageCode?.Trim();
        if (string.IsNullOrEmpty(key)) return (null, null);
        if (key.Length > MaxKeyChars || !WinstonPageCatalogue.TryGet(key, out var page) || page is null || !page.Permissions.All(permissions.Contains)) return (null, "That page is not one Winston knows.");
        return (page, null);
    }
}
