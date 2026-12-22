using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The further facilities views (industry expansion V1). See docs/kpi-fixtures.md for the figures.</summary>
public class FacilitiesViewsTests
{
    [Fact]
    public void Quantiles_interpolate_between_counted_days()
    {
        (int, int)[] counted = [(1, 2), (5, 2)];
        Assert.Equal((1d, 3d, 5d), (FacilitiesCharts.Quantile(counted, 0.25), FacilitiesCharts.Quantile(counted, 0.5), FacilitiesCharts.Quantile(counted, 0.75)));
    }

    [Fact]
    public void Days_are_put_into_equal_bins_and_the_vendor_range_skips_orders_without_one()
    {
        var shapes = new WorkShapes([new("Fixture Vendor", 2, 3), new("Fixture Vendor", 6, 1), new(null, 23, 4)], [], []);
        var bins = FacilitiesCharts.DaysToComplete(shapes)!.Chart!.Series[0].Points;
        Assert.Equal(("0 to 1", "22 to 23"), ((string)bins[0].X, (string)bins[^1].X));
        Assert.Equal(8d, bins.Sum(p => p.Y!.Value));
        var vendor = FacilitiesCharts.VendorDays(shapes)!.Chart!.Series[0].Points.Single();
        Assert.Equal((2d, 2d, 6d), (vendor.Y!.Value, vendor.Low!.Value, vendor.High!.Value));
    }
}
