using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Short stays (E7): hand-calculated values (docs/kpi-fixtures.md section 89).</summary>
public class ResidenceReviewTests
{
    [Fact]
    public void Stay_value_and_the_turn_window()
    {
        var stay = new ShortStayRow { Beds = 10, NightlyRate = 40m, ArrivalDate = new DateOnly(2027, 6, 1), DepartureDate = new DateOnly(2027, 6, 15) };
        Assert.Equal(14, ResidenceReviews.Nights(stay));
        Assert.Equal(5_600m, ResidenceReviews.Value(stay));
        Assert.False(ResidenceReviews.Conflicts(stay));
        stay.DepartureDate = new DateOnly(2027, 8, 1);
        Assert.True(ResidenceReviews.Conflicts(stay));
    }
}
