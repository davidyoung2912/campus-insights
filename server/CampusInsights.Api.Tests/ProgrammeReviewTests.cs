using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Community programmes (E19): hand-calculated values (docs/kpi-fixtures.md section 105).</summary>
public class ProgrammeReviewTests
{
    [Fact]
    public void Thin_turnout_and_move_in_gaps()
    {
        Assert.True(ProgrammeReviews.ThinlyAttended(new ProgrammeEventRow { ActualCost = 100, Attendance = 14 }));
        Assert.False(ProgrammeReviews.ThinlyAttended(new ProgrammeEventRow { ActualCost = 100, Attendance = 15 }));
        Assert.False(ProgrammeReviews.ThinlyAttended(new ProgrammeEventRow { ActualCost = 0, Attendance = 1 }));
        ProgrammeEventRow[] events = [new() { PropertyCode = "A", EventDate = new DateOnly(2026, 8, 20) }, new() { PropertyCode = "B", EventDate = new DateOnly(2026, 9, 3) }];
        Assert.Equal(("B", new DateOnly(2026, 8, 1)), Assert.Single(ProgrammeReviews.Gaps(events, new DateOnly(2026, 12, 1))));
    }
}
