using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

public class ToolFamilyTests
{
    private static readonly DateOnly AsOf = new(2026, 10, 31);
    private static readonly FamilyTool Tool = new("t", "basis");

    private static decimal? Fact(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    [Fact]
    public void A_due_list_separates_overdue_from_what_is_coming()
    {
        var r = ToolCalculators.DueList(Tool, AsOf, 30, [new(AsOf.AddDays(-1), "late"), new(AsOf.AddDays(10), "soon"), new(AsOf.AddDays(90), "far")]);
        Assert.Equal(1m, Fact(r, "overdue"));
        Assert.Equal(1m, Fact(r, "due"));
        Assert.Equal(10m, Fact(r, "next"));
        Assert.Equal(new[] { "30 Oct 2026: late (overdue)", "10 Nov 2026: soon" }, r.Working);
        Assert.Null(Fact(ToolCalculators.DueList(Tool, AsOf, 30, []), "overdue"));
    }

    [Fact]
    public void Ageing_bands_count_and_add_each_item_once()
    {
        var r = ToolCalculators.Ageing(Tool, AsOf, [30, 60], [new(AsOf, 1m), new(AsOf.AddDays(-30), 2m), new(AsOf.AddDays(-31), 4m), new(AsOf.AddDays(-61), 8m)]);
        Assert.Equal(new decimal?[] { 2m, 1m, 1m, 3m, 4m, 8m }, r.Table!.Rows.Select(x => x.Values[0]).ToArray());
        Assert.Equal(61m, Fact(r, "oldest"));
        Assert.Null(ToolCalculators.Ageing(Tool, AsOf, [30], []).Table);
    }

    [Fact]
    public void Gap_split_change_share_and_checklist_never_turn_nothing_into_zero()
    {
        var gap = ToolCalculators.GapToTarget(Tool, "COUNT", 90m, 100m, 4m);
        Assert.Equal(2.5m, Fact(gap, "perWeek"));
        Assert.Null(Fact(ToolCalculators.GapToTarget(Tool, "COUNT", null, 100m, 4m), "gap"));
        Assert.Null(Fact(ToolCalculators.GapToTarget(Tool, "COUNT", 90m, 100m, 0m), "perWeek"));

        var split = ToolCalculators.EvenSplit(Tool, 10, 3);
        Assert.Equal(3m, Fact(split, "each"));
        Assert.Equal(1m, Fact(split, "extra"));
        Assert.Null(Fact(ToolCalculators.EvenSplit(Tool, 10, 0), "each"));

        var change = ToolCalculators.PercentChange(Tool, 10m, [new("a", "A", "COUNT", 50m), new("b", "B", "COUNT", null)]);
        Assert.Equal(55m, change.Comparison!.Lines[0].Scenario);
        Assert.Null(change.Comparison.Lines[1].Scenario);

        Assert.Equal(0.75m, Fact(ToolCalculators.Concentration(Tool, "CURRENCY", 1, [new("x", 2m), new("x", 1m), new("y", 1m)]), "share"));
        Assert.Null(Fact(ToolCalculators.Concentration(Tool, "CURRENCY", 1, []), "share"));

        var list = ToolCalculators.Checklist(Tool, [new("one", true), new("two", false)]);
        Assert.Equal(0.5m, Fact(list, "share"));
        Assert.Equal(new[] { "Open: two" }, list.Working);
    }

    [Fact]
    public void Written_inputs_are_checked_by_their_kind()
    {
        var spec = new ToolSpec("t", "T", "S", [], [], [],
        [
            new("on", "On", ToolInputKinds.Date, 0m, 0m),
            new("note", "Note", ToolInputKinds.Text, 0m, 0m),
            new("way", "Way", ToolInputKinds.Choice, 0m, 0m, Options: [new("a", "A")]),
        ]);
        (string, string)? Check(string key, string value) => ToolCatalog.Problem(spec, new Dictionary<string, decimal>(), [], new Dictionary<string, string> { [key] = value });
        Assert.Null(Check("on", "2026-10-31"));
        Assert.NotNull(Check("on", "31/10/2026"));
        Assert.Null(Check("note", new string('x', ToolCatalog.MaxTextLength)));
        Assert.NotNull(Check("note", new string('x', ToolCatalog.MaxTextLength + 1)));
        Assert.Null(Check("way", "a"));
        Assert.NotNull(Check("way", "b"));
        Assert.NotNull(ToolCatalog.Problem(spec, new Dictionary<string, decimal> { ["on"] = 1m }, []));
    }
}
