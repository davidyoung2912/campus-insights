using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The tools over the V3 reviews, by hand (docs/kpi-fixtures.md section 102).</summary>
public class CostToolTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 1);

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    [Fact]
    public void Deals_are_repriced_at_one_cap_rate()
    {
        // 10,000,000 at 6% earns 600,000, which at 8% is worth 7,500,000.
        var deals = new[] { new DealRow { DirectionCode = "ACQUISITION", StageCode = "DILIGENCE", Price = 10_000_000m, CapRate = 0.06m } };
        var r = ToolCalculators.DealPrice(deals, new Dictionary<string, decimal> { ["capRatePercent"] = 8m });
        Assert.Equal(7_500_000m, Fact(r, "value"));
        Assert.Equal(2_500_000m, Fact(r, "gap"));
    }

    [Fact]
    public void Damage_under_the_deductible_is_ours()
    {
        // 1% of 1,000,000 is 10,000, all under a 25,000 deductible; 1% of 10,000,000 is 100,000, of which 25,000.
        var plans = new[] { new ContinuityRow { InsuredValue = 1_000_000m, Deductible = 25_000m }, new ContinuityRow { InsuredValue = 10_000_000m, Deductible = 25_000m } };
        var r = ToolCalculators.StormLoss(plans, new Dictionary<string, decimal> { ["damagePercent"] = 1m });
        Assert.Equal(110_000m, Fact(r, "damage"));
        Assert.Equal(35_000m, Fact(r, "kept"));
    }

    [Fact]
    public void Deductions_avoided_are_a_share_of_the_last_year()
    {
        var fees = new[] { new AgreementFeeRow { MonthStart = new(2026, 11, 1), BaseFee = 1000m, Deduction = 200m }, new AgreementFeeRow { MonthStart = new(2025, 6, 1), Deduction = 900m } };
        var r = ToolCalculators.FeeAtRisk(fees, AsOf, new Dictionary<string, decimal> { ["avoidPercent"] = 25m });
        Assert.Equal(200m, Fact(r, "deducted"));
        Assert.Equal(50m, Fact(r, "back"));
    }
}
