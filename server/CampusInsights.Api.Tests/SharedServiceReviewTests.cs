using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Head office and shared services (E29): hand-calculated values (docs/kpi-fixtures.md section 111).</summary>
public class SharedServiceReviewTests
{
    [Fact]
    public void Hours_each_is_a_ratio_of_sums()
    {
        Assert.Equal(7.5m, SharedServiceReviews.HoursEach([new() { Volume = 10, ElapsedHours = 100 }, new() { Volume = 30, ElapsedHours = 200 }]));
        Assert.Null(SharedServiceReviews.HoursEach([]));
    }
}
