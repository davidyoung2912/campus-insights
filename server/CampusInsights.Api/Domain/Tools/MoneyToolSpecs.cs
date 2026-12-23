using CampusInsights.Api.Auth;
using CampusInsights.Api.Metrics;
using static CampusInsights.Api.Domain.ToolCatalog;

namespace CampusInsights.Api.Domain;

/// <summary>The review tools for money, buildings, people and risk (docs/tool-expansion-plan.md, TE3).</summary>
internal static class MoneyToolSpecs
{
    private const string Row = "reviewRow";

    public static readonly IReadOnlyList<ToolSpec> All =
    [
        T("lease-bridge", "Lease bridge", "One lease from contracted rent to what was billed.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER"],
            ["review-assurance"],
            [], choices: [Row]),
        T("writeoff-compare", "Back-bill or write off", "What each choice brings in or gives up for one lease.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER"],
            ["review-assurance"],
            [], choices: [Row]),
        T("cover-message", "Missing cover message", "Leases without liability cover by property, with a reminder to copy.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER", "REGIONAL_MANAGER"],
            ["review-assurance"],
            []),
        T("aid-instalments", "Instalments around the aid date", "Unpaid rent split into instalments from the next aid day.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER"],
            ["review-payments"],
            [new("instalments", "Instalments", ToolInputKinds.Integer, 1m, 12m, "A starting value.")], choices: [Row]),
        T("autopay-effect", "Autopay target effect", "How many more payments on autopay reach a target.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER"],
            ["review-payments"],
            [new("targetPercent", "Autopay target (%)", ToolInputKinds.Number, 0m, 100m, "Starts at the review's target.")]),
        T("method-cost", "Processing cost by method", "What each way of paying costs for the money it brings in.",
            [PermissionCodes.FinanceRead],
            ["FINANCE", "ASSET_MANAGER"],
            ["review-payments"],
            []),
        T("unbilled-addons", "Money waiting to be billed", "Add-ons in use and not billed, at the listed price.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "ASSET_MANAGER"],
            ["review-addons"],
            []),
        T("waiting-stock", "Waiting list against stock", "Who is waiting and how much is free to give them.",
            [PermissionCodes.PortfolioRead],
            ["PROPERTY_MANAGER", "REGIONAL_MANAGER", "ASSET_MANAGER"],
            ["review-addons"],
            []),
        T("purchase-approval", "Who approves this purchase", "The approvals a purchase of this size needs.",
            [PermissionCodes.FinanceRead],
            ["PROCUREMENT"],
            ["review-contracts"],
            [new("amount", "Amount", ToolInputKinds.Number, 1m, 250000m)]),
        T("duplicate-invoice", "Duplicate invoice check", "Other invoices from the same vendor that look alike.",
            [PermissionCodes.FinanceRead],
            ["PROCUREMENT"],
            ["review-contracts"],
            [], choices: [Row]),
        T("budget-after", "Budget after a purchase", "A category's budget once a purchase is added.",
            [PermissionCodes.FinanceRead],
            ["PROCUREMENT"],
            ["review-contracts"],
            [new("amount", "Purchase amount", ToolInputKinds.Number, 0m, 250000m)], choices: ["category"]),
        T("value-per-bed", "Value per bed against median", "A contract's yearly value a bed beside others of its kind.",
            [PermissionCodes.FinanceRead],
            ["PROCUREMENT"],
            ["review-contracts"],
            [], choices: [Row]),
    ];
}
