using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C8d, hand-calculated in docs/kpi-fixtures.md section 28j. Every threshold is an untuned starting value.</summary>
public class NoiVarianceTests
{
    private static readonly Guid A = Guid.NewGuid(), B = Guid.NewGuid(), C = Guid.NewGuid(), D = Guid.NewGuid();
    private static readonly DateOnly Month = new(2026, 11, 1);

    private static NoiCase Case(Guid id, string code, decimal actual, decimal budget) => new(id, code, "Property " + code, actual, budget);

    private static IReadOnlyList<NoiCase> Scope() =>
    [
        Case(A, "A", 150_000m, 200_000m), // 50,000 behind, 25.0% of its budget
        Case(B, "B", 90_000m, 100_000m),  // 10,000 behind, 10.0%
        Case(C, "C", 120_000m, 100_000m), // 20,000 ahead
        Case(D, "D", 10_000m, 40_000m),   // budget under the 50,000 floor
    ];

    private static BridgeStep Step(string label, decimal impact) => new(label.ToUpperInvariant(), label, "Section", 0m, 0m, impact, FinanceCalculator.Favorability(Direction.HigherIsFavorable, impact));

    [Fact]
    public void The_scope_variance_is_a_ratio_of_sums_and_the_shortfalls_reconcile()
    {
        // Counted: A, B, C. Budget 400,000, actual 360,000: 40,000 behind. Shortfalls 60,000 less gains 20,000.
        var r = NoiVarianceCalculator.Calculate(Scope(), []);
        Assert.Equal(-40_000m, r.ScopeVariance);
        Assert.Equal(400_000m, r.ScopeBudget);
        Assert.Equal(360_000m, r.ScopeActual);
        Assert.Equal(3, r.Counted);
        Assert.Equal(60_000m, r.TotalShortfall);
        Assert.Equal(0m, r.Unexplained);
        Assert.Equal(["A", "B"], r.Contributors.Select(c => c.PropertyCode).ToArray());
        var a = r.Contributors[0];
        Assert.Equal(50_000m, a.Shortfall);
        Assert.Equal(0.25m, a.Percent);
        Assert.Equal(50_000m / 60_000m, a.Share);
        Assert.Equal(1m, r.Contributors.Sum(c => c.Share));
    }

    [Fact]
    public void A_property_with_a_budget_under_the_floor_is_left_out_and_listed_never_counted_as_zero()
    {
        var r = NoiVarianceCalculator.Calculate(Scope(), []);
        Assert.Equal(["D"], r.Excluded.ToArray());
        Assert.DoesNotContain(r.Contributors, c => c.PropertyCode == "D");
    }

    [Fact]
    public void No_property_at_the_floor_means_no_comparison() =>
        Assert.Null(NoiVarianceCalculator.Calculate([Case(D, "D", 10_000m, 40_000m)], []).ScopeVariance);

    [Fact]
    public void The_drivers_are_the_steps_that_lowered_noi_largest_first()
    {
        var r = NoiVarianceCalculator.Calculate(Scope(), [Step("Rent", -20_000m), Step("Utilities", -30_000m), Step("Other income", 5_000m)]);
        Assert.Equal(["Utilities", "Rent"], r.Drivers.Select(s => s.Label).ToArray());
    }

    private static FinanceLine Line(Guid id, string cls, decimal amount, string currency = "USD") =>
        new(id, "A", "Property A", Month, cls == NoiClasses.Revenue ? "4000" : "6000", cls == NoiClasses.Revenue ? "Rent" : "Utilities", cls, cls == NoiClasses.Revenue ? "RENT" : "UTILITIES", true, currency, amount, null);

    private static NoiMonthSource Source(decimal budgetRevenue, decimal budgetExpense, decimal actualRevenue, decimal actualExpense, string? status = "CLOSED", string currency = "USD") =>
        new(A, "A", "Property A", 100, status,
            [Line(A, NoiClasses.Revenue, actualRevenue, currency), Line(A, NoiClasses.OperatingExpense, actualExpense, currency)],
            [Line(A, NoiClasses.Revenue, budgetRevenue, currency), Line(A, NoiClasses.OperatingExpense, budgetExpense, currency)]);

    [Fact]
    public void A_property_is_flagged_when_its_shortfall_reaches_a_rung_and_the_evidence_names_the_largest_category()
    {
        // Budget NOI 400,000 (500,000 - 100,000), actual 360,000 (480,000 - 120,000): 40,000 short, 10.0% = the high rung exactly. Utilities lowered NOI by 20,000 and rent by 20,000.
        var o = Assert.Single(NoiBehindBudget.Observe([Source(500_000m, 100_000m, 480_000m, 120_000m)], NoiBehindBudgetParameters.Parse("{}"), Month));
        Assert.Equal("A|2026-11", o.EntityKey);
        Assert.Equal(SeverityLadder.High, o.Severity);
        Assert.Contains("not why", o.Summary);
        Assert.Equal(40_000m, o.Evidence[0].Numerator);
        Assert.Equal(0.1m, o.Evidence[1].Actual);
        Assert.Equal(4, o.Evidence.Count); // the NOI line, the share, and two category steps
        Assert.All(o.Evidence.Skip(2), e => Assert.Equal(-20_000m, e.Actual));
    }

    [Fact]
    public void A_shortfall_under_the_materiality_amount_gives_no_finding() =>
        // 24,000 short of 400,000 is 6.0%: a rung is reached, but 24,000 is under 25,000.
        Assert.Empty(NoiBehindBudget.Observe([Source(500_000m, 100_000m, 500_000m, 124_000m)], NoiBehindBudgetParameters.Parse("{}"), Month));

    [Fact]
    public void A_property_ahead_of_budget_or_under_the_floor_gives_no_finding()
    {
        Assert.Empty(NoiBehindBudget.Observe([Source(500_000m, 100_000m, 520_000m, 100_000m)], NoiBehindBudgetParameters.Parse("{}"), Month));
        Assert.Empty(NoiBehindBudget.Observe([Source(60_000m, 30_000m, 20_000m, 30_000m)], NoiBehindBudgetParameters.Parse("{}"), Month)); // budget NOI 30,000
    }

    [Fact]
    public void A_property_with_more_than_one_currency_is_not_read()
    {
        var mixed = new NoiMonthSource(A, "A", "Property A", 100, "CLOSED", [Line(A, NoiClasses.Revenue, 1m, "USD"), Line(A, NoiClasses.OperatingExpense, 1m, "CAD")], [Line(A, NoiClasses.Revenue, 500_000m)]);
        Assert.Empty(NoiBehindBudget.Observe([mixed], NoiBehindBudgetParameters.Parse("{}"), Month));
    }

    [Fact]
    public void An_open_month_is_said_on_the_evidence()
    {
        var o = Assert.Single(NoiBehindBudget.Observe([Source(500_000m, 100_000m, 480_000m, 120_000m, "OPEN")], NoiBehindBudgetParameters.Parse("{}"), Month));
        Assert.Contains("provisional", o.Evidence[0].Limitation);
    }

    [Theory]
    [InlineData("FIN-007", ConditionKinds.NoiBehind)]
    [InlineData("FIN-001", null)]
    public void A_metric_maps_to_its_condition_kind(string code, string? kind) => Assert.Equal(kind, ConditionKinds.ForMetric(code));

    [Fact]
    public void Noi_against_budget_needs_finance_access_and_cannot_be_watched()
    {
        Assert.Equal("FINANCE.READ", ConditionKinds.PermissionFor(ConditionKinds.NoiBehind));
        Assert.False(ConditionKinds.CanWatch(ConditionKinds.NoiBehind));
    }
}
