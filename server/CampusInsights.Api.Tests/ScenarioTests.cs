using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The scenario arithmetic and the accuracy scoring against the hand-calculated fixtures in docs/kpi-fixtures.md section 23.</summary>
public class ScenarioTests
{
    private static readonly ScenarioBase Base = new(850m, 1000m, 800m);

    private static ScenarioLine Line(IReadOnlyList<ScenarioLine> lines, string key) => lines.Single(l => l.Key == key);

    [Fact]
    public void A_five_point_slower_pace_loses_fifty_beds_and_400000_of_term_rent()
    {
        var lines = ScenarioCalculator.Run(Base, new ScenarioInput(-5m, 0m, 0));
        Assert.Equal(800m, Line(lines, "leased-beds").Scenario);
        Assert.Equal(-50m, Line(lines, "leased-beds").Delta);
        Assert.Equal(0.80m, Line(lines, "leased-rate").Scenario);
        Assert.Equal(6_800_000m, Line(lines, "term-revenue").Base);
        Assert.Equal(6_400_000m, Line(lines, "term-revenue").Scenario);
        Assert.Equal(-400_000m, Line(lines, "term-revenue").Delta);
    }

    [Fact]
    public void Offline_beds_cap_the_leased_beds_and_rent_moves_the_price()
    {
        var lines = ScenarioCalculator.Run(Base, new ScenarioInput(10m, 5m, 100));
        Assert.Equal(900m, Line(lines, "leased-beds").Scenario); // 850 + 100 = 950, capped at 1,000 - 100
        Assert.Equal(7_560_000m, Line(lines, "term-revenue").Scenario); // 900 x 840 x 10
    }

    [Fact]
    public void Leased_beds_never_go_below_zero_and_no_rent_means_no_revenue_line_value()
    {
        var lines = ScenarioCalculator.Run(new ScenarioBase(100m, 1000m, null), new ScenarioInput(-25m, 0m, 0));
        Assert.Equal(0m, Line(lines, "leased-beds").Scenario);
        Assert.Null(Line(lines, "term-revenue").Base);
        Assert.Null(Line(lines, "term-revenue").Scenario);
        Assert.Null(Line(lines, "term-revenue").Delta);
    }

    [Fact]
    public void Inputs_outside_the_limits_are_refused()
    {
        Assert.Null(ScenarioCalculator.Problem(new ScenarioInput(25m, -20m, 1000), 1000m));
        Assert.NotNull(ScenarioCalculator.Problem(new ScenarioInput(25.1m, 0m, 0), 1000m));
        Assert.NotNull(ScenarioCalculator.Problem(new ScenarioInput(0m, 20.1m, 0), 1000m));
        Assert.NotNull(ScenarioCalculator.Problem(new ScenarioInput(0m, 0m, -1), 1000m));
        Assert.NotNull(ScenarioCalculator.Problem(new ScenarioInput(0m, 0m, 1001), 1000m));
    }

    [Fact]
    public void A_scenario_needs_a_name_of_reasonable_length()
    {
        Assert.NotNull(ScenarioRules.NameProblem(null));
        Assert.NotNull(ScenarioRules.NameProblem("   "));
        Assert.NotNull(ScenarioRules.NameProblem(new string('x', ScenarioParameters.MaxNameLength + 1)));
        Assert.Null(ScenarioRules.NameProblem("Slow fall pace"));
    }

    private static ForecastVersionRow Version(string model) =>
        new(Guid.NewGuid(), model, "S", 1, "PUBLISHED", new DateOnly(2026, 12, 7), null, null, "{}", DateTime.UtcNow, null, null, null, 7);

    [Fact]
    public void A_published_pace_version_is_scored_against_the_actual_term_start_beds()
    {
        var v = Version("LEASING_PACE");
        var s = ForecastAccuracyCalculator.Score(v, 1, [new BacktestPoint("2027-28", 850m, 900m)]);
        Assert.Equal(1, s.ComparedPoints);
        Assert.Equal(50m / 900m, s.Summary.Wape);
        Assert.Equal(-50m / 900m, s.Summary.Bias);
        Assert.Equal(1m, s.ActualizedShare);
    }

    [Fact]
    public void A_version_with_no_actuals_yet_has_no_error_and_no_actualized_share_of_nothing()
    {
        var s = ForecastAccuracyCalculator.Score(Version("OCCUPANCY"), 6, []);
        Assert.Null(s.Summary.Wape);
        Assert.Equal(0m, s.ActualizedShare);
        Assert.Null(ForecastAccuracyCalculator.Score(Version("OCCUPANCY"), 0, []).ActualizedShare);
    }

    [Fact]
    public void Occupancy_points_fall_due_at_the_end_of_their_month_and_models_are_summarised_apart()
    {
        var data = new OccupancyForecastData("FCT-002", new DateOnly(2026, 3, 1), 0.94m, 2,
            [new OccupancyForecastMonthData(new DateOnly(2026, 4, 1), 1, 0.95m, null, null, null), new OccupancyForecastMonthData(new DateOnly(2026, 5, 1), 2, null, null, null, "NoData")],
            new BacktestData(0, null, null, []), "m", "BASELINE", 1);
        var (total, points) = ForecastAccuracyCalculator.OccupancyPoints(data);
        Assert.Equal(1, total);
        Assert.Equal(new DateOnly(2026, 4, 30), points[0].Due);
        var pace = ForecastAccuracyCalculator.Score(Version("LEASING_PACE"), 1, [new BacktestPoint("a", 100m, 110m)]);
        var occ = ForecastAccuracyCalculator.Score(Version("OCCUPANCY"), 1, [new BacktestPoint("b", 0.9m, 0.8m)]);
        var models = ForecastAccuracyCalculator.ByModel([pace, occ]);
        Assert.Equal(new[] { "LEASING_PACE", "OCCUPANCY" }, models.Select(m => m.ModelCode));
        Assert.Equal(10m / 110m, models[0].Summary.Wape);
        Assert.Equal(0.1m / 0.8m, models[1].Summary.Wape);
    }
}
