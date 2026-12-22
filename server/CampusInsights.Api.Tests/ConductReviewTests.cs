using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Conduct (E21): hand-calculated values (docs/kpi-fixtures.md section 107).</summary>
public class ConductReviewTests
{
    [Fact]
    public void Follow_up_overdue()
    {
        var asOf = new DateOnly(2026, 12, 1);
        Assert.True(ConductReviews.Overdue(new ConductCaseRow { FollowUpDueDate = new DateOnly(2026, 11, 30) }, asOf));
        Assert.False(ConductReviews.Overdue(new ConductCaseRow { FollowUpDueDate = asOf }, asOf));
        Assert.False(ConductReviews.Overdue(new ConductCaseRow { FollowUpDueDate = new DateOnly(2026, 11, 1), ClosedDate = new DateOnly(2026, 11, 5) }, asOf));
    }
}
