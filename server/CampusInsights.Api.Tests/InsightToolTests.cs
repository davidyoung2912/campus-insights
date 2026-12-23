using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The TE4 home, measure and performance tools' fixtures (docs/tool-fixtures.md).</summary>
public class InsightToolTests
{
    private static readonly DateOnly AsOf = new(2026, 3, 20);
    private static readonly ToolChooserData Chooser = new("metric", "Measure", "m", []);

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static MetricValue Ratio(decimal top, decimal bottom) => MetricValue.Ratio("LEASED_OCCUPANCY", top, bottom);

    private static KpiDetailData Kpi(decimal? yardstick, params decimal?[] trend) => new(
        new KpiDefinitionData("m", "Measure", "", "Top / bottom", "PERCENT", "COO", "CERTIFIED", "1"),
        new KpiMetric("m", "Measure", "PERCENT", 0.8m, "CERTIFIED", "1", Numerator: 80m, Denominator: 100m, Yardstick: new KpiYardstick("TARGET", "BEHIND", "", yardstick)),
        trend.Select((v, i) => new KpiTrendPointData($"{i}", v)).ToList(), []);

    [Fact]
    public void Cases_short_are_the_scope_rate_applied_here()
    {
        PropertyFunnel Property(Guid id, int eligible, int applied)
        {
            var none = MetricValue.Unavailable("x", UnavailableReason.NoData);
            return new(new FunnelRow(id, "A", "A", 0, 0, eligible, applied, 10, 5), new FunnelMetricSet(none, none, none, none));
        }
        var here = Guid.NewGuid();
        // 60 of 200 apply across both, so 100 here would give 30 against 20.
        var r = ToolCalculators.FunnelLeak([Property(here, 100, 20), Property(Guid.NewGuid(), 100, 40)], here, Chooser);
        Assert.Equal(10m, Fact(r, "apply-short"));
        Assert.Equal(0m, Fact(r, "lease-short"));
    }

    [Fact]
    public void A_run_rate_adds_the_recent_average_for_each_month_left()
    {
        var months = Enumerable.Range(1, 10).Select(m => new FinanceMonth(new DateOnly(2026, m, 1), "CLOSED", 0m, 0m, m * 10m, m * 10m, null)).ToList();
        var r = ToolCalculators.NoiRunRate(months, new FinancePeriod(new DateOnly(2026, 1, 1), new DateOnly(2026, 10, 1)), "USD", new Dictionary<string, decimal>());
        // 550 to date, and two more months at (80 + 90 + 100) / 3.
        Assert.Equal(730m, Fact(r, "year-end"));
    }

    [Fact]
    public void More_expense_lowers_income()
    {
        var account = new AccountRow("5100", "Repairs", NoiClasses.OperatingExpense, "REPAIRS", true, 200m, null, null, new Variance(null, null, null, MetricValue.Unavailable("x", UnavailableReason.NoData), "UNKNOWN"));
        var r = ToolCalculators.AccountWhatIf(account, 1000m, "USD", Chooser, new Dictionary<string, decimal> { ["changePercent"] = 10m });
        Assert.Equal(980m, Fact(r, "after"));
    }

    [Fact]
    public void A_share_of_each_adverse_category_is_recovered()
    {
        NoiTreeNode Node(string label, decimal impact, params NoiTreeNode[] children) => new("CATEGORY", label, 0m, 0m, impact, "UNFAVORABLE", null, null, children, []);
        var tree = Node("NOI", -60m, Node("Expenses", -60m, Node("Repairs", -80m), Node("Utilities", 20m)));
        var r = ToolCalculators.NoiRecover(tree, "USD", new Dictionary<string, decimal> { ["sharePercent"] = 50m });
        Assert.Equal(40m, Fact(r, "back"));
        Assert.Equal(-20m, Fact(r, "after"));
    }

    [Fact]
    public void Payback_is_cost_over_the_gain()
    {
        var r = ToolCalculators.ImprovementPayback(Ratio(5m, 100m), MetricValue.Unavailable("x", UnavailableReason.NoData), "USD",
            new Dictionary<string, decimal> { ["cost"] = 300m, ["annualGain"] = 100m });
        Assert.Equal(3m, Fact(r, "years"));
        Assert.Equal(2000m, Fact(r, "value"));
    }

    [Fact]
    public void A_change_moves_the_underwriting_variance()
    {
        var none = MetricValue.Unavailable("x", UnavailableReason.NoData);
        var property = new AssetPropertyInvestment(new FinanceProperty(Guid.NewGuid(), "A", "A"), 100m, 105m, none, null, 0, 0, none, null, none, none, false);
        var r = ToolCalculators.UnderwritingChange([property], "USD", new Dictionary<string, decimal> { ["noiChangePercent"] = 10m });
        Assert.Equal(-5m, Fact(r, "now"));
        Assert.Equal(5m, Fact(r, "after"));
    }

    [Fact]
    public void Two_dates_are_set_side_by_side()
    {
        OccupancyMetricSet Set(decimal leased)
        {
            var none = MetricValue.Unavailable("x", UnavailableReason.NoData);
            return new(none, none, none, Ratio(leased, 100m), none, none);
        }
        var r = ToolCalculators.AsOfChange(AsOf.AddDays(-30), AsOf, Set(80m), Set(90m), null, null);
        Assert.Equal(0.1m, r.Comparison!.Lines[0].Delta);
    }

    [Fact]
    public void Open_work_is_counted_by_property_with_the_oldest_age()
    {
        var r = ToolCalculators.WorkRollup([new("A", AsOf.AddDays(-10), true, true), new("A", AsOf.AddDays(-3), false, false), new("B", AsOf, true, false)], AsOf, false);
        Assert.Equal(2m, Fact(r, "actions"));
        Assert.Equal([1m, 1m, 1m, 10m], r.Table!.Rows[0].Values.Select(v => v!.Value));
    }

    [Fact]
    public void The_top_and_the_bottom_each_reach_the_yardstick_alone()
    {
        // 80 of 100 against 90%: ten more on top, or about eleven fewer underneath.
        var r = ToolCalculators.KpiMove(Kpi(0.9m), Chooser);
        Assert.Equal(10m, Fact(r, "top"));
        Assert.Equal(-11.1m, Fact(r, "bottom"));
    }

    [Fact]
    public void A_run_ends_at_the_first_step_the_other_way()
    {
        var r = ToolCalculators.KpiTrend(Kpi(null, 5m, 9m, 4m, null, 6m, 7m), Chooser);
        Assert.Equal(2m, Fact(r, "run"));
        Assert.Equal(9m, Fact(r, "high"));
        Assert.Equal(4m, Fact(r, "low"));
    }

    [Fact]
    public void Beds_to_the_average_are_rounded_up()
    {
        PropertyOccupancy Property(string name, decimal leased, decimal beds)
        {
            var none = MetricValue.Unavailable("x", UnavailableReason.NoData);
            return new(Guid.NewGuid(), name, name, AsOf, new OccupancyMetricSet(none, none, none, Ratio(leased, beds), none, none));
        }
        // 170 of 200 is 85%; A needs 85 of 100, so 4.5 rounds to 5.
        var r = ToolCalculators.BedsNeeded(Ratio(170m, 200m), [Property("A", 80.5m, 100m), Property("B", 89.5m, 100m)]);
        Assert.Equal(1m, Fact(r, "below"));
        Assert.Equal(5m, Fact(r, "beds"));
    }

    [Fact]
    public void Renewals_needed_are_rounded_up_to_a_bed()
    {
        var one = MetricValue.Unavailable("x", UnavailableReason.NoData);
        var property = new RenewalPropertyResult(new RenewalProperty(Guid.NewGuid(), "A", "A"), true, false, 33, 10, 4, 0, one, one);
        var r = ToolCalculators.RenewalTarget([property], Ratio(10m, 33m), new Dictionary<string, decimal> { ["targetPercent"] = 50m });
        Assert.Equal(7m, Fact(r, "needed"));
        Assert.Equal(4m, Fact(r, "pending"));
    }
}
