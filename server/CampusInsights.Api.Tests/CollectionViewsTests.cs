using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The further collections views (industry expansion V1). See docs/kpi-fixtures.md for the figures.</summary>
public class CollectionViewsTests
{
    private static readonly DateOnly Due = new(2026, 11, 1);
    private static readonly DateOnly Today = new(2026, 11, 13);

    private static ResidentChargeFact Charge(long account, DateOnly? paid) => new(account, "RENT", Due, 100m, paid is null ? 0m : 100m, paid, 0m);

    [Fact]
    public void Survival_falls_as_charges_are_paid_and_the_late_days_are_binned()
    {
        var charts = WorklistCharts.Collections([Charge(1, Due), Charge(2, Due.AddDays(7)), Charge(3, null), Charge(4, null)], [], Today);
        var survival = charts.Single(c => c.WidgetType == "SURVIVAL").Series.Single().Points;
        Assert.Equal([0.75d, 0.75d, 0.5d], survival.Select(p => p.Y!.Value));
        var late = charts.Single(c => c.WidgetType == "HISTOGRAM").Series.Single().Points;
        Assert.Equal([1d, 1d], late.Select(p => p.Y!.Value));
        var mix = charts.Single(c => c.WidgetType == "DONUT").Series.Single().Points;
        Assert.Equal(200d, mix.Single().Y);
    }
}
