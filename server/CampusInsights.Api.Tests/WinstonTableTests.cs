using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Winston context, W3: the table state is display state only, checked and worded by the server (docs/winston-context-plan.md).</summary>
public class WinstonTableTests
{
    private static string Known => AiTableWidgets.ReadableKeys[0];

    private static (WinstonTableState? State, string? Problem) Check(string? key, IReadOnlyList<(string?, string?, string?)>? sorts = null,
        IReadOnlyList<(string?, string?, string?, IReadOnlyList<string>?, decimal?, decimal?, string?, string?)>? filters = null, int? shown = null, int? of = null) => WinstonTableRules.Check(key, sorts, filters, shown, of);

    [Fact]
    public void Nothing_sent_or_an_unknown_table_is_no_state()
    {
        foreach (var key in new string?[] { null, "  ", "not-a-table" })
        {
            var (state, problem) = Check(key);
            Assert.Null(state);
            Assert.Null(problem);
        }
    }

    [Fact]
    public void A_malformed_key_or_row_count_is_refused()
    {
        Assert.NotNull(Check("bad key!").Problem);
        Assert.NotNull(Check(Known, shown: 5, of: 3).Problem);
        Assert.NotNull(Check(Known, shown: -1).Problem);
    }

    [Fact]
    public void Sorts_and_filters_are_cleaned_and_unusable_ones_dropped()
    {
        var (state, problem) = Check(Known,
            [("balance", "Balance", "DESC"), ("1bad", "x", "asc"), ("name", "Name", "sideways")],
            [("status", "Status", "values", new[] { "Late", "  ", "Open" }, null, null, null, null), ("amount", "Amount", "range", null, null, null, null, null), ("due", "Due", "dates", null, null, null, "2026-12-01", null)]);
        Assert.Null(problem);
        Assert.Equal([new WinstonTableSort("balance", "Balance", "desc")], state!.Sorts);
        Assert.Equal(2, state.Filters.Count);
        Assert.Equal(["Late", "Open"], state.Filters[0].Values);
        Assert.Equal("2026-12-01", state.Filters[1].From);
    }

    [Fact]
    public void Too_many_or_bad_dates_are_refused()
    {
        Assert.NotNull(Check(Known, sorts: Enumerable.Range(0, 4).Select(i => ((string?)("c" + i), (string?)"C", (string?)"asc")).ToList()).Problem);
        Assert.NotNull(Check(Known, filters: [("due", "Due", "DATES", null, null, null, "tomorrow", null)]).Problem);
        Assert.NotNull(Check(Known, filters: [("s", "S", "VALUES", Enumerable.Range(0, 31).Select(i => "v" + i).ToList(), null, null, null, null)]).Problem);
    }

    [Fact]
    public void The_sentence_is_product_text_and_says_when_rows_are_hidden()
    {
        var (state, _) = Check(Known, [("balance", "Balance", "desc")], [("status", "Status", "VALUES", new[] { "Late" }, null, null, null, null), ("amount", "Amount", "RANGE", null, 100m, null, null, null)], 4, 12);
        var text = WinstonTableRules.Describe(state)!;
        Assert.Contains("sorted by Balance descending", text);
        Assert.Contains("Status is \"Late\"", text);
        Assert.Contains("Amount at least 100", text);
        Assert.Contains("showing 4 of 12 rows", text);
    }

    [Fact]
    public void A_table_at_its_defaults_says_nothing()
    {
        var (state, _) = Check(Known, shown: 12, of: 12);
        Assert.Null(WinstonTableRules.Describe(state));
        Assert.Null(WinstonTableRules.Describe(null));
    }
}
