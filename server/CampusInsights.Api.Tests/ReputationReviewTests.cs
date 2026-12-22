using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Reputation (E20): hand-calculated values (docs/kpi-fixtures.md section 106).</summary>
public class ReputationReviewTests
{
    [Fact]
    public void Rating_and_a_falling_run()
    {
        PublicReviewRow[] reviews = [.. new[] { (8, 5), (9, 4), (10, 3), (11, 2) }.Select(x => new PublicReviewRow { PostedDate = new DateOnly(2026, x.Item1, 5), Stars = x.Item2 })];
        Assert.Equal(3.5m, ReputationReviews.Rating(reviews));
        Assert.True(ReputationReviews.Falling(reviews, new DateOnly(2026, 12, 1)));
        Assert.False(ReputationReviews.Falling(reviews[1..], new DateOnly(2026, 12, 1)));
        Assert.Null(ReputationReviews.Rating([]));
    }
}
