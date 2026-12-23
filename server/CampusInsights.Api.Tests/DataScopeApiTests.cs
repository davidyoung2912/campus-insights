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
    public async Task A_saved_set_is_the_owners_and_holds_only_what_they_may_see()
    {
        const string sets = "/api/v1/datascope/sets";
        var analyst = await As("demo.analyst");
        var facilities = await As("demo.facilities");
        var both = new { name = "Both houses", propertyIds = new[] { FakeDataScopeStore.Alder, FakeDataScopeStore.Birch } };

        Assert.Equal(HttpStatusCode.BadRequest, (await facilities.PostAsJsonAsync(sets, both)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await analyst.PostAsJsonAsync(sets, new { name = "One", propertyIds = new[] { FakeDataScopeStore.Alder } })).StatusCode);

        var saved = (await Json(await analyst.PostAsJsonAsync(sets, both))).GetProperty("data").GetProperty("sets");
        var id = Assert.Single(saved.EnumerateArray()).GetProperty("setId").GetGuid();
        Assert.Empty((await Json(await facilities.GetAsync(sets))).GetProperty("data").GetProperty("sets").EnumerateArray());
        Assert.Equal(HttpStatusCode.NotFound, (await facilities.DeleteAsync($"{sets}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await analyst.DeleteAsync($"{sets}/{id}")).StatusCode);
    }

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
        Assert.Equal(["WORK", "RESULTS", "FUNNEL", "TURNS", "OCCUPANCY", "LEASES", "RECEIVABLES", "MARKETING", "RENEWALS", "SERVICE", "FEEDBACK"], catalogue.GetProperty("datasets").EnumerateArray().Select(d => d.GetProperty("code").GetString()));

        // Marketing holds DATASCOPE.USE and reads leasing only: no work, money or receivables, and a direct query of one is refused.
        var marketing = await As("demo.marketing");
        var theirs = (await Json(await marketing.GetAsync("/api/v1/datascope/datasets"))).GetProperty("data").GetProperty("datasets").EnumerateArray();
        var codes = theirs.Select(d => d.GetProperty("code").GetString()).ToList();
        Assert.Contains("FUNNEL", codes);
        Assert.DoesNotContain("WORK", codes);
        Assert.DoesNotContain("RESULTS", codes);
        Assert.DoesNotContain("RECEIVABLES", codes);
        Assert.Equal(HttpStatusCode.Forbidden, (await marketing.PostAsJsonAsync(Query, Spec())).StatusCode);

        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.investor")).GetAsync("/api/v1/datascope/datasets")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync(Query, Spec())).StatusCode);
    }

    [Fact]
    public async Task Money_figures_need_the_finance_permission()
    {
        var facilities = await As("demo.facilities");
        var dataset = Assert.Single((await Json(await facilities.GetAsync("/api/v1/datascope/datasets"))).GetProperty("data").GetProperty("datasets").EnumerateArray(),
            d => d.GetProperty("code").GetString() == "WORK");
        Assert.DoesNotContain(dataset.GetProperty("measures").EnumerateArray(), m => m.GetProperty("unit").GetString() == "CURRENCY");
        foreach (var measure in new[] { "COST", "COST_PER_ORDER" })
            Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync(Query, new { dataset = "WORK", rows = new[] { "VENDOR" }, measures = new[] { measure } })).StatusCode);
    }

    [Fact]
    public async Task Explain_and_ties_out_follow_the_same_permissions()
    {
        var facilities = await As("demo.facilities");
        var money = new { dataset = "RESULTS", measures = new[] { "EXPENSE" }, compare = "BUDGET" };
        var before = factory.DataScope.Queries.Count;
        Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync("/api/v1/datascope/explain", new { spec = money, measure = "EXPENSE" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync("/api/v1/datascope/tieout", money)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await (await As("demo.analyst")).PostAsJsonAsync("/api/v1/datascope/explain", new { spec = new { dataset = "WORK" }, measure = "ORDERS" })).StatusCode);
        Assert.Equal(before, factory.DataScope.Queries.Count);

        // Work measured by date opened is not how the facilities page counts it, so it says so and runs nothing.
        var tie = (await Json(await facilities.PostAsJsonAsync("/api/v1/datascope/tieout", Spec()))).GetProperty("data");
        Assert.Equal("NOT_COMPARABLE", tie.GetProperty("status").GetString());
        Assert.Equal(before, factory.DataScope.Queries.Count);
    }

    [Fact]
    public async Task The_records_behind_a_figure_follow_scope_cell_and_permissions()
    {
        const string Drill = "/api/v1/datascope/drillthrough";
        var cell = new[] { new { dimension = "CATEGORY", values = new[] { "HVAC" } } };
        var analyst = await As("demo.analyst");
        var all = (await Json(await analyst.PostAsJsonAsync(Drill, new { spec = Spec(), measure = "DAYS", cell }))).GetProperty("data");
        Assert.Equal(3, all.GetProperty("total").GetInt32());
        Assert.Contains("Cost", all.GetProperty("columns").EnumerateArray().Select(c => c.GetProperty("label").GetString()));
        Assert.StartsWith("/records/property/", all.GetProperty("rows")[0].GetProperty("route").GetString());

        // Facilities sees one property, and no money column.
        var facilities = await As("demo.facilities");
        var one = (await Json(await facilities.PostAsJsonAsync(Drill, new { spec = Spec(), measure = "ORDERS", cell }))).GetProperty("data");
        Assert.Equal(2, one.GetProperty("total").GetInt32());
        Assert.DoesNotContain("Cost", one.GetProperty("columns").EnumerateArray().Select(c => c.GetProperty("label").GetString()));

        var before = factory.DataScope.RecordQueries.Count;
        Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync(Drill, new { spec = Spec(), measure = "COST" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.marketing")).PostAsJsonAsync(Drill, new { spec = Spec(), measure = "ORDERS" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await analyst.PostAsJsonAsync(Drill, new { spec = Spec(), measure = "ORDERS", cell = new[] { new { dimension = "CATEGORY", values = new[] { "HVAC", "PLUMBING" } } } })).StatusCode);
        Assert.Equal(before, factory.DataScope.RecordQueries.Count);
    }

    [Fact]
    public async Task An_unknown_code_is_a_400_and_nothing_is_run()
    {
        var before = factory.DataScope.Queries.Count;
        var r = await (await As("demo.analyst")).PostAsJsonAsync(Query, new { dataset = "WORK", rows = new[] { "TenantName" }, measures = new[] { "ORDERS" } });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
        Assert.Equal(before, factory.DataScope.Queries.Count);
    }

    [Fact]
    public async Task A_method_runs_in_the_callers_scope_and_permissions()
    {
        const string Method = "/api/v1/datascope/method";
        var spec = new { dataset = "WORK", measures = new[] { "ORDERS" }, period = new { from = "2026-11-01", to = "2026-11-30" }, asOfDate = "2026-12-01" };

        var made = (await Json(await (await As("demo.analyst")).PostAsJsonAsync(Method, new { spec, method = "CONTRIBUTION", measure = "ORDERS" }))).GetProperty("data");
        Assert.Equal(["HVAC", "PLUMBING"], made.GetProperty("rows").EnumerateArray().Select(r => r.GetProperty("label").GetString()));

        var facilities = await As("demo.facilities");
        var one = (await Json(await facilities.PostAsJsonAsync(Method, new { spec, method = "COMPARE", measure = "ORDERS" }))).GetProperty("data");
        Assert.Equal("Alder House", Assert.Single(one.GetProperty("rows").EnumerateArray()).GetProperty("label").GetString());

        var before = factory.DataScope.Queries.Count;
        Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync(Method, new { spec = new { dataset = "RESULTS" }, method = "COMPARE", measure = "EXPENSE" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await facilities.PostAsJsonAsync(Method, new { spec, method = "GUESS", measure = "ORDERS" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await facilities.PostAsJsonAsync(Method, new { spec, method = "CONTRIBUTION", measure = "DAYS" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await facilities.PostAsJsonAsync(Method, new { spec, method = "COMPARE", measure = "ORDERS", field = "MONTH" })).StatusCode);
        Assert.Equal(before, factory.DataScope.Queries.Count);

        // The funnel and the pace are leasing methods; marketing may run them and facilities may not.
        Assert.Equal(HttpStatusCode.BadRequest, (await facilities.PostAsJsonAsync(Method, new { spec, method = "FUNNEL" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync(Method, new { spec = new { dataset = "FUNNEL" }, method = "PACE", measure = "PROSPECTS" })).StatusCode);
        var pace = (await Json(await (await As("demo.marketing")).PostAsJsonAsync(Method, new { spec = new { dataset = "FUNNEL" }, method = "PACE", measure = "PROSPECTS" }))).GetProperty("data");
        Assert.Equal("PACE", pace.GetProperty("method").GetString());
    }
}
