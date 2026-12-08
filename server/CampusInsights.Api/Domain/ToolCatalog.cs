using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>The kinds of input the drawer's one form can draw.</summary>
public static class ToolInputKinds
{
    public const string Number = "NUMBER";
    public const string Integer = "INTEGER";
    /// <summary>A slider between Min and Max.</summary>
    public const string Range = "RANGE";
}

public sealed record ToolInput(string Key, string Label, string Kind, decimal Min, decimal Max, string? Hint = null);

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
    public const int Version = 4;

    /// <summary>What each deadline source needs, the same as its own page.</summary>
    public static readonly IReadOnlyList<string> PartnershipSource = [PermissionCodes.PartnerRead];
    public static readonly IReadOnlyList<string> LegalSource = [PermissionCodes.LegalRead];
    public static readonly IReadOnlyList<string> ProjectSource = [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead];

    /// <summary>The longest value a choice may send: a public id or a business code.</summary>
    public const int MaxChoiceLength = 64;

    private const decimal MaxAmount = 1_000_000_000m;

    private const decimal MaxCount = 100_000m;

    private static ToolInput Share(string key, string label) => new(key, label, ToolInputKinds.Number, 0m, 100m);

    private static ToolSpec T(string code, string title, string summary, string[] permissions, string[] personas, string[] pages, ToolInput[] inputs, int minProperties = 0, int maxProperties = 0, string[]? choices = null, IReadOnlyList<string>[]? anyOf = null)
        => new(code, title, summary, permissions, personas, pages, inputs, minProperties, maxProperties, choices, anyOf);

    public static readonly IReadOnlyList<ToolSpec> All =
    [
        T("pace-target", "Beds to target", "Beds still to lease and the weekly rate it takes, against recent weeks and last year.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "REGIONAL_MANAGER", "EXECUTIVE", "COO"],
            ["performance", "property", "analysis"],
            [new("targetBeds", "Target beds", ToolInputKinds.Integer, 0m, MaxCount, "Starts at the term's target.")]),
        T("net-rent", "Rent and concession", "Net monthly rent for an offer, and the extra beds that pay for the concession.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER"],
            ["performance", "property"],
            [
                new("monthlyRent", "Monthly rent offered", ToolInputKinds.Number, 1m, MaxCount, "Starts at the average for this scope."),
                new("concession", "One-off concession per bed", ToolInputKinds.Number, 0m, MaxCount),
                new("termMonths", "Months in the lease", ToolInputKinds.Integer, 1m, 24m),
                new("offerBeds", "Beds given the concession", ToolInputKinds.Integer, 1m, MaxCount),
            ]),
        T("funnel-back", "Funnel back-solver", "Applications and prospects needed for a number of further leases.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "MARKETING", "PROPERTY_MANAGER", "ANALYST"],
            ["performance", "property", "marketing"],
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
            ["performance"],
            [], 2, 4),
        T("noi-sense", "NOI sensitivity", "Move revenue and controllable expense and see income, margin and the gap to budget.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER"],
            ["finance", "finance-property", "asset"],
            [
                new("revenuePercent", "Revenue change (%)", ToolInputKinds.Range, -20m, 20m),
                new("expensePercent", "Controllable expense change (%)", ToolInputKinds.Range, -20m, 20m),
            ]),
        T("dscr", "Covenant headroom", "How far income can fall before debt service coverage reaches the covenant.",
            [PermissionCodes.FinanceRead],
            ["ASSET_MANAGER", "FINANCE"],
            ["asset"],
            [new("covenant", "Covenant (times)", ToolInputKinds.Number, 1m, 3m, "Starts at a stand-in value, not a loan term.")]),
        T("value", "Value at a cap rate", "What a change in income does to value at a cap rate.",
            [PermissionCodes.FinanceRead],
            ["ASSET_MANAGER"],
            ["asset"],
            [
                new("noiChangePercent", "Change in NOI (%)", ToolInputKinds.Number, -50m, 50m),
                new("capRatePercent", "Cap rate (%)", ToolInputKinds.Number, 1m, 20m, "Starts at the rate implied by the last valuation."),
            ]),
        T("variance-note", "Variance commentary", "A draft of what moved against budget, for you to edit.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "PROCUREMENT"],
            ["finance", "finance-property", "procurement"],
            [new("accounts", "Accounts to include", ToolInputKinds.Integer, 1m, 10m)]),
        T("close-check", "Close check", "Open months and unmapped accounts that keep results provisional.",
            [PermissionCodes.FinanceRead],
            ["FINANCE"],
            ["finance", "finance-property"],
            []),
        T("collect", "Collections what-if", "Collect a share of each age of debt and see what is left.",
            [PermissionCodes.FinanceRead],
            ["FINANCE"],
            ["finance", "finance-property"],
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
            ["facilities"],
            [new("perWeek", "Work orders completed a week", ToolInputKinds.Number, 0m, MaxCount, "Starts at the recent rate.")]),
        T("turns", "Turn capacity", "How many late and due unit turns your crews can finish.",
            [PermissionCodes.OperationsRead],
            ["FACILITIES", "PROPERTY_MANAGER", "COO"],
            ["facilities", "property"],
            [
                new("crews", "Crews", ToolInputKinds.Integer, 1m, 500m),
                new("daysPerTurn", "Days a turn takes", ToolInputKinds.Number, 0.5m, 90m, "Starts at the average of finished turns."),
            ]),
        T("vendor-sheet", "Vendor review sheet", "One vendor's spend and on-time work, for the meeting with them.",
            [PermissionCodes.FinanceRead],
            ["PROCUREMENT"],
            ["procurement"],
            [], choices: ["vendor"]),
        T("headroom", "Budget headroom", "What a project has left, and what a change order would do.",
            [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead],
            ["DEVELOPMENT", "ASSET_MANAGER"],
            ["development", "asset"],
            [new("changeAmount", "Change order amount", ToolInputKinds.Number, -MaxAmount, MaxAmount, "A saving is a minus figure.")], choices: ["project"]),
        T("gate-check", "Gate readiness", "What a project's next stage gate still needs.",
            [PermissionCodes.FinanceRead, PermissionCodes.OperationsRead],
            ["DEVELOPMENT"],
            ["development"],
            [], choices: ["project"]),
        T("visit", "Property visit sheet", "One property's figures, exceptions and actions on one sheet.",
            [PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.OperationsRead],
            ["REGIONAL_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER"],
            ["property", "performance"],
            [], choices: ["property"]),
        T("channel-shift", "Move marketing budget", "Move spend between channels at their past cost per lease.",
            [PermissionCodes.LeasingRead],
            ["MARKETING"],
            ["marketing"],
            [new("amount", "Amount to move", ToolInputKinds.Number, 0m, MaxAmount)], choices: ["from", "to"]),
        T("deadlines", "Deadline radar", "What is overdue or coming due, and what lacks evidence.",
            [],
            ["UNIVERSITY_PARTNERSHIP", "LEGAL_RISK", "DEVELOPMENT"],
            ["partnerships", "legal", "development"],
            [], choices: ["window"], anyOf: [PartnershipSource, LegalSource, ProjectSource]),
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
            ["data-health"],
            [], choices: ["dataset"]),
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
            if (spec.Choices?.Contains(key) != true) return ("choices", $"The tool has no choice '{key}'.");
            if (string.IsNullOrWhiteSpace(value) || value.Length > MaxChoiceLength) return ("choices", "A choice is not one of the options.");
        }
        foreach (var (key, value) in inputs)
        {
            var input = spec.Inputs.FirstOrDefault(i => i.Key == key);
            if (input is null) return ("inputs", $"The tool has no input '{key}'.");
            if (value < input.Min || value > input.Max) return (key, $"{input.Label} must be between {input.Min} and {input.Max}.");
            if (input.Kind == ToolInputKinds.Integer && value != decimal.Truncate(value)) return (key, $"{input.Label} must be a whole number.");
        }
        if (spec.MaxProperties == 0) return propertyIds.Count == 0 ? null : ("propertyIds", "This tool works on the page's scope and takes no property list.");
        if (propertyIds.Count < spec.MinProperties || propertyIds.Count > spec.MaxProperties || propertyIds.Distinct().Count() != propertyIds.Count)
            return ("propertyIds", $"Choose {spec.MinProperties} to {spec.MaxProperties} different properties.");
        return null;
    }
}
