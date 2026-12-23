using CampusInsights.Api.Auth;
using static CampusInsights.Api.Domain.ToolCatalog;

namespace CampusInsights.Api.Domain;

/// <summary>The review tools for leasing, residents and the market (docs/tool-expansion-plan.md, TE2).</summary>
internal static class ReviewToolSpecs
{
    /// <summary>The choice the drawer fills from the row selected on the review.</summary>
    private const string Row = "reviewRow";

    public static readonly IReadOnlyList<ToolSpec> All =
    [
        T("where-first", "Where to look first", "Records waiting or past their date, review by review.",
            [PermissionCodes.PortfolioRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "REGIONAL_MANAGER", "COO"],
            ["reviews"],
            []),
        T("review-queue", "My review queue", "The records that are yours or waiting for approval.",
            [PermissionCodes.PortfolioRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER", "REGIONAL_MANAGER", "COO"],
            ["reviews"],
            []),
        T("reply-cover", "Reply cover by hour", "When inquiries arrive, against the hours somebody replies.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-leads"],
            [new("fromHour", "Cover from (hour)", ToolInputKinds.Integer, 0m, 23m), new("toHour", "Cover to (hour)", ToolInputKinds.Integer, 1m, 24m)]),
        T("lost-reasons", "Lost-lead reasons", "Why leads are lost, with a follow-up question to copy.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-leads"],
            []),
        T("signed-per-100", "Signed per 100 inquiries", "Each property's leases per 100 inquiries, against the whole scope.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-leads"],
            []),
        T("offer-breakeven", "Offer break-even", "What an offer is worth and how long an empty bed would cancel it.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-renewals"],
            [new("upliftPercent", "Uplift (%)", ToolInputKinds.Number, -10m, 20m, "Starts at the offer rule.")], choices: [Row]),
        T("offer-ladder", "Offer deadline ladder", "Unanswered offers by how soon they are due.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-renewals"],
            []),
        T("acceptance-needed", "Acceptance needed", "The share of open beds that must accept to reach a target.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-renewals"],
            [new("targetPercent", "Renewal target, share of expiring beds (%)", ToolInputKinds.Number, 0m, 100m, "A starting value.")]),
        T("stay-quote", "Quote builder", "Nights, value and quote text for a summer enquiry.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-shortstays"],
            [], choices: [Row]),
        T("stay-overlap", "Turn overlap", "Held stays that run into the August turn.",
            [PermissionCodes.LeasingRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-shortstays"],
            []),
        T("slowest-check", "Slowest check", "Days each kind of screening check takes, and what is open.",
            [PermissionCodes.ScreeningRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-screening"],
            []),
        T("document-request", "Document request wording", "A request for what an application is still missing.",
            [PermissionCodes.ScreeningRead],
            ["LEASING_MANAGER", "PROPERTY_MANAGER"],
            ["review-screening"],
            [], choices: [Row]),
    ];
}
