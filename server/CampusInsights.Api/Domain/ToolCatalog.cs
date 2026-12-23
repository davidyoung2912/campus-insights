using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>The kinds of input the drawer's one form can draw.</summary>
public static class ToolInputKinds
{
    public const string Number = "NUMBER";
    public const string Integer = "INTEGER";
    /// <summary>A slider between Min and Max.</summary>
    public const string Range = "RANGE";
    /// <summary>A day, sent as yyyy-MM-dd.</summary>
    public const string Date = "DATE";
    /// <summary>A short line the person writes. It is used for that run only: never logged, stored or sent to a model.</summary>
    public const string Text = "TEXT";
    /// <summary>One of the input's own fixed options; the first is the starting one.</summary>
    public const string Choice = "CHOICE";

    /// <summary>The kinds whose value is not a number. They travel with the choices.</summary>
    public static readonly IReadOnlyList<string> Written = [Date, Text, Choice];
}

public sealed record ToolOption(string Value, string Label);

public sealed record ToolInput(string Key, string Label, string Kind, decimal Min, decimal Max, string? Hint = null, IReadOnlyList<ToolOption>? Options = null);

/// <param name="Permissions">Every one is required. They decide access, and are checked again when the tool runs.</param>
/// <param name="Personas">Whose "For your role" list it is on. Relevance only, not a security control.</param>
/// <param name="Pages">Page catalogue keys that list it under "On this page".</param>
/// <param name="AnyOf">For a tool over several sources: at least one of these sets must be held in full. Each source is then read only with its own set.</param>
/// <param name="MinProperties">Properties the person must choose (0 for a tool that works on the page's scope).</param>
public sealed record ToolSpec(string Code, string Title, string Summary, IReadOnlyList<string> Permissions, IReadOnlyList<string> Personas, IReadOnlyList<string> Pages,
    IReadOnlyList<ToolInput> Inputs, int MinProperties = 0, int MaxProperties = 0, IReadOnlyList<string>? Choices = null,
    IReadOnlyList<IReadOnlyList<string>>? AnyOf = null);

/// <summary>
/// The calculating tools of the tool drawer (docs/tool-drawer-plan.md, T2). Framework-free and versioned like <see cref="WorkspaceCatalog"/>. The page instruments run in the browser and
/// are listed there. A new tool is an entry here plus a pure calculator and a case in the tool service; the client draws it from this description.
/// </summary>
public static class ToolCatalog
{
    public const int Version = 22;

    /// <summary>What each deadline source needs, the same as its own page.</summary>
    public static readonly IReadOnlyList<string> PartnershipSource = [PermissionCodes.PartnerRead];
    public static readonly IReadOnlyList<string> LegalSource = [PermissionCodes.LegalRead];
    public static readonly IReadOnlyList<string> ProjectSource = [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead];

    public static readonly IReadOnlyList<string> DepositSource = [PermissionCodes.PortfolioRead];
    public static readonly IReadOnlyList<string> EnergySource = [PermissionCodes.OperationsRead];
    public static readonly IReadOnlyList<string> LicenceSource = [PermissionCodes.RiskRead];
    public static readonly IReadOnlyList<string> ContractSource = [PermissionCodes.FinanceRead];
    public static readonly IReadOnlyList<string> RiskSource = [PermissionCodes.RiskRead];

    /// <summary>The longest value a choice may send: a public id or a business code.</summary>
    public const int MaxChoiceLength = 64;

    /// <summary>The longest text input.</summary>
    public const int MaxTextLength = 200;

    private const decimal MaxAmount = 1_000_000_000m;

    private const decimal MaxCount = 100_000m;

    private static ToolInput Share(string key, string label) => new(key, label, ToolInputKinds.Number, 0m, 100m);

    internal static ToolSpec T(string code, string title, string summary, string[] permissions, string[] personas, string[] pages, ToolInput[] inputs, int minProperties = 0, int maxProperties = 0, string[]? choices = null, IReadOnlyList<string>[]? anyOf = null)
        => new(code, title, summary, permissions, personas, pages, inputs, minProperties, maxProperties, choices, anyOf);

    public static readonly IReadOnlyList<ToolSpec> All =
    [
        T("pace-target", "Beds to target", "Beds still to lease and the weekly rate it takes, against recent weeks and last year.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "REGIONAL_MANAGER", "EXECUTIVE", "COO"],
            ["performance", "property", "analysis", "pricing"],
            [new("targetBeds", "Target beds", ToolInputKinds.Integer, 0m, MaxCount, "Starts at the term's target.")]),
        T("net-rent", "Rent and concession", "Net monthly rent for an offer, and the extra beds that pay for the concession.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER"],
            ["performance", "property", "pricing"],
            [
                new("monthlyRent", "Monthly rent offered", ToolInputKinds.Number, 1m, MaxCount, "Starts at the average for this scope."),
                new("concession", "One-off concession per bed", ToolInputKinds.Number, 0m, MaxCount),
                new("termMonths", "Months in the lease", ToolInputKinds.Integer, 1m, 24m),
                new("offerBeds", "Beds given the concession", ToolInputKinds.Integer, 1m, MaxCount),
            ]),
        T("funnel-back", "Funnel back-solver", "Applications and prospects needed for a number of further leases.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "MARKETING", "PROPERTY_MANAGER", "ANALYST"],
            ["performance", "property", "marketing", "review-experience"],
            [
                new("leases", "Further leases wanted", ToolInputKinds.Integer, 1m, MaxCount),
                new("leadToApplicationPercent", "Prospects who apply (%)", ToolInputKinds.Number, 0.1m, 100m, "Starts at the recent rate."),
                new("applicationToLeasePercent", "Applications that lease (%)", ToolInputKinds.Number, 0.1m, 100m, "Starts at the recent rate."),
            ]),
        T("whatif", "Quick what-if", "Move pace, rent and offline beds and see the term's leased beds and rent.",
            [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ForecastManage],
            ["EXECUTIVE", "COO", "ASSET_MANAGER", "REGIONAL_MANAGER", "ANALYST", "LEASING_MANAGER"],
            ["analysis"],
            [
                new("paceShiftPoints", "Pace shift (points of target)", ToolInputKinds.Range, -Metrics.ScenarioParameters.MaxShiftPoints, Metrics.ScenarioParameters.MaxShiftPoints),
                new("rentChangePercent", "Rent change (%)", ToolInputKinds.Range, -Metrics.ScenarioParameters.MaxRentChangePercent, Metrics.ScenarioParameters.MaxRentChangePercent),
                new("offlineBeds", "Beds taken offline", ToolInputKinds.Integer, 0m, MaxCount),
            ]),
        T("compare", "Compare properties", "Two to four properties side by side on the same measures.",
            [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead],
            ["REGIONAL_MANAGER", "COO", "ANALYST", "EXECUTIVE"],
            ["performance", "compare"],
            [], 2, 4),
        T("noi-sense", "NOI sensitivity", "Move revenue and controllable expense and see income, margin and the gap to budget.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER"],
            ["finance", "finance-property", "asset", "review-close"],
            [
                new("revenuePercent", "Revenue change (%)", ToolInputKinds.Range, -20m, 20m),
                new("expensePercent", "Controllable expense change (%)", ToolInputKinds.Range, -20m, 20m),
            ]),
        T("dscr", "Covenant headroom", "How far income can fall before debt service coverage reaches the covenant.",
            [PermissionCodes.FinanceRead],
            ["ASSET_MANAGER", "FINANCE"],
            ["asset", "review-capital"],
            [new("covenant", "Covenant (times)", ToolInputKinds.Number, 1m, 3m, "Starts at the strictest loan minimum in view.")]),
        T("value", "Value at a cap rate", "What a change in income does to value at a cap rate.",
            [PermissionCodes.FinanceRead],
            ["ASSET_MANAGER"],
            ["asset", "review-capital"],
            [
                new("noiChangePercent", "Change in NOI (%)", ToolInputKinds.Number, -50m, 50m),
                new("capRatePercent", "Cap rate (%)", ToolInputKinds.Number, 1m, 20m, "Starts at the rate implied by the last valuation."),
            ]),
        T("variance-note", "Variance commentary", "A draft of what moved against budget, for you to edit.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "PROCUREMENT"],
            ["finance", "finance-property", "procurement", "review-close"],
            [new("accounts", "Accounts to include", ToolInputKinds.Integer, 1m, 10m)]),
        T("close-check", "Close check", "Open months, unmapped accounts and close tasks that keep results provisional.",
            [PermissionCodes.FinanceRead],
            ["FINANCE"],
            ["finance", "finance-property", "review-close"],
            []),
        T("collect", "Collections what-if", "Collect a share of each age of debt and see what is left.",
            [PermissionCodes.FinanceRead],
            ["FINANCE"],
            ["finance", "finance-property", "collections"],
            [
                Share("collectCurrent", "Current: share collected (%)"),
                Share("collect1To30", "1 to 30 days (%)"),
                Share("collect31To60", "31 to 60 days (%)"),
                Share("collect61To90", "61 to 90 days (%)"),
                Share("collect90Plus", "Over 90 days (%)"),
            ]),
        T("backlog", "Backlog burn-down", "How long the open and overdue work orders take to clear.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "COO", "PROPERTY_MANAGER"],
            ["facilities", "maintenance"],
            [new("perWeek", "Work orders completed a week", ToolInputKinds.Number, 0m, MaxCount, "Starts at the recent rate.")]),
        T("turns", "Turn capacity", "How many late and due unit turns your crews can finish.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROPERTY_MANAGER", "COO"],
            ["facilities", "property"],
            [
                new("crews", "Crews", ToolInputKinds.Integer, 1m, 500m),
                new("daysPerTurn", "Days a turn takes", ToolInputKinds.Number, 0.5m, 90m, "Starts at the average of finished turns."),
            ]),
        T("vendor-sheet", "Vendor review sheet", "One vendor's spend, contracts and on-time work, for the meeting with them.",
            [PermissionCodes.FinanceRead],
            ["PROCUREMENT"],
            ["procurement", "review-contracts"],
            [], choices: ["vendor"]),
        T("headroom", "Budget headroom", "What a project has left, and what a change order would do.",
            [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead],
            ["DEVELOPMENT", "ASSET_MANAGER"],
            ["development", "asset", "review-capital"],
            [new("changeAmount", "Change order amount", ToolInputKinds.Number, -MaxAmount, MaxAmount, "A saving is a minus figure.")], choices: ["project"]),
        T("gate-check", "Gate readiness", "What a project's next stage gate still needs.",
            [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead],
            ["DEVELOPMENT"],
            ["development"],
            [], choices: ["project"]),
        T("visit", "Property visit sheet", "One property's figures, exceptions and actions on one sheet.",
            [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.OperationsRead],
            ["REGIONAL_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER"],
            ["property", "performance", "team", "weekly"],
            [], choices: ["property"]),
        T("channel-shift", "Move marketing budget", "Move spend between channels at their past cost per lease.",
            [PermissionCodes.LeasingRead],
            ["MARKETING"],
            ["marketing", "review-experience"],
            [new("amount", "Amount to move", ToolInputKinds.Number, 0m, MaxAmount)], choices: ["from", "to"]),
        T("deadlines", "Deadline radar", "Obligations, milestones, contracts, policies and inspections overdue or coming due.",
            [],
            ["UNIVERSITY_PARTNERSHIP", "LEGAL_RISK", "DEVELOPMENT", "PROCUREMENT"],
            ["partnerships", "legal", "development", "review-contracts", "review-risk"],
            [], choices: ["window"], anyOf: [PartnershipSource, LegalSource, ProjectSource, ContractSource, RiskSource]),
        T("capital", "Capital position", "A vehicle's unfunded commitment and payouts, with a next call or distribution.",
            [PermissionCodes.InvestorRead],
            ["INVESTOR_REPORTING", "LEGAL_RISK"],
            ["investor"],
            [
                new("call", "Next capital call", ToolInputKinds.Number, 0m, MaxAmount),
                new("distribution", "Next distribution", ToolInputKinds.Number, 0m, MaxAmount),
            ], choices: ["vehicle"]),
        T("blast", "What does this dataset touch?", "The screens that read a dataset, starting with one that is not current.",
            [PermissionCodes.AdminData],
            ["DATA_ADMIN"],
            ["data-health", "governance"],
            [], choices: ["dataset"]),

        T("rate-check", "Rate change check", "A proposed rent against comparables, signing so far and a year of rent.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "REGIONAL_MANAGER", "ASSET_MANAGER"],
            ["pricing"],
            [new("proposedRate", "Proposed monthly rent per bed", ToolInputKinds.Number, 1m, MaxCount, "Starts at next year's listed rent.")], choices: ["property", "plan"]),
        T("payment-plan", "Payment plan", "Instalments for a past-due account, as text to agree with the resident.",
            [PermissionCodes.CollectionsWork],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "FINANCE"],
            ["collections"],
            [new("instalments", "Monthly instalments", ToolInputKinds.Integer, 1m, 12m)], choices: ["property", "account"]),
        T("move-in", "Move-in readiness", "Whether the turn board can be finished before each move-in.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROPERTY_MANAGER", "COO"],
            ["turns"],
            [new("perDay", "Units finished a day", ToolInputKinds.Number, 0.5m, 500m)], choices: ["property"]),
        T("repair-replace", "Repair or replace", "How many years of repairs a replacement is worth, for one item of equipment.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROPERTY_MANAGER", "ASSET_MANAGER"],
            ["maintenance"],
            [
                new("yearlyRepair", "Repairs a year", ToolInputKinds.Number, 0m, MaxAmount, "Starts at half the last 24 months."),
                new("replacementCost", "Replacement cost", ToolInputKinds.Number, 1m, MaxAmount),
            ], choices: ["property", "equipment"]),
        T("renewal-price", "Contract renewal", "What a price change means for a contract, with its end date and insurance.",
            [PermissionCodes.FinanceRead],
            ["PROCUREMENT"],
            ["review-contracts", "procurement"],
            [new("changePercent", "Price change (%)", ToolInputKinds.Number, -50m, 100m)], choices: ["contract"]),
        T("utility-saving", "Utility saving", "What using less on one meter is worth in a year.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROPERTY_MANAGER", "ASSET_MANAGER"],
            ["review-utilities"],
            [new("reductionPercent", "Use less by (%)", ToolInputKinds.Range, 0m, 50m)], choices: ["meter"]),
        T("demand-check", "Beds per student", "A campus market after an enrolment change and new supply.",
            [PermissionCodes.PortfolioRead],
            ["EXECUTIVE", "ASSET_MANAGER", "MARKETING", "UNIVERSITY_PARTNERSHIP", "DEVELOPMENT"],
            ["review-market"],
            [
                new("enrolmentPercent", "Enrolment change (%)", ToolInputKinds.Range, -20m, 20m),
                new("newBeds", "New beds in the market", ToolInputKinds.Integer, 0m, MaxCount, "Starts at the listed pipeline."),
            ], choices: ["campus"]),
        T("refinance", "Refinance check", "Debt service cover at a different interest rate, against the lender's minimum.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER"],
            ["review-capital", "asset"],
            [new("ratePercent", "Interest rate (%)", ToolInputKinds.Number, 0m, 25m, "Starts at the loan's rate.")], choices: ["loan"]),
        T("overtime-hire", "Overtime or hire", "A year of one role's overtime against the cost of a hire.",
            [PermissionCodes.OperationsRead],
            ["COO", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "FACILITIES"],
            ["review-people"],
            [
                new("hourlyRate", "Hourly rate", ToolInputKinds.Number, 1m, 500m, "A stand-in: pay rates are not in the data."),
                new("hireCost", "Cost of one hire a year", ToolInputKinds.Number, 1000m, 500_000m, "A stand-in."),
            ], choices: ["position"]),

        T("lead-plan", "Lead follow-up plan", "How long the waiting leads take to clear.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-leads"],
            [new("perDay", "Follow-ups a day", ToolInputKinds.Number, 1m, 500m)]),
        T("renewal-offer", "Renewal offer price", "What the offers still to send are worth at one uplift.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER"],
            ["review-renewals"],
            [new("upliftPercent", "Uplift on the rent now (%)", ToolInputKinds.Number, -10m, 20m)]),
        T("billing-fix", "Billing put-right", "What putting a share of the billing differences right brings in.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER"],
            ["review-assurance"],
            [new("recoverPercent", "Share put right (%)", ToolInputKinds.Number, 0m, 100m)]),
        T("screening-queue", "Screening queue", "How long the open application checks take to clear.",
            [PermissionCodes.ScreeningRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-screening"],
            [new("perDay", "Checks finished a day", ToolInputKinds.Number, 1m, 500m)]),
        T("relet-value", "Re-let value", "What re-letting the leases that fell through would recover.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "REGIONAL_MANAGER"],
            ["review-changes"],
            [new("reletPercent", "Share re-let (%)", ToolInputKinds.Number, 0m, 100m), new("months", "Months of rent left", ToolInputKinds.Number, 1m, 12m)]),
        T("bed-fill", "Bed filling", "Who the assignment rule can place in the beds that are free.",
            [PermissionCodes.OperationsRead],
            ["PROPERTY_MANAGER"],
            ["review-assignments"],
            []),
        T("deposit-clock", "Deposit deadline clock", "Deposits still open, how many are late and how long they take to clear.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "FINANCE"],
            ["review-deposits"],
            [new("perDay", "Statements a day", ToolInputKinds.Number, 1m, 500m)]),
        T("cash-outlook", "Thirteen-week cash", "The last quarter of receipts repeated, with a share of arrears collected.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER"],
            ["review-payments"],
            [new("collectPercent", "Share of arrears collected (%)", ToolInputKinds.Number, 0m, 100m)]),
        T("addon-price", "Add-on price", "What a different monthly price means for what is in use.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "ASSET_MANAGER"],
            ["review-addons"],
            [new("monthlyPrice", "Monthly price", ToolInputKinds.Number, 1m, 1000m, "Starts at the listed price.")], choices: ["kind"]),
        T("summer-block", "Summer block", "What a group block is worth, and what is already held into the turn.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-shortstays"],
            [new("beds", "Beds", ToolInputKinds.Number, 1m, 2000m), new("nights", "Nights", ToolInputKinds.Number, 1m, 120m), new("nightlyRate", "Nightly rate a bed", ToolInputKinds.Number, 1m, 1000m, "Starts at the confirmed average.")]),
        T("move-staffing", "Move weekend staffing", "Booked arrivals against the staff planned for each hour.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROPERTY_MANAGER", "COO"],
            ["review-movedays"],
            [new("perStaffHour", "Arrivals one person handles an hour", ToolInputKinds.Number, 1m, 100m)]),

        T("appeal-value", "Appeal value", "What a lower assessed value would save.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER"],
            ["review-tax"],
            [new("reductionPercent", "Value reduction (%)", ToolInputKinds.Number, 0m, 50m), new("feePercent", "Fee on the saving (%)", ToolInputKinds.Number, 0m, 100m)]),
        T("cash-stress", "Cash stress", "Cash in thirteen weeks if receipts fall.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER"],
            ["review-cash"],
            [new("receiptsDownPercent", "Receipts lower by (%)", ToolInputKinds.Number, 0m, 100m)]),
        T("deal-price", "Price at a cap rate", "What the deals are worth at your cap rate.",
            [PermissionCodes.DealsRead],
            ["ASSET_MANAGER", "DEVELOPMENT", "EXECUTIVE", "FINANCE"],
            ["review-deals"],
            [new("capRatePercent", "Cap rate (%)", ToolInputKinds.Number, 1m, 20m, "Starts at the quoted average.")], choices: ["deal"]),
        T("fee-at-risk", "Fees kept", "What avoiding deductions would keep.",
            [PermissionCodes.PortfolioRead],
            ["COO", "REGIONAL_MANAGER"],
            ["review-agreements"],
            [new("avoidPercent", "Share of deductions avoided (%)", ToolInputKinds.Number, 0m, 100m)]),
        T("storm-loss", "Storm loss", "What a loss would cost us under the deductibles.",
            [PermissionCodes.RiskRead],
            ["COO", "EXECUTIVE", "LEGAL_RISK", "PROPERTY_MANAGER"],
            ["review-emergencies"],
            [new("damagePercent", "Damage, share of insured value (%)", ToolInputKinds.Number, 0m, 100m)]),
        T("energy-penalty", "Energy penalty", "What using less would do to the estimate.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "ASSET_MANAGER"],
            ["review-energy"],
            [new("cutPercent", "Energy used less (%)", ToolInputKinds.Number, 0m, 60m)]),
        T("licence-runway", "Renewal runway", "Renewals and training to work in a set time.",
            [PermissionCodes.RiskRead],
            ["LEGAL_RISK", "PROPERTY_MANAGER", "REGIONAL_MANAGER"],
            ["review-licences"],
            [new("days", "Days ahead", ToolInputKinds.Number, 1m, 730m)]),
        T("replace-budget", "Replacement budget", "Furniture due in the years ahead.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROPERTY_MANAGER", "PROCUREMENT"],
            ["review-condition"],
            [new("years", "Years ahead", ToolInputKinds.Number, 1m, 5m)]),
        T("hold-sell", "Hold or sell", "Selling today against holding and selling later, in today's money.",
            [PermissionCodes.FinanceRead],
            ["ASSET_MANAGER"],
            ["asset", "review-capital", "review-deals"],
            [
                new("capRatePercent", "Cap rate (%)", ToolInputKinds.Number, 1m, 20m, "Starts at the rate implied by the last valuation."),
                new("sellCostPercent", "Selling cost (%)", ToolInputKinds.Number, 0m, 10m),
                new("years", "Years held", ToolInputKinds.Integer, 1m, 10m),
                new("growthPercent", "Income growth a year (%)", ToolInputKinds.Number, -10m, 10m, "A stand-in."),
                new("discountPercent", "Discount rate (%)", ToolInputKinds.Number, 0m, 20m, "A stand-in."),
            ]),
        T("penalty-exposure", "Missed-date exposure", "Late deposits, energy limits and expired licences side by side.",
            [],
            ["LEGAL_RISK", "COO"],
            ["review-deposits", "review-energy", "review-licences"],
            [], anyOf: [DepositSource, EnergySource, LicenceSource]),
        T("reorder-point", "Reorder point", "The stock level at which to order again.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROCUREMENT", "PROPERTY_MANAGER"],
            ["review-supplychain"],
            [new("dailyUse", "Used a day", ToolInputKinds.Number, 0m, 1000m), new("leadDays", "Days an order takes", ToolInputKinds.Integer, 0m, 180m), new("safetyDays", "Days of cushion", ToolInputKinds.Integer, 0m, 90m)]),
        T("monthly-cost", "Total monthly cost", "Rent with every mandatory fee counted.",
            [PermissionCodes.PortfolioRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "MARKETING"],
            ["review-fees"],
            [new("rent", "Rent a month", ToolInputKinds.Number, 0m, 10000m), new("monthlyFees", "Mandatory fees a month", ToolInputKinds.Number, 0m, 2000m), new("oneOffFees", "One-off fees", ToolInputKinds.Number, 0m, 5000m), new("months", "Lease months", ToolInputKinds.Integer, 1m, 24m)]),
        T("opening-slip", "Opening slip", "Beds and fallback cost if units slip further.",
            [PermissionCodes.PortfolioRead],
            ["DEVELOPMENT", "COO", "LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-openings"],
            [new("extraDays", "Further days late", ToolInputKinds.Number, 0m, 180m), new("nightlyCost", "Fallback cost a bed a night", ToolInputKinds.Number, 1m, 1000m)]),
        .. RecordToolSpecs.All,
        .. ReviewToolSpecs.All,
        .. MoneyToolSpecs.All,
        .. SiteToolSpecs.All,
        .. InsightToolSpecs.All,
        .. OfficeToolSpecs.All,
        .. EngineToolSpecs.All,
        .. WorkToolSpecs.All,
        .. MeToolSpecs.All,
    ];

    public static ToolSpec? Find(string? code) => All.FirstOrDefault(t => string.Equals(t.Code, code, StringComparison.Ordinal));

    public static bool Allows(ToolSpec tool, IReadOnlySet<string> permissions) =>
        tool.Permissions.All(permissions.Contains) && (tool.AnyOf is null || tool.AnyOf.Any(set => set.All(permissions.Contains)));

    public static IReadOnlyList<ToolSpec> For(IReadOnlySet<string> permissions) => All.Where(t => Allows(t, permissions)).ToList();

    /// <summary>The first problem with what was sent, by field, or null. Only declared inputs inside their limits get through.</summary>
    public static (string Field, string Problem)? Problem(ToolSpec spec, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<Guid> propertyIds, IReadOnlyDictionary<string, string>? choices = null)
    {
        foreach (var (key, value) in choices ?? new Dictionary<string, string>())
        {
            if (spec.Inputs.FirstOrDefault(i => i.Key == key && ToolInputKinds.Written.Contains(i.Kind)) is { } written)
            {
                if (WrittenProblem(written, value) is { } problem) return (key, problem);
                continue;
            }
            if (spec.Choices?.Contains(key) != true) return ("choices", $"The tool has no choice '{key}'.");
            if (string.IsNullOrWhiteSpace(value) || value.Length > MaxChoiceLength) return ("choices", "A choice is not one of the options.");
        }
        foreach (var (key, value) in inputs)
        {
            var input = spec.Inputs.FirstOrDefault(i => i.Key == key);
            if (input is null || ToolInputKinds.Written.Contains(input.Kind)) return ("inputs", $"The tool has no input '{key}'.");
            if (value < input.Min || value > input.Max) return (key, $"{input.Label} must be between {input.Min} and {input.Max}.");
            if (input.Kind == ToolInputKinds.Integer && value != decimal.Truncate(value)) return (key, $"{input.Label} must be a whole number.");
        }
        if (spec.MaxProperties == 0) return propertyIds.Count == 0 ? null : ("propertyIds", "This tool works on the page's scope and takes no property list.");
        if (propertyIds.Count < spec.MinProperties || propertyIds.Count > spec.MaxProperties || propertyIds.Distinct().Count() != propertyIds.Count)
            return ("propertyIds", $"Choose {spec.MinProperties} to {spec.MaxProperties} different properties.");
        return null;
    }

    private static string? WrittenProblem(ToolInput input, string value) => input.Kind switch
    {
        ToolInputKinds.Date => DateOnly.TryParseExact(value, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _) ? null : $"{input.Label} must be a date.",
        ToolInputKinds.Text => string.IsNullOrWhiteSpace(value) || value.Length > MaxTextLength ? $"{input.Label} must be 1 to {MaxTextLength} characters." : null,
        _ => input.Options?.Any(o => o.Value == value) == true ? null : $"{input.Label} is not one of the options.",
    };
}
