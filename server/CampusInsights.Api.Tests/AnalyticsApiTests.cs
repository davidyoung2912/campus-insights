using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Tests;

/// <summary>The leasing and occupancy endpoints through the real pipeline (auth, permissions, problem details) over the fixture stores.</summary>
public class AnalyticsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string AsOf = "asOfDate=2026-10-31";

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

    private static readonly string[] LeasingPaths =
    [
        "/api/v1/analytics/leasing/summary", "/api/v1/analytics/leasing/pace", "/api/v1/analytics/leasing/funnel",
        "/api/v1/analytics/leasing/stage-aging", "/api/v1/analytics/leasing/cancellations",
    ];

    private static readonly string[] OccupancyPaths = ["/api/v1/analytics/occupancy/summary", "/api/v1/analytics/occupancy/trend", "/api/v1/analytics/occupancy/availability"];

    [Fact]
    public async Task Anonymous_callers_get_401_on_every_analytics_route()
    {
        var c = factory.CreateClient();
        foreach (var path in LeasingPaths.Concat(OccupancyPaths))
            Assert.Equal(HttpStatusCode.Unauthorized, (await c.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Leasing_needs_leasing_read_and_occupancy_needs_portfolio_read()
    {
        var cfo = await As("demo.cfo");   // PORTFOLIO.READ and FINANCE.READ, not LEASING.READ
        foreach (var path in LeasingPaths) Assert.Equal(HttpStatusCode.Forbidden, (await cfo.GetAsync(path)).StatusCode);
        foreach (var path in OccupancyPaths) Assert.Equal(HttpStatusCode.OK, (await cfo.GetAsync($"{path}?{AsOf}")).StatusCode);

        var admin = await As("demo.dataadmin");
        foreach (var path in LeasingPaths.Concat(OccupancyPaths)) Assert.Equal(HttpStatusCode.Forbidden, (await admin.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Leasing_summary_returns_the_hand_calculated_values_with_status_and_warnings_in_meta()
    {
        var c = await As("demo.analyst");
        var r = await c.GetAsync($"/api/v1/analytics/leasing/summary?{AsOf}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await Json(r);
        var data = body.GetProperty("data");
        Assert.Equal("TARGET_RENTABLE_BEDS", data.GetProperty("paceBasis").GetString());
        var pace = Metric(data.GetProperty("metrics"), "LEA-010");
        Assert.Equal(0.617834m, Math.Round(pace.GetProperty("value").GetDecimal(), 6));
        Assert.Equal(970m, pace.GetProperty("numerator").GetDecimal());
        Assert.Equal(1570m, pace.GetProperty("denominator").GetDecimal());
        Assert.Equal(6.153846m, Math.Round(Metric(data.GetProperty("metrics"), "LEA-012").GetProperty("value").GetDecimal(), 6));
        Assert.Equal("PARTIAL", body.GetProperty("meta").GetProperty("dataStatus").GetString());
        Assert.NotEmpty(body.GetProperty("meta").GetProperty("warnings").EnumerateArray());
        Assert.Equal("1.0", body.GetProperty("meta").GetProperty("metricDefinitionVersion").GetString());
    }

    [Fact]
    public async Task A_metric_without_a_value_is_null_with_a_reason_never_zero()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/leasing/summary?{AsOf}&propertyId={KpiFixtures.Z}"))).GetProperty("data");
        var pace = Metric(data.GetProperty("metrics"), "LEA-010");
        Assert.False(pace.TryGetProperty("value", out _));   // null values are omitted from the JSON
        Assert.Equal("ZeroDenominator", pace.GetProperty("unavailableReason").GetString());
        Assert.Equal(0m, Metric(data.GetProperty("metrics"), "LEA-009").GetProperty("value").GetDecimal()); // a true zero count is a value
    }

    [Fact]
    public async Task Pace_funnel_stage_aging_and_cancellations_answer_with_their_metrics()
    {
        var c = await As("demo.analyst");
        var pace = (await Json(await c.GetAsync($"/api/v1/analytics/leasing/pace?{AsOf}"))).GetProperty("data");
        Assert.Equal(2, pace.GetProperty("points").GetArrayLength());
        Assert.Equal(365, pace.GetProperty("points")[0].GetProperty("daysBeforeTermStart").GetInt32());

        var funnel = (await Json(await c.GetAsync($"/api/v1/analytics/leasing/funnel?{AsOf}"))).GetProperty("data");
        Assert.Equal(0.217391m, Math.Round(Metric(funnel.GetProperty("metrics"), "LEA-004").GetProperty("value").GetDecimal(), 6));
        Assert.Equal("2026-08-02", funnel.GetProperty("cohortStartDate").GetString());

        var aging = (await Json(await c.GetAsync($"/api/v1/analytics/leasing/stage-aging?{AsOf}"))).GetProperty("data");
        Assert.Equal(2.333333m, Math.Round(aging.GetProperty("stages")[0].GetProperty("averageDays").GetProperty("value").GetDecimal(), 6));

        var cancel = (await Json(await c.GetAsync($"/api/v1/analytics/leasing/cancellations?{AsOf}"))).GetProperty("data");
        Assert.Equal(0.06m, Math.Round(cancel.GetProperty("cancellationRate").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(30, cancel.GetProperty("windowDays").GetInt32());
    }

    [Fact]
    public async Task Occupancy_summary_trend_and_availability_answer()
    {
        var c = await As("demo.analyst");
        var summary = (await Json(await c.GetAsync($"/api/v1/analytics/occupancy/summary?{AsOf}"))).GetProperty("data");
        Assert.Equal(0.900637m, Math.Round(Metric(summary.GetProperty("metrics"), "OCC-005").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(0.712102m, Math.Round(summary.GetProperty("preleasing").GetProperty("value").GetDecimal(), 6));

        var trend = (await Json(await c.GetAsync("/api/v1/analytics/occupancy/trend?fromDate=2026-09-01&toDate=2026-10-31"))).GetProperty("data");
        Assert.Equal(2, trend.GetProperty("series").GetArrayLength());

        var availability = (await Json(await c.GetAsync($"/api/v1/analytics/occupancy/availability?{AsOf}"))).GetProperty("data");
        Assert.Equal(104m, availability.GetProperty("totalAvailableBeds").GetProperty("value").GetDecimal());
        var codes = availability.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("property").GetProperty("propertyCode").GetString()!).ToArray();
        Assert.Equal(["FX-W", "FX-A", "FX-S", "FX-Z", "FX-N"], codes);   // most available beds first (54, 40, 10, 0), no data last
    }

    [Fact]
    public async Task A_user_sees_only_the_properties_in_their_scope()
    {
        var coo = await As("demo.coo");
        var data = (await Json(await coo.GetAsync($"/api/v1/analytics/leasing/summary?{AsOf}"))).GetProperty("data");
        Assert.Equal(1, data.GetProperty("propertiesInScope").GetInt32());
        Assert.Equal(["FX-S"], data.GetProperty("properties").EnumerateArray().Select(p => p.GetProperty("property").GetProperty("propertyCode").GetString()!).ToArray());
        Assert.Equal(0.78m, Metric(data.GetProperty("metrics"), "LEA-010").GetProperty("value").GetDecimal());
    }

    [Fact]
    public async Task An_out_of_scope_property_is_a_404_that_reveals_nothing_on_every_route()
    {
        var coo = await As("demo.coo");
        var analyst = await As("demo.analyst");
        var unknown = Guid.NewGuid();
        foreach (var path in LeasingPaths.Concat(OccupancyPaths))
        {
            var outOfScope = await coo.GetAsync($"{path}?{AsOf}&propertyId={KpiFixtures.A}");
            var missing = await analyst.GetAsync($"{path}?{AsOf}&propertyId={unknown}");
            Assert.Equal(HttpStatusCode.NotFound, outOfScope.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
            var a = await outOfScope.Content.ReadAsStringAsync();
            Assert.DoesNotContain(KpiFixtures.A.ToString(), a);
            Assert.DoesNotContain("FX-A", a);
        }
    }

    [Fact]
    public async Task An_unknown_academic_year_is_a_404_and_bad_input_is_a_400()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/leasing/summary?{AsOf}&academicYearId={Guid.NewGuid()}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/leasing/summary?{AsOf}&termType=SPRING")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/v1/analytics/leasing/summary?{AsOf}&termType=fall%20term")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/v1/analytics/leasing/funnel?{AsOf}&fromDate=2026-10-31&toDate=2026-09-01")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/v1/analytics/leasing/funnel?{AsOf}&toDate=2026-11-30")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/analytics/occupancy/trend?fromDate=2010-01-01&toDate=2026-10-31")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/analytics/leasing/summary?asOfDate=not-a-date")).StatusCode);
    }

    [Fact]
    public async Task No_analytics_response_carries_an_internal_key()
    {
        var c = await As("demo.analyst");
        foreach (var path in LeasingPaths.Concat(OccupancyPaths))
        {
            var text = await (await c.GetAsync($"{path}?{AsOf}")).Content.ReadAsStringAsync();
            Assert.DoesNotMatch(new Regex("\"\\w*(Key|key)\"\\s*:"), text);
            Assert.DoesNotMatch(new Regex("\"\\w*Id\"\\s*:\\s*\\d"), text);   // an id is a GUID string, never a number
        }
    }
}
