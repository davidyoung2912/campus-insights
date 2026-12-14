using CampusInsights.Api.Auth;

namespace CampusInsights.Api.Domain;

/// <summary>One thing a persona may do from its workspace, and the permission that decides it. The server still enforces the permission on the endpoint; this only tells the client what to offer.</summary>
public sealed record PermittedAction(string Code, string RequiredPermission);

/// <param name="Version">Bumped whenever this persona's entry changes, so a client can tell the configuration moved.</param>
/// <param name="HomeDashboard">The composite dashboard the Home tab shows (<c>executive</c>, <c>operations</c>, <c>finance</c> and so on), or null for the plain Home.</param>
/// <param name="Tabs">Tab keys in order. A tab whose permission the person lacks is still dropped.</param>
/// <param name="Widgets">The widget keys Home draws, in order. The dashboard payload carries them; this is the configured set.</param>
/// <param name="DefaultFilters">Starting values for the context bar (<c>comparison</c> is the only one the client reads today).</param>
public sealed record WorkspaceConfig(string PersonaCode, int Version, string Title, string HomeRoute, string? HomeDashboard, IReadOnlyList<string> Tabs, IReadOnlyList<string> Widgets,
    IReadOnlyDictionary<string, string> DefaultFilters, IReadOnlyList<PermittedAction> Actions);

/// <summary>
/// Server-controlled, versioned workspace configuration per persona (E11-S01). Framework-free, so it is unit tested. Adding a persona dashboard is an entry here plus a dashboard
/// payload; the client reads the configuration and draws what it names. A persona with no entry gets <see cref="Default"/>, which is the Phase 7 tab set and the plain Home.
/// </summary>
public static class WorkspaceCatalog
{
    /// <summary>The master list of tabs. Each persona's entry picks from it; the permission is the same one the tab's screens need.</summary>
    private static readonly IReadOnlyDictionary<string, (string Label, string Route, string Icon, string? Permission)> Tabs = new Dictionary<string, (string, string, string, string?)>
    {
        ["home"] = ("Home", "/", "home", null),
        ["performance"] = ("Performance", "/performance", "chart", PermissionCodes.PortfolioRead),
        ["work"] = ("Work", "/work", "tasks", PermissionCodes.ActionsWrite),
        ["analysis"] = ("Analysis", "/analysis", "explore", PermissionCodes.PortfolioRead),
        ["finance"] = ("Finance", "/finance", "finance", PermissionCodes.FinanceRead),
        ["asset"] = ("Assets", "/asset", "asset", PermissionCodes.FinanceRead),
        ["facilities"] = ("Facilities", "/facilities", "facilities", PermissionCodes.OperationsRead),
        ["marketing"] = ("Marketing", "/marketing", "marketing", PermissionCodes.LeasingRead),
        ["procurement"] = ("Procurement", "/procurement", "procurement", PermissionCodes.FinanceRead),
        ["partnerships"] = ("Partners", "/partnerships", "partnerships", PermissionCodes.PartnerRead),
        ["development"] = ("Projects", "/development", "development", PermissionCodes.FinanceRead),
        ["investor"] = ("Ownership", "/investor", "investor", PermissionCodes.InvestorRead),
        ["legal"] = ("Legal", "/legal", "legal", PermissionCodes.LegalRead),
        ["mycroft"] = ("Mycroft", "/mycroft", "mycroft", PermissionCodes.AdminData),
        ["winston"] = ("Winston", "/winston", "winston", PermissionCodes.AdminData),
        ["me"] = ("Me", "/me", "user", null),
    };

    private static readonly string[] AllTabs = ["home", "performance", "work", "analysis", "me"];

    private static readonly IReadOnlyDictionary<string, string> PriorYear = new Dictionary<string, string> { ["comparison"] = "PRIOR_YEAR" };

    private static readonly PermittedAction[] WorkActions =
    [
        new("action.create", PermissionCodes.ActionsWrite), new("action.update", PermissionCodes.ActionsWrite), new("exception.update", PermissionCodes.ActionsWrite),
        new("report.export", PermissionCodes.ReportsExport),
    ];

    public static readonly WorkspaceConfig Executive = new("EXECUTIVE", 1, "Executive cockpit", "/", "executive", AllTabs,
        ["executive-kpis", "executive-briefing", "portfolio-scorecard", "material-movements", "occupancy-trend", "exception-queue"], PriorYear, WorkActions);

    public static readonly WorkspaceConfig Coo = new("COO", 2, "Operations cockpit", "/", "operations", ["home", "performance", "facilities", "work", "analysis", "me"],
        ["operations-kpis", "operations-briefing", "properties-needing-attention", "property-comparison", "occupancy-trend", "exception-queue", "action-queue"], PriorYear, WorkActions);

    /// <summary>The finance persona (P03): the finance briefing as Home, the full Finance workspace as its own tab. Performance and Analysis are leasing and occupancy screens a finance role has no permission for, so they are not offered.</summary>
    public static readonly WorkspaceConfig Finance = new("FINANCE", 1, "Finance workspace", "/", "finance", ["home", "finance", "work", "me"],
        ["finance-kpis", "finance-basis", "finance-trend", "property-noi-ranking"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The asset manager (P04): NOI against budget and the asset watchlist as Home and as its own tab, beside the leasing Performance tab. Scope is the manager's regions and properties.</summary>
    public static readonly WorkspaceConfig Asset = new("ASSET_MANAGER", 1, "Asset management workspace", "/", "asset", ["home", "asset", "performance", "work", "me"],
        ["asset-kpis", "asset-basis", "asset-trend", "asset-watchlist"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The facilities persona (P11): the facilities briefing as Home (work-order backlog and SLA, turns, availability exposure) and the same page as its own tab. Facilities roles have no leasing permission, so no Performance or Analysis tab.</summary>
    public static readonly WorkspaceConfig Facilities = new("FACILITIES", 1, "Facilities workspace", "/", "facilities", ["home", "facilities", "work", "me"],
        ["facilities-kpis", "facilities-basis", "backlog-by-age", "priority-sla", "properties-by-backlog"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The marketing persona (P09): channel spend and cost per lead, application and lease as Home, and the same page as its own tab, beside the leasing Performance tab.</summary>
    public static readonly WorkspaceConfig Marketing = new("MARKETING", 1, "Marketing workspace", "/", "marketing", ["home", "marketing", "performance", "me"],
        ["marketing-kpis", "marketing-basis", "channels-by-cost", "marketing-channels"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The procurement persona (P12): vendor spend concentration and SLA, utility cost and controllable expense variance as Home and as its own tab. The role holds no leasing permission, so no Performance tab.</summary>
    public static readonly WorkspaceConfig Procurement = new("PROCUREMENT", 1, "Procurement workspace", "/", "procurement", ["home", "procurement", "work", "me"],
        ["procurement-kpis", "procurement-basis", "vendor-spend", "property-expenses"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The development persona (P13): capital project cost and schedule as Home and as its own tab. The projects are reached only through the persona's PROJECT scope grants.</summary>
    public static readonly WorkspaceConfig Development = new("DEVELOPMENT", 1, "Development workspace", "/", "development", ["home", "development", "work", "me"],
        ["development-kpis", "development-basis", "capital-projects", "critical-milestones"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The university partnership persona (P10): obligation completion and what is overdue as Home and as its own tab. Agreements are reached only through the persona's PARTNERSHIP grants.</summary>
    public static readonly WorkspaceConfig Partnership = new("UNIVERSITY_PARTNERSHIP", 1, "Partnerships workspace", "/", "partnerships", ["home", "partnerships", "work", "me"],
        ["partnership-kpis", "partnership-basis", "partnership-agreements", "open-obligations"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The investor and ownership reporting persona (P14): capital contributed and distributions as Home and as its own tab. Vehicles are reached only through the persona's OWNERSHIP_VEHICLE grants.</summary>
    public static readonly WorkspaceConfig InvestorReporting = new("INVESTOR_REPORTING", 1, "Ownership reporting workspace", "/", "investor", ["home", "investor", "me"],
        ["investor-kpis", "investor-basis", "ownership-vehicles"], new Dictionary<string, string>(), WorkActions);

    /// <summary>The legal, risk and compliance persona (P16): the obligation register as Home and as its own tab, with the ownership view beside it. Vehicles come only from OWNERSHIP_VEHICLE grants.</summary>
    public static readonly WorkspaceConfig LegalRisk = new("LEGAL_RISK", 1, "Legal and risk workspace", "/", "legal", ["home", "legal", "investor", "me"],
        ["legal-kpis", "legal-basis", "legal-vehicles", "legal-open-obligations"], new Dictionary<string, string>(), WorkActions);

    // The last five roles to get a cockpit (Phase 26 H3). The first four reuse the leasing, regional and property payloads, whose headline cards the client draws as the "-kpis" widget.
    public static readonly WorkspaceConfig RegionalManager = new("REGIONAL_MANAGER", 1, "Regional cockpit", "/", "regional", AllTabs,
        ["regional-kpis", "pace-ranking", "property-comparison", "occupancy-trend"], PriorYear, WorkActions);

    /// <summary>The property payload needs a property: Home uses the context bar's, or the first in scope with a picker.</summary>
    public static readonly WorkspaceConfig PropertyManager = new("PROPERTY_MANAGER", 1, "Property cockpit", "/", "property", AllTabs,
        ["property-kpis", "pace-curve", "occupancy-trend", "funnel", "inventory"], PriorYear, WorkActions);

    public static readonly WorkspaceConfig LeasingManager = new("LEASING_MANAGER", 1, "Leasing cockpit", "/", "leasing", AllTabs,
        ["leasing-kpis", "pace-curve", "pace-ranking", "funnel", "stage-aging"], PriorYear, WorkActions);

    public static readonly WorkspaceConfig Analyst = new("ANALYST", 1, "Analyst workspace", "/", "leasing", AllTabs,
        ["leasing-kpis", "pace-curve", "funnel", "occupancy-trend", "pace-ranking"], PriorYear, WorkActions);

    /// <summary>The data administrator also gets the Mycroft tab (M2: capture, sources and workers; M4: activity and the Simulator) and the Winston tab (M4: how Winston is set up). Version 3.</summary>
    private static readonly string[] DataAdminTabs = ["home", "performance", "work", "analysis", "mycroft", "winston", "me"];

    public static readonly WorkspaceConfig DataAdmin = new("DATA_ADMIN", 3, "Platform workspace", "/", "platform", DataAdminTabs,
        ["platform-basis", "platform-datasets", "platform-quality", "platform-access"], new Dictionary<string, string>(), WorkActions);

    public static readonly WorkspaceConfig Default = new("DEFAULT", 1, "Campus Insights", "/", null, AllTabs, [], new Dictionary<string, string>(), WorkActions);

    private static readonly IReadOnlyList<WorkspaceConfig> Configured = [Executive, Coo, Finance, Asset, Facilities, Marketing, Procurement, Development, Partnership, InvestorReporting, LegalRisk, RegionalManager, PropertyManager, LeasingManager, Analyst, DataAdmin];

    /// <summary>The entry for a persona code, or <see cref="Default"/> when it has none.</summary>
    public static WorkspaceConfig For(string? personaCode) =>
        Configured.FirstOrDefault(c => string.Equals(c.PersonaCode, personaCode, StringComparison.OrdinalIgnoreCase)) ?? Default;

    /// <summary>The configured tabs the person has permission for, in the configured order. Every persona keeps Home and Me.</summary>
    public static IReadOnlyList<NavigationItemSpec> NavigationFor(WorkspaceConfig config, IReadOnlySet<string> permissions) =>
        config.Tabs.Where(Tabs.ContainsKey)
            .Select(k => (Key: k, Tab: Tabs[k]))
            .Where(t => t.Tab.Permission is null || permissions.Contains(t.Tab.Permission))
            .Select(t => new NavigationItemSpec(t.Key, t.Tab.Label, t.Tab.Route, t.Tab.Icon, t.Tab.Permission))
            .ToList();

    /// <summary>The configured actions the person has permission for.</summary>
    public static IReadOnlyList<string> ActionsFor(WorkspaceConfig config, IReadOnlySet<string> permissions) =>
        config.Actions.Where(a => permissions.Contains(a.RequiredPermission)).Select(a => a.Code).ToList();

    /// <summary>Whether the home dashboard can be opened with these permissions: the same ones its endpoint requires.</summary>
    public static bool CanOpenHome(WorkspaceConfig config, IReadOnlySet<string> permissions) => config.HomeDashboard switch
    {
        null => false,
        "finance" or "asset" => permissions.Contains(PermissionCodes.FinanceRead),
        "facilities" => permissions.Contains(PermissionCodes.OperationsRead),
        "marketing" => permissions.Contains(PermissionCodes.LeasingRead),
        "procurement" => permissions.Contains(PermissionCodes.FinanceRead),
        "partnerships" => permissions.Contains(PermissionCodes.PartnerRead),
        "investor" => permissions.Contains(PermissionCodes.InvestorRead),
        "legal" => permissions.Contains(PermissionCodes.LegalRead),
        "platform" => permissions.Contains(PermissionCodes.AdminData),
        "development" => permissions.Contains(PermissionCodes.FinanceRead) && permissions.Contains(PermissionCodes.OperationsRead),
        _ => permissions.Contains(PermissionCodes.PortfolioRead) && permissions.Contains(PermissionCodes.LeasingRead),
    };
}

public sealed record NavigationItemSpec(string Key, string Label, string Route, string Icon, string? Permission);
