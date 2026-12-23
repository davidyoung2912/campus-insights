using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

public class DataScopeApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Query = "/api/v1/datascope/query";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private static object Spec(string[]? columns = null) => new
    {
        dataset = "WORK", rows = new[] { "PROPERTY" }, columns, measures = new[] { "ORDERS", "DAYS" },
        period = new { from = "2026-11-01", to = "2026-11-30" }, asOfDate = "2026-12-01",
    };

    private static decimal? Value(JsonElement cell) => cell.TryGetProperty("value", out var v) ? v.GetDecimal() : null;

    [Fact]
    public async Task Each_account_sees_its_own_scope_with_subtotals_and_ratios()
    {
        var all = (await Json(await (await As("demo.analyst")).PostAsJsonAsync(Query, Spec(["CATEGORY"])))).GetProperty("data");
        Assert.Equal(2, all.GetProperty("propertiesInScope").GetInt32());
        Assert.Equal(5m, Value(all.GetProperty("grandTotal")[0]));
        Assert.Equal(6m, Value(all.GetProperty("grandTotal")[1])); // (2 + 4 + 12) / 3
        Assert.Equal(["HVAC", "PLUMBING"], all.GetProperty("columns").EnumerateArray().Select(c => c.GetProperty("path")[0].GetProperty("key").GetString()));
        Assert.Equal(2, all.GetProperty("rows").GetArrayLength());

        var one = (await Json(await (await As("demo.facilities")).PostAsJsonAsync(Query, Spec()))).GetProperty("data");
        Assert.Equal(1, one.GetProperty("propertiesInScope").GetInt32());
        Assert.Equal(3m, Value(one.GetProperty("grandTotal")[0]));
        Assert.Equal("Alder House", Assert.Single(one.GetProperty("rows").EnumerateArray()).GetProperty("path")[0].GetProperty("label").GetString());
    }

    [Fact]
    public async Task The_catalogue_and_queries_follow_permissions()
    {
        var catalogue = (await Json(await (await As("demo.analyst")).GetAsync("/api/v1/datascope/datasets"))).GetProperty("data");
        Assert.Equal("WORK", Assert.Single(catalogue.GetProperty("datasets").EnumerateArray()).GetProperty("code").GetString());

        // Marketing holds DATASCOPE.USE and no operations permission: no dataset, and a direct query is refused.
        var marketing = await As("demo.marketing");
        Assert.Empty((await Json(await marketing.GetAsync("/api/v1/datascope/datasets"))).GetProperty("data").GetProperty("datasets").EnumerateArray());
        Assert.Equal(HttpStatusCode.Forbidden, (await marketing.PostAsJsonAsync(Query, Spec())).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.investor")).GetAsync("/api/v1/datascope/datasets")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync(Query, Spec())).StatusCode);
    }

    [Fact]
    public async Task Money_figures_need_the_finance_permission()
    {
        var facilities = await As("demo.facilities");
        var dataset = Assert.Single((await Json(await facilities.GetAsync("/api/v1/datascope/datasets"))).GetProperty("data").GetProperty("datasets").EnumerateArray());
        Assert.DoesNotContain(dataset.GetProperty("measures").EnumerateArray(), m => m.GetProperty("unit").GetString() == "CURRENCY");
        foreach (var measure in new[] { "COST", "COST_PER_ORDER" })
            Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync(Query, new { dataset = "WORK", rows = new[] { "VENDOR" }, measures = new[] { measure } })).StatusCode);
    }

    [Fact]
    public async Task An_unknown_code_is_a_400_and_nothing_is_run()
    {
        var before = factory.DataScope.Queries.Count;
        var r = await (await As("demo.analyst")).PostAsJsonAsync(Query, new { dataset = "WORK", rows = new[] { "TenantName" }, measures = new[] { "ORDERS" } });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(before, factory.DataScope.Queries.Count);
    }
}
