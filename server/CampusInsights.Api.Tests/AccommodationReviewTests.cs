using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Accommodation requests (E22): hand-calculated values (docs/kpi-fixtures.md section 108).</summary>
public class AccommodationReviewTests
{
    [Fact]
    public void Waiting_step_and_due_date()
    {
        var a = new AccommodationRow { ReceivedDate = new DateOnly(2026, 11, 1) };
        Assert.Equal("RECEIVED", AccommodationReviews.Waiting(a));
        Assert.Equal(new DateOnly(2026, 11, 4), AccommodationReviews.Due(a));
        a.AcknowledgedDate = new DateOnly(2026, 11, 2);
        Assert.Equal(new DateOnly(2026, 11, 15), AccommodationReviews.Due(a));
        a.DecidedDate = new DateOnly(2026, 11, 10);
        a.OutcomeCode = "APPROVED";
        Assert.Equal(new DateOnly(2026, 12, 1), AccommodationReviews.Due(a));
        a.MoveInDate = new DateOnly(2026, 11, 20);
        Assert.Equal(new DateOnly(2026, 11, 20), AccommodationReviews.Due(a));
        a.OutcomeCode = "DECLINED";
        Assert.Null(AccommodationReviews.Waiting(a));
    }
}
