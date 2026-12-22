using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The claim size spread (industry expansion V1). See docs/kpi-fixtures.md for the figures.</summary>
public class SupplyViewsTests
{
    [Fact]
    public void Too_few_claims_show_no_spread() => Assert.Empty(WorkforceRiskReviews.ClaimBins([100m, 200m]));

    [Fact]
    public void Claims_go_into_equal_bins_and_the_largest_into_the_last()
    {
        var bins = WorkforceRiskReviews.ClaimBins([500m, 1_500m, 1_600m, 2_500m, 3_500m, 4_500m, 4_900m, 5_000m]);
        Assert.Equal([1d, 2d, 1d, 1d, 3d], bins.Select(p => p.Y!.Value));
    }
}
