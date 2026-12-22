using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Controls (E30): hand-calculated values (docs/kpi-fixtures.md section 112).</summary>
public class ControlReviewTests
{
    [Fact]
    public void Results_and_overdue()
    {
        Assert.Equal(2, ControlReviews.Result(new ControlTestRow { SampleSize = 25, ExceptionCount = 0 }));
        Assert.Equal(1, ControlReviews.Result(new ControlTestRow { SampleSize = 25, ExceptionCount = 2 }));
        Assert.Equal(0, ControlReviews.Result(new ControlTestRow { SampleSize = 25, ExceptionCount = 3 }));
        var asOf = new DateOnly(2026, 12, 1);
        Assert.True(ControlReviews.Overdue(new ControlFindingRow { DueDate = new DateOnly(2026, 11, 30) }, asOf));
        Assert.False(ControlReviews.Overdue(new ControlFindingRow { DueDate = asOf }, asOf));
    }
}
