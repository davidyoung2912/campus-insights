using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C8b, hand-calculated in docs/kpi-fixtures.md section 28h. Every threshold is an untuned starting value.</summary>
public class TurnReadinessTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);

    /// <summary>Late: move-in passed, in paint. At risk: three days left at the inspect stage (six stages remain, two days each). On track: a month left. Ready: ready.</summary>
    private static List<TurnSourceRow> Board(Guid id, string code, int late, int atRisk, int onTrack, int ready)
    {
        TurnSourceRow Row(string stage, int daysToMoveIn) => new(id, code, "Property " + code, 100, stage, Today.AddDays(daysToMoveIn), 0, true);
        return [.. Enumerable.Range(0, late).Select(_ => Row("PAINT", -1)), .. Enumerable.Range(0, atRisk).Select(_ => Row("INSPECT", 3)),
            .. Enumerable.Range(0, onTrack).Select(_ => Row("INSPECT", 30)), .. Enumerable.Range(0, ready).Select(_ => Row("READY", 5))];
    }

    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid();

    private static IReadOnlyList<TurnSourceRow> Scope() =>
    [
        .. Board(A, "A", 3, 2, 3, 2),   // 10 turns, 5 not on track
        .. Board(B, "B", 0, 1, 5, 4),   // 10 turns, 1
        .. Board(C, "C", 2, 2, 8, 8),   // 20 turns, 4
    ];

    private static IEnumerable<TurnCase> Cases(IEnumerable<TurnSourceRow> rows) =>
        rows.Select(x => new TurnCase(x.PropertyPublicId, x.PropertyCode, x.PropertyName, x.StageCode, TurnRisk.Risk(x.StageCode, x.MoveInDate, Today), x.FailedInspections, x.HasVendor));

    [Fact]
    public void The_scope_share_is_a_ratio_of_sums_and_the_excess_reconciles()
    {
        // 5 + 1 + 4 = 10 of 40 turns: 25%. A expects 2.5 of 10 and has 5 (excess 2.5); B expects 2.5 and has 1 (-1.5); C expects 5 and has 4 (-1).
        var r = TurnReadinessCalculator.Calculate(Cases(Scope()));
        Assert.Equal(0.25m, r.ScopeShare);
        Assert.Equal(40, r.Turns);
        Assert.Equal(10, r.NotOnTrack);
        var a = Assert.Single(r.Contributors);
        Assert.Equal("A", a.PropertyCode);
        Assert.Equal(2.5m, a.ExcessTurns);
        Assert.Equal(0.5m, a.Share);
        Assert.Equal(3, a.Late);
        Assert.Equal(0m, r.Unexplained);
    }

    [Fact]
    public void The_worst_stage_is_the_one_holding_most_of_the_late_and_at_risk_turns()
    {
        var a = TurnReadinessCalculator.Calculate(Cases(Scope())).Contributors.Single();
        Assert.Equal("PAINT", a.WorstStage); // 3 late in paint against 2 at risk at inspect
        Assert.Equal(3, a.WorstStageCount);
    }

    [Fact]
    public void A_property_with_too_few_turns_is_left_out_and_listed_never_counted_as_zero()
    {
        var r = TurnReadinessCalculator.Calculate(Cases([.. Scope(), .. Board(D, "D", 4, 4, 0, 1)])); // 9 turns
        Assert.Equal(["D"], r.Excluded.ToArray());
        Assert.Equal(3, r.Counted);
        Assert.Equal(0.25m, r.ScopeShare);
    }

    [Fact]
    public void No_counted_property_means_no_share()
    {
        var r = TurnReadinessCalculator.Calculate(Cases(Board(D, "D", 2, 2, 2, 2)));
        Assert.Null(r.ScopeShare);
        Assert.Empty(r.Contributors);
    }

    [Fact]
    public void A_property_is_flagged_when_its_share_reaches_a_rung_above_the_scope()
    {
        // A is 25.0 points above the scope, exactly the high rung; the rung is reached at its value.
        var p = TurnReadinessParameters.Parse("{}");
        var found = TurnReadiness.Observe(Scope(), Today, p);
        var o = Assert.Single(found);
        Assert.Equal("A", o.EntityKey);
        Assert.Equal(SeverityLadder.High, o.Severity);
        Assert.Contains("not why", o.Summary);
    }

    [Fact]
    public void One_counted_property_alone_has_no_peers_and_gives_no_finding() =>
        Assert.Empty(TurnReadiness.Observe(Board(A, "A", 5, 3, 1, 1), Today, TurnReadinessParameters.Parse("{}")));

    [Theory]
    [InlineData("OCC-010", ConditionKinds.TurnReadiness)]
    [InlineData("LEA-004", ConditionKinds.StageLeadToApplication)]
    [InlineData("FIN-001", null)]
    public void A_metric_maps_to_its_condition_kind(string code, string? kind) => Assert.Equal(kind, ConditionKinds.ForMetric(code));

    [Fact]
    public void Turn_readiness_needs_operations_access_and_cannot_be_watched()
    {
        Assert.Equal("OPERATIONS.READ", ConditionKinds.PermissionFor(ConditionKinds.TurnReadiness));
        Assert.Equal("LEASING.READ", ConditionKinds.PermissionFor(ConditionKinds.PaceGap));
        Assert.False(ConditionKinds.CanWatch(ConditionKinds.TurnReadiness));
    }

    [Fact]
    public void The_heat_map_counts_late_and_at_risk_turns_by_property_and_stage_and_carries_the_measure()
    {
        var items = new List<TurnItemData>
        {
            new(Guid.NewGuid(), "U1", "B1", "PAINT", 3, Today.AddDays(-1), -1, TurnRisk.Late, null, null, 0),
            new(Guid.NewGuid(), "U2", "B1", "PAINT", 2, Today.AddDays(-2), -2, TurnRisk.Late, null, null, 0),
            new(Guid.NewGuid(), "U3", "B1", "INSPECT", 1, Today.AddDays(3), 3, TurnRisk.AtRisk, null, null, 1),
            new(Guid.NewGuid(), "U4", "B1", "READY", 0, Today.AddDays(5), 5, TurnRisk.Ready, null, null, 0),
        };
        var board = new TurnBoardData(A, "Property A", Today, null, 4, 1, 1, 2, items, [], [], false, "");
        var w = WorklistDashboardBuilder.TurnHeat([board]);
        Assert.Equal("turn-heat", w.Key);
        Assert.Equal("OCC-010", w.Chart!.MetricCode);
        var row = Assert.Single(w.Chart.Series);
        Assert.Equal(TurnReadinessCalculator.OpenStages.Count, row.Points.Count);
        Assert.Equal(2d, row.Points.Single(p => (string)p.X == "Paint").Y);
        Assert.Equal(1d, row.Points.Single(p => (string)p.X == "Inspect").Y);
        Assert.Equal(0d, row.Points.Single(p => (string)p.X == "Clean").Y);
        Assert.DoesNotContain(w.Chart.Series.SelectMany(s => s.Points), p => p.Label is not null && p.Label.Contains("U1"));
    }
}
