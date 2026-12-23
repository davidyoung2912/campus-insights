using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Cash applications for the two fixture properties (docs/kpi-fixtures.md section 13b): October has receipts of 1,000 (3 entries) and a reversal of 200 (1) at A; November has receipts of
/// 2,000 (4) at A, 500 (2) at B, and an adjustment of 50 (1) at A. Totals: receipts 3,500, reversals 200, net received 3,300, adjustments 50, 11 entries.
/// </summary>
public sealed class FixtureCashApplicationStore : ICashApplicationStore
{
    private static readonly IReadOnlyList<CashApplicationRow> Rows =
    [
        new(FinanceFixtures.A, FinanceFixtures.Oct, CashTypes.RentReceipt, "USD", 1_000m, 3),
        new(FinanceFixtures.A, FinanceFixtures.Oct, CashTypes.Reversal, "USD", 200m, 1),
        new(FinanceFixtures.A, FinanceFixtures.Nov, CashTypes.RentReceipt, "USD", 2_000m, 4),
        new(FinanceFixtures.B, FinanceFixtures.Nov, CashTypes.RentReceipt, "USD", 500m, 2),
        new(FinanceFixtures.A, FinanceFixtures.Nov, CashTypes.Adjustment, "USD", 50m, 1),
    ];

    public Task<CashApplicationFacts> CashAsync(long userKey, DateTime now, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter f, CancellationToken ct)
    {
        bool Visible(Guid p) => userKey == 102 && (f.PropertyId is null || f.PropertyId == p);
        return Task.FromResult(new CashApplicationFacts(
            FinanceFixtures.Properties.Where(p => Visible(p.PropertyId)).ToList(),
            Rows.Where(r => Visible(r.PropertyId) && r.MonthStart >= fromMonth && r.MonthStart <= toMonth).ToList()));
    }
}

public class CashApplicationCalculatorTests
{
    [Fact]
    public void Net_received_is_receipts_less_reversals_and_adjustments_stand_alone()
    {
        var t = CashApplicationCalculator.Totals([
            new(FinanceFixtures.A, FinanceFixtures.Oct, CashTypes.RentReceipt, "USD", 1_000m, 3),
            new(FinanceFixtures.A, FinanceFixtures.Oct, CashTypes.Reversal, "USD", 200m, 1),
            new(FinanceFixtures.A, FinanceFixtures.Oct, CashTypes.Adjustment, "USD", 50m, 1),
            new(FinanceFixtures.A, FinanceFixtures.Oct, CashTypes.Other, "USD", 7m, 1)]);
        Assert.Equal(1_000m, t.Receipts);
        Assert.Equal(200m, t.Reversals);
        Assert.Equal(800m, t.NetReceived);
        Assert.Equal(50m, t.Adjustments);
        Assert.Equal(7m, t.Other);
        Assert.Equal(6, t.Entries);
    }

    [Fact]
    public void A_month_or_property_without_rows_has_no_entries()
    {
        Assert.Equal(CashTotals.None, CashApplicationCalculator.Totals([]));
        var p = CashApplicationCalculator.Properties(FinanceFixtures.Properties, [new(FinanceFixtures.A, FinanceFixtures.Oct, CashTypes.RentReceipt, "USD", 10m, 1)]);
        Assert.True(p[0].HasData);
        Assert.False(p[1].HasData);
        var months = CashApplicationCalculator.Months(new FinancePeriod(FinanceFixtures.Oct, FinanceFixtures.Nov), []);
        Assert.Equal(2, months.Count);
        Assert.All(months, m => Assert.Equal(0, m.Totals.Entries));
    }
}

/// <summary>The NOI analysis, cash applications, one property's performance and the asset dashboard through the real pipeline over the fixtures.</summary>
public class AssetAndCashApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Period = "asOfDate=2026-12-06&fromDate=2026-10-01&toDate=2026-11-30";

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

    private static readonly string[] Paths =
    [
        "/api/v1/analytics/finance/noi", "/api/v1/analytics/finance/cash-applications", "/api/v1/dashboards/asset", $"/api/v1/assets/{FinanceFixtures.A}/performance",
    ];

    [Fact]
    public async Task These_routes_need_a_sign_in_and_finance_read()
    {
        var anonymous = factory.CreateClient();
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.Unauthorized, (await anonymous.GetAsync(p)).StatusCode);
        foreach (var who in new[] { "demo.marketing", "demo.coo", "demo.dataadmin" })
        {
            var c = await As(who);
            foreach (var p in Paths) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{p}?{Period}")).StatusCode);
        }
        var cfo = await As("demo.cfo");
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.OK, (await cfo.GetAsync($"{p}?{Period}")).StatusCode);
    }

    [Fact]
    public async Task Noi_analysis_returns_the_summary_figures_with_its_drivers_and_definition()
    {
        var c = await As("demo.cfo");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/finance/noi?{Period}"))).GetProperty("data");
        var noi = data.GetProperty("metrics").EnumerateArray().Single(m => m.GetProperty("code").GetString() == "FIN-003");
        Assert.Equal(135_000m, noi.GetProperty("value").GetDecimal());
        Assert.Equal(11_000m, data.GetProperty("noiVsBudget").GetProperty("amount").GetProperty("value").GetDecimal());
        Assert.True(data.GetProperty("driversReconcile").GetBoolean());
        Assert.Equal(data.GetProperty("noiVsBudget").GetProperty("amount").GetProperty("value").GetDecimal(), data.GetProperty("drivers").EnumerateArray().Sum(s => s.GetProperty("noiImpact").GetDecimal()));
        Assert.Contains("net of concessions", data.GetProperty("definition").GetString());
        Assert.Equal(2, data.GetProperty("months").GetArrayLength());
    }

    [Fact]
    public async Task Cash_applications_match_the_hand_totals_and_split_by_month_and_property()
    {
        var c = await As("demo.cfo");
        var body = await Json(await c.GetAsync($"/api/v1/analytics/finance/cash-applications?{Period}"));
        var data = body.GetProperty("data");
        var total = data.GetProperty("total");
        Assert.Equal(3_500m, total.GetProperty("receipts").GetDecimal());
        Assert.Equal(200m, total.GetProperty("reversals").GetDecimal());
        Assert.Equal(3_300m, total.GetProperty("netReceived").GetDecimal());
        Assert.Equal(50m, total.GetProperty("adjustments").GetDecimal());
        Assert.Equal(11, total.GetProperty("entries").GetInt32());
        var months = data.GetProperty("months");
        Assert.Equal(800m, months[0].GetProperty("totals").GetProperty("netReceived").GetDecimal());
        Assert.Equal(2_500m, months[1].GetProperty("totals").GetProperty("netReceived").GetDecimal());
        Assert.Equal(2, data.GetProperty("propertiesWithData").GetInt32());
        Assert.Contains("Adjustments", string.Join(" ", body.GetProperty("meta").GetProperty("warnings").EnumerateArray().Select(w => w.GetString())));
        Assert.Contains("not operating cash flow", data.GetProperty("definition").GetString());
    }

    [Fact]
    public async Task One_propertys_performance_is_scoped_to_that_property()
    {
        var c = await As("demo.cfo");
        var data = (await Json(await c.GetAsync($"/api/v1/assets/{FinanceFixtures.A}/performance?{Period}"))).GetProperty("data");
        Assert.Equal(FinanceFixtures.A, data.GetProperty("property").GetProperty("propertyId").GetGuid());
        Assert.Equal("NOI", data.GetProperty("lines").EnumerateArray().Last().GetProperty("key").GetString());
        Assert.Equal(2, data.GetProperty("months").GetArrayLength());
        Assert.Equal(data.GetProperty("onWatchlist").GetBoolean(), data.GetProperty("watchlistReasons").GetArrayLength() > 0);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/assets/{Guid.NewGuid()}/performance?{Period}")).StatusCode);
    }

    [Fact]
    public async Task The_asset_dashboard_carries_the_scorecard_watchlist_and_basis()
    {
        var c = await As("demo.cfo");
        var data = (await Json(await c.GetAsync($"/api/v1/dashboards/asset?{Period}"))).GetProperty("data");
        var keys = data.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()).ToList();
        Assert.Contains("asset-kpis", keys);
        Assert.Contains("asset-basis", keys);
        Assert.Contains("asset-watchlist", keys);
        Assert.Equal("ASSET", data.GetProperty("dashboardCode").GetString());
        // The fixture has no ledger a year earlier, so there is no same-store growth: the card is there, with no value.
        var growth = data.GetProperty("kpis").EnumerateArray().Single(k => k.GetProperty("key").GetString() == "noi-growth");
        Assert.False(growth.GetProperty("metric").TryGetProperty("value", out _));   // null values are omitted from the JSON
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/dashboards/asset?{Period}&propertyId={Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task No_response_contains_an_internal_key()
    {
        var c = await As("demo.cfo");
        foreach (var p in Paths)
            Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), await (await c.GetAsync($"{p}?{Period}")).Content.ReadAsStringAsync());
    }
}
