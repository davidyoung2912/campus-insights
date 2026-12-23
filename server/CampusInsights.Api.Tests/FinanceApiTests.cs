using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Tests;

/// <summary>The finance endpoints through the real pipeline (auth, permissions, problem details) over the fixture store.</summary>
public class FinanceApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Period = "asOfDate=2026-12-06&fromDate=2026-10-01&toDate=2026-11-30";

    private static readonly string[] Paths =
    [
        "/api/v1/analytics/finance/summary", "/api/v1/analytics/finance/profit-and-loss", "/api/v1/analytics/finance/variance-bridge",
        "/api/v1/analytics/finance/account-detail", "/api/v1/analytics/receivables/aging", "/api/v1/dashboards/finance",
    ];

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
    public async Task Anonymous_callers_get_401_on_every_finance_route()
    {
        var c = factory.CreateClient();
        foreach (var path in Paths) Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Finance_routes_need_finance_read()
    {
        foreach (var who in new[] { "demo.marketing", "demo.coo", "demo.dataadmin" })
        {
            var c = await As(who);
            foreach (var path in Paths) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{path}?{Period}")).StatusCode);
        }
        var cfo = await As("demo.cfo");
        foreach (var path in Paths) Assert.Equal(HttpStatusCode.OK, (await cfo.GetAsync($"{path}?{Period}")).StatusCode);
    }

    [Fact]
    public async Task Summary_returns_the_hand_calculated_values_with_its_basis()
    {
        var c = await As("demo.cfo");
        var body = await Json(await c.GetAsync($"/api/v1/analytics/finance/summary?{Period}"));
        var data = body.GetProperty("data");
        Assert.Equal(135_000m, Metric(data.GetProperty("metrics"), "FIN-003").GetProperty("value").GetDecimal());
        Assert.Equal(0.487365m, Math.Round(Metric(data.GetProperty("metrics"), "FIN-004").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(900m, Metric(data.GetProperty("metrics"), "FIN-012").GetProperty("value").GetDecimal());
        Assert.Equal(11_000m, data.GetProperty("noiVsBudget").GetProperty("amount").GetProperty("value").GetDecimal());
        Assert.Equal("FAVORABLE", data.GetProperty("noiVsBudget").GetProperty("favorability").GetString());
        Assert.Equal(7_000m, data.GetProperty("noiVsForecast").GetProperty("amount").GetProperty("value").GetDecimal());
        Assert.Equal(2, data.GetProperty("months").GetArrayLength());
        var basis = data.GetProperty("basis");
        Assert.Equal("USD", basis.GetProperty("currencyCode").GetString());
        Assert.Equal("2026-10-01", basis.GetProperty("periodStart").GetString());
        Assert.Equal("2026-11-30", basis.GetProperty("periodEnd").GetString());
        Assert.Equal("CERTIFIED", basis.GetProperty("certification").GetString());
        Assert.Equal("FX-BUDGET-V1", basis.GetProperty("budgetVersions")[0].GetString());
        Assert.Equal("ILLUSTRATIVE", body.GetProperty("meta").GetProperty("dataStatus").GetString());
    }

    [Fact]
    public async Task The_bridge_parts_add_up_to_the_total_in_the_response()
    {
        var c = await As("demo.cfo");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/finance/variance-bridge?{Period}"))).GetProperty("data");
        Assert.True(data.GetProperty("reconciles").GetBoolean());
        var sum = data.GetProperty("steps").EnumerateArray().Sum(s => s.GetProperty("noiImpact").GetDecimal());
        Assert.Equal(data.GetProperty("variance").GetDecimal(), sum);
        Assert.Equal("FIN-007", data.GetProperty("metricCode").GetString());
    }

    [Fact]
    public async Task Profit_and_loss_account_detail_and_receivables_answer()
    {
        var c = await As("demo.cfo");
        var pnl = (await Json(await c.GetAsync($"/api/v1/analytics/finance/profit-and-loss?{Period}"))).GetProperty("data");
        Assert.Equal("NOI", pnl.GetProperty("lines").EnumerateArray().Last().GetProperty("key").GetString());
        var accounts = (await Json(await c.GetAsync($"/api/v1/analytics/finance/account-detail?{Period}"))).GetProperty("data");
        Assert.Equal(4, accounts.GetProperty("rows").GetArrayLength());
        var ar = (await Json(await c.GetAsync("/api/v1/analytics/receivables/aging?asOfDate=2026-12-06"))).GetProperty("data");
        Assert.Equal(95_000m, ar.GetProperty("balance").GetProperty("value").GetDecimal());
        Assert.Equal(5, ar.GetProperty("buckets").GetArrayLength());
        Assert.Equal("2026-11-30", ar.GetProperty("snapshotDate").GetString());
    }

    [Fact]
    public async Task The_dashboard_carries_the_finance_widgets()
    {
        var c = await As("demo.cfo");
        var data = (await Json(await c.GetAsync($"/api/v1/dashboards/finance?{Period}"))).GetProperty("data");
        var keys = data.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()).ToList();
        Assert.Contains("finance-kpis", keys);
        Assert.Contains("noi-bridge", keys);
        Assert.Contains("account-detail", keys);
    }

    [Fact]
    public async Task An_unknown_or_out_of_scope_property_is_a_404_that_reveals_nothing()
    {
        var c = await As("demo.cfo");
        foreach (var path in Paths)
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"{path}?{Period}&propertyId={Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task A_backwards_period_is_a_400()
    {
        var c = await As("demo.cfo");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/analytics/finance/summary?asOfDate=2026-12-06&fromDate=2026-11-01&toDate=2026-09-30")).StatusCode);
    }

    [Fact]
    public async Task No_finance_response_contains_an_internal_key()
    {
        var c = await As("demo.cfo");
        foreach (var path in Paths)
        {
            var text = await (await c.GetAsync($"{path}?{Period}")).Content.ReadAsStringAsync();
            Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), text);
        }
    }
}
