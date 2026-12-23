using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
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

    [Fact]
    public void A_request_with_no_benefit_has_no_payback_and_ranks_last()
    {
        var records = new[]
        {
            new ReviewRecordRow { Sequence = 1, KindCode = "CAPITAL_REQUEST", Title = "Roof", StatusCode = ReviewStatus.Pending, Amount = 100m, SecondAmount = 0m },
            new ReviewRecordRow { Sequence = 2, KindCode = "CAPITAL_REQUEST", Title = "Lights", StatusCode = ReviewStatus.Pending, Amount = 100m, SecondAmount = 50m },
        };
        var r = ToolCalculators.PaybackRanking(records);
        Assert.Equal(1m, Fact(r, "none"));
        Assert.Equal(new decimal?[] { 2m, null }, r.Table!.Rows.Select(x => x.Values[0]).ToArray());
    }

    [Fact]
    public void A_cap_holds_the_cost_of_a_rate_rise()
    {
        var hedges = new[]
        {
            new HedgeRow { LoanCode = "A", PropertyCode = "A", LoanBalance = 1000m, RatePercent = 5m, StrikePercent = 5m, ExpiryDate = AsOf },
            new HedgeRow { LoanCode = "B", PropertyCode = "B", LoanBalance = 1000m, RatePercent = 5m },
        };
        var r = ToolCalculators.RateRise(hedges, Name, None);
        Assert.Equal(10m, Fact(r, "extra"));
        Assert.Equal(10m, Fact(r, "uncapped"));
    }

    [Fact]
    public void A_budget_trial_with_no_rates_changes_nothing()
    {
        var year = new[] { new BaseYearRow { PropertyCode = "A", Revenue = 1000m, Expense = 400m, OccupiedBeds = 9, RentableBeds = 10 } };
        Assert.Equal(0m, Fact(ToolCalculators.BudgetTrial(year, None), "change"));
        Assert.Equal(100m, Fact(ToolCalculators.BudgetTrial(year, new Dictionary<string, decimal> { ["rentPercent"] = 10m }), "change"));
    }

    [Fact]
    public void A_lost_appeal_counts_as_no_cut()
    {
        TaxRow Row(int year, string? result, decimal? reduced) => new() { PropertyCode = "A", TaxYear = year, AssessedValue = 1000m, TaxRate = 0.1m, ResultCode = result, ReducedValue = reduced, AppealDeadline = AsOf.AddDays(5) };
        var rows = new[] { Row(2023, "WON", 800m), Row(2024, "LOST", null), Row(2025, null, null) };
        Assert.Equal(0.1m, Fact(ToolCalculators.AppealHistory(rows, AsOf, Name, NoChoice), "cut"));
        Assert.Equal(5m, Fact(ToolCalculators.FilingCountdown(rows, AsOf, Name), "next"));
    }

    [Fact]
    public void A_deal_is_set_against_sales_as_a_ratio_of_sums()
    {
        var facts = new DealFacts([new DealRow { DealCode = "D", CampusName = "C", StageCode = "SCREENING", Beds = 100, Price = 9000m, CapRate = 0.06m }], [],
            [new ComparableSaleRow { CampusName = "C", Beds = 10, Price = 1000m }, new ComparableSaleRow { CampusName = "C", Beds = 90, Price = 7000m }], []);
        Assert.Equal(80m, Fact(ToolCalculators.DealComps(facts, NoChoice), "comps"));
    }

    [Fact]
    public void A_punch_list_that_is_not_falling_has_no_date()
    {
        PunchWeekRow Week(int n, int open) => new() { WeekStart = AsOf.AddDays(7 * n), OpenItems = open };
        Assert.Equal(3m, Fact(ToolCalculators.PunchBurn(new OpeningFacts([], [], [Week(0, 50), Week(1, 40), Week(2, 30)]), AsOf), "needed"));
        Assert.Null(Fact(ToolCalculators.PunchBurn(new OpeningFacts([], [], [Week(0, 30), Week(1, 30)]), AsOf), "needed"));
    }

    [Fact]
    public void An_order_reaches_the_reorder_level_and_the_cover()
    {
        StockItemRow Item(string code, string property, int onHand) => new() { ItemCode = code, PropertyCode = property, PartCode = "P", OnHand = onHand, ReorderLevel = 10, WeeklyUse = 2m, UnitCost = 3m };
        var r = ToolCalculators.OrderTransfer([Item("1", "A", 4), Item("2", "B", 17)], "A", Name, None, NoChoice);
        Assert.Equal(22m, Fact(r, "quantity"));
        Assert.Equal(66m, Fact(r, "cost"));
        Assert.Equal(7m, Fact(r, "spare"));
    }
}
