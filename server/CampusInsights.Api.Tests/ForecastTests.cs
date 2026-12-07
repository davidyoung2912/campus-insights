using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// The baseline forecasts against the hand-calculated fixtures in docs/kpi-fixtures.md section 23. Pace: two earlier terms with 600 and 500 beds at the 90-day milestone and 900 and 800 at term start;
/// this term has 550 beds (target 1,000) at 90 days. Occupancy: 100 rentable beds a month, 2025 climbing 90 to 99 and back to 97, then 92, 93, 94 in early 2026.
/// </summary>
public class ForecastTests
{
    private static PaceSeries Year(string code, int startYear, params (int Days, int Net, int Target)[] pts) =>
        new(code, new DateOnly(startYear, 8, 20), pts.Select(p => new ForecastPacePoint(p.Days, p.Net, p.Target)).ToList());

    private static readonly PaceSeries Y1 = Year("2024-25", 2024, (90, 600, 1000), (0, 900, 1000));
    private static readonly PaceSeries Y2 = Year("2025-26", 2025, (90, 500, 1000), (0, 800, 1000));

    [Fact]
    public void Pace_forecast_is_current_beds_times_the_ratio_of_sums_with_a_range_from_the_earlier_terms()
    {
        var f = LeasingPaceForecaster.Forecast(Year("2026-27", 2026, (180, 300, 1000), (90, 550, 1000)), [Y1, Y2]);
        Assert.Equal(90, f.DaysBefore);
        Assert.Equal(850m, f.ForecastNet);
        Assert.Equal(825m, f.Low);
        Assert.Equal(880m, f.High);
        Assert.Equal(0.85m, f.ForecastRate);
        Assert.Equal(0.55m, f.CurrentRate);
        Assert.Equal(2, f.HistoryTerms);
    }

    [Fact]
    public void Pace_backtest_leaves_one_term_out()
    {
        var f = LeasingPaceForecaster.Forecast(Year("2026-27", 2026, (90, 550, 1000)), [Y1, Y2]);
        Assert.Equal(2, f.Backtest.Count);
        Assert.Equal(960m, f.Backtest.Points[0].Predicted);
        Assert.Equal(750m, f.Backtest.Points[1].Predicted);
        Assert.Equal(110m / 1700m, f.Backtest.Wape);
        Assert.Equal(10m / 1700m, f.Backtest.Bias);
    }

    [Fact]
    public void Pace_with_one_earlier_term_has_no_range_and_no_backtest()
    {
        var f = LeasingPaceForecaster.Forecast(Year("2026-27", 2026, (90, 550, 1000)), [Y1]);
        Assert.Equal(550m * 900 / 600, f.ForecastNet);
        Assert.Null(f.Low);
        Assert.Null(f.High);
        Assert.Equal(0, f.Backtest.Count);
        Assert.Null(f.Backtest.Wape);
    }

    [Fact]
    public void Pace_matches_the_exact_milestone_never_the_nearest()
    {
        var f = LeasingPaceForecaster.Forecast(Year("2026-27", 2026, (75, 550, 1000)), [Y1, Y2]);
        Assert.Null(f.ForecastNet);
        Assert.Equal(UnavailableReason.NoData, f.Reason);
    }

    [Fact]
    public void Pace_with_no_snapshot_is_unavailable_and_at_term_start_is_the_actual()
    {
        Assert.Equal(UnavailableReason.NoData, LeasingPaceForecaster.Forecast(Year("x", 2026), [Y1]).Reason);
        var done = LeasingPaceForecaster.Forecast(Year("2026-27", 2026, (0, 940, 1000)), [Y1, Y2]);
        Assert.Equal(940m, done.ForecastNet);
        Assert.Equal(940m, done.Low);
    }

    private static List<OccMonth> Occupancy()
    {
        var list = new List<OccMonth>();
        var y2025 = new[] { 90, 91, 92, 93, 94, 95, 96, 97, 98, 99, 98, 97 };
        for (var m = 0; m < 12; m++) list.Add(new OccMonth(new DateOnly(2025, m + 1, 28), y2025[m], 100));
        foreach (var (m, v) in new[] { (1, 92), (2, 93), (3, 94) }) list.Add(new OccMonth(new DateOnly(2026, m, 28), v, 100));
        return list;
    }

    [Fact]
    public void Occupancy_is_the_same_month_last_year_plus_the_latest_year_on_year_change()
    {
        var f = OccupancyForecaster.Forecast(Occupancy(), 2);
        Assert.Equal(new DateOnly(2026, 3, 1), f.LatestMonth);
        Assert.Equal(0.94m, f.LatestRate);
        Assert.Equal(0.95m, f.Months[0].Rate);
        Assert.Equal(0.96m, f.Months[1].Rate);
        Assert.Equal(new DateOnly(2026, 4, 1), f.Months[0].Month);
    }

    [Fact]
    public void Occupancy_backtest_and_band_come_from_past_misses()
    {
        var f = OccupancyForecaster.Forecast(Occupancy(), 1);
        Assert.Equal(3, f.Backtest.Count);
        Assert.Equal(0m, f.Backtest.Wape);
        Assert.Equal(f.Months[0].Rate, f.Months[0].Low);
        Assert.Equal(f.Months[0].Rate, f.Months[0].High);
    }

    [Fact]
    public void Occupancy_month_without_a_year_earlier_has_no_forecast_and_empty_input_has_none()
    {
        var short1 = Occupancy().Where(m => m.Month.Month != 5 || m.Month.Year != 2025).ToList();
        var f = OccupancyForecaster.Forecast(short1, 2);
        Assert.NotNull(f.Months[0].Rate);
        Assert.Null(f.Months[1].Rate);
        Assert.Equal(UnavailableReason.NoData, f.Months[1].Reason);
        Assert.Null(OccupancyForecaster.Forecast([], 3).LatestMonth);
    }

    [Fact]
    public void Occupancy_is_held_between_zero_and_one()
    {
        var series = Occupancy();
        series[3] = new OccMonth(series[3].Month, 100, 100); // Apr 2025 = 100%, latest change +2 points -> 102% clamped
        Assert.Equal(1m, OccupancyForecaster.Forecast(series, 1).Months[0].Rate);
    }

    [Fact]
    public void Lifecycle_needs_a_second_person_to_review_and_publish_and_published_is_final()
    {
        Assert.Equal(ErrorCodes.Forbidden, ForecastLifecycle.ReviewProblem("DRAFT", true)?.Code);
        Assert.Equal(ErrorCodes.Conflict, ForecastLifecycle.ReviewProblem("REVIEWED", false)?.Code);
        Assert.Null(ForecastLifecycle.ReviewProblem("DRAFT", false));
        Assert.Equal(ErrorCodes.Forbidden, ForecastLifecycle.PublishProblem("REVIEWED", true)?.Code);
        Assert.Equal(ErrorCodes.Conflict, ForecastLifecycle.PublishProblem("DRAFT", false)?.Code);
        Assert.Null(ForecastLifecycle.PublishProblem("REVIEWED", false));
        Assert.Null(ForecastLifecycle.DiscardProblem("DRAFT", true));
        Assert.Equal(ErrorCodes.Conflict, ForecastLifecycle.DiscardProblem("PUBLISHED", true)?.Code);
        Assert.Equal(ErrorCodes.Forbidden, ForecastLifecycle.DiscardProblem("DRAFT", false)?.Code);
        Assert.True(ForecastLifecycle.IsImmutable("PUBLISHED"));
        Assert.False(ForecastLifecycle.IsImmutable("REVIEWED"));
    }

    [Fact]
    public void Scope_signature_ignores_order_and_changes_with_the_properties()
    {
        var a = Guid.NewGuid();
        var b = Guid.NewGuid();
        Assert.Equal(ForecastLifecycle.ScopeSignature([a, b]), ForecastLifecycle.ScopeSignature([b, a]));
        Assert.NotEqual(ForecastLifecycle.ScopeSignature([a, b]), ForecastLifecycle.ScopeSignature([a]));
        Assert.Equal(64, ForecastLifecycle.ScopeSignature([a]).Length);
    }
}
