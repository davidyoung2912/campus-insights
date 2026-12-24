using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Domain.DataScope;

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
    public async Task A_saved_analysis_is_private_until_shared_and_sharing_gives_no_access()
    {
        const string url = "/api/v1/datascope/analyses";
        var analyst = await As("demo.analyst");
        var marketing = await As("demo.marketing");
        object Save(string visibility) => new { name = "Cost by vendor", visibility, address = "d=WORK&m=ORDERS%2CDAYS&r=VENDOR" };

        var saved = (await Json(await analyst.PostAsJsonAsync(url, Save("PERSONAL")))).GetProperty("data");
        var id = saved.GetProperty("analysisId").GetGuid();
        Assert.True(saved.GetProperty("mine").GetBoolean());
        Assert.Equal(HttpStatusCode.NotFound, (await marketing.GetAsync($"{url}/{id}")).StatusCode);

        // Shared: it opens only for someone who could run it themselves, and only its owner changes it.
        Assert.Equal(HttpStatusCode.OK, (await analyst.PutAsJsonAsync($"{url}/{id}", Save("SHARED"))).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await marketing.GetAsync($"{url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await (await As("demo.facilities")).GetAsync($"{url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await marketing.DeleteAsync($"{url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await marketing.PostAsJsonAsync(url, Save("PERSONAL"))).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await analyst.DeleteAsync($"{url}/{id}")).StatusCode);
    }

    [Theory]
    [InlineData("d=WORK&m=ORDERS&asof=2026-11-01")]
    [InlineData("d=WORK&m=ORDERS&f=CATEGORY~%3Cb%3E")]
    [InlineData("d=NOPE&m=ORDERS")]
    [InlineData("d=WORK")]
    public async Task Only_an_analysis_address_is_kept(string address) =>
        Assert.Equal(HttpStatusCode.BadRequest, (await (await As("demo.analyst")).PostAsJsonAsync("/api/v1/datascope/analyses", new { name = "x", address })).StatusCode);

    [Fact]
    public async Task A_story_keeps_captioned_steps_and_a_starter_needs_the_publish_permission()
    {
        const string url = "/api/v1/datascope/analyses";
        var story = new { name = "Three steps", kind = "STORY", visibility = "PERSONAL", steps = new[] { new { address = "d=WORK&m=ORDERS", caption = "Where it starts" } } };
        var saved = (await Json(await (await As("demo.analyst")).PostAsJsonAsync(url, story))).GetProperty("data");
        Assert.Equal("Where it starts", saved.GetProperty("steps")[0].GetProperty("caption").GetString());
        var starter = new { name = "Start here", visibility = "STARTER", address = "d=WORK&m=ORDERS" };
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.facilities")).PostAsJsonAsync(url, starter)).StatusCode);
    }

    [Fact]
    public async Task Team_sharing_opens_for_that_role_only_and_a_changed_arrangement_is_kept()
    {
        const string url = "/api/v1/datascope/analyses";
        var analyst = await As("demo.analyst");
        var facilities = await As("demo.facilities");
        object Save(string address, string? role) => new { name = "Orders", visibility = "TEAM", teamRoleCode = role, address, description = "  Where orders sit  " };

        Assert.Equal(HttpStatusCode.BadRequest, (await analyst.PostAsJsonAsync(url, Save("d=WORK&m=ORDERS", "NOBODY"))).StatusCode);
        var saved = (await Json(await analyst.PostAsJsonAsync(url, Save("d=WORK&m=ORDERS", "FACILITIES")))).GetProperty("data");
        var id = saved.GetProperty("analysisId").GetGuid();
        Assert.Equal("Where orders sit", saved.GetProperty("description").GetString());
        Assert.Equal(HttpStatusCode.OK, (await facilities.GetAsync($"{url}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await (await As("demo.marketing")).GetAsync($"{url}/{id}")).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await analyst.PutAsJsonAsync($"{url}/{id}", Save("d=WORK&m=ORDERS&r=VENDOR", "FACILITIES"))).StatusCode);
        var versions = (await Json(await analyst.GetAsync($"{url}/{id}/versions"))).GetProperty("data").GetProperty("versions");
        Assert.Equal("d=WORK&m=ORDERS", versions[0].GetProperty("address").GetString());
        Assert.Equal(HttpStatusCode.NotFound, (await facilities.GetAsync($"{url}/{id}/versions")).StatusCode);
    }

    [Fact]
    public void Every_dataset_has_an_owner_and_only_a_certified_metric_is_labelled_certified()
    {
        foreach (var dataset in DataScopeRegistry.Datasets)
        {
            Assert.True(FigureRules.Owners.ContainsKey(dataset.Code), dataset.Code);
            foreach (var measure in dataset.Measures.Where(m => m.MetricCode is null))
                Assert.Equal(FigureCertifications.NotCertified, FigureRules.Describe(dataset, measure, null).Certification);
        }
    }

    [Fact]
    public async Task An_export_is_the_exporters_own_result()
    {
        var response = await (await As("demo.analyst")).PostAsJsonAsync("/api/v1/datascope/export", new { spec = Spec(), format = "CSV" });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var text = await response.Content.ReadAsStringAsync();
        Assert.Contains("Alder House", text);
        Assert.Contains("Grand total", text);
        Assert.Contains("Freshness:", text);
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
