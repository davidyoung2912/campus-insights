using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>CRW6c: monitors OPS-007 to OPS-012 and the CRW-004 chart and playbooks, hand-calculated in docs/kpi-fixtures.md section 54h. Every threshold is an untuned starting value.</summary>
public class CrewMeasureTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid();
    private static CrewMeasureSourceRow Row(Guid id, string code, string measure, decimal n, int d) => new(id, code, "Property " + code, 100, measure, n, d);
    private static CrewMeasureParameters P(string rule) => CrewMeasureParameters.Parse(rule, "{}")!;

    [Fact]
    public void A_ratio_measure_is_compared_with_the_scope_ratio_of_sums_on_the_worse_side()
    {
        // Decline: A 12 of 20, B 2 of 20, C 1 of 10 = 15 of 50 = 30%. A is 30.0 points above (HIGH); B and C are below and raise nothing.
        var o = Assert.Single(CrewMeasureRule.Observe([Row(A, "A", "CRW-002", 12, 20), Row(B, "B", "CRW-002", 2, 20), Row(C, "C", "CRW-002", 1, 10)], P("OPS-008")));
        Assert.Equal("A", o.EntityKey);
        Assert.Equal(SeverityLadder.High, o.Severity);
        Assert.Equal(0.3m, o.Evidence[1].Actual);
    }

    [Fact]
    public void A_measure_where_lower_is_worse_flags_the_property_below_the_scope()
    {
        // First-time fix: A 2 of 10 (20%), B 8 of 10 (80%): scope 50%, A is 30.0 points below (HIGH).
        var o = Assert.Single(CrewMeasureRule.Observe([Row(A, "A", "CRW-003", 2, 10), Row(B, "B", "CRW-003", 8, 10)], P("OPS-009")));
        Assert.Equal("A", o.EntityKey);
        Assert.Equal(SeverityLadder.High, o.Severity);
        Assert.Contains("below", o.Summary);
    }

    [Fact]
    public void Acceptance_time_is_hours_over_accepted_jobs_never_an_average_of_averages()
    {
        // A 120 hours over 10 jobs (12.0), B 40 over 10 (4.0): scope 160 / 20 = 8.0. A is 4.0 hours above: under the first rung (6), so none. With 180 over 10 (18.0) the scope is 11.0 and A is 7.0 above: MODERATE.
        Assert.Empty(CrewMeasureRule.Observe([Row(A, "A", "CRW-001", 120, 10), Row(B, "B", "CRW-001", 40, 10)], P("OPS-007")));
        var o = Assert.Single(CrewMeasureRule.Observe([Row(A, "A", "CRW-001", 180, 10), Row(B, "B", "CRW-001", 40, 10)], P("OPS-007")));
        Assert.Equal(SeverityLadder.Moderate, o.Severity);
        Assert.Equal(11m, o.Evidence[1].Actual);
    }

    [Fact]
    public void A_property_under_the_floor_is_left_out_and_one_property_alone_has_no_peers()
    {
        Assert.Empty(CrewMeasureRule.Observe([Row(A, "A", "CRW-005", 9, 9), Row(B, "B", "CRW-005", 0, 7)], P("OPS-010"))); // B has 7 under the floor of 8, leaving one counted property
        Assert.Empty(CrewMeasureRule.Observe([Row(A, "A", "CRW-005", 9, 9)], P("OPS-010")));
    }

    [Fact]
    public void Each_rule_code_maps_to_one_measure_and_an_unknown_code_has_none()
    {
        Assert.Equal(["CRW-001", "CRW-002", "CRW-003", "CRW-005", "CRW-006", "CRW-007"], CrewMeasureSpecs.All.Select(s => s.MeasureCode));
        Assert.Equal(["OPS-007", "OPS-008", "OPS-009", "OPS-010", "OPS-011", "OPS-012"], CrewMeasureSpecs.All.Select(s => s.RuleCode));
        Assert.Null(CrewMeasureParameters.Parse("OPS-001", "{}"));
    }

    [Fact]
    public void Build_gives_one_row_per_measure_with_something_to_divide_and_names_nobody()
    {
        var now = new DateTime(2026, 12, 14, 9, 0, 0, DateTimeKind.Utc);
        var job = new CrewJobFact(Guid.Empty, "", "ACCEPTED", now.AddHours(-5), now.AddHours(-3), now.Date, "COMPLETED", now, 4, 1, 1, 0, "ACCEPTED");
        var doc = new CrewDocumentFact(Guid.Empty, "", new DateTime(2026, 12, 20));
        var rows = CrewMeasureRule.Build([(A, "A", "Property A", 1, [job], [doc])], new DateOnly(2026, 12, 14), 4);
        Assert.Equal(1m, rows.Single(r => r.MeasureCode == "CRW-007").Numerator); // the document ends within 30 days
        Assert.Equal(2m, rows.Single(r => r.MeasureCode == "CRW-001").Numerator);  // two hours from offer to acceptance
        Assert.DoesNotContain(typeof(CrewMeasureSourceRow).GetProperties(), x => x.Name.Contains("Company") || x.Name.Contains("Worker") || x.Name.Contains("User"));
        Assert.Equal("OPERATIONS.READ", new CrewMeasureEvaluator(null!).RequiredPermission);
    }

    [Fact]
    public void Rework_is_split_by_property_against_the_scope_share_and_small_properties_are_excluded()
    {
        // A 12 of 20, B 2 of 20, C 1 of 10 = 15 of 50 (30%); D has 7 reviewed and is excluded. A is 6 more than 30% of 20 would give.
        var r = CrewReworkCalculator.Calculate([new(A, "A", "A", 20, 12), new(B, "B", "B", 20, 2), new(C, "C", "C", 10, 1), new(Guid.NewGuid(), "D", "D", 7, 7)]);
        Assert.Equal(0.3m, r.ScopeShare);
        Assert.Equal(["D"], r.Excluded);
        var top = Assert.Single(r.Contributors);
        Assert.Equal(6m, top.ExcessReworked);
        Assert.Null(CrewReworkCalculator.Calculate([new(A, "A", "A", 3, 3)]).ScopeShare);
    }

    [Fact]
    public void The_chart_carries_crw_004_and_the_measure_maps_to_a_playbook_kind_that_needs_operations_access()
    {
        var w = FacilitiesDashboardBuilder.CrewReworkHeat([new(A, "A", "Property A", 10, 4), new(B, "B", "Property B", 0, 0)])!;
        Assert.Equal("crew-rework-heat", w.Key);
        Assert.Equal("CRW-004", w.Chart!.MetricCode);
        var row = Assert.Single(w.Chart.Series);
        Assert.Equal([6d, 4d], row.Points.Select(p => p.Y!.Value).ToArray());
        Assert.Null(FacilitiesDashboardBuilder.CrewReworkHeat([]));
        Assert.Equal(ConditionKinds.CrewRework, ConditionKinds.ForMetric("CRW-004"));
        Assert.Equal("OPERATIONS.READ", ConditionKinds.PermissionFor(ConditionKinds.CrewRework));
        Assert.False(ConditionKinds.CanWatch(ConditionKinds.CrewRework));
    }
}
