using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Access and site security (E24): hand-calculated values (docs/kpi-fixtures.md section 110).</summary>
public class AccessReviewTests
{
    [Fact]
    public void Open_faults_and_live_fobs()
    {
        Assert.True(AccessReviews.Open(new SiteFaultRow { OpenedDate = new DateOnly(2026, 11, 19) }));
        Assert.False(AccessReviews.Open(new SiteFaultRow()));
        Assert.True(AccessReviews.Live(new AccessKeyRow { KindCode = "FOB" }));
        Assert.False(AccessReviews.Live(new AccessKeyRow { KindCode = "KEY" }));
        Assert.False(AccessReviews.Live(new AccessKeyRow { KindCode = "FOB", DeactivatedDate = new DateOnly(2026, 8, 2) }));
    }
}
