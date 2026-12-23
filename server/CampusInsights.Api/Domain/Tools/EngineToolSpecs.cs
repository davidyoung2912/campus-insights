using CampusInsights.Api.Auth;
using static CampusInsights.Api.Domain.ToolCatalog;

namespace CampusInsights.Api.Domain;

/// <summary>The tools for the engine pages and findings: automations, predictions, the season, the value record and a Mycroft finding (docs/tool-expansion-plan.md, TE6).</summary>
internal static class EngineToolSpecs
{
    public static readonly IReadOnlyList<ToolSpec> All =
    [
        T("auto-threshold", "Threshold finder", "How often a watch would have fired at limits around its own.",
            [PermissionCodes.AutomationManage],
            ["COO", "REGIONAL_MANAGER", "DATA_ADMIN"],
            ["automations"],
            [], choices: ["automation"]),
        T("auto-trigger", "Trigger check", "What a listed trigger found lately, before anything is composed.",
            [PermissionCodes.AutomationManage],
            ["COO", "REGIONAL_MANAGER", "DATA_ADMIN"],
            ["automations"],
            [], choices: ["trigger"]),
        T("prediction-range", "Range from the miss record", "A prediction with its typical miss on each side.",
            [PermissionCodes.PortfolioRead],
            ["EXECUTIVE", "COO", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER", "ANALYST"],
            ["predictions"],
            [], choices: ["prediction", "subject"]),
        T("season-gap", "Seeded against simulated", "Each property's choices beside the leases they are set against.",
            [PermissionCodes.SeasonPlay],
            ["EXECUTIVE", "COO", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "LEASING_MANAGER", "ASSET_MANAGER"],
            ["season"],
            []),
        T("season-cost", "Cost of chosen levers", "What the choices have cost so far, by property.",
            [PermissionCodes.SeasonPlay],
            ["EXECUTIVE", "COO", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "LEASING_MANAGER", "ASSET_MANAGER"],
            ["season"],
            []),
        T("value-quarter", "Quarter summary", "One quarter's findings: measured, estimated and not known, kept apart.",
            [PermissionCodes.PortfolioRead],
            ["EXECUTIVE", "COO", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER", "ANALYST"],
            ["value"],
            [], choices: ["quarter"]),
        T("value-open", "Found but not acted on", "Findings still shown with no action recorded, largest first.",
            [PermissionCodes.PortfolioRead],
            ["EXECUTIVE", "COO", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "ASSET_MANAGER", "ANALYST"],
            ["value"],
            []),
        T("finding-distance", "Distance from threshold", "How far each piece of a finding's evidence is from its limit.",
            [PermissionCodes.MycroftRead],
            ["EXECUTIVE", "COO", "FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "LEASING_MANAGER", "ANALYST", "FACILITIES"],
            ["finding"],
            [], choices: ["finding"]),
        T("finding-days", "Days open and history", "How long a finding has been open and what has happened on it.",
            [PermissionCodes.MycroftRead],
            ["EXECUTIVE", "COO", "FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER", "PROPERTY_MANAGER", "LEASING_MANAGER", "ANALYST", "FACILITIES"],
            ["finding"],
            [], choices: ["finding"]),
    ];
}
