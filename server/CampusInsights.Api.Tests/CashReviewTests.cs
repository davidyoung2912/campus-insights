using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Cash (E10): hand-calculated values (docs/kpi-fixtures.md section 93).</summary>
public class CashReviewTests
{
    [Fact]
    public void Projection_repeats_the_average_and_takes_off_what_is_due()
    {
        var weeks = CashReviews.Project(new DateOnly(2026, 12, 7), 1_000m, [100m, 100m], [(new DateOnly(2026, 12, 22), 500m)], 3);
        Assert.Equal([1_100m, 700m, 800m], weeks.Select(w => w.Balance));
        Assert.Equal(weeks[0].Balance, weeks[0].Low);
        Assert.Empty(CashReviews.Project(new DateOnly(2026, 12, 7), 1_000m, [], [], 3));
    }

    [Fact]
    public void Interest_stops_at_the_cap()
    {
        Assert.Equal(60_000m, CashReviews.Interest(1_000_000m, 5m, 1m, null));
        Assert.Equal(55_000m, CashReviews.Interest(1_000_000m, 5m, 2m, 5.5m));
    }
}
