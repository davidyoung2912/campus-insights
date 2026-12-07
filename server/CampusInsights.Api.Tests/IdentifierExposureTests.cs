using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Tests;

/// <summary>No dashboard or analytics payload carries an internal key: every `...Key` field is an internal BIGINT and never leaves the data-access layer (CLAUDE.md).</summary>
public class IdentifierExposureTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly Regex InternalKey = new(@"""\w+Key""\s*:", RegexOptions.Compiled);
    private const string Query = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";

    private static readonly string[] Dashboards =
        ["leasing", "regional", "executive", "operations", "finance", "facilities", "marketing", "procurement", "asset", "development", "partnerships", "investor", "legal"];

    private static readonly string[] Analytics =
        ["renewals/summary", "leasing/rent-realization", "occupancy/readiness", "leasing/lead-performance", "enterprise/exceptions-and-actions", "expenses/summary", "vendors/performance",
         "finance/forecast-quality", "finance/noi"];

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task No_dashboard_or_analytics_payload_exposes_an_internal_key()
    {
        var paths = Dashboards.Select(d => $"/api/v1/dashboards/{d}").Concat(Analytics.Select(a => $"/api/v1/analytics/{a}")).ToList();
        var checkedBodies = 0;
        foreach (var who in new[] { "demo.analyst", "demo.coo", "demo.cfo", "demo.asset" })
        {
            var c = await As(who);
            foreach (var p in paths)
            {
                var r = await c.GetAsync($"{p}?{Query}");
                if (r.StatusCode != HttpStatusCode.OK) continue; // refused or not wired for this fixture user: nothing is exposed
                var body = await r.Content.ReadAsStringAsync();
                Assert.False(InternalKey.IsMatch(body), $"{who} {p} exposes an internal key");
                checkedBodies++;
            }
        }
        Assert.True(checkedBodies > 0, "no payload was checked");
    }
}
