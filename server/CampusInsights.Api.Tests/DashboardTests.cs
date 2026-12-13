using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The pure parts: how a metric becomes a card, and how the quality of several parts is combined.</summary>
public class DashboardBuilderTests
{
    private static PaceComparison Prior(decimal now, decimal before, decimal delta) =>
        new(new MetricValue(MetricRegistry.LeasingPace, now), new MetricValue(MetricRegistry.LeasingPace, before), new MetricValue(MetricRegistry.PriorYearPaceDelta, delta), 2);

    [Fact]
    public void A_pace_ahead_of_last_year_is_up_and_favourable()
    {
        var m = DashboardBuilder.Metric(new MetricValue(MetricRegistry.LeasingPace, 0.6m, 600, 1000), MetricStatus.Synthetic, Prior(0.6m, 0.5m, 10m));
        Assert.Equal("UP", m.Trend);
        Assert.Equal("FAVORABLE", m.Favorability);
        Assert.Equal(10m, m.Variance);
        Assert.Equal("PERCENT_POINTS", m.VarianceUnit);
        Assert.Equal(0.5m, m.PriorValue);
        Assert.Equal("CERTIFIED", m.CertificationStatus);
    }

    [Fact]
    public void A_pace_behind_last_year_is_down_and_unfavourable_and_a_flat_one_is_neutral()
    {
        var behind = DashboardBuilder.Metric(new MetricValue(MetricRegistry.LeasingPace, 0.4m), MetricStatus.Synthetic, Prior(0.4m, 0.5m, -10m));
        Assert.Equal(("DOWN", "UNFAVORABLE"), (behind.Trend, behind.Favorability));
        var flat = DashboardBuilder.Metric(new MetricValue(MetricRegistry.LeasingPace, 0.5m), MetricStatus.Synthetic, Prior(0.5m, 0.5m, 0m));
        Assert.Equal(("FLAT", "NEUTRAL"), (flat.Trend, flat.Favorability));
    }

    [Fact]
    public void A_metric_without_a_value_keeps_its_reason_and_a_missing_comparison_says_so()
    {
        var none = new PaceComparison(MetricValue.Unavailable("LEA-010", UnavailableReason.NoData), MetricValue.Unavailable("LEA-010", UnavailableReason.NoData),
            MetricValue.Unavailable("LEA-012", UnavailableReason.NoData), 0);
        var m = DashboardBuilder.Metric(MetricValue.Unavailable(MetricRegistry.LeasingPace, UnavailableReason.NoData), MetricStatus.Failed, none);
        Assert.Null(m.Value);
        Assert.Null(m.Variance);
        Assert.Equal("NoData", m.UnavailableReason);
        Assert.Contains("No prior-year comparison", m.ComparisonLabel);
    }

    [Fact]
    public void A_provisional_status_makes_the_metric_provisional()
    {
        Assert.Equal("PROVISIONAL", DashboardBuilder.Metric(new MetricValue(MetricRegistry.CancellationRate, 0.06m), MetricStatus.Provisional).CertificationStatus);
    }

    [Fact]
    public void The_page_takes_the_weakest_status_and_freshness_and_keeps_each_warning_once()
    {
        var good = new AnalyticsQuality(MetricStatus.Synthetic, new DataFreshness(DataStatuses.Current), ["a"]);
        var partial = new AnalyticsQuality(MetricStatus.Partial, new DataFreshness(DataStatuses.Partial), ["a", "b"]);
        var stale = new AnalyticsQuality(MetricStatus.Stale, new DataFreshness(DataStatuses.Stale), []);
        var merged = DashboardService.Merge([good, partial, stale]);
        Assert.Equal(MetricStatus.Stale, merged.Status);
        Assert.Equal(DataStatuses.Stale, merged.Freshness.Status);
        Assert.Equal(new[] { "a", "b" }, merged.Warnings.ToArray());
        Assert.Equal(MetricStatus.Synthetic, DashboardService.Merge([good, good]).Status);
    }
}

/// <summary>The three dashboards through the real pipeline over the fixture stores: values from the hand calculation, scope, permissions, no internal keys.</summary>
public class DashboardApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string AsOf = "asOfDate=2026-10-31";
    private static readonly string[] Paths = ["/api/v1/dashboards/leasing", "/api/v1/dashboards/regional", $"/api/v1/dashboards/property?propertyId={KpiFixtures.S}"];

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

    private static JsonElement Kpi(JsonElement data, string key) => data.GetProperty("kpis").EnumerateArray().Single(k => k.GetProperty("key").GetString() == key);

    private static JsonElement Widget(JsonElement data, string key) => data.GetProperty("widgets").EnumerateArray().Single(w => w.GetProperty("key").GetString() == key);

    private static string Url(string path, string query) => path.Contains('?') ? $"{path}&{query}" : $"{path}?{query}";

    [Fact]
    public async Task Anonymous_callers_get_401_and_users_without_leasing_read_get_403()
    {
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(p)).StatusCode);
        foreach (var who in new[] { "demo.cfo", "demo.dataadmin" })
        {
            var c = await As(who);
            foreach (var p in Paths) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(Url(p, AsOf))).StatusCode);
        }
    }

    [Fact]
    public async Task The_trend_window_is_twelve_or_twenty_four_months_and_nothing_else()
    {
        var c = await As("demo.analyst");
        foreach (var p in Paths)
        {
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(Url(Url(p, AsOf), "trendMonths=12"))).StatusCode);
            Assert.Equal(HttpStatusCode.OK, (await c.GetAsync(Url(Url(p, AsOf), "trendMonths=24"))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync(Url(Url(p, AsOf), "trendMonths=18"))).StatusCode);
            Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync(Url(Url(p, AsOf), "trendMonths=0"))).StatusCode);
        }
    }

    [Fact]
    public async Task The_leasing_dashboard_carries_the_calculated_pace_with_its_prior_year_change()
    {
        var c = await As("demo.analyst");
        var r = await c.GetAsync(Url(Paths[0], AsOf));
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await Json(r);
        var data = body.GetProperty("data");
        Assert.Equal("LEASING", data.GetProperty("dashboardCode").GetString());
        var pace = Kpi(data, "pace").GetProperty("metric");
        Assert.Equal("LEA-010", pace.GetProperty("code").GetString());
        Assert.Equal(0.617834m, Math.Round(pace.GetProperty("value").GetDecimal(), 6));
        Assert.Equal(6.153846m, Math.Round(pace.GetProperty("variance").GetDecimal(), 6));
        Assert.Equal("UP", pace.GetProperty("trend").GetString());
        Assert.Equal("FAVORABLE", pace.GetProperty("favorability").GetString());
        Assert.Equal("PARTIAL", body.GetProperty("meta").GetProperty("dataStatus").GetString());
        Assert.NotEmpty(body.GetProperty("meta").GetProperty("warnings").EnumerateArray());
        Assert.Equal("1.0", body.GetProperty("meta").GetProperty("metricDefinitionVersion").GetString());
    }

    [Fact]
    public async Task The_leasing_dashboard_has_the_curve_the_ranking_the_funnel_and_the_stage_chart()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync(Url(Paths[0], AsOf)))).GetProperty("data");
        var curve = Widget(data, "pace-curve").GetProperty("chart");
        Assert.Equal("LINE", curve.GetProperty("widgetType").GetString());
        Assert.Equal(2, curve.GetProperty("series").GetArrayLength());
        Assert.Equal(["365", "270"], curve.GetProperty("series")[0].GetProperty("points").EnumerateArray().Select(p => p.GetProperty("x").GetString()!).ToArray());

        var items = Widget(data, "pace-ranking").GetProperty("items").EnumerateArray().ToList();
        Assert.Equal("Strong", items[0].GetProperty("label").GetString());
        Assert.Equal(0.78m, items[0].GetProperty("value").GetDecimal());
        Assert.StartsWith("/performance/properties/", items[0].GetProperty("route").GetString());
        Assert.Equal(KpiFixtures.S, items[0].GetProperty("propertyId").GetGuid());
        Assert.False(items[^1].TryGetProperty("value", out var v) && v.ValueKind == JsonValueKind.Number);   // no pace: no number, never 0

        Assert.Equal("TABLE", Widget(data, "funnel").GetProperty("widgetType").GetString());
        Assert.Equal("BAR", Widget(data, "stage-aging").GetProperty("chart").GetProperty("widgetType").GetString());
        var ordered = data.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("priority").GetInt32()).ToList();
        Assert.Equal(ordered.Order().ToList(), ordered);
    }

    [Fact]
    public async Task The_regional_dashboard_compares_every_property_in_scope()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync(Url(Paths[1], AsOf)))).GetProperty("data");
        Assert.Equal("REGIONAL", data.GetProperty("dashboardCode").GetString());
        Assert.Equal(0.900637m, Math.Round(Kpi(data, "physical-occupancy").GetProperty("metric").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(104m, Kpi(data, "available-beds").GetProperty("metric").GetProperty("value").GetDecimal());
        var table = Widget(data, "property-comparison").GetProperty("table");
        Assert.Equal(5, table.GetProperty("rows").GetArrayLength());
        Assert.Equal(6, table.GetProperty("columns").GetArrayLength());
    }

    [Fact]
    public async Task The_regional_dashboard_for_a_user_with_one_property_shows_only_that_property()
    {
        var coo = await As("demo.coo");
        var data = (await Json(await coo.GetAsync(Url(Paths[1], AsOf)))).GetProperty("data");
        var rows = Widget(data, "property-comparison").GetProperty("table").GetProperty("rows").EnumerateArray().ToList();
        Assert.Single(rows);
        Assert.Equal("Strong", rows[0].GetProperty("property").GetString());
    }

    [Fact]
    public async Task The_property_dashboard_keeps_lease_execution_and_physical_occupancy_apart()
    {
        var c = await As("demo.analyst");
        var body = await Json(await c.GetAsync(Url(Paths[2], AsOf)));
        var data = body.GetProperty("data");
        Assert.Equal("Strong", data.GetProperty("title").GetString());
        Assert.Equal(0.97m, Kpi(data, "physical-occupancy").GetProperty("metric").GetProperty("value").GetDecimal());
        Assert.Equal(0.98m, Kpi(data, "leased-occupancy").GetProperty("metric").GetProperty("value").GetDecimal());
        Assert.Equal(0.78m, Kpi(data, "pace").GetProperty("metric").GetProperty("value").GetDecimal());
        Assert.Equal(KpiFixtures.S, data.GetProperty("context").GetProperty("propertyIds")[0].GetGuid());
        Assert.Equal("Strong", data.GetProperty("context").GetProperty("propertyName").GetString());
        Assert.Equal(3, Widget(data, "inventory").GetProperty("kpis").GetArrayLength());
    }

    [Fact]
    public async Task The_property_dashboard_needs_a_property_and_an_out_of_scope_one_is_a_404_that_reveals_nothing()
    {
        var analyst = await As("demo.analyst");
        var coo = await As("demo.coo");
        Assert.Equal(HttpStatusCode.BadRequest, (await analyst.GetAsync($"/api/v1/dashboards/property?{AsOf}")).StatusCode);
        var denied = await coo.GetAsync($"/api/v1/dashboards/property?{AsOf}&propertyId={KpiFixtures.A}");
        var missing = await analyst.GetAsync($"/api/v1/dashboards/property?{AsOf}&propertyId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, denied.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        var text = await denied.Content.ReadAsStringAsync();
        Assert.DoesNotContain(KpiFixtures.A.ToString(), text);
        Assert.DoesNotContain("FX-A", text);
        foreach (var path in Paths.Take(2))
            Assert.Equal(HttpStatusCode.NotFound, (await coo.GetAsync($"{path}?{AsOf}&propertyId={KpiFixtures.A}")).StatusCode);
    }

    [Fact]
    public async Task An_unknown_term_is_a_404_and_bad_input_is_a_400()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync(Url(Paths[0], $"{AsOf}&academicYearId={Guid.NewGuid()}"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync(Url(Paths[1], $"{AsOf}&termType=fall%20term"))).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync(Url(Paths[0], $"{AsOf}&toDate=2026-11-30"))).StatusCode);
    }

    [Fact]
    public async Task No_dashboard_carries_an_internal_key()
    {
        var c = await As("demo.analyst");
        foreach (var path in Paths)
        {
            var text = await (await c.GetAsync(Url(path, AsOf))).Content.ReadAsStringAsync();
            Assert.DoesNotMatch(new Regex("\"\\w*(Key|key)\"\\s*:"), text);
            Assert.DoesNotMatch(new Regex("\"\\w*Id\"\\s*:\\s*\\d"), text);
        }
    }
}
