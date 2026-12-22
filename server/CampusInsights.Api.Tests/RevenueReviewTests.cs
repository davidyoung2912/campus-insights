using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Revenue assurance (E28): hand-calculated values (docs/kpi-fixtures.md section 83).</summary>
public class RevenueReviewTests
{
    private static LeaseCheckRow Lease(decimal notBilled = 0, decimal billedShort = 0, decimal contracted = 100, decimal applied = 100, bool cover = true) =>
        new() { NotBilled = notBilled, BilledShort = billedShort, ContractedConcession = contracted, BilledConcession = applied, HasCover = cover };

    [Fact]
    public void Missed_money_and_a_clean_lease()
    {
        Assert.Equal(850m, RevenueReviews.Missed(Lease(notBilled: 700, billedShort: 50, applied: 200)));
        Assert.Equal(0m, RevenueReviews.OverConcession(Lease(applied: 0)));
        Assert.True(RevenueReviews.Clean(Lease()));
        Assert.False(RevenueReviews.Clean(Lease(cover: false)));
    }
}
