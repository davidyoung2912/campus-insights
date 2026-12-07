using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

public class ReferenceApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    [Fact]
    public async Task Anonymous_callers_get_401_everywhere()
    {
        var c = factory.CreateClient();
        foreach (var path in new[] { "/api/v1/me", "/api/v1/workspace", "/api/v1/navigation", "/api/v1/properties", "/api/v1/regions", "/api/v1/metric-definitions" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Me_lists_roles_permissions_and_scopes_by_public_id()
    {
        var c = await As("demo.analyst");
        var r = await c.GetAsync("/api/v1/me");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var data = (await Json(r)).GetProperty("data");
        Assert.Equal("ANALYST", data.GetProperty("activeRoleCode").GetString());
        Assert.Contains("PORTFOLIO.READ", data.GetProperty("permissions").EnumerateArray().Select(p => p.GetString()));
        Assert.Equal(FakeReferenceStore.EastRegion, data.GetProperty("scopes")[0].GetProperty("scopeId").GetGuid());
    }

    [Fact]
    public async Task A_data_administrator_can_see_identity_but_not_business_data()
    {
        var c = await As("demo.dataadmin");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/me")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/navigation")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/properties")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/regions")).StatusCode);
    }

    [Fact]
    public async Task Navigation_follows_permissions()
    {
        var analyst = await (await (await As("demo.analyst")).GetAsync("/api/v1/navigation")).Content.ReadFromJsonAsync<JsonElement>();
        var admin = await (await (await As("demo.dataadmin")).GetAsync("/api/v1/navigation")).Content.ReadFromJsonAsync<JsonElement>();
        var analystKeys = analyst.GetProperty("data").EnumerateArray().Select(i => i.GetProperty("key").GetString()!).ToArray();
        var adminKeys = admin.GetProperty("data").EnumerateArray().Select(i => i.GetProperty("key").GetString()!).ToArray();
        Assert.Equal(["home", "performance", "work", "analysis", "me"], analystKeys);
        Assert.Equal(["home", "me"], adminKeys);
    }

    [Fact]
    public async Task Properties_are_limited_to_the_callers_scope()
    {
        var analyst = await (await As("demo.analyst")).GetFromJsonAsync<JsonElement>("/api/v1/properties");
        var coo = await (await As("demo.coo")).GetFromJsonAsync<JsonElement>("/api/v1/properties");
        Assert.Equal(3, analyst.GetProperty("data").GetProperty("items").GetArrayLength());
        Assert.Equal(1, coo.GetProperty("data").GetProperty("items").GetArrayLength());
        Assert.Equal(1, coo.GetProperty("data").GetProperty("page").GetProperty("totalCount").GetInt32());
    }

    [Fact]
    public async Task An_out_of_scope_property_is_404_not_403()
    {
        var c = await As("demo.coo");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/v1/properties/{FakeReferenceStore.Harborstone}")).StatusCode);
        var denied = await c.GetAsync($"/api/v1/properties/{FakeReferenceStore.Lakeview}");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/properties/{Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/properties/{FakeReferenceStore.Lakeview}/inventory")).StatusCode);
    }

    [Fact]
    public async Task A_non_guid_property_id_never_reaches_the_handler()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/v1/properties/17")).StatusCode);
    }

    [Fact]
    public async Task Paging_uses_opaque_cursors_and_rejects_bad_input()
    {
        var c = await As("demo.analyst");
        var first = await c.GetFromJsonAsync<JsonElement>("/api/v1/properties?pageSize=2");
        var page = first.GetProperty("data").GetProperty("page");
        Assert.True(page.GetProperty("hasMore").GetBoolean());
        var cursor = page.GetProperty("nextCursor").GetString()!;
        var second = await c.GetFromJsonAsync<JsonElement>($"/api/v1/properties?pageSize=2&cursor={Uri.EscapeDataString(cursor)}");
        Assert.Equal(1, second.GetProperty("data").GetProperty("items").GetArrayLength());
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/properties?cursor=not-a-cursor!")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/properties?pageSize=0")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/properties?sort=PropertyName;DROP TABLE x")).StatusCode);
    }

    [Fact]
    public async Task Inventory_reports_illustrative_data_with_freshness()
    {
        var c = await As("demo.analyst");
        var root = await c.GetFromJsonAsync<JsonElement>($"/api/v1/properties/{FakeReferenceStore.Harborstone}/inventory?asOfDate=2026-10-15");
        Assert.Equal("ILLUSTRATIVE", root.GetProperty("meta").GetProperty("dataStatus").GetString());
        Assert.Equal("2026-10-15", root.GetProperty("data").GetProperty("asOfDate").GetString());
        Assert.True(root.GetProperty("meta").TryGetProperty("freshness", out _));
    }

    [Fact]
    public async Task Preferences_round_trip_and_reject_bad_names()
    {
        var c = await As("demo.analyst");
        var ok = await c.PutAsJsonAsync("/api/v1/me/preferences", new { preferences = new { theme = "dark", density = "compact" } });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var got = (await c.GetFromJsonAsync<JsonElement>("/api/v1/me/preferences")).GetProperty("data").GetProperty("preferences");
        Assert.Equal("dark", got.GetProperty("theme").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync("/api/v1/me/preferences", new { preferences = new Dictionary<string, string> { ["bad name!"] = "x" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync("/api/v1/me/preferences", new { })).StatusCode);
    }

    [Fact]
    public async Task Dashboard_layouts_are_per_user_and_only_for_held_roles()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/v1/me/dashboard-layouts/CFO")).StatusCode);
        var put = await c.PutAsJsonAsync("/api/v1/me/dashboard-layouts/ANALYST", new { personaCode = "ANALYST", layoutCode = "DEFAULT", layout = new { widgets = new[] { "occupancy" } } });
        Assert.Equal(HttpStatusCode.OK, put.StatusCode);
        var got = (await c.GetFromJsonAsync<JsonElement>("/api/v1/me/dashboard-layouts/ANALYST")).GetProperty("data");
        Assert.Equal("occupancy", got.GetProperty("layout").GetProperty("widgets")[0].GetString());
        var other = await As("demo.coo");
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/v1/me/dashboard-layouts/COO")).StatusCode);
        Assert.Empty((await other.GetFromJsonAsync<JsonElement>("/api/v1/me/dashboard-layouts/COO")).GetProperty("data").GetProperty("layout").EnumerateObject());
    }

    [Fact]
    public async Task Metric_definitions_validate_their_code()
    {
        var c = await As("demo.cfo");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/metric-definitions/occ-002")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/v1/metric-definitions/NOPE-1")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync("/api/v1/metric-definitions/a'b")).StatusCode);
    }
}
