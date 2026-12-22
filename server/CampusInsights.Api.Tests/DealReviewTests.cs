using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Deals (E11): hand-calculated values (docs/kpi-fixtures.md section 94).</summary>
public class DealReviewTests
{
    [Fact]
    public void Value_index_and_share()
    {
        Assert.Equal(100_000m, DealReviews.PerBed(40_000_000m, 400));
        Assert.Equal(21_000_000m, DealReviews.Value(20_000_000m, 0.06m, 0.05m, 0));
        Assert.Equal(18_461_538m, DealReviews.Value(20_000_000m, 0.06m, 0, 0.005m));
        Assert.Equal(125m, DealReviews.Index(500m, 400m));
        Assert.Null(DealReviews.Index(500m, null));
        Assert.Equal(0.3m, DealReviews.Share(200, 100, 900));
    }
}
