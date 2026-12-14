using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C8c, hand-calculated in docs/kpi-fixtures.md section 28i. Every threshold is an untuned starting value.</summary>
public class BacklogAgeTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid();

    private static BacklogSourceRow Row(Guid id, string code, string priority, int open, int aged, int onHold = 0) => new(id, code, "Property " + code, 100, priority, open, aged, onHold);

    private static IReadOnlyList<BacklogSourceRow> Scope() =>
    [
        Row(A, "A", "CRITICAL", 5, 2), Row(A, "A", "HIGH", 15, 10, 6), Row(A, "A", "MEDIUM", 20, 8), // 40 open, 20 aged
        Row(B, "B", "HIGH", 30, 3),                                                                 // 30 open, 3 aged
        Row(C, "C", "MEDIUM", 30, 7),                                                               // 30 open, 7 aged
    ];

    private static IEnumerable<BacklogCase> Cases(IEnumerable<BacklogSourceRow> rows) =>
        rows.Select(x => new BacklogCase(x.PropertyPublicId, x.PropertyCode, x.PropertyName, x.PriorityCode, x.OpenCount, x.Age31Plus, x.OnHoldCount));

    [Fact]
    public void The_scope_share_is_a_ratio_of_sums_and_the_excess_reconciles()
    {
        // 20 + 3 + 7 = 30 of 100 open: 30%. A expects 12 of 40 and has 20 (excess 8); B expects 9 and has 3 (-6); C expects 9 and has 7 (-2).
        var r = BacklogAgeCalculator.Calculate(Cases(Scope()));
        Assert.Equal(0.3m, r.ScopeShare);
        Assert.Equal(100, r.Open);
        Assert.Equal(30, r.Aged);
        var a = Assert.Single(r.Contributors);
        Assert.Equal("A", a.PropertyCode);
        Assert.Equal(8m, a.ExcessAged);
        Assert.Equal(0.5m, a.Share);
        Assert.Equal(6, a.OnHold);
        Assert.Equal(0m, r.Unexplained);
    }

    [Fact]
    public void The_worst_priority_is_the_one_holding_most_of_the_aged_work_orders()
    {
        var a = BacklogAgeCalculator.Calculate(Cases(Scope())).Contributors.Single();
        Assert.Equal("HIGH", a.WorstPriority); // 10 aged at high against 8 at medium and 2 at critical
        Assert.Equal(10, a.WorstPriorityCount);
    }

    [Fact]
    public void A_property_with_too_few_open_work_orders_is_left_out_and_listed_never_counted_as_zero()
    {
        var r = BacklogAgeCalculator.Calculate(Cases([.. Scope(), Row(D, "D", "HIGH", 19, 15)]));
        Assert.Equal(["D"], r.Excluded.ToArray());
        Assert.Equal(3, r.Counted);
        Assert.Equal(0.3m, r.ScopeShare);
    }

    [Fact]
    public void A_property_with_no_open_work_orders_is_neither_counted_nor_listed()
    {
        var r = BacklogAgeCalculator.Calculate(Cases([.. Scope(), Row(D, "D", "HIGH", 0, 0)]));
        Assert.Empty(r.Excluded);
        Assert.Equal(3, r.Counted);
    }

    [Fact]
    public void No_counted_property_means_no_share()
    {
        var r = BacklogAgeCalculator.Calculate(Cases([Row(D, "D", "HIGH", 5, 5)]));
        Assert.Null(r.ScopeShare);
        Assert.Empty(r.Contributors);
    }

    [Fact]
    public void A_property_is_flagged_when_its_share_reaches_a_rung_above_the_scope()
    {
        // A is 20.0 points above the scope, exactly the high rung; the rung is reached at its value.
        var o = Assert.Single(BacklogAgeRule.Observe(Scope(), BacklogAgeParameters.Parse("{}")));
        Assert.Equal("A", o.EntityKey);
        Assert.Equal(SeverityLadder.High, o.Severity);
        Assert.Contains("not why", o.Summary);
    }

    [Fact]
    public void One_counted_property_alone_has_no_peers_and_gives_no_finding() =>
        Assert.Empty(BacklogAgeRule.Observe([Row(A, "A", "HIGH", 40, 30)], BacklogAgeParameters.Parse("{}")));

    [Theory]
    [InlineData("MNT-002", ConditionKinds.BacklogAge)]
    [InlineData("OCC-010", ConditionKinds.TurnReadiness)]
    [InlineData("MNT-003", null)]
    public void A_metric_maps_to_its_condition_kind(string code, string? kind) => Assert.Equal(kind, ConditionKinds.ForMetric(code));

    [Fact]
    public void The_backlog_needs_operations_access_and_cannot_be_watched()
    {
        Assert.Equal("OPERATIONS.READ", ConditionKinds.PermissionFor(ConditionKinds.BacklogAge));
        Assert.False(ConditionKinds.CanWatch(ConditionKinds.BacklogAge));
    }

    [Fact]
    public void The_heat_map_counts_open_work_orders_by_property_and_age_band_and_carries_the_measure()
    {
        var property = new FacilitiesProperty(A, "A", "Property A");
        var ages = new AgeBuckets(4, 3, 2, 1);
        var empty = new FacilitiesProperty(B, "B", "Property B");
        var result = new FacilitiesResult(new DateOnly(2026, 12, 14), new DateOnly(2026, 9, 15), new DateOnly(2026, 12, 14), null!, ages, 0, 0, [], new TurnExposure(0, 0, 0, 0, 0, 0), new TurnPercentiles(null, null),
            [new FacilitiesPropertyResult(property, true, 10, 0, default!, default!, default!, 0, 0, ages), new FacilitiesPropertyResult(empty, false, 0, 0, default!, default!, default!, 0, 0, new AgeBuckets(0, 0, 0, 0))], 2, 1, default!, default!, [], "v");
        var w = FacilitiesDashboardBuilder.BacklogAgeHeat(result);
        Assert.Equal("backlog-age-heat", w.Key);
        Assert.Equal("MNT-002", w.Chart!.MetricCode);
        var row = Assert.Single(w.Chart.Series);
        Assert.Equal([4d, 3d, 2d, 1d], row.Points.Select(p => p.Y!.Value).ToArray());
        Assert.Equal("Over 30 days", (string)row.Points[3].X);
    }
}
