using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Internet and building technology (E23): hand-calculated values (docs/kpi-fixtures.md section 109).</summary>
public class NetworkReviewTests
{
    [Fact]
    public void Day_states()
    {
        Assert.Equal(2, NetworkReviews.State(0.995m, 0.995m));
        Assert.Equal(1, NetworkReviews.State(0.99m, 0.995m));
        Assert.Equal(0, NetworkReviews.State(0.80m, 0.995m));
    }
}
