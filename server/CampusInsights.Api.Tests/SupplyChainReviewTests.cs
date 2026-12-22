using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Stores and warranties (E31): hand-calculated values (docs/kpi-fixtures.md section 113).</summary>
public class SupplyChainReviewTests
{
    [Fact]
    public void Cover_differences_and_missed_warranty()
    {
        var s = new StockItemRow { OnHand = 9, WeeklyUse = 4, CountedQuantity = 5 };
        Assert.Equal(2.2m, SupplyChainReviews.CoverWeeks(s));
        Assert.Equal(-4, SupplyChainReviews.Difference(s));
        Assert.Null(SupplyChainReviews.CoverWeeks(new StockItemRow { OnHand = 3 }));
        var asOf = new DateOnly(2026, 12, 1);
        Assert.Equal(300, SupplyChainReviews.Missed(new WarrantyCoverRow { EndDate = asOf, RepairPaid = 500, ClaimedAmount = 200 }, asOf));
        Assert.Equal(0, SupplyChainReviews.Missed(new WarrantyCoverRow { EndDate = asOf.AddDays(-1), RepairPaid = 500 }, asOf));
    }
}
