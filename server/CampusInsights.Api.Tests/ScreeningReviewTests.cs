using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Screening (E1): hand-calculated values (docs/kpi-fixtures.md section 84).</summary>
public class ScreeningReviewTests
{
    [Fact]
    public void Quartiles_and_the_expected_band()
    {
        Assert.Equal(3m, ScreeningReviews.Quantile([1, 2, 3, 4, 5], 0.5m));
        Assert.Equal(1.75m, ScreeningReviews.Quantile([1, 2, 3, 4], 0.25m));
        Assert.Equal((0.01m, 0.19m), ScreeningReviews.Band(0.1m, 100));
        Assert.Equal((0m, 1m), ScreeningReviews.Band(0.5m, 1));
    }
}
