using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The lead desk (E25): hand-calculated values (docs/kpi-fixtures.md section 81).</summary>
public class LeasingWorkReviewTests
{
    [Fact]
    public void Median_hours_is_the_middle_lead()
    {
        Assert.Equal(3m, LeasingWorkReviews.MedianHours([(1, 2), (3, 1), (10, 2)]));
        Assert.Equal(2m, LeasingWorkReviews.MedianHours([(1, 1), (3, 1)]));
        Assert.Null(LeasingWorkReviews.MedianHours([]));
    }

    [Fact]
    public void Offer_rule_and_unanswered_share()
    {
        Assert.Equal(721m, LeasingWorkReviews.RulePrice(700m));
        var seen = new DateOnly(2026, 12, 1);
        var offered = seen.AddDays(-60);
        var curve = LeasingWorkReviews.Undecided([(offered, offered.AddDays(5)), (offered, offered.AddDays(12)), (offered, null), (offered, null), (seen, null)], seen);
        Assert.Equal((0, 1m), curve[0]);
        Assert.Equal((5, 0.75m), curve[1]);
        Assert.Equal((60, 0.5m), curve[^1]);
        Assert.Empty(LeasingWorkReviews.Undecided([(seen, null)], seen));
    }

    [Fact]
    public void Reply_bins_are_three_hours_wide_and_keep_empty_ones()
    {
        var bins = LeasingWorkReviews.ReplyBins([(0, 2), (2, 1), (7, 4)]);
        Assert.Equal([("0 to 3 h", 3), ("3 to 6 h", 0), ("6 to 9 h", 4)], bins);
        Assert.Empty(LeasingWorkReviews.ReplyBins([]));
    }
}
