using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The tools over a review's own records.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? ReviewTool(string code, long userKey, IReadOnlySet<string> permissions, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "lead-plan" => DeskAsync(userKey, scope, async r => ToolCalculators.LeadFollowUp((await reviews.LeadsAsync(r, ct)).Waiting, r.AsOf, inputs), ct),
        "renewal-offer" => DeskAsync(userKey, scope, async r => ToolCalculators.RenewalOffer((await reviews.RenewalsAsync(r, ct)).Leases, inputs), ct),
        "billing-fix" => DeskAsync(userKey, scope, async r => ToolCalculators.BillingPutRight((await reviews.AssuranceAsync(r, ct)).Leases, inputs), ct),
        "screening-queue" => DeskAsync(userKey, scope, async r => ToolCalculators.ScreeningQueue((await reviews.ScreeningAsync(r, ct)).Checks, r.AsOf, inputs), ct),
        "relet-value" => DeskAsync(userKey, scope, async r => ToolCalculators.ReletValue((await reviews.ChangesAsync(r, ct)).Leases, inputs), ct),
        "bed-fill" => DeskAsync(userKey, scope, async r => ToolCalculators.BedFill(await reviews.AssignmentsAsync(r, ct), inputs), ct),
        "deposit-clock" => DeskAsync(userKey, scope, async r => ToolCalculators.DepositClock((await reviews.DepositsAsync(r, ct)).Deposits, r.AsOf, inputs), ct),
        "cash-outlook" => DeskAsync(userKey, scope, async r => ToolCalculators.CashOutlook(await reviews.PaymentsAsync(r, ct), r.AsOf, inputs), ct),
        "summer-block" => DeskAsync(userKey, scope, async r => ToolCalculators.SummerBlock((await reviews.ShortStaysAsync(r, ct)).Stays, r.AsOf, inputs), ct),
        "move-staffing" => DeskAsync(userKey, scope, async r => ToolCalculators.MoveWeekend((await reviews.MoveDaysAsync(r, ct)).Slots, r.AsOf, inputs), ct),
        "appeal-value" => DeskAsync(userKey, scope, async r => ToolCalculators.AppealValueCheck((await reviews.TaxAsync(r, ct)).Assessments, r.AsOf, inputs), ct),
        "cash-stress" => DeskAsync(userKey, scope, async r => ToolCalculators.CashStress((await reviews.CashAsync(r, ct)).Weeks, inputs), ct),
        "deal-price" => DeskAsync(userKey, scope, async r => ToolCalculators.DealPrice(Chosen((await reviews.DealsAsync(r, ct)).Deals, choices, "deal", d => d.DealCode), inputs), ct),
        "fee-at-risk" => DeskAsync(userKey, scope, async r => ToolCalculators.FeeAtRisk((await reviews.AgreementsAsync(r, ct)).Fees, r.AsOf, inputs), ct),
        "storm-loss" => DeskAsync(userKey, scope, async r => ToolCalculators.StormLoss((await reviews.EmergenciesAsync(r, ct)).Plans, inputs), ct),
        "energy-penalty" => DeskAsync(userKey, scope, async r => ToolCalculators.EnergyPenalty((await reviews.EnergyAsync(r, ct)).Years, inputs), ct),
        "licence-runway" => DeskAsync(userKey, scope, async r => ToolCalculators.LicenceRunway(await reviews.LicencesAsync(r, ct), r.AsOf, inputs), ct),
        "replace-budget" => DeskAsync(userKey, scope, async r => ToolCalculators.ReplaceBudget((await reviews.ConditionAsync(r, ct)).Units, r.AsOf, inputs), ct),
        "opening-slip" => DeskAsync(userKey, scope, async r => ToolCalculators.OpeningSlip(await reviews.OpeningsAsync(r, ct), inputs), ct),
        "reorder-point" => DeskAsync(userKey, scope, _ => Task.FromResult(ToolCalculators.ReorderPoint(inputs)), ct),
        "monthly-cost" => DeskAsync(userKey, scope, _ => Task.FromResult(ToolCalculators.MonthlyCost(inputs)), ct),
        "penalty-exposure" => DeskAsync(userKey, scope, async r => ToolCalculators.PenaltyExposure(
            ToolCatalog.DepositSource.All(permissions.Contains) ? await reviews.DepositsAsync(r, ct) : null,
            ToolCatalog.EnergySource.All(permissions.Contains) ? await reviews.EnergyAsync(r, ct) : null,
            ToolCatalog.LicenceSource.All(permissions.Contains) ? await reviews.LicencesAsync(r, ct) : null, r.AsOf), ct),
        _ => null,
    };
}
