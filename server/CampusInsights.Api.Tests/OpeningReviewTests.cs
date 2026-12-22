using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Openings (E27): hand-calculated values (docs/kpi-fixtures.md section 100).</summary>
public class OpeningReviewTests
{
    private static OpeningItemRow Item(string code, int forecastDay, string waits = "") =>
        new() { ItemCode = code, DependsOn = waits, PlannedDate = new DateOnly(2027, 6, 1), ForecastDate = new DateOnly(2027, 6, 1).AddDays(forecastDay) };

    [Fact]
    public void Critical_chain_follows_the_latest_predecessor()
    {
        var items = new[] { Item("SHELL", 0), Item("FIRE", 10, "SHELL"), Item("FURN", 40, "SHELL"), Item("NET", 5, "SHELL"), Item("OPEN", 50, "FIRE,FURN,NET") };
        Assert.Equal(["OPEN", "FURN", "SHELL"], OpeningReviews.CriticalChain(items));
        Assert.Equal(40, OpeningReviews.Slip(items[2]));
        Assert.Equal(0, OpeningReviews.State(items[2]));
    }

    [Fact]
    public void Only_signed_beds_in_units_late_for_the_opening_count()
    {
        var opening = new DateOnly(2027, 8, 1);
        var units = new[]
        {
            new OpeningUnitRow { SignedBeds = 2, ForecastReadyDate = new DateOnly(2027, 8, 10) },
            new OpeningUnitRow { SignedBeds = 2, ForecastReadyDate = new DateOnly(2027, 7, 20) },
            new OpeningUnitRow { SignedBeds = 2, ForecastReadyDate = new DateOnly(2027, 8, 10), ReadyDate = new DateOnly(2026, 12, 1) },
        };
        Assert.Equal(2, OpeningReviews.AffectedBeds(units, opening));
    }
}
