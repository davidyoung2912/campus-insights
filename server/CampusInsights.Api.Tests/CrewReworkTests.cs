using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Tests;

/// <summary>CRW6b (OPS-006, Campus Crew rework above peers), hand-calculated in docs/kpi-fixtures.md section 54g. Every threshold is an untuned starting value.</summary>
public class CrewReworkTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid();

    private static CrewReworkSourceRow Row(Guid id, string code, int reviewed, int reworked) => new(id, code, "Property " + code, 100, reviewed, reworked);

    // Counted: A 12 of 20, B 2 of 20, C 1 of 10 = 15 of 50, a scope share of 30%.
    private static IReadOnlyList<CrewReworkSourceRow> Scope() => [Row(A, "A", 20, 12), Row(B, "B", 20, 2), Row(C, "C", 10, 1)];

    [Fact]
    public void A_property_is_flagged_by_its_points_above_the_scope_ratio_of_sums()
    {
        // A is 60% against 30%: 30.0 points above, past the high rung (25) and short of the critical one (40). B and C are below the scope.
        var o = Assert.Single(CrewReworkRule.Observe(Scope(), CrewReworkParameters.Parse("{}")));
        Assert.Equal("A", o.EntityKey);
        Assert.Equal(SeverityLadder.High, o.Severity);
        Assert.Equal(30m, Math.Round(o.Evidence[0].Actual!.Value, 1));
        Assert.Equal(0.3m, o.Evidence[1].Actual);
        Assert.Equal(15m, o.Evidence[1].Numerator);
        Assert.Equal(50m, o.Evidence[1].Denominator);
        Assert.Contains("not whose work or why", o.Summary);
    }

    [Fact]
    public void A_property_with_too_few_reviewed_jobs_is_left_out_never_counted_as_zero()
    {
        // D has 7 reviewed jobs, under the floor of 8: it is not read and does not move the scope share.
        var o = Assert.Single(CrewReworkRule.Observe([.. Scope(), Row(D, "D", 7, 7)], CrewReworkParameters.Parse("{}")));
        Assert.Equal("A", o.EntityKey);
        Assert.Equal(0.3m, o.Evidence[1].Actual);
    }

    [Fact]
    public void One_counted_property_alone_has_no_peers_and_gives_no_finding() =>
        Assert.Empty(CrewReworkRule.Observe([Row(A, "A", 20, 20)], CrewReworkParameters.Parse("{}")));

    [Fact]
    public void The_rung_is_reached_at_its_value()
    {
        // Equal sizes, 55% against 40% overall is not exact; use 10 and 10 jobs: A 8 of 10 (80%), B 0 of 10; scope 40%, A 40.0 points above, exactly critical.
        var o = Assert.Single(CrewReworkRule.Observe([Row(A, "A", 10, 8), Row(B, "B", 10, 0)], CrewReworkParameters.Parse("{}")));
        Assert.Equal(SeverityLadder.Critical, o.Severity);
    }

    [Fact]
    public void The_evaluator_needs_operations_access_and_names_no_company_or_worker()
    {
        var e = new CrewReworkEvaluator(null!);
        Assert.Equal("OPERATIONS.READ", e.RequiredPermission);
        Assert.Equal("OPS006_CREW_REWORK", e.EvaluatorCode);
        Assert.DoesNotContain(typeof(CrewReworkSourceRow).GetProperties(), x => x.Name.Contains("Company") || x.Name.Contains("Worker") || x.Name.Contains("User"));
    }
}
