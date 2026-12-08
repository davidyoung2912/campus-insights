using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated fixtures: docs/kpi-fixtures.md section 28.</summary>
public class YardstickTests
{
    private static KpiMetric Metric(string code, decimal? value, string unit = "PERCENT") => new(code, code, unit, value, "CERTIFIED", "1.0");

    [Fact]
    public void A_target_over_several_properties_is_weighted_by_beds()
    {
        // 90 of 100 beds against 94%, 180 of 200 against 91%: actual 90.0%, target (94 + 182) / 300 = 92.0%.
        var m = Yardsticks.WithTargets(Metric(MetricRegistry.PhysicalOccupancy, 0.90m), [new TargetPart(90, 100, 94), new TargetPart(180, 200, 91)]);

        Assert.Equal(0.92m, m.TargetValue);
        Assert.Equal(YardstickStatuses.Watch, m.Yardstick!.StatusCode);
        Assert.Equal("2.0 points below the approved target of 92.0%", m.Yardstick.Text);
    }

    [Fact]
    public void A_property_without_a_target_is_left_out_and_no_bar_is_drawn()
    {
        var m = Yardsticks.WithTargets(Metric(MetricRegistry.PhysicalOccupancy, 0.80m), [new TargetPart(95, 100, 94), new TargetPart(65, 100, null)]);

        Assert.Null(m.TargetValue);
        Assert.Equal(YardstickStatuses.OnTrack, m.Yardstick!.StatusCode);
        Assert.Equal("1.0 points above the approved target of 94.0%, over the 1 of 2 properties that have one", m.Yardstick.Text);
    }

    [Fact]
    public void With_no_target_at_all_the_figure_says_so()
    {
        var m = Yardsticks.Fill(Yardsticks.WithTargets(Metric(MetricRegistry.PhysicalOccupancy, 0.9m), [new TargetPart(90, 100, null)]));

        Assert.Equal(YardstickSources.None, m.Yardstick!.SourceCode);
        Assert.Equal("No target set", m.Yardstick.Text);
    }

    [Fact]
    public void A_ceiling_standard_is_behind_when_the_figure_is_above_it()
    {
        var m = Yardsticks.Fill(Metric(MetricRegistry.CancellationRate, 0.081m));

        Assert.Equal(YardstickStatuses.Behind, m.Yardstick!.StatusCode);
        Assert.Equal("3.1 points above the standard of 5.0% (starting value)", m.Yardstick.Text);
    }

    [Fact]
    public void Money_is_read_against_budget_by_share()
    {
        var noi = Metric(MetricRegistry.Noi, 970m, "CURRENCY") with { VarianceUnit = "CURRENCY", ComparisonLabel = "budget", Variance = -30m, PriorValue = 1000m, Favorability = "UNFAVORABLE" };

        var m = Yardsticks.Fill(noi);

        Assert.Equal(YardstickSources.Budget, m.Yardstick!.SourceCode);
        Assert.Equal(YardstickStatuses.Watch, m.Yardstick.StatusCode);
        Assert.Equal("3.0% below budget", m.Yardstick.Text);
    }

    [Fact]
    public void A_missing_value_is_not_compared()
    {
        Assert.Equal(YardstickStatuses.None, Yardsticks.Fill(Metric(MetricRegistry.CancellationRate, null)).Yardstick!.StatusCode);
    }
}
