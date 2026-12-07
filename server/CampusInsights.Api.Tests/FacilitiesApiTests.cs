using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The facilities and marketing endpoints through the real pipeline (auth, permissions, scope, problem details) over the fixture stores.</summary>
public class FacilitiesApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Query = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";

    private static readonly string[] FacilitiesPaths =
    [
        "/api/v1/analytics/facilities/work-orders", "/api/v1/analytics/facilities/turns", "/api/v1/analytics/facilities/availability-exposure", "/api/v1/dashboards/facilities",
    ];

    private static readonly string[] MarketingPaths = ["/api/v1/analytics/marketing/channels", "/api/v1/dashboards/marketing"];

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

    private static JsonElement Metric(JsonElement metrics, string code) => metrics.EnumerateArray().Single(m => m.GetProperty("code").GetString() == code);

    [Fact]
    public async Task Anonymous_callers_get_401()
    {
        var c = factory.CreateClient();
        foreach (var path in FacilitiesPaths.Concat(MarketingPaths)) Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Facilities_routes_need_operations_read_and_marketing_routes_need_leasing_read()
    {
        foreach (var who in new[] { "demo.cfo", "demo.dataadmin" })
        {
            var c = await As(who);
            foreach (var path in FacilitiesPaths.Concat(MarketingPaths)) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{path}?{Query}")).StatusCode);
        }
        var facilities = await As("demo.facilities");
        foreach (var path in FacilitiesPaths) Assert.Equal(HttpStatusCode.OK, (await facilities.GetAsync($"{path}?{Query}")).StatusCode);
        foreach (var path in MarketingPaths) Assert.Equal(HttpStatusCode.Forbidden, (await facilities.GetAsync($"{path}?{Query}")).StatusCode);
        var marketing = await As("demo.marketing");
        foreach (var path in MarketingPaths) Assert.Equal(HttpStatusCode.OK, (await marketing.GetAsync($"{path}?{Query}")).StatusCode);
        foreach (var path in FacilitiesPaths) Assert.Equal(HttpStatusCode.Forbidden, (await marketing.GetAsync($"{path}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task Work_orders_return_the_hand_calculated_values()
    {
        var c = await As("demo.coo");
        var body = await Json(await c.GetAsync($"/api/v1/analytics/facilities/work-orders?{Query}"));
        var data = body.GetProperty("data");
        var metrics = data.GetProperty("metrics");
        Assert.Equal(7m, Metric(metrics, "MNT-001").GetProperty("value").GetDecimal());
        Assert.Equal(0.6m, Metric(metrics, "MNT-003").GetProperty("value").GetDecimal());
        Assert.Equal(3.7m, Metric(metrics, "MNT-004").GetProperty("value").GetDecimal());
        Assert.Equal(6, data.GetProperty("overdueOpen").GetInt32());
        Assert.Equal(1, data.GetProperty("onHold").GetInt32());
        Assert.Equal(4, data.GetProperty("priorities").GetArrayLength());
        Assert.Equal(2, data.GetProperty("properties").GetArrayLength());
        Assert.Equal("ILLUSTRATIVE", body.GetProperty("meta").GetProperty("dataStatus").GetString());
    }

    [Fact]
    public async Task Turns_and_exposure_return_the_hand_calculated_values()
    {
        var c = await As("demo.coo");
        var turns = (await Json(await c.GetAsync($"/api/v1/analytics/facilities/turns?{Query}"))).GetProperty("data");
        Assert.Equal(10.6m, Metric(turns.GetProperty("metrics"), "MNT-006").GetProperty("value").GetDecimal());
        Assert.Equal(500m, Metric(turns.GetProperty("metrics"), "MNT-007").GetProperty("value").GetDecimal());
        Assert.Equal(0.9m, Metric(turns.GetProperty("metrics"), "MNT-008").GetProperty("value").GetDecimal());
        Assert.Equal(10m, turns.GetProperty("medianCycleDays").GetDecimal());
        var exposure = (await Json(await c.GetAsync($"/api/v1/analytics/facilities/availability-exposure?{Query}"))).GetProperty("data");
        Assert.Equal(2m, exposure.GetProperty("exposure").GetProperty("value").GetDecimal());
        Assert.Equal(5, exposure.GetProperty("overdueBeds").GetInt32() + exposure.GetProperty("dueSoonBeds").GetInt32());
    }

    [Fact]
    public async Task A_scoped_user_sees_only_their_property()
    {
        var c = await As("demo.facilities");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/facilities/work-orders?{Query}"))).GetProperty("data");
        Assert.Equal(4m, Metric(data.GetProperty("metrics"), "MNT-001").GetProperty("value").GetDecimal());
        Assert.Equal(1, data.GetProperty("properties").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/facilities/work-orders?{Query}&propertyId={FacilitiesFixtures.B}")).StatusCode);
    }

    [Fact]
    public async Task Marketing_channels_return_the_hand_calculated_values_and_the_attribution_basis()
    {
        var c = await As("demo.marketing");
        var body = await Json(await c.GetAsync($"/api/v1/analytics/marketing/channels?{Query}"));
        var data = body.GetProperty("data");
        Assert.Equal(1700m, Metric(data.GetProperty("metrics"), "MKT-001").GetProperty("value").GetDecimal());
        Assert.Equal(85m, Metric(data.GetProperty("metrics"), "MKT-004").GetProperty("value").GetDecimal());
        Assert.Contains("First-source attribution", data.GetProperty("attributionBasis").GetString());
        Assert.Equal(["WEB", "REF"], data.GetProperty("channels").EnumerateArray().Select(x => x.GetProperty("leadSourceCode").GetString()));
        Assert.Equal("USD", data.GetProperty("currencyCode").GetString());
    }

    [Fact]
    public async Task The_dashboards_carry_their_widgets()
    {
        var f = await As("demo.facilities");
        var fd = (await Json(await f.GetAsync($"/api/v1/dashboards/facilities?{Query}"))).GetProperty("data");
        var fk = fd.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()).ToList();
        Assert.Equal("FACILITIES", fd.GetProperty("dashboardCode").GetString());
        Assert.All(new[] { "facilities-kpis", "facilities-basis", "backlog-by-age", "priority-sla", "property-facilities" }, k => Assert.Contains(k, fk));
        var m = await As("demo.marketing");
        var md = (await Json(await m.GetAsync($"/api/v1/dashboards/marketing?{Query}"))).GetProperty("data");
        var mk = md.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()).ToList();
        Assert.All(new[] { "marketing-kpis", "marketing-basis", "channels-by-cost", "marketing-channels" }, k => Assert.Contains(k, mk));
    }

    [Fact]
    public async Task A_bad_period_is_a_400_and_an_unknown_property_a_404()
    {
        var c = await As("demo.coo");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/analytics/facilities/turns?asOfDate=2026-12-06&fromDate=2026-12-01&toDate=2026-11-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/analytics/marketing/channels?asOfDate=2026-12-06&toDate=2026-12-20")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/dashboards/facilities?{Query}&propertyId={Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task No_response_contains_an_internal_key()
    {
        var c = await As("demo.coo");
        foreach (var path in FacilitiesPaths.Concat(MarketingPaths))
        {
            var text = await (await c.GetAsync($"{path}?{Query}")).Content.ReadAsStringAsync();
            Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), text);
        }
    }

    [Fact]
    public void The_facilities_and_marketing_personas_are_configured()
    {
        Assert.Equal(["home", "facilities", "work", "me"], WorkspaceCatalog.Facilities.Tabs);
        Assert.Equal(["home", "marketing", "performance", "me"], WorkspaceCatalog.Marketing.Tabs);
        Assert.Same(WorkspaceCatalog.Facilities, WorkspaceCatalog.For("FACILITIES"));
        Assert.Same(WorkspaceCatalog.Marketing, WorkspaceCatalog.For("marketing"));
        var ops = new HashSet<string> { "OPERATIONS.READ", "PORTFOLIO.READ" };
        Assert.True(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Facilities, ops));
        Assert.False(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Marketing, ops));
        Assert.Equal(["home", "facilities", "me"], WorkspaceCatalog.NavigationFor(WorkspaceCatalog.Facilities, ops).Select(t => t.Key));
    }

    [Fact]
    public void The_dashboard_builder_never_invents_a_number()
    {
        var r = new FacilitiesService(new FixtureFacilitiesStore(), new FakeReferenceStore(), new SystemClockStub()).FacilitiesAsync(101, new DateOnly(2026, 12, 6), new DateOnly(2026, 9, 7),
            new DateOnly(2026, 12, 6), new(), CancellationToken.None).GetAwaiter().GetResult();
        var cards = FacilitiesDashboardBuilder.FacilitiesCards(r);
        Assert.Equal(6, cards.Count);
        Assert.Equal("WARNING", cards[0].Severity);
        Assert.Equal(7m, cards[0].Metric.Value);
        Assert.Contains("Median 10.0 days", cards[3].Subtitle);
    }
}

file sealed class SystemClockStub : IClock
{
    public DateTime UtcNow => new(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
}
