using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Tests;

/// <summary>DataScope DS10: the Leasing and Living teams' own datasets and routes.</summary>
public class DataScopeTeamTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Leasing = "/api/v1/leasing/team/datascope";
    private const string Living = "/api/v1/living/team/datascope";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private static async Task<string[]> Codes(HttpClient c, string root) =>
        (await Json(await c.GetAsync($"{root}/datasets"))).GetProperty("data").GetProperty("datasets").EnumerateArray().Select(d => d.GetProperty("code").GetString()!).ToArray();

    [Fact]
    public async Task Each_team_sees_only_its_own_datasets()
    {
        Assert.Equal(["FUNNEL"], await Codes(await As("demo.leasing.manager"), Leasing));
        Assert.Equal(["FUNNEL", "MARKETING"], await Codes(await As("demo.leasing.marketing"), Leasing));
        Assert.Equal(["SERVICE", "EVENTS", "AMENITY"], await Codes(await As("demo.living.manager"), Living));
    }

    [Fact]
    public async Task A_team_account_reaches_no_staff_dataset_and_no_other_team()
    {
        var manager = await As("demo.leasing.manager");
        foreach (var dataset in new[] { "WORK", "RESULTS", "MARKETING", "SERVICE" })
        {
            var asked = await manager.PostAsJsonAsync($"{Leasing}/query", new { dataset, measures = new[] { "PROSPECTS" } });
            Assert.Contains(asked.StatusCode, new[] { HttpStatusCode.BadRequest, HttpStatusCode.Forbidden });
        }
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync("/api/v1/datascope/datasets")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await manager.GetAsync($"{Living}/datasets")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.analyst")).GetAsync($"{Living}/datasets")).StatusCode);
    }

    [Fact]
    public void No_team_dataset_about_events_or_amenities_is_a_staff_one()
    {
        Assert.Null(DataScopeRegistry.Dataset("EVENTS"));
        Assert.Null(DataScopeRegistry.Dataset("AMENITY"));
        Assert.Empty(TeamDatasets.Open(TeamDatasets.Leasing, new HashSet<string> { PermissionCodes.LeasingRead, PermissionCodes.DataScopeUse }));
    }
}
