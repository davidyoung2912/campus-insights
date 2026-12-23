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
        _ => null,
    };
}
