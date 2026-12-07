using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated readiness and lead fixtures (docs/kpi-fixtures.md section 20). As-of 2026-12-06, period 2026-09-07 to 2026-12-06. Two properties, A and B.</summary>
public static class PipelineFixtures
{
    public static readonly ScopedProperty PropA = new(FacilitiesFixtures.A, "FX-A", "Fixture A");
    public static readonly ScopedProperty PropB = new(FacilitiesFixtures.B, "FX-B", "Fixture B");

    public static readonly IReadOnlyList<ExpectedVacancyRow> Vacancy = [new(FacilitiesFixtures.A, 3, 10), new(FacilitiesFixtures.B, 1, 2)];

    public static readonly IReadOnlyList<ReadinessRow> Readiness = [new(FacilitiesFixtures.A, 5, 15, 4, 12, 6, 54), new(FacilitiesFixtures.B, 3, 9, 3, 9, 4, 36)];

    public static readonly IReadOnlyList<UtilizationRow> Utilization = [new(FacilitiesFixtures.A, 3, 270, 300), new(FacilitiesFixtures.B, 3, 180, 200)];

    public static readonly IReadOnlyList<OpenApplicationRow> Applications = [new(FacilitiesFixtures.A, 10, 200, 4), new(FacilitiesFixtures.B, 5, 100, 1)];

    public static readonly IReadOnlyList<LeadResponseRow> Responses = [new(FacilitiesFixtures.A, 20, 1200), new(FacilitiesFixtures.B, 10, 600)];

    public static readonly IReadOnlyList<LeadToLeaseRow> ToLease = [new(FacilitiesFixtures.A, 30, 6, 10), new(FacilitiesFixtures.B, 10, 4, 10)];
}

/// <summary>Pipeline fixture store: the analyst (100), COO (101) and marketing user (105) see both properties; everyone else nothing.</summary>
public sealed class FixturePipelineStore : IPipelineStore
{
    private static bool Visible(long userKey, Guid property, OccupancyFilter f) => userKey is 100 or 101 or 105 && (f.PropertyId is null || f.PropertyId == property);

    private static IReadOnlyList<ScopedProperty> Properties(long userKey, OccupancyFilter f) =>
        new[] { PipelineFixtures.PropA, PipelineFixtures.PropB }.Where(p => Visible(userKey, p.PropertyId, f)).ToList();

    public Task<ReadinessFacts> ReadinessAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new ReadinessFacts(Properties(userKey, f), PipelineFixtures.Vacancy.Where(r => Visible(userKey, r.PropertyId, f)).ToList(),
            PipelineFixtures.Readiness.Where(r => Visible(userKey, r.PropertyId, f)).ToList(), PipelineFixtures.Utilization.Where(r => Visible(userKey, r.PropertyId, f)).ToList()));

    public Task<LeadFacts> LeadsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new LeadFacts(Properties(userKey, f), PipelineFixtures.Applications.Where(r => Visible(userKey, r.PropertyId, f)).ToList(),
            PipelineFixtures.Responses.Where(r => Visible(userKey, r.PropertyId, f)).ToList(), PipelineFixtures.ToLease.Where(r => Visible(userKey, r.PropertyId, f)).ToList(), new ResponsePercentiles(40m, 120m)));
}

/// <summary>The readiness and lead arithmetic against the hand-calculated fixtures.</summary>
public class PipelineCalculatorTests
{
    [Fact]
    public void Readiness_measures_are_ratios_of_sums()
    {
        var m = PipelineCalculator.Readiness(PipelineFixtures.Vacancy, PipelineFixtures.Readiness, PipelineFixtures.Utilization);
        Assert.Equal(12m, m.ExpectedVacancy.Value);
        Assert.Equal(21m / 24m, m.ReadinessRate.Value);
        Assert.Equal(9m, m.DaysToReady.Value);
        Assert.Equal(0.9m, m.Utilization.Value);
    }

    [Fact]
    public void Lead_measures_are_ratios_of_sums()
    {
        var m = PipelineCalculator.Leads(PipelineFixtures.Applications, PipelineFixtures.Responses, PipelineFixtures.ToLease);
        Assert.Equal(20m, m.ApplicationAge.Value);
        Assert.Equal(1m, m.ResponseTime.Value);
        Assert.Equal(0.25m, m.LeadToLease.Value);
        Assert.Equal((10m, 40m), (m.LeadToLease.Numerator!.Value, m.LeadToLease.Denominator!.Value));
    }

    [Fact]
    public void Nothing_to_divide_gives_no_value_never_zero()
    {
        var r = PipelineCalculator.Readiness([], [], []);
        Assert.Equal(0m, r.ExpectedVacancy.Value);
        Assert.Null(r.ReadinessRate.Value);
        Assert.Null(r.DaysToReady.Value);
        Assert.Null(r.Utilization.Value);
        var l = PipelineCalculator.Leads([], [], []);
        Assert.Null(l.ApplicationAge.Value);
        Assert.Null(l.ResponseTime.Value);
        Assert.Null(l.LeadToLease.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, l.LeadToLease.Reason);
    }
}

/// <summary>The readiness and lead endpoints through the real pipeline over the fixture store.</summary>
public class PipelineApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Query = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";
    private const string Readiness = "/api/v1/analytics/occupancy/readiness";
    private const string Leads = "/api/v1/analytics/leasing/lead-performance";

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
    public async Task Anonymous_gets_401_and_a_caller_without_the_permission_gets_403()
    {
        foreach (var p in new[] { Readiness, Leads }) Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(p)).StatusCode);
        var c = await As("demo.dataadmin");
        foreach (var p in new[] { Readiness, Leads }) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{p}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task Readiness_returns_the_hand_calculated_values()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync($"{Readiness}?{Query}"))).GetProperty("data");
        var metrics = data.GetProperty("metrics");
        Assert.Equal(12m, Metric(metrics, "OCC-008").GetProperty("value").GetDecimal());
        Assert.Equal(21m / 24m, Metric(metrics, "OCC-010").GetProperty("value").GetDecimal());
        Assert.Equal(9m, Metric(metrics, "OCC-011").GetProperty("value").GetDecimal());
        Assert.Equal(0.9m, Metric(metrics, "OCC-013").GetProperty("value").GetDecimal());
        Assert.Contains("Projected lease expiration", data.GetProperty("vacancyBasis").GetString());
        Assert.Equal(2, data.GetProperty("properties").GetArrayLength());
    }

    [Fact]
    public async Task Leads_return_the_hand_calculated_values_and_count_immature_prospects_apart()
    {
        var c = await As("demo.analyst");
        var data = (await Json(await c.GetAsync($"{Leads}?{Query}"))).GetProperty("data");
        var metrics = data.GetProperty("metrics");
        Assert.Equal(20m, Metric(metrics, "LEA-014").GetProperty("value").GetDecimal());
        Assert.Equal(1m, Metric(metrics, "LEA-019").GetProperty("value").GetDecimal());
        Assert.Equal(0.25m, Metric(metrics, "LEA-020").GetProperty("value").GetDecimal());
        Assert.Equal(20, data.GetProperty("immatureProspects").GetInt32());
        Assert.Equal(40m, data.GetProperty("medianResponseMinutes").GetDecimal());
        Assert.Equal(5, data.GetProperty("agingApplications").GetInt32());
    }

    [Fact]
    public async Task A_bad_period_is_a_400_an_unknown_property_a_404_and_no_internal_key_is_returned()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"{Leads}?asOfDate=2026-12-06&fromDate=2026-12-01&toDate=2026-11-01")).StatusCode);
        foreach (var p in new[] { Readiness, Leads })
        {
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"{p}?{Query}&propertyId={Guid.NewGuid()}")).StatusCode);
            var text = await (await c.GetAsync($"{p}?{Query}")).Content.ReadAsStringAsync();
            Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), text);
        }
    }
}
