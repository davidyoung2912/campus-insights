using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Energy (E14): hand-calculated values (docs/kpi-fixtures.md section 97).</summary>
public class EnergyReviewTests
{
    [Fact]
    public void Intensity_and_estimated_penalty()
    {
        Assert.Equal(55m, EnergyReviews.Intensity(5_500_000m, 100_000m));
        Assert.Null(EnergyReviews.Intensity(5_500_000m, 0));
        Assert.Equal(75_000m, EnergyReviews.Penalty(55m, 52m, 100_000m));
        Assert.Equal(0m, EnergyReviews.Penalty(50m, 52m, 100_000m));
        Assert.Equal(0m, EnergyReviews.Penalty(55m, null, 100_000m));
    }
}
