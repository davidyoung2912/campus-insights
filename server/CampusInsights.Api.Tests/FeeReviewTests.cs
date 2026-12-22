using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Fees and price disclosure (E17): hand-calculated values (docs/kpi-fixtures.md section 103).</summary>
public class FeeReviewTests
{
    [Fact]
    public void Missing_fees_and_the_latest_check()
    {
        PropertyFeeRow[] fees = [new() { PropertyCode = "A", IsMandatory = true }, new() { PropertyCode = "A", IsMandatory = true }, new() { PropertyCode = "A", IsMandatory = false }];
        var old = new ListingCheckRow { PropertyCode = "A", ChannelCode = "PRINT", CheckedDate = new DateOnly(2026, 1, 15), MandatoryShown = 2 };
        var latest = new ListingCheckRow { PropertyCode = "A", ChannelCode = "PRINT", CheckedDate = new DateOnly(2026, 4, 15), MandatoryShown = 0 };
        Assert.Same(latest, Assert.Single(FeeReviews.Latest([old, latest])));
        Assert.Equal(2, FeeReviews.Missing(latest, fees));
        Assert.Equal(0, FeeReviews.Missing(old, fees));
    }
}
