using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated renewal and rent fixtures (docs/kpi-fixtures.md section 19). As-of 2026-12-06, period 2026-09-07 to 2026-12-06. Two properties, A (mature cohort) and B (immature).</summary>
public static class RenewalFixtures
{
    public static readonly RenewalProperty PropA = new(FacilitiesFixtures.A, "FX-A", "Fixture A");
    public static readonly RenewalProperty PropB = new(FacilitiesFixtures.B, "FX-B", "Fixture B");

    public static readonly IReadOnlyList<RenewalRow> Cohorts =
    [
        new(FacilitiesFixtures.A, true, true, 100, 90, 60, 50, 20, 10),
        new(FacilitiesFixtures.B, true, false, 50, 40, 30, 20, 5, 5),
    ];

    public static readonly IReadOnlyList<RentRow> Rent =
    [
        new(FacilitiesFixtures.A, "USD", 10, 12, 6000m, 18000m, 1000m, 36),
        new(FacilitiesFixtures.B, "USD", 5, 5, 2500m, 7500m, 0m, 15),
    ];
}

/// <summary>Renewal fixture store: the analyst (100), COO (101) and marketing user (105) see both properties; everyone else nothing.</summary>
public sealed class FixtureRenewalStore : IRenewalStore
{
    private static bool Visible(long userKey, Guid property, OccupancyFilter f) => userKey is 100 or 101 or 105 && (f.PropertyId is null || f.PropertyId == property);

    private static IReadOnlyList<RenewalProperty> Properties(long userKey, OccupancyFilter f) =>
        new[] { RenewalFixtures.PropA, RenewalFixtures.PropB }.Where(p => Visible(userKey, p.PropertyId, f)).ToList();

    public Task<RenewalFacts> RenewalsAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new RenewalFacts(Properties(userKey, f), RenewalFixtures.Cohorts.Where(r => Visible(userKey, r.PropertyId, f)).ToList()));

    public Task<RentFacts> RentAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new RentFacts(Properties(userKey, f), RenewalFixtures.Rent.Where(r => Visible(userKey, r.PropertyId, f)).ToList()));
}

/// <summary>The renewal and rent arithmetic against the hand-calculated fixtures.</summary>
public class RenewalCalculatorTests
{
    [Fact]
    public void Renewal_measures_are_ratios_of_sums()
    {
        var m = RenewalCalculator.Metrics(RenewalFixtures.Cohorts);
        Assert.Equal(150m, m.Eligible.Value);
        Assert.Equal(130m, m.Offers.Value);
        Assert.Equal(90m, m.Accepted.Value);
        Assert.Equal(70m, m.Executed.Value);
        Assert.Equal(70m / 150m, m.ConversionRate.Value);
        Assert.Equal(130m / 150m, m.OfferRate.Value);
        Assert.Equal(0.5m, m.Maturity.Value);
    }

    [Fact]
    public void A_property_rate_is_not_averaged_into_the_portfolio_rate()
    {
        var a = RenewalCalculator.Property(RenewalFixtures.PropA, RenewalFixtures.Cohorts);
        var b = RenewalCalculator.Property(RenewalFixtures.PropB, RenewalFixtures.Cohorts);
        Assert.Equal(0.5m, a.ConversionRate.Value);
        Assert.Equal(0.4m, b.ConversionRate.Value);
        Assert.NotEqual((a.ConversionRate.Value!.Value + b.ConversionRate.Value!.Value) / 2m, RenewalCalculator.Metrics(RenewalFixtures.Cohorts).ConversionRate.Value);
    }

    [Fact]
    public void No_cohort_gives_no_value_never_zero()
    {
        var none = new[] { new RenewalRow(FacilitiesFixtures.A, false, false, 0, 0, 0, 0, 0, 0) };
        var m = RenewalCalculator.Metrics(none);
        Assert.Null(m.ConversionRate.Value);
        Assert.Null(m.Maturity.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, m.ConversionRate.Reason);
        Assert.Null(RenewalCalculator.Property(RenewalFixtures.PropA, none).ConversionRate.Value);
    }

    [Fact]
    public void Rent_measures_match_the_fixture()
    {
        var m = RenewalCalculator.Rent(RenewalFixtures.Rent);
        Assert.Equal(500m, m.AverageRent.Value);
        Assert.Equal(24500m / 51m, m.EffectiveRent.Value);
        Assert.Equal(1000m / 25500m, m.ConcessionRate.Value);
        Assert.Equal(25500m, m.ScheduledRent.Value);
        Assert.Equal(1000m, m.Concessions.Value);
        Assert.Equal(24500m, m.EffectiveContractualRent.Value);
    }

    [Fact]
    public void No_rent_gives_no_value_never_zero()
    {
        var m = RenewalCalculator.Rent([]);
        Assert.Null(m.AverageRent.Value);
        Assert.Null(m.EffectiveRent.Value);
        Assert.Null(m.ConcessionRate.Value);
    }
}

/// <summary>The renewal and rent endpoints through the real pipeline over the fixture store.</summary>
public class RenewalApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Query = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";
    private static readonly string[] Paths = ["/api/v1/analytics/renewals/summary", "/api/v1/analytics/leasing/rent-realization"];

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
    public async Task Anonymous_gets_401_and_a_caller_without_leasing_read_gets_403()
    {
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(p)).StatusCode);
        var c = await As("demo.cfo");
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{p}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task Renewals_return_the_hand_calculated_values_and_say_the_cohort_is_not_mature()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/renewals/summary?{Query}"))).GetProperty("data");
        var metrics = data.GetProperty("metrics");
        Assert.Equal(150m, Metric(metrics, "REN-001").GetProperty("value").GetDecimal());
        Assert.Equal(70m, Metric(metrics, "REN-004").GetProperty("value").GetDecimal());
        Assert.Equal(70m / 150m, Metric(metrics, "REN-005").GetProperty("value").GetDecimal());
        Assert.Equal(0.5m, Metric(metrics, "REN-009").GetProperty("value").GetDecimal());
        Assert.False(data.GetProperty("allCohortsMature").GetBoolean());
        Assert.Equal(2, data.GetProperty("properties").GetArrayLength());
    }

    [Fact]
    public async Task Rent_returns_the_hand_calculated_values_in_one_currency()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/leasing/rent-realization?{Query}"))).GetProperty("data");
        var metrics = data.GetProperty("metrics");
        Assert.Equal(500m, Metric(metrics, "LEA-016").GetProperty("value").GetDecimal());
        Assert.Equal(25500m, Metric(metrics, "REV-001").GetProperty("value").GetDecimal());
        Assert.Equal(24500m, Metric(metrics, "REV-003").GetProperty("value").GetDecimal());
        Assert.Equal("USD", data.GetProperty("currencyCode").GetString());
        Assert.Equal(15, data.GetProperty("inForceLeases").GetInt32());
    }

    [Fact]
    public async Task A_bad_period_is_a_400_an_unknown_property_a_404_and_no_internal_key_is_returned()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/analytics/leasing/rent-realization?asOfDate=2026-12-06&fromDate=2026-12-01&toDate=2026-11-01")).StatusCode);
        foreach (var p in Paths)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"{p}?{Query}&propertyId={Guid.NewGuid()}")).StatusCode);
            var text = await (await c.GetAsync($"{p}?{Query}")).Content.ReadAsStringAsync();
            Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), text);
        }
    }
}
