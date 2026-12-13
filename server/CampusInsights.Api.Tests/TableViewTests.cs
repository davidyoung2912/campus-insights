using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>"Export this view": reading and applying a table view, with no server.</summary>
public class TableViewRulesTests
{
    private static readonly IReadOnlyList<TableColumn> Cols =
    [
        new("status", "Status", "STATUS"), new("cost", "Cost", "CURRENCY"), new("due", "Due", "DATE"), new("open", "Open", "LINK"),
    ];

    private static IReadOnlyDictionary<string, object?> Row(string? s, double? n, string? d) => new Dictionary<string, object?> { ["status"] = s, ["cost"] = n, ["due"] = d };

    private static readonly IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows =
    [
        Row("Open", 100, "2026-01-05"), Row("Late", 500, "2026-02-10"), Row("Open", null, "2026-03-01"), Row("Done", 900, null),
    ];

    [Fact]
    public void No_text_is_no_view_and_bad_text_is_a_problem()
    {
        Assert.Equal((null, null), TableViewRules.Parse(null));
        Assert.NotNull(TableViewRules.Parse("{").Problem);
        Assert.NotNull(TableViewRules.Parse("[]").Problem);
        Assert.NotNull(TableViewRules.Parse("""{"nope":1}""").Problem);
        Assert.NotNull(TableViewRules.Parse("""{"rows":7}""").Problem);
        Assert.NotNull(TableViewRules.Parse("""{"sorts":[{"key":"a","dir":"up"}]}""").Problem);
        Assert.NotNull(TableViewRules.Parse("""{"sorts":[{"key":"a","dir":"asc"},{"key":"b","dir":"asc"},{"key":"c","dir":"asc"},{"key":"d","dir":"asc"}]}""").Problem);
        Assert.NotNull(TableViewRules.Parse("""{"columns":["a b"]}""").Problem);
        Assert.NotNull(TableViewRules.Parse(new string('x', TableViewRules.MaxJsonLength + 1)).Problem);
    }

    [Fact]
    public void A_view_naming_a_missing_column_or_a_filter_that_does_not_suit_is_refused()
    {
        string? Check(string json) => TableViewRules.Validate(TableViewRules.Parse(json).Spec!, Cols);
        Assert.Null(Check("""{"columns":["cost","status"],"sorts":[{"key":"cost","dir":"desc"}],"filters":{"cost":{"min":200},"status":{"values":["Open"]},"due":{"from":"2026-02-01"}},"rows":10}"""));
        Assert.NotNull(Check("""{"columns":["gone"]}"""));
        Assert.NotNull(Check("""{"sorts":[{"key":"gone","dir":"asc"}]}"""));
        Assert.NotNull(Check("""{"filters":{"gone":{"min":1}}}"""));
        Assert.NotNull(Check("""{"filters":{"status":{"min":1}}}"""));
        Assert.NotNull(Check("""{"filters":{"cost":{"values":["x"]}}}"""));
        Assert.NotNull(Check("""{"filters":{"open":{"values":["x"]}}}"""));
    }

    [Fact]
    public void Filters_keep_only_rows_with_a_matching_value()
    {
        List<object?> Costs(string json) => TableViewRules.Apply(TableViewRules.Parse(json).Spec!, Cols, Rows).Rows.Select(r => r["cost"]).ToList();
        Assert.Equal([100d, null], Costs("""{"filters":{"status":{"values":["Open"]}}}"""));
        Assert.Equal([500d, 900d], Costs("""{"filters":{"cost":{"min":200}}}"""));
        Assert.Equal([100d, 500d], Costs("""{"filters":{"cost":{"max":500}}}"""));
        Assert.Equal([500d, null], Costs("""{"filters":{"due":{"from":"2026-02-01"}}}"""));
        Assert.Equal([500d], Costs("""{"filters":{"status":{"values":["Open","Late"]},"cost":{"min":200}}}"""));
        Assert.Equal(4, Costs("""{"filters":{"cost":{}}}""").Count);
    }

    [Fact]
    public void Sorts_are_stable_with_missing_values_last_in_either_direction()
    {
        List<object?> Costs(string json) => TableViewRules.Apply(TableViewRules.Parse(json).Spec!, Cols, Rows).Rows.Select(r => r["cost"]).ToList();
        Assert.Equal([100d, 500d, 900d, null], Costs("""{"sorts":[{"key":"cost","dir":"asc"}]}"""));
        Assert.Equal([900d, 500d, 100d, null], Costs("""{"sorts":[{"key":"cost","dir":"desc"}]}"""));
        Assert.Equal([900d, 500d, 100d, null], Costs("""{"sorts":[{"key":"status","dir":"asc"},{"key":"cost","dir":"asc"}]}"""));
    }

    [Fact]
    public void Rows_are_cut_after_filter_and_sort_and_columns_follow_the_chosen_order()
    {
        var (cols, rows, notes) = TableViewRules.Apply(TableViewRules.Parse("""{"columns":["cost","status"],"sorts":[{"key":"cost","dir":"desc"}],"rows":10}""").Spec!, Cols, Rows);
        Assert.Equal(["cost", "status"], cols.Select(c => c.Key));
        Assert.Equal(4, rows.Count);
        Assert.Contains(notes, n => n.StartsWith("sorted by Cost descending"));
        var big = Enumerable.Range(0, 30).Select(i => Row("Open", i, "2026-01-01")).ToList();
        var cut = TableViewRules.Apply(TableViewRules.Parse("""{"sorts":[{"key":"cost","dir":"desc"}],"rows":10}""").Spec!, Cols, big);
        Assert.Equal(10, cut.Rows.Count);
        Assert.Equal(29d, cut.Rows[0]["cost"]);
        Assert.Contains(cut.Notes, n => n.Contains("first 10 of 30"));
    }
}

public class TableViewApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Url = "/api/v1/exports/table?dashboard=marketing&widget=marketing-channels&asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task A_view_is_applied_noted_and_checked()
    {
        var c = await As("demo.marketing");
        var ok = await c.GetAsync(Url + "&view=" + Uri.EscapeDataString("""{"rows":10}"""));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Contains("View:", Encoding.UTF8.GetString(await ok.Content.ReadAsByteArrayAsync()));
        var plain = await c.GetAsync(Url);
        Assert.DoesNotContain("View:", Encoding.UTF8.GetString(await plain.Content.ReadAsByteArrayAsync()));
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync(Url + "&view=" + Uri.EscapeDataString("""{"columns":["no_such_column"]}"""))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync(Url + "&view=%7B")).StatusCode);
    }
}
