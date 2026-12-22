using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Emergencies (E13): hand-calculated values (docs/kpi-fixtures.md section 96).</summary>
public class EmergencyReviewTests
{
    [Fact]
    public void Currency_and_what_is_retained()
    {
        var asOf = new DateOnly(2026, 12, 1);
        Assert.Equal(2, EmergencyReviews.Currency(new DateOnly(2026, 10, 1), EmergencyReviews.DrillDays, asOf));
        Assert.Equal(1, EmergencyReviews.Currency(new DateOnly(2026, 6, 20), EmergencyReviews.DrillDays, asOf));
        Assert.Equal(0, EmergencyReviews.Currency(new DateOnly(2026, 5, 1), EmergencyReviews.DrillDays, asOf));
        Assert.Equal(0, EmergencyReviews.Currency(null, EmergencyReviews.PlanDays, asOf));
        Assert.Equal(50_000m, EmergencyReviews.Retained(180_000m, 50_000m));
        Assert.Equal(12_000m, EmergencyReviews.Retained(12_000m, 50_000m));
    }
}
