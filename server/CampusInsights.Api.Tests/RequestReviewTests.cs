using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Resident requests (E18): hand-calculated values (docs/kpi-fixtures.md section 104).</summary>
public class RequestReviewTests
{
    [Fact]
    public void Waited_and_overdue()
    {
        var asOf = new DateOnly(2026, 12, 1);
        var open = new ServiceRequestRow { OpenedAtUtc = new DateTime(2026, 12, 1, 14, 0, 0) };
        Assert.Equal(10, RequestReviews.Waited(open, asOf));
        Assert.True(RequestReviews.Overdue(open, asOf));
        open.FirstReplyAtUtc = new DateTime(2026, 12, 1, 17, 0, 0);
        Assert.Equal(3, RequestReviews.Waited(open, asOf));
        Assert.False(RequestReviews.Overdue(open, asOf));
    }
}
