using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class TableTotalsTests
{
    private static IReadOnlyDictionary<string, object?> Row(string name, object? open, object? rate) => new Dictionary<string, object?> { ["name"] = name, ["open"] = open, ["rate"] = rate };

    private static DataTableWidget Table(IReadOnlyList<IReadOnlyDictionary<string, object?>> rows, int? total = null) =>
        new("T", [new TableColumn("name", "Name", "TEXT"), new TableColumn("open", "Open", "COUNT"), new TableColumn("rate", "Rate", "PERCENT")], rows, TotalRows: total ?? rows.Count);

    [Fact]
    public void Named_columns_are_summed_and_marked_and_a_rate_is_never_summed()
    {
        var t = TableTotals.WithSums(Table([Row("a", 3, 0.5m), Row("b", 4m, 0.25m)]), "open");
        Assert.Equal(7m, t.Totals!["open"]);
        Assert.False(t.Totals!.ContainsKey("rate"));
        Assert.Equal("SUM", t.Columns.Single(c => c.Key == "open").Aggregation);
        Assert.Null(t.Columns.Single(c => c.Key == "rate").Aggregation);
    }

    [Fact]
    public void A_blank_row_means_no_total_not_a_smaller_one() =>
        Assert.Null(TableTotals.WithSums(Table([Row("a", 3, null), Row("b", null, null)]), "open").Totals!["open"]);

    [Fact]
    public void A_table_cut_short_has_no_totals_row()
    {
        var t = TableTotals.WithSums(Table([Row("a", 3, null)], total: 9), "open");
        Assert.Null(t.Totals);
        Assert.All(t.Columns, c => Assert.Null(c.Aggregation));
    }

    [Fact]
    public void An_unknown_key_is_ignored_and_an_unknown_metric_code_throws()
    {
        Assert.Null(TableTotals.WithSums(Table([Row("a", 1, null)]), "missing").Totals);
        Assert.Throws<ArgumentException>(() => TableTotals.WithMetrics(Table([Row("a", 1, null)]), ("rate", "NOPE-999")));
    }
}
