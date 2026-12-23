using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The V5 planners: hand-calculated values (docs/kpi-fixtures.md section 117).</summary>
public class PlanToolTests
{
    [Fact]
    public void Selling_now_against_one_year_held()
    {
        // NOI 100 at a 10% cap rate, no selling cost, one year, no growth, discounted at 25%.
        var capRate = new MetricValue("IMPLIED_CAP_RATE", 0.10m, 100m, 1000m);
        var result = ToolCalculators.HoldSell("USD", capRate, new Dictionary<string, decimal> { ["sellCostPercent"] = 0m, ["years"] = 1m, ["growthPercent"] = 0m, ["discountPercent"] = 25m });

        Assert.Equal([1000m, 80m, 800m, 880m, -120m], result.Facts.Select(f => f.Value));
    }

    [Fact]
    public void Reorder_point_and_total_monthly_cost()
    {
        var order = ToolCalculators.ReorderPoint(new Dictionary<string, decimal> { ["dailyUse"] = 1.5m, ["leadDays"] = 10m, ["safetyDays"] = 3m });
        Assert.Equal([20m, 5m], order.Facts.Select(f => f.Value));

        var cost = ToolCalculators.MonthlyCost(new Dictionary<string, decimal> { ["rent"] = 800m, ["monthlyFees"] = 50m, ["oneOffFees"] = 600m, ["months"] = 12m });
        Assert.Equal([900m, 100m, 0.1111m], cost.Facts.Select(f => f.Value));
    }

    [Fact]
    public void Exposure_shows_only_the_sources_it_was_given()
    {
        var deposits = new DepositFacts([new DepositReviewRow { HeldAmount = 400, DeadlineDate = new DateOnly(2026, 11, 9) }], [], []);
        var result = ToolCalculators.PenaltyExposure(deposits, null, null, new DateOnly(2026, 11, 10));

        Assert.Equal(["lateDeposits", "lateHeld"], result.Facts.Select(f => f.Key));
        Assert.Equal([1m, 400m], result.Facts.Select(f => f.Value));
    }
}
