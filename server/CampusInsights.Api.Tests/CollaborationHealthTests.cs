using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Fixtures: docs/kpi-fixtures.md section 120.</summary>
public class CollaborationHealthTests
{
    private static HealthMeasure One(HealthFacts facts, string code) => CollaborationHealth.Calculate(facts).Single(m => m.Code == code);

    [Fact]
    public void A_mean_is_the_sum_over_the_count_and_groups_by_kind()
    {
        var m = One(new HealthFacts { BlockedDays = [new Span { Label = "APPROVAL", Length = 2 }, new Span { Label = "APPROVAL", Length = 4 }, new Span { Label = "OTHER", Length = 9 }] }, "DAYS_BLOCKED");
        Assert.Equal(5m, m.Value);
        Assert.Equal(3m, m.Rows.Single(r => r.Label == "APPROVAL").Value);
    }

    [Fact]
    public void A_share_is_a_ratio_of_sums()
    {
        var tallies = new List<Tally> { new() { Label = "A", Met = 1, Total = 1 }, new() { Label = "B", Met = 1, Total = 3 } };
        Assert.Equal(0.5m, One(new HealthFacts { CycleSteps = tallies }, "CYCLE_STEPS_ON_TIME_SHARE").Value);
    }

    [Fact]
    public void Nothing_to_measure_is_unavailable_and_not_zero() =>
        Assert.All(CollaborationHealth.Calculate(new HealthFacts()).Where(m => m.Unit != "COUNT"), m => Assert.Null(m.Value));

    [Fact]
    public void Every_measure_has_its_own_code()
    {
        var measures = CollaborationHealth.Calculate(new HealthFacts());
        Assert.Equal(measures.Count, measures.Select(m => m.Code).Distinct().Count());
    }
}
