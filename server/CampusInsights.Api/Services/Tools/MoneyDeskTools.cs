using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The money, building, people and risk review tools (TE3). Each reads its review's own records, with the same property check as the review.</summary>
public sealed partial class ToolService
{
    private Task<ToolRun>? MoneyDeskTool(string code, long userKey, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs,
        IReadOnlyDictionary<string, string> choices, CancellationToken ct) => code switch
    {
        "lease-bridge" => DeskAsync(userKey, scope, async r => ToolCalculators.LeaseBridge((await reviews.AssuranceAsync(r, ct)).Leases, await NamesAsync(r, ct), choices), ct),
        "writeoff-compare" => DeskAsync(userKey, scope, async r => ToolCalculators.WriteOffCompare((await reviews.AssuranceAsync(r, ct)).Leases, await NamesAsync(r, ct), choices), ct),
        "cover-message" => DeskAsync(userKey, scope, async r => ToolCalculators.CoverMessage((await reviews.AssuranceAsync(r, ct)).Leases, await NamesAsync(r, ct)), ct),
        "aid-instalments" => DeskAsync(userKey, scope, async r => ToolCalculators.AidInstalments((await reviews.PaymentsAsync(r, ct)).Unpaid, r.AsOf, await NamesAsync(r, ct), inputs, choices), ct),
        "autopay-effect" => DeskAsync(userKey, scope, async r => ToolCalculators.AutopayEffect((await reviews.PaymentsAsync(r, ct)).Mix, await NamesAsync(r, ct), inputs), ct),
        "method-cost" => DeskAsync(userKey, scope, async r => ToolCalculators.MethodCost((await reviews.PaymentsAsync(r, ct)).Mix), ct),
        "unbilled-addons" => DeskAsync(userKey, scope, async r => ToolCalculators.UnbilledAddOns(await reviews.AddOnsAsync(r, ct), r.AsOf), ct),
        "waiting-stock" => DeskAsync(userKey, scope, async r => ToolCalculators.WaitingStock((await reviews.AddOnsAsync(r, ct)).Stock, await NamesAsync(r, ct)), ct),
        "purchase-approval" => DeskAsync(userKey, scope, _ => Task.FromResult(ToolCalculators.PurchaseApproval(inputs)), ct),
        "duplicate-invoice" => DeskAsync(userKey, scope, async r => ToolCalculators.DuplicateInvoice((await reviews.ContractsAsync(r, ct)).Invoices, await NamesAsync(r, ct), choices), ct),
        "budget-after" => DeskAsync(userKey, scope, async r => ToolCalculators.BudgetAfter((await reviews.ContractsAsync(r, ct)).Spend, inputs, choices), ct),
        "value-per-bed" => DeskAsync(userKey, scope, async r =>
        {
            // The median needs every property the person may see, not only the page's one.
            var all = r with { PropertyId = null };
            return ToolCalculators.ValuePerBed((await reviews.ContractsAsync(all, ct)).Contracts, await reviews.PropertiesAsync(all, ct), await NamesAsync(all, ct), choices);
        }, ct),
        "payback-ranking" => DeskAsync(userKey, scope, async r => ToolCalculators.PaybackRanking(await reviews.RecordsAsync(r, "capital", ct)), ct),
        "contingency-burn" => DeskAsync(userKey, scope, async r => ToolCalculators.ContingencyBurn((await reviews.CapitalAsync(r, ct)).Projects, await reviews.RecordsAsync(r, "capital", ct)), ct),
        "loan-ladder" => DeskAsync(userKey, scope, async r => ToolCalculators.LoanLadder((await reviews.CapitalAsync(r, ct)).Loans, r.AsOf), ct),
        "budget-trial" => DeskAsync(userKey, scope, async r => ToolCalculators.BudgetTrial((await reviews.CloseAsync(r, ct)).BaseYear, inputs), ct),
        "variance-per-bed" => DeskAsync(userKey, scope, async r => ToolCalculators.VariancePerBed((await reviews.CloseAsync(r, ct)).Variances, await reviews.PropertiesAsync(r, ct)), ct),
        "accrual-gap" => DeskAsync(userKey, scope, async r => ToolCalculators.AccrualGap((await reviews.TaxAsync(r, ct)).Assessments, await reviews.RecordsAsync(r, "tax", ct), await reviews.PropertiesAsync(r, ct)), ct),
        "appeal-history" => DeskAsync(userKey, scope, async r => ToolCalculators.AppealHistory((await reviews.TaxAsync(r, ct)).Assessments, r.AsOf, await NamesAsync(r, ct), choices), ct),
        "filing-countdown" => DeskAsync(userKey, scope, async r => ToolCalculators.FilingCountdown((await reviews.TaxAsync(r, ct)).Assessments, r.AsOf, await NamesAsync(r, ct)), ct),
        "transfer-finder" => DeskAsync(userKey, scope, async r => ToolCalculators.TransferFinder(await reviews.CashAsync(r, ct), await NamesAsync(r, ct)), ct),
        "draw-room" => DeskAsync(userKey, scope, async r => ToolCalculators.DrawRoom((await reviews.CashAsync(r, ct)).Reserves, await NamesAsync(r, ct)), ct),
        "rate-rise" => DeskAsync(userKey, scope, async r => ToolCalculators.RateRise((await reviews.CashAsync(r, ct)).Hedges, await NamesAsync(r, ct), inputs), ct),
        "deal-comps" => DeskAsync(userKey, scope, async r => ToolCalculators.DealComps(await reviews.DealsAsync(r, ct), choices), ct),
        "diligence-ready" => DeskAsync(userKey, scope, async r => ToolCalculators.DiligenceReady(await reviews.DealsAsync(r, ct), r.AsOf), ct),
        "notice-stake" => DeskAsync(userKey, scope, async r => ToolCalculators.NoticeStake(await reviews.AgreementsAsync(r, ct), r.AsOf, await NamesAsync(r, ct)), ct),
        "pass-margin" => DeskAsync(userKey, scope, async r => ToolCalculators.PassMargin(await reviews.AgreementsAsync(r, ct), await NamesAsync(r, ct)), ct),
        "punch-burn" => DeskAsync(userKey, scope, async r => ToolCalculators.PunchBurn(await reviews.OpeningsAsync(r, ct), r.AsOf), ct),
        "critical-float" => DeskAsync(userKey, scope, async r => ToolCalculators.CriticalFloat((await reviews.OpeningsAsync(r, ct)).Items), ct),
        "fallback-cost" => DeskAsync(userKey, scope, async r => ToolCalculators.FallbackCost(await reviews.OpeningsAsync(r, ct), inputs), ct),
        "order-transfer" => DeskAsync(userKey, scope, async r =>
        {
            // A transfer may come from any property the person may see, so all are read.
            var all = r with { PropertyId = null };
            var page = r.PropertyId is { } id ? (await reviews.PropertiesAsync(all, ct)).FirstOrDefault(p => p.PropertyId == id)?.PropertyCode : null;
            return ToolCalculators.OrderTransfer((await reviews.SupplyChainAsync(all, ct)).Stock, page, await NamesAsync(all, ct), inputs, choices);
        }, ct),
        "kit-shortfall" => DeskAsync(userKey, scope, async r => ToolCalculators.KitShortfall((await reviews.SupplyChainAsync(r, ct)).Kits, r.AsOf), ct),
        "warranty-sheet" => DeskAsync(userKey, scope, async r => ToolCalculators.WarrantySheet((await reviews.SupplyChainAsync(r, ct)).Warranties, r.AsOf, await NamesAsync(r, ct)), ct),
        "bulk-saving" => DeskAsync(userKey, scope, async r => ToolCalculators.BulkSaving(await reviews.SupplyChainAsync(r, ct), r.AsOf), ct),
        _ => null,
    };
}
