using CampusInsights.Api.Data;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Tests;

public class DataScopeMethodTests
{
    private static readonly DatasetDef Results = DataScopeRegistry.Results;
    private static readonly MeasureDef Expense = Results.Measure("EXPENSE")!;
    private static readonly DimensionDef Property = Results.Dimension("PROPERTY")!;

    private static ResultRow Row(string name, Cell cell, string? type = null) =>
        new(type is null ? 1 : 2, type is null ? [new(name, name)] : [new(type, type), new(name, name)], false, [], [cell]);

    private static Cell Against(decimal value, decimal compare) => new(value, Compare: compare, Change: value - compare);

    [Fact]
    public void A_bridge_reconciles_and_shows_what_no_step_holds()
    {
        // The total moved by 50; the two members with a budget line account for 30.
        var rows = new[] { Row("A", Against(120, 100)), Row("B", Against(210, 200)), Row("C", new Cell(20)) };
        var o = DataScopeMethods.Bridge(Expense, Property, rows, Against(350, 300), "Budget");

        Assert.Equal(["A", "B", "Not in any step"], o.Rows.Select(r => r.Label));
        Assert.Equal(50m, o.Rows.Sum(r => r.Values[0]));
        Assert.Equal(20m, o.Figures.Single(f => f.Label == "Not in any step").Value);
        var points = Assert.Single(o.Charts).Series[0].Points;
        Assert.Equal((300d, 350d), (points[0].Y, points[^1].Y));
    }

    [Fact]
    public void A_bridge_with_nothing_to_start_from_draws_nothing()
    {
        var o = DataScopeMethods.Bridge(Expense, Property, [Row("A", new Cell(5))], new Cell(5), "Budget");
        Assert.Empty(o.Charts);
        Assert.Empty(o.Rows);
    }

    [Fact]
    public void Peers_are_ranked_against_the_median_and_a_small_group_has_none()
    {
        var rows = new[]
        {
            Row("A", new Cell(10), "Tower"), Row("B", new Cell(20), "Tower"), Row("C", new Cell(60), "Tower"),
            Row("D", new Cell(5), "House"),
        };
        // Expense: lower is better, so the dearest is last and listed first as furthest behind.
        var o = DataScopeMethods.Compare(Expense, Property, rows, byType: true);
        var c = o.Rows.Single(r => r.Label == "C");
        Assert.Equal(new decimal?[] { 60m, 20m, 40m, 3m }, c.Values);
        Assert.Equal("Behind, Tower", c.Note);
        Assert.Null(o.Rows.Single(r => r.Label == "D").Values[1]);
        Assert.Equal(["D", "C", "B", "A"], o.Rows.Select(r => r.Label));
    }

    [Fact]
    public void A_spread_shows_the_tail_the_average_hides()
    {
        var work = DataScopeRegistry.Work;
        SpreadRow[] rows = [new("a", "Alder", 2, 9), new("a", "Alder", 30, 1), new("b", "Birch", 4, 3)];
        var o = DataScopeMethods.Distribution(work.Measure("DAYS")!, work.Dimension("PROPERTY")!, rows);

        Assert.Equal(["Alder", "Birch"], o.Rows.Select(r => r.Label));
        Assert.Equal(10m, o.Rows[0].Values[0]);
        Assert.Equal(4.8m, o.Rows[0].Values[1]);
        Assert.Equal(2m, o.Rows[0].Values[2]);
        Assert.Equal(30m, o.Rows[0].Values[4]);
        Assert.Equal(13d, o.Charts[0].Series[0].Points.Sum(p => p.Y));
        // Birch has too few rows for a box.
        var box = Assert.Single(o.Charts[1].Series[0].Points);
        Assert.Equal([30d], box.Outliers);
    }

    [Fact]
    public void A_relationship_needs_enough_points_that_change()
    {
        Assert.Null(DataScopeMethods.Correlation([(1, 1), (2, 2), (3, 3), (4, 4)]));
        Assert.Null(DataScopeMethods.Correlation([(1, 5), (2, 5), (3, 5), (4, 5), (5, 5)]));
        Assert.Equal(1d, DataScopeMethods.Correlation([(1, 2), (2, 4), (3, 6), (4, 8), (5, 10)])!.Value, 6);
        Assert.Equal(-1d, DataScopeMethods.Correlation([(1, 5), (2, 4), (3, 3), (4, 2), (5, 1)])!.Value, 6);
    }

    [Fact]
    public void A_cohort_is_blank_until_everyone_has_had_that_long()
    {
        var funnel = DataScopeRegistry.Funnel;
        SpreadRow[] rows = [new("2026-09", "2026-09", -1, 6), new("2026-09", "2026-09", 20, 2), new("2026-09", "2026-09", 45, 2), new("2026-11", "2026-11", 10, 5)];
        var o = DataScopeMethods.Cohorts(funnel.Measure("LEASED")!, funnel.Dimension("MONTH")!, rows, new(2026, 12, 6));

        Assert.Equal(new decimal?[] { 10m, 0.2m, 0.4m, null, null, null, null }, o.Rows[0].Values);
        // November ended less than 30 days before the as-of date.
        Assert.Equal(new decimal?[] { 5m, null, null, null, null, null, null }, o.Rows[1].Values);
        Assert.Null(o.Figures[1].Value);
        Assert.Equal(new DateOnly(2026, 6, 30), DataScopeMethods.CohortEnd("2026-Q2"));
    }

    [Fact]
    public void A_funnel_counts_each_prospect_once_at_the_furthest_stage()
    {
        // Inquiry only, toured, applied, leased: ten unique prospects.
        Cell[] cells = [new(4), new(3), new(1), new(2)];
        var o = DataScopeMethods.Funnel(DataScopeRegistry.Funnel.Dimension("SOURCE")!, [new(1, [new("WEB", "Website")], false, [], cells)], cells);
        Assert.Equal(new decimal?[] { 10m, 6m, 3m, 2m, 0.2m }, o.Rows[0].Values);
        Assert.Equal(["FUNNEL", "SANKEY"], o.Charts.Select(c => c.WidgetType));
        Assert.Equal(10d, o.Charts[1].Series.Sum(s => s.Points[0].Y));
    }

    [Fact]
    public void A_trend_leaves_out_a_year_before_that_is_not_there()
    {
        var month = Results.Dimension("MONTH")!;
        var o = DataScopeMethods.Trend(Expense, month, [Row("2026-10", new Cell(5)), Row("2026-11", new Cell(6))], compared: true, note: null);
        Assert.Single(o.Charts[0].Series);
        Assert.Single(o.Columns);
        Assert.Equal(6m, o.Figures[0].Value);
    }

    [Fact]
    public void Contributions_share_the_total_and_are_withheld_when_a_part_is_negative()
    {
        ShapedResult Shape(params decimal[] values) => new([], values.Select((v, i) => Row($"M{i}", new Cell(v))).ToList(), [], [new Cell(values.Sum())], false, false, true, "USD");

        var o = DataScopeMethods.Contribution(Expense, Property, null, Shape(10, 70, 20));
        Assert.Equal(["M1", "M2", "M0"], o.Rows.Select(r => r.Label));
        Assert.Equal(new decimal?[] { 70m, 0.7m, 0.7m }, o.Rows[0].Values);
        Assert.Equal(1m, o.Rows[^1].Values[2]);
        Assert.Equal(2m, o.Figures[1].Value);
        Assert.Equal("PARETO", o.Charts[0].WidgetType);

        var mixed = DataScopeMethods.Contribution(Expense, Property, null, Shape(10, -5));
        Assert.Single(mixed.Columns);
        Assert.Equal("BAR", mixed.Charts[0].WidgetType);
    }
}
