using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The TE3 review tools' fixtures (docs/tool-fixtures.md).</summary>
public class MoneyToolTests
{
    private static readonly DateOnly AsOf = new(2026, 3, 20);
    private static readonly Dictionary<string, decimal> None = [];
    private static readonly Dictionary<string, string> NoChoice = [];

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static string Name(string code) => code;

    [Fact]
    public void A_lease_bridge_ends_at_what_was_billed()
    {
        var lease = new LeaseCheckRow { LeaseCode = "L", ScheduledRent = 3000m, ContractedConcession = 100m, BilledRent = 1900m, BilledConcession = 150m, NotBilled = 1000m, BilledShort = 100m };
        var bridge = ToolCalculators.LeaseBridge([lease], Name, NoChoice);
        Assert.Equal(2900m, Fact(bridge, "contracted"));
        Assert.Equal(1750m, Fact(bridge, "billed"));
        Assert.Equal(1750m, bridge.Table!.Rows.Take(4).Sum(r => r.Values[0]!.Value));
        Assert.Equal(1100m, Fact(ToolCalculators.WriteOffCompare([lease], Name, NoChoice), "writeoff"));
    }

    [Fact]
    public void Instalments_add_up_to_what_is_owed()
    {
        var unpaid = new[] { new UnpaidRentRow { LeaseCode = "L", PropertyCode = "A", Amount = 100m, NextAidDate = AsOf.AddDays(10) } };
        var r = ToolCalculators.AidInstalments(unpaid, AsOf, Name, None, NoChoice);
        Assert.Equal(33.33m, Fact(r, "part"));
        Assert.Equal(100m, r.Table!.Rows.Sum(x => x.Values[0]!.Value));
    }

    [Fact]
    public void An_autopay_target_is_counted_in_payments()
    {
        var mix = new[] { new PaymentMixRow { PropertyCode = "A", MethodCode = "BANK", Due = 10, Autopay = 4, Amount = 1000m, Cost = 5m } };
        Assert.Equal(2m, Fact(ToolCalculators.AutopayEffect(mix, Name, None), "more"));
        Assert.Equal(0.005m, Fact(ToolCalculators.MethodCost(mix), "share"));
    }

    [Fact]
    public void Unbilled_add_ons_count_every_month_begun()
    {
        var facts = new AddOnFacts([new AddOnStockRow { PropertyCode = "A", KindCode = "PARKING", Capacity = 5, InUse = 4, Waiting = 3, MonthlyPrice = 50m }],
            [new AddOnLeaseRow { PropertyCode = "A", KindCode = "PARKING", LeaseCode = "L", StartDate = new DateOnly(2026, 1, 31) }], []);
        Assert.Equal(150m, Fact(ToolCalculators.UnbilledAddOns(facts, AsOf), "since"));
        Assert.Equal(1m, Fact(ToolCalculators.WaitingStock(facts.Stock, Name), "give"));
    }

    [Fact]
    public void A_contract_is_set_beside_the_median_of_its_category()
    {
        ContractRow Row(string code, string property, decimal value) => new() { ContractCode = code, PropertyCode = property, CategoryCode = "HVAC", AnnualValue = value, EndDate = AsOf };
        var contracts = new[] { Row("1", "A", 3000m), Row("2", "B", 1000m), Row("3", "C", 2000m) };
        var properties = new[] { "A", "B", "C" }.Select(c => new ReviewPropertyRow { PropertyCode = c, Beds = 100 }).ToList();
        var r = ToolCalculators.ValuePerBed(contracts, properties, Name, NoChoice);
        Assert.Equal(20m, Fact(r, "median"));
        Assert.Equal(1000m, Fact(r, "gap"));
        Assert.Null(Fact(ToolCalculators.PurchaseApproval(None), "headroom"));
    }
}
