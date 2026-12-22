using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The benchmark workbench (V5d): hand-calculated values (docs/kpi-fixtures.md section 118).</summary>
public class BenchmarkReviewTests
{
    private static BenchmarkRow Row(string code, decimal top, decimal bottom) => new() { PropertyCode = code, Numerator = top, Denominator = bottom };

    [Fact]
    public void A_group_is_the_ratio_of_sums_and_ranks_start_at_the_highest()
    {
        BenchmarkRow[] month = [Row("A", 90, 100), Row("B", 190, 200), Row("C", 0, 0)];

        Assert.Equal(0.9333m, BenchmarkReviews.Value(month));
        var ranks = BenchmarkReviews.Ranks(month);
        Assert.Equal(1, ranks["B"]);
        Assert.Equal(2, ranks["A"]);
        Assert.False(ranks.ContainsKey("C"));
        Assert.Null(BenchmarkReviews.Value([]));
    }
}
