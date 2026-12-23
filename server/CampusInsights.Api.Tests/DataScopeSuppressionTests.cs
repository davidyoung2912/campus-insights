using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Tests;

public class DataScopeSuppressionTests
{
    // The size is the only figure besides itself, as a count of requests is.
    private static IReadOnlyList<Cell> Of(decimal n) => [new(n), new(n)];

    private static ResultRow Row(string key, int depth, decimal total, params decimal[] columns) =>
        new(depth, Enumerable.Repeat(new Member(key, key), depth).ToList(), false, columns.Select(Of).ToList(), Of(total));

    private static ShapedResult Shape(IReadOnlyList<ResultRow> rows, decimal grand, params decimal[] columnTotals) =>
        new(columnTotals.Select((_, i) => new ResultColumn([new($"c{i}", $"c{i}")], false)).ToList(), rows, columnTotals.Select(Of).ToList(), Of(grand),
            false, false, true, null);

    private static bool Hidden(IReadOnlyList<Cell> cells) => cells[0].Reason == Suppression.SmallGroup && cells[0].Value is null;

    [Fact]
    public void A_small_group_takes_another_with_it_so_it_cannot_be_subtracted()
    {
        var o = Suppression.Apply(Shape([Row("C", 1, 20), Row("B", 1, 10), Row("A", 1, 3)], 33), 5);

        Assert.Equal(33m, o.GrandTotal[0].Value);
        Assert.Single(o.GrandTotal);
        Assert.Equal(["C", "A", "B"], o.Rows.Select(r => r.Path[0].Key));
        Assert.False(Hidden(o.Rows[0].Total));
        Assert.True(Hidden(o.Rows[1].Total) && Hidden(o.Rows[2].Total));
    }

    [Fact]
    public void A_lone_small_child_hides_its_parent_and_a_sibling_of_the_parent()
    {
        var o = Suppression.Apply(Shape([Row("A", 1, 3), Row("A1", 2, 3), Row("B", 1, 40), Row("B1", 2, 40)], 43), 5);

        Assert.All(o.Rows, r => Assert.True(Hidden(r.Total)));
        Assert.Equal(43m, o.GrandTotal[0].Value);
    }

    [Fact]
    public void Nothing_hidden_can_be_worked_out_along_a_row_or_down_a_column()
    {
        var o = Suppression.Apply(Shape([Row("A", 1, 32, 2, 10, 20), Row("B", 1, 60, 30, 20, 10), Row("C", 1, 45, 25, 10, 10)], 137, 57, 40, 40), 5);

        var grid = o.Rows.Select(r => r.Cells.Select(Hidden).ToList()).ToList();
        Assert.True(o.Rows.Single(r => r.Path[0].Key == "A").Cells[0][0].Value is null);
        Assert.All(grid, row => Assert.NotEqual(1, row.Count(h => h)));
        Assert.All(Enumerable.Range(0, 3), c => Assert.NotEqual(1, grid.Count(row => row[c])));
    }

    [Fact]
    public void Nothing_is_hidden_where_every_group_is_large_or_empty()
    {
        var o = Suppression.Apply(Shape([Row("A", 1, 8), Row("B", 1, 0)], 8), 5);
        Assert.Equal([8m, 0m], o.Rows.Select(r => r.Total[0].Value!.Value));
    }
}
