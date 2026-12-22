using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The further leasing views (industry expansion V1). See docs/kpi-fixtures.md for the figures.</summary>
public class LeasingViewsTests
{
    private static readonly Guid P = Guid.Parse("a1000000-0000-0000-0000-000000000001");
    private static readonly DateOnly AsOf = new(2026, 12, 6);   // a Sunday
    private static readonly DateOnly Start = new(2027, 8, 15);

    private static LeaseSigningRow Row(DateOnly on, int n, bool prior = false) => new(P, on, prior ? Start.AddYears(-1) : Start, "2x2", n, prior);

    [Fact]
    public void A_week_runs_from_monday_and_an_empty_week_is_zero()
    {
        var chart = LeasingCharts.WeeklyByPlan([Row(new(2026, 11, 30), 2), Row(new(2026, 12, 6), 3)], AsOf);
        var points = chart!.Chart!.Series.Single().Points;
        Assert.Equal(LeasingCharts.SigningWeeks, points.Count);
        Assert.Equal(("2026-11-30", 5d), ((string)points[^1].X, points[^1].Y!.Value));
        Assert.Equal(0d, points[^2].Y);
    }

    [Fact]
    public void Months_this_year_has_not_reached_are_gaps()
    {
        var chart = LeasingCharts.SignedByMonth([Row(new(2025, 12, 1), 4, prior: true), Row(new(2026, 3, 1), 6, prior: true), Row(new(2026, 12, 1), 5)], AsOf, "2027-28");
        var current = chart!.Chart!.Series[1].Points;
        Assert.Equal("8 before", current[0].X);
        Assert.Equal(5d, current[0].Y);
        Assert.Null(current[1].Y);
        Assert.Equal(6d, chart.Chart.Series[0].Points.Single(p => (string)p.X == "5 before").Y);
    }

    [Fact]
    public void A_stage_with_fewer_than_five_moves_has_no_box()
    {
        var thin = new StageAgingRow("A", "Applied", 1, 4, 8m, 2m, 3m, 1m, 1m, 3m, 3m);
        var full = new StageAgingRow("B", "Review", 2, 9, 20m, 2m, 4m, 1m, 1m, 3m, 5m);
        var chart = LeasingCharts.StageSpread(new StageAgingResult(AsOf, AsOf, AsOf, [new StageAging(thin, null!), new StageAging(full, null!)], 1, null!));
        var point = chart!.Chart!.Series.Single().Points.Single();
        Assert.Equal((2d, 1d, 3d, 9d), (point.Y!.Value, point.Q1!.Value, point.Q3!.Value, point.Size!.Value));
    }
}
