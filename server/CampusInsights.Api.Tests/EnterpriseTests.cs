using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated exception and action fixtures (docs/kpi-fixtures.md section 21). As-of 2026-12-06, period 2026-09-07 to 2026-12-06. Two properties, A and B.</summary>
public static class EnterpriseFixtures
{
    public static readonly IReadOnlyList<EnterpriseRow> Rows =
    [
        new(FacilitiesFixtures.A, "USD", 4, 3, 30000m, 2, 600, 3, 4320, 10, 3),
        new(FacilitiesFixtures.B, "USD", 2, 1, 5000m, 2, 300, 1, 1440, 5, 2),
    ];
}

/// <summary>Enterprise fixture store: the analyst (100), COO (101) and marketing user (105) see both properties; everyone else nothing.</summary>
public sealed class FixtureEnterpriseStore : IEnterpriseStore
{
    private static bool Visible(long userKey, Guid property, OccupancyFilter f) => userKey is 100 or 101 or 105 && (f.PropertyId is null || f.PropertyId == property);

    public Task<EnterpriseFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new EnterpriseFacts(new[] { PipelineFixtures.PropA, PipelineFixtures.PropB }.Where(p => Visible(userKey, p.PropertyId, f)).ToList(),
            EnterpriseFixtures.Rows.Where(r => Visible(userKey, r.PropertyId, f)).ToList()));
}

public class EnterpriseCalculatorTests
{
    [Fact]
    public void Measures_are_ratios_of_sums()
    {
        var m = EnterpriseCalculator.Metrics(EnterpriseFixtures.Rows);
        Assert.Equal(35000m, m.Exposure.Value);
        Assert.Equal(5m / 15m, m.ActionOverdue.Value);
        Assert.Equal(3.75m, m.TimeToAcknowledge.Value);
        Assert.Equal(24m, m.TimeToResolve.Value);
        Assert.Equal((5m, 15m), (m.ActionOverdue.Numerator!.Value, m.ActionOverdue.Denominator!.Value));
    }

    [Fact]
    public void A_property_rate_is_not_averaged_into_the_portfolio_rate()
    {
        var a = EnterpriseCalculator.Property(PipelineFixtures.PropA, EnterpriseFixtures.Rows);
        var b = EnterpriseCalculator.Property(PipelineFixtures.PropB, EnterpriseFixtures.Rows);
        Assert.Equal(0.3m, a.ActionOverdue.Value);
        Assert.Equal(0.4m, b.ActionOverdue.Value);
        Assert.NotEqual(0.35m, EnterpriseCalculator.Metrics(EnterpriseFixtures.Rows).ActionOverdue.Value);
        Assert.Equal(1, b.OpenWithoutEstimate);
    }

    [Fact]
    public void Nothing_to_divide_gives_no_value_never_zero()
    {
        var m = EnterpriseCalculator.Metrics([]);
        Assert.Equal(0m, m.Exposure.Value);
        Assert.Null(m.ActionOverdue.Value);
        Assert.Null(m.TimeToAcknowledge.Value);
        Assert.Null(m.TimeToResolve.Value);
    }
}

public class EnterpriseApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/v1/analytics/enterprise/exceptions-and-actions";
    private const string Query = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";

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
    public async Task Anonymous_gets_401_and_a_caller_without_portfolio_read_gets_403()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.dataadmin")).GetAsync($"{Path}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task Returns_the_hand_calculated_values_and_names_the_exceptions_without_an_estimate()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync($"{Path}?{Query}"))).GetProperty("data");
        var metrics = data.GetProperty("metrics");
        Assert.Equal(35000m, Metric(metrics, "ENT-001").GetProperty("value").GetDecimal());
        Assert.Equal(5m / 15m, Metric(metrics, "ENT-002").GetProperty("value").GetDecimal());
        Assert.Equal(3.75m, Metric(metrics, "ENT-003").GetProperty("value").GetDecimal());
        Assert.Equal(24m, Metric(metrics, "ENT-004").GetProperty("value").GetDecimal());
        Assert.Equal(2, data.GetProperty("openWithoutEstimate").GetInt32());
        Assert.Equal("USD", data.GetProperty("currencyCode").GetString());
    }

    [Fact]
    public async Task A_bad_period_is_a_400_an_unknown_property_a_404_and_no_internal_key_is_returned()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"{Path}?asOfDate=2026-12-06&fromDate=2026-12-01&toDate=2026-11-01")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"{Path}?{Query}&propertyId={Guid.NewGuid()}")).StatusCode);
        Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), await (await c.GetAsync($"{Path}?{Query}")).Content.ReadAsStringAsync());
    }
}
