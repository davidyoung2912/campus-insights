using CampusInsights.Api.Auth;
using static CampusInsights.Api.Domain.ToolCatalog;

namespace CampusInsights.Api.Domain;

/// <summary>The tools about the record or property in view (docs/tool-expansion-plan.md, TE1).</summary>
internal static class RecordToolSpecs
{
    public static readonly IReadOnlyList<ToolSpec> All =
    [
        T("open-items", "Open items here", "Open exceptions, actions and findings for the property or record in view.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "COO", "EXECUTIVE", "LEASING_MANAGER", "ASSET_MANAGER", "ANALYST"],
            ["property", "record"],
            [], choices: ["record", "kind", "property"]),
        T("who-to-ask", "Who do I ask", "Who answers for each duty at the property or record, and the backup.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "COO", "EXECUTIVE", "LEASING_MANAGER", "ASSET_MANAGER", "ANALYST"],
            ["property", "record", "work-exception"],
            [], choices: ["record", "kind", "property"]),
        T("record-clock", "This record's clock", "Age, due date, days left or late and what blocks an action, exception or case.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "COO", "EXECUTIVE", "LEASING_MANAGER", "ASSET_MANAGER", "ANALYST"],
            ["work-action", "work-exception", "work-case"],
            [], choices: ["action", "exception", "case"]),
        T("record-brief", "Record brief", "The facts, who answers and the open items for a property or record, as text.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "COO", "EXECUTIVE", "LEASING_MANAGER", "ASSET_MANAGER", "ANALYST"],
            ["property", "record"],
            [], choices: ["record", "kind", "property"]),
    ];
}
