using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>A widget a person may put on Home. <c>Code</c> is <c>page:key</c>: the composite dashboard that carries it and its key there.</summary>
public sealed record WidgetEntry(string Page, string Key, string Title, string Description, string[] Permissions, string[] Sizes)
{
    public string Code => $"{Page}:{Key}";
}

/// <summary>
/// The widget library for the Home board (Phase 26 H4). Pure. A widget's permissions are those of the dashboard that carries it, so adding one never shows more than that page would;
/// the dashboard endpoint still enforces them. The role's configured list stays the default. A gate test (src/gates/widgets.test.ts) keeps this in step with the builders and endpoints.
/// </summary>
public static class WidgetCatalog
{
    /// <summary>Starting values, untuned: how much one Home may hold. Each source page is one dashboard call.</summary>
    public const int MaxWidgets = 12;
    public const int MaxSourcePages = 3;

    public const string Half = "HALF";
    public const string Full = "FULL";

    private static readonly string[] AnySize = [Half, Full];
    /// <summary>Scorecards and wide tables read badly in half a column.</summary>
    private static readonly string[] FullOnly = [Full];

    private static readonly IReadOnlyDictionary<string, (string Title, string[] Permissions)> Pages = new Dictionary<string, (string, string[])>
    {
        ["executive"] = ("Executive cockpit", [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead]),
        ["operations"] = ("Operations cockpit", [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead]),
        ["regional"] = ("Regional briefing", [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead]),
        ["leasing"] = ("Leasing analysis", [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead]),
        ["property"] = ("One property", [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead]),
        ["finance"] = ("Finance", [PermissionCodes.FinanceRead]),
        ["asset"] = ("Assets", [PermissionCodes.FinanceRead]),
        ["facilities"] = ("Facilities", [PermissionCodes.OperationsRead]),
        ["marketing"] = ("Marketing", [PermissionCodes.LeasingRead]),
        ["procurement"] = ("Procurement", [PermissionCodes.FinanceRead]),
        ["development"] = ("Capital projects", [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead]),
        ["partnerships"] = ("Partnerships", [PermissionCodes.PartnerRead]),
        ["investor"] = ("Ownership", [PermissionCodes.InvestorRead]),
        ["legal"] = ("Legal obligations", [PermissionCodes.LegalRead]),
        ["platform"] = ("Platform", [PermissionCodes.AdminData]),
        ["pricing"] = ("Pricing", [PermissionCodes.LeasingRead]),
        ["collections"] = ("Resident collections", [PermissionCodes.CollectionsWork]),
        ["turns"] = ("Unit turns", [PermissionCodes.OperationsRead]),
        ["resident-comms"] = ("Resident communications", [PermissionCodes.ResidentCommsRead]),
        ["leads"] = ("Lead desk", [PermissionCodes.LeasingRead]),
        ["renewals"] = ("Renewal desk", [PermissionCodes.LeasingRead]),
        ["assurance"] = ("Revenue assurance", [PermissionCodes.FinanceRead]),
        ["screening"] = ("Screening and guarantors", [PermissionCodes.ScreeningRead]),
        ["changes"] = ("Lease changes", [PermissionCodes.LeasingRead]),
        ["assignments"] = ("Room assignment", [PermissionCodes.OperationsRead]),
        ["deposits"] = ("Security deposits", [PermissionCodes.PortfolioRead]),
        ["payments"] = ("Payments and cash timing", [PermissionCodes.FinanceRead]),
        ["addons"] = ("Add-on revenue", [PermissionCodes.PortfolioRead]),
        ["shortstays"] = ("Summer and short stays", [PermissionCodes.LeasingRead]),
        ["movedays"] = ("Move-in days", [PermissionCodes.OperationsRead]),
        ["tax"] = ("Property tax", [PermissionCodes.FinanceRead]),
        ["cash"] = ("Cash and reserves", [PermissionCodes.FinanceRead]),
        ["deals"] = ("Acquisitions and disposals", [PermissionCodes.DealsRead]),
        ["agreements"] = ("Management agreements", [PermissionCodes.PortfolioRead]),
        ["emergencies"] = ("Emergencies and continuity", [PermissionCodes.RiskRead]),
        ["energy"] = ("Energy and sustainability", [PermissionCodes.OperationsRead]),
        ["licences"] = ("Licences and rules", [PermissionCodes.RiskRead]),
        ["condition"] = ("Furniture, pests and water", [PermissionCodes.OperationsRead]),
        ["fees"] = ("Fees and price disclosure", [PermissionCodes.PortfolioRead]),
        ["requests"] = ("Resident requests and response", [PermissionCodes.OperationsRead]),
        ["programmes"] = ("Community programmes", [PermissionCodes.PortfolioRead]),
        ["reputation"] = ("Reputation and public reviews", [PermissionCodes.LeasingRead]),
        ["conduct"] = ("Conduct and community standards", [PermissionCodes.ConductRead]),
        ["accommodations"] = ("Accommodation requests", [PermissionCodes.AccommodationRead]),
        ["network"] = ("Internet and building technology", [PermissionCodes.OperationsRead]),
        ["access"] = ("Access, keys and site security", [PermissionCodes.OperationsRead]),
        ["sharedservices"] = ("Head office and shared services", [PermissionCodes.OperationsRead]),
        ["openings"] = ("Opening a new building", [PermissionCodes.PortfolioRead]),
        ["contracts"] = ("Contracts and purchasing", [PermissionCodes.FinanceRead]),
        ["utilities"] = ("Utilities", [PermissionCodes.OperationsRead]),
        ["market"] = ("Market and demand", [PermissionCodes.PortfolioRead]),
        ["experience"] = ("Campaigns and residents", [PermissionCodes.LeasingRead]),
        ["capital"] = ("Capital and debt", [PermissionCodes.FinanceRead]),
        ["close"] = ("Budget and close", [PermissionCodes.PlanWork]),
        ["people"] = ("Staffing", [PermissionCodes.OperationsRead]),
        ["risk"] = ("Risk and insurance", [PermissionCodes.RiskRead]),
    };

    private static WidgetEntry W(string page, string key, string title, string description, bool wide = false) =>
        new(page, key, title, description, Pages[page].Permissions, wide || key.EndsWith("-kpis", StringComparison.Ordinal) ? FullOnly : AnySize);

    public static readonly IReadOnlyList<WidgetEntry> All =
    [
        W("pricing", "pricing-position", "Pricing position by property", "Floor plans above or below the market, and changes waiting.", wide: true),
        W("collections", "collections-past-due", "Past due by property", "Where resident balances are oldest and largest."),
        W("collections", "collections-follow-up", "Collections follow-up", "Accounts behind, broken promises and write-offs waiting."),
        W("turns", "turn-readiness", "Turn readiness by property", "Ready, at-risk and late turns.", wide: true),
        W("turns", "turns-in-trouble", "Turns late or at risk", "One bar for each property in trouble."),
        W("turns", "turn-heat", "Late and at-risk turns by stage", "Where in the turn each property's late and at-risk units are waiting.", wide: true),

        W("resident-comms", "comms-by-property", "Resident communications by property", "Open, overdue and disputed items and the acknowledgement rate.", wide: true),
        W("resident-comms", "comms-oldest-open", "Oldest open resident items", "The requests and acknowledgements that have waited longest.", wide: true),

        W("leads", "leads-figures", "Lead desk: figures", "The headline figures of the review."),
        W("leads", "leads-chart", "Lead desk: chart", "The first chart of the review.", wide: true),
        W("renewals", "renewals-figures", "Renewal desk: figures", "The headline figures of the review."),
        W("renewals", "renewals-chart", "Renewal desk: chart", "The first chart of the review.", wide: true),
        W("assurance", "assurance-figures", "Revenue assurance: figures", "The headline figures of the review."),
        W("assurance", "assurance-chart", "Revenue assurance: chart", "The first chart of the review.", wide: true),
        W("screening", "screening-figures", "Screening and guarantors: figures", "The headline figures of the review."),
        W("screening", "screening-chart", "Screening and guarantors: chart", "The first chart of the review.", wide: true),
        W("changes", "changes-figures", "Lease changes: figures", "The headline figures of the review."),
        W("changes", "changes-chart", "Lease changes: chart", "The first chart of the review.", wide: true),
        W("assignments", "assignments-figures", "Room assignment: figures", "The headline figures of the review."),
        W("assignments", "assignments-chart", "Room assignment: chart", "The first chart of the review.", wide: true),
        W("deposits", "deposits-figures", "Security deposits: figures", "The headline figures of the review."),
        W("deposits", "deposits-chart", "Security deposits: chart", "The first chart of the review.", wide: true),
        W("payments", "payments-figures", "Payments and cash timing: figures", "The headline figures of the review."),
        W("payments", "payments-chart", "Payments and cash timing: chart", "The first chart of the review.", wide: true),
        W("addons", "addons-figures", "Add-on revenue: figures", "The headline figures of the review."),
        W("addons", "addons-chart", "Add-on revenue: chart", "The first chart of the review.", wide: true),
        W("shortstays", "shortstays-figures", "Summer and short stays: figures", "The headline figures of the review."),
        W("shortstays", "shortstays-chart", "Summer and short stays: chart", "The first chart of the review.", wide: true),
        W("movedays", "movedays-figures", "Move-in days: figures", "The headline figures of the review."),
        W("movedays", "movedays-chart", "Move-in days: chart", "The first chart of the review.", wide: true),
        W("tax", "tax-figures", "Property tax: figures", "The headline figures of the review."),
        W("tax", "tax-chart", "Property tax: chart", "The first chart of the review.", wide: true),
        W("cash", "cash-figures", "Cash and reserves: figures", "The headline figures of the review."),
        W("cash", "cash-chart", "Cash and reserves: chart", "The first chart of the review.", wide: true),
        W("deals", "deals-figures", "Acquisitions and disposals: figures", "The headline figures of the review."),
        W("deals", "deals-chart", "Acquisitions and disposals: chart", "The first chart of the review.", wide: true),
        W("agreements", "agreements-figures", "Management agreements: figures", "The headline figures of the review."),
        W("agreements", "agreements-chart", "Management agreements: chart", "The first chart of the review.", wide: true),
        W("emergencies", "emergencies-figures", "Emergencies and continuity: figures", "The headline figures of the review."),
        W("emergencies", "emergencies-chart", "Emergencies and continuity: chart", "The first chart of the review.", wide: true),
        W("energy", "energy-figures", "Energy and sustainability: figures", "The headline figures of the review."),
        W("energy", "energy-chart", "Energy and sustainability: chart", "The first chart of the review.", wide: true),
        W("licences", "licences-figures", "Licences and rules: figures", "The headline figures of the review."),
        W("licences", "licences-chart", "Licences and rules: chart", "The first chart of the review.", wide: true),
        W("condition", "condition-figures", "Furniture, pests and water: figures", "The headline figures of the review."),
        W("condition", "condition-chart", "Furniture, pests and water: chart", "The first chart of the review.", wide: true),
        W("fees", "fees-figures", "Fees and price disclosure: figures", "The headline figures of the review."),
        W("fees", "fees-chart", "Fees and price disclosure: chart", "The first chart of the review.", wide: true),
        W("requests", "requests-figures", "Resident requests and response: figures", "The headline figures of the review."),
        W("requests", "requests-chart", "Resident requests and response: chart", "The first chart of the review.", wide: true),
        W("programmes", "programmes-figures", "Community programmes: figures", "The headline figures of the review."),
        W("programmes", "programmes-chart", "Community programmes: chart", "The first chart of the review.", wide: true),
        W("reputation", "reputation-figures", "Reputation and public reviews: figures", "The headline figures of the review."),
        W("reputation", "reputation-chart", "Reputation and public reviews: chart", "The first chart of the review.", wide: true),
        W("conduct", "conduct-figures", "Conduct and community standards: figures", "The headline figures of the review."),
        W("conduct", "conduct-chart", "Conduct and community standards: chart", "The first chart of the review.", wide: true),
        W("accommodations", "accommodations-figures", "Accommodation requests: figures", "The headline figures of the review."),
        W("accommodations", "accommodations-chart", "Accommodation requests: chart", "The first chart of the review.", wide: true),
        W("network", "network-figures", "Internet and building technology: figures", "The headline figures of the review."),
        W("network", "network-chart", "Internet and building technology: chart", "The first chart of the review.", wide: true),
        W("access", "access-figures", "Access, keys and site security: figures", "The headline figures of the review."),
        W("access", "access-chart", "Access, keys and site security: chart", "The first chart of the review.", wide: true),
        W("sharedservices", "sharedservices-figures", "Head office and shared services: figures", "The headline figures of the review."),
        W("sharedservices", "sharedservices-chart", "Head office and shared services: chart", "The first chart of the review.", wide: true),
        W("openings", "openings-figures", "Opening a new building: figures", "The headline figures of the review."),
        W("openings", "openings-chart", "Opening a new building: chart", "The first chart of the review.", wide: true),
        W("contracts", "contracts-figures", "Contracts and purchasing: figures", "The headline figures of the review."),
        W("contracts", "contracts-chart", "Contracts and purchasing: chart", "The first chart of the review.", wide: true),
        W("utilities", "utilities-figures", "Utilities: figures", "The headline figures of the review."),
        W("utilities", "utilities-chart", "Utilities: chart", "The first chart of the review.", wide: true),
        W("market", "market-figures", "Market and demand: figures", "The headline figures of the review."),
        W("market", "market-chart", "Market and demand: chart", "The first chart of the review.", wide: true),
        W("experience", "experience-figures", "Campaigns and residents: figures", "The headline figures of the review."),
        W("experience", "experience-chart", "Campaigns and residents: chart", "The first chart of the review.", wide: true),
        W("capital", "capital-figures", "Capital and debt: figures", "The headline figures of the review."),
        W("capital", "capital-chart", "Capital and debt: chart", "The first chart of the review.", wide: true),
        W("close", "close-figures", "Budget and close: figures", "The headline figures of the review."),
        W("close", "close-chart", "Budget and close: chart", "The first chart of the review.", wide: true),
        W("people", "people-figures", "Staffing: figures", "The headline figures of the review."),
        W("people", "people-chart", "Staffing: chart", "The first chart of the review.", wide: true),
        W("risk", "risk-figures", "Risk and insurance: figures", "The headline figures of the review."),
        W("risk", "risk-chart", "Risk and insurance: chart", "The first chart of the review.", wide: true),

        W("executive", "executive-kpis", "Portfolio scorecard", "Leasing and occupancy headline figures."),
        W("executive", "executive-briefing", "Portfolio briefing", "Pace, occupancy and exceptions in sentences."),
        W("executive", "portfolio-scorecard", "Property scorecard", "Every property side by side.", wide: true),
        W("executive", "material-movements", "Material movements", "Properties whose pace moved most against last year."),
        W("executive", "occupancy-trend", "Occupancy trend", "Physical and leased occupancy by month."),
        W("executive", "exception-queue", "Exception queue", "Open exceptions in your scope."),

        W("operations", "operations-kpis", "Operations at a glance", "Occupancy, availability and leasing headline figures."),
        W("operations", "operations-briefing", "Operations briefing", "Occupancy, pace and exceptions in sentences."),
        W("operations", "properties-needing-attention", "Properties needing attention", "Lowest physical occupancy first."),
        W("operations", "property-comparison", "Property comparison", "Pace and occupancy for each property.", wide: true),
        W("operations", "occupancy-trend", "Occupancy trend", "Physical and leased occupancy by month."),
        W("operations", "occupied-waffle", "Occupied beds out of 100", "Today at a glance."),
        W("operations", "exception-queue", "Exception queue", "Open exceptions in your scope."),
        W("operations", "action-queue", "Action queue", "Unfinished actions in your scope."),

        W("regional", "regional-kpis", "Regional scorecard", "Pace, occupancy and availability headline figures."),
        W("regional", "pace-ranking", "Properties by leasing pace", "Who is ahead and who is behind."),
        W("regional", "property-comparison", "Property comparison", "Pace and occupancy for each property.", wide: true),
        W("regional", "occupancy-trend", "Occupancy trend", "Physical and leased occupancy by month."),
        W("regional", "vacancy-horizon", "Vacancy by property over time", "Which properties are emptying."),
        W("regional", "renewal-map", "Renewal rate by property and region", "Ranked, or tiles by region."),
        W("regional", "pace-by-property", "Leasing pace by property", "Pace as bars, one per property."),
        W("regional", "pace-occupancy-scatter", "Pace against occupancy", "Each property placed on both measures."),

        W("leasing", "leasing-kpis", "Leasing scorecard", "Pace, leased beds, target and cancellations."),
        W("leasing", "pace-curve", "Leasing pace through the cycle", "This year against last, by days before term."),
        W("leasing", "pace-ranking", "Properties by leasing pace", "Who is ahead and who is behind."),
        W("leasing", "stage-aging", "Days in each application stage", "Where applications wait."),
        W("leasing", "funnel", "Leasing funnel", "Prospects to leases for each property.", wide: true),
        W("leasing", "conversion-lead", "Lead to application by property", "Which properties convert fewer prospects than the scope."),
        W("leasing", "conversion-lease", "Application to lease by property", "Which properties convert fewer applications than the scope."),
        W("leasing", "occupancy-trend", "Occupancy trend", "Physical and leased occupancy by month."),
        W("leasing", "signings-by-plan", "Weekly leases by floor plan", "What is being signed now."),
        W("leasing", "signings-by-month", "Leases signed by month", "This year beside last."),
        W("leasing", "pace-rank", "Property pace rank by week", "Who moved up and down."),
        W("leasing", "pace-last-year", "Pace against last year", "Each property, two years."),
        W("leasing", "stage-spread", "Spread of days in each stage", "Typical and longest waits."),

        W("property", "property-kpis", "Property scorecard", "Pace and occupancy for one property."),
        W("property", "pace-curve", "Property leasing pace", "One property's pace against last year."),
        W("property", "occupancy-trend", "Property occupancy trend", "One property's occupancy by month."),
        W("property", "funnel", "Property leasing funnel", "One property's prospects to leases.", wide: true),
        W("property", "inventory", "Property beds", "Total, rentable and offline beds.", wide: true),

        W("finance", "finance-kpis", "Financial scorecard", "Revenue, expenses and NOI against budget."),
        W("finance", "finance-basis", "Finance briefing", "What the figures rest on."),
        W("finance", "finance-trend", "NOI by month", "Actual against budget and forecast."),
        W("finance", "noi-bridge", "NOI variance bridge", "What moved NOI away from budget.", wide: true),
        W("finance", "finance-pnl", "Profit and loss", "Actual, budget and forecast by line.", wide: true),
        W("finance", "property-noi-ranking", "Properties by NOI against budget", "Furthest behind first."),
        W("finance", "receivables-aging", "Receivables by age", "Balances by how long they are owed.", wide: true),
        W("finance", "finance-revenue-month", "Net revenue by month", "Revenue net of concessions."),
        W("finance", "finance-cash", "Cash applied by month", "Receipts kept and reversed."),
        W("finance", "finance-noi-vs-budget", "NOI against budget by property", "Behind and ahead of budget."),
        W("finance", "finance-margin-strip", "NOI margin across properties", "Every property on one line."),
        W("finance", "finance-margin-map", "NOI margin by property and region", "Ranked, or tiles by region."),
        W("finance", "finance-revenue-mix", "Revenue size and mix", "Revenue by property and account."),
        W("finance", "finance-expense-map", "Expense by account and property", "Where the spending is."),

        W("asset", "asset-kpis", "Asset scorecard", "NOI, growth, margin and expenses."),
        W("asset", "asset-basis", "Asset briefing", "What the figures rest on."),
        W("asset", "asset-trend", "Asset NOI by month", "Monthly NOI for your assets."),
        W("asset", "asset-watchlist", "Asset watchlist", "Properties a rule flags.", wide: true),
        W("asset", "asset-investment", "Asset investment", "Underwriting, plan and debt by property.", wide: true),
        W("asset", "asset-value-change", "Value at the last two valuations", "Value estimates then and now."),
        W("asset", "asset-yield-growth", "Yield, growth and size", "Cap rate, NOI growth and value."),
        W("asset", "asset-plan-progress", "Asset plan progress", "Milestones done against due."),

        W("facilities", "facilities-kpis", "Facilities scorecard", "Backlog, SLA, turns and availability."),
        W("facilities", "facilities-basis", "Facilities briefing", "What the figures rest on."),
        W("facilities", "work-days-spread", "Days to complete a work order", "How long repairs take."),
        W("facilities", "vendor-days-range", "Vendor completion days", "Fastest, typical and slowest."),
        W("facilities", "work-opened-heat", "Work orders by month and kind", "When each kind of work arrives."),
        W("facilities", "turn-days-spread", "Turn days by property", "How long turns take."),
        W("facilities", "backlog-by-age", "Open work orders by age", "How old the backlog is."),
        W("facilities", "backlog-age-heat", "Open work orders by age and property", "Where in the backlog each property's older work sits.", wide: true),
        W("facilities", "crew-rework-heat", "Crew jobs reviewed by property", "Where reviewed Campus Crew jobs were sent back for rework.", wide: true),
        W("facilities", "priority-sla", "Backlog and SLA by priority", "Where targets are missed.", wide: true),
        W("facilities", "properties-by-backlog", "Properties by work orders past target", "Where the late work is."),

        W("marketing", "marketing-kpis", "Marketing scorecard", "Spend and what it bought."),
        W("marketing", "marketing-basis", "Marketing briefing", "How channels are credited."),
        W("marketing", "channels-by-cost", "Channels by cost per lead", "Cheapest first."),
        W("marketing", "channel-spend-chart", "Marketing spend by channel", "Where the money goes."),
        W("marketing", "channel-scatter", "Cost per lead against lead to lease", "Each channel placed on both measures."),
        W("marketing", "channel-funnel", "Funnel by lead source", "Prospects to leases for each channel."),
        W("marketing", "marketing-channels", "Marketing channels", "Cost per lead, application and lease.", wide: true),

        W("procurement", "procurement-kpis", "Procurement scorecard", "Vendor concentration, SLA and utilities."),
        W("procurement", "procurement-basis", "Procurement briefing", "What the figures rest on."),
        W("procurement", "vendor-spend-chart", "Work-order spend by vendor", "Spend as bars."),
        W("procurement", "vendor-scatter", "Cost per work order against on time", "Each vendor placed on both measures."),
        W("procurement", "vendor-spend", "Vendors by work-order spend", "Spend, share and SLA.", wide: true),
        W("procurement", "property-expenses", "Property expenses", "Utility and controllable expense by property.", wide: true),

        W("development", "development-kpis", "Capital projects scorecard", "Cost and schedule against baseline."),
        W("development", "development-basis", "Capital projects briefing", "What the figures rest on."),
        W("development", "capital-projects", "Capital projects", "Largest overrun first.", wide: true),
        W("development", "critical-milestones", "Critical milestones", "Slip against plan.", wide: true),

        W("partnerships", "partnership-kpis", "Partnerships scorecard", "Obligation completion."),
        W("partnerships", "partnership-basis", "Partnerships briefing", "What the figures rest on."),
        W("partnerships", "partnership-agreements", "Partnership agreements", "Most overdue first.", wide: true),
        W("partnerships", "open-obligations", "Open partnership obligations", "Earliest due first.", wide: true),

        W("investor", "investor-kpis", "Ownership scorecard", "Capital contributed and distributions."),
        W("investor", "investor-basis", "Ownership briefing", "What the figures rest on."),
        W("investor", "ownership-vehicles", "Ownership vehicles", "Capital position by vehicle.", wide: true),

        W("legal", "legal-kpis", "Obligations scorecard", "Obligation completion."),
        W("legal", "legal-basis", "Legal briefing", "What the figures rest on."),
        W("legal", "legal-vehicles", "Obligations by vehicle", "Most overdue first.", wide: true),
        W("legal", "legal-open-obligations", "Open legal obligations", "Earliest due first.", wide: true),

        W("platform", "platform-basis", "Platform briefing", "Data and access in sentences."),
        W("platform", "platform-datasets", "Datasets", "Refresh state of each dataset.", wide: true),
        W("platform", "platform-quality", "Failing quality rules", "Rules that did not pass.", wide: true),
        W("platform", "platform-access", "Access to review", "Grants flagged for review.", wide: true) with { Permissions = [PermissionCodes.AdminData, PermissionCodes.AdminAccess] },
    ];

    public static string PageTitle(string page) => Pages[page].Title;

    /// <summary>The widgets whose every permission the person holds.</summary>
    public static IReadOnlyList<WidgetEntry> For(IReadOnlySet<string> permissions) => All.Where(w => w.Permissions.All(permissions.Contains)).ToList();
}
