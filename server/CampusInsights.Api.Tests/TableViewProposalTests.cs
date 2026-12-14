using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Table experience P8: Winston's proposal to arrange a table. Display state only, checked against the table's own columns.</summary>
public class TableViewProposalTests
{
    private static readonly IReadOnlyList<TableViewColumn> Columns =
    [
        new("property", "Property", "TEXT"),
        new("status", "Status", "STATUS"),
        new("cost", "Cost", "CURRENCY"),
        new("due", "Due", "DATE"),
        new("open", "Open", "LINK"),
    ];

    private static string? Problem(TableViewParams v) => TableViewProposalRules.Describe(v).Problem;

    [Fact]
    public void A_sort_a_filter_and_rows_are_described_in_words()
    {
        var v = new TableViewParams(Columns,
            Sorts: [new("cost", "desc")],
            Filters: [new("status", "VALUES", ["Late", "Open"]), new("cost", "RANGE", Min: 500)],
            Rows: 10);
        var (lines, problem) = TableViewProposalRules.Describe(v);
        Assert.Null(problem);
        Assert.Contains("Sorts by Cost (highest first).", lines);
        Assert.Contains("Keeps rows where Status is Late or Open.", lines);
        Assert.Contains("Keeps rows where Cost is at least 500.", lines);
        Assert.Contains("Shows the first 10 rows.", lines);
    }

    [Fact]
    public void Nothing_requested_or_no_table_is_a_plain_problem()
    {
        Assert.NotNull(Problem(new TableViewParams()));
        Assert.NotNull(Problem(new TableViewParams(Columns)));
    }

    [Fact]
    public void A_column_the_table_does_not_have_is_refused_everywhere()
    {
        Assert.NotNull(Problem(new TableViewParams(Columns, Sorts: [new("salary", "asc")])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("salary", "RANGE", Min: 1)])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Hidden: ["salary"])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Shown: ["salary"])));
    }

    [Fact]
    public void A_key_that_is_not_a_plain_column_key_is_refused()
    {
        var odd = new List<TableViewColumn> { new("x; DROP TABLE", "Bad", "TEXT") };
        Assert.NotNull(Problem(new TableViewParams(odd, Rows: 10)));
    }

    [Fact]
    public void Sorts_are_limited_and_need_a_direction()
    {
        Assert.NotNull(Problem(new TableViewParams(Columns, Sorts: [new("cost", "up")])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Sorts: [new("cost", "asc"), new("cost", "desc")])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Sorts: [new("property", "asc"), new("status", "asc"), new("cost", "asc"), new("due", "asc")])));
    }

    [Fact]
    public void A_filter_must_be_the_kind_the_column_allows()
    {
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("cost", "VALUES", ["1"])])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("status", "RANGE", Min: 1)])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("open", "VALUES", ["x"])])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("cost", "RANGE", Min: 9, Max: 1)])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("due", "DATES", From: "next week")])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("due", "DATES", From: "2026-12-31", To: "2026-01-01")])));
        Assert.Null(Problem(new TableViewParams(Columns, Filters: [new("due", "DATES", From: "2026-01-01")])));
    }

    [Fact]
    public void Value_lists_and_names_are_capped()
    {
        var many = Enumerable.Range(0, TableViewProposalRules.MaxValues + 1).Select(i => $"v{i}").ToList();
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("status", "VALUES", many)])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Filters: [new("status", "VALUES", [])])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Rows: 10, Name: new string('n', TableViewProposalRules.MaxNameChars + 1))));
        Assert.NotNull(Problem(new TableViewParams(Columns, Rows: 10, Name: "  ")));
        Assert.Null(Problem(new TableViewParams(Columns, Rows: 10, Name: "My late items")));
    }

    [Fact]
    public void Rows_are_ten_twenty_five_or_all()
    {
        Assert.Null(Problem(new TableViewParams(Columns, Rows: 0)));
        Assert.Null(Problem(new TableViewParams(Columns, Rows: 25)));
        Assert.NotNull(Problem(new TableViewParams(Columns, Rows: 7)));
    }

    [Fact]
    public void At_least_one_column_stays_and_none_is_hidden_and_shown()
    {
        Assert.NotNull(Problem(new TableViewParams(Columns, Hidden: ["property", "status", "cost", "due", "open"])));
        Assert.NotNull(Problem(new TableViewParams(Columns, Hidden: ["cost"], Shown: ["cost"])));
        Assert.Null(Problem(new TableViewParams(Columns, Hidden: ["cost"])));
    }

    [Fact]
    public void The_proposal_needs_no_permission_and_writes_nothing()
    {
        var none = new HashSet<string>();
        var (preview, problem) = WinstonProposalRules.Preview(ProposalKinds.TableView, new ProposalParams(View: new TableViewParams(Columns, Sorts: [new("cost", "desc")])), none, none);
        Assert.Null(problem);
        Assert.Equal(ProposalEffects.Display, preview!.Effect);
        Assert.Equal(0, preview.Tier);
        Assert.Contains("Cost", preview.Lines[0]);
        Assert.Contains(ProposalKinds.TableView, WinstonProposalCatalogue.Offered("finance", none, none));
        Assert.DoesNotContain(ProposalKinds.TableView, WinstonProposalCatalogue.Offered("finance", none, new HashSet<string> { ProposalKinds.TableView }));
    }
}
