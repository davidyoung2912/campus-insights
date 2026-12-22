using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Licences (E15): hand-calculated values (docs/kpi-fixtures.md section 98).</summary>
public class LicenceReviewTests
{
    [Fact]
    public void Expiry_state_and_coverage()
    {
        var asOf = new DateOnly(2026, 12, 1);
        Assert.Equal("Expired", LicenceReviews.State(new DateOnly(2026, 11, 30), asOf));
        Assert.Equal("Expiring", LicenceReviews.State(new DateOnly(2027, 3, 1), asOf));
        Assert.Equal("Current", LicenceReviews.State(new DateOnly(2027, 3, 2), asOf));
        Assert.Equal(0.75m, LicenceReviews.Coverage(9, 12));
        Assert.Equal(1m, LicenceReviews.Coverage(14, 12));
        Assert.Null(LicenceReviews.Coverage(0, 0));
    }
}
