using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living TA2: the roommate's and the team's tools. The hand-worked cases are in docs/tool-fixtures.md.</summary>
public class TeamToolTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Team = "/api/v1/living/team/tools";
    private const string Household = "/api/v1/living/household-member/tools";
    private static readonly DateOnly Today = new(2026, 3, 2);

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static Task<HttpResponseMessage> Run(HttpClient c, string route, string code) => c.PostAsJsonAsync($"{route}/{code}/run", new { });

    private static async Task<List<string>> Codes(HttpClient c, string route)
    {
        var r = await c.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("items").EnumerateArray().Select(t => t.GetProperty("code").GetString()!).ToList();
    }

    private static async Task RunsAll(HttpClient c, string route, IReadOnlyList<string> codes)
    {
        foreach (var code in codes)
        {
            var r = await Run(c, route, code);
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{code}: {r.StatusCode}");
            var data = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data");
            var draft = data.TryGetProperty("draft", out var d) ? d.GetString() : null;
            Assert.False(draft is not null && System.Text.RegularExpressions.Regex.IsMatch(draft, "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-"), $"{code} writes an identifier");
        }
    }

    [Theory]
    [InlineData("demo.living.desk", "desk-")]
    [InlineData("demo.living.assistant", "assistant-")]
    [InlineData("demo.living.manager", "manager-")]
    public async Task A_team_member_is_listed_their_own_tools_and_each_runs(string who, string prefix)
    {
        var c = await As(who);
        var codes = await Codes(c, Team);
        Assert.Contains(codes, x => x.StartsWith(prefix, StringComparison.Ordinal));
        Assert.All(codes, x => Assert.True(x.StartsWith(prefix, StringComparison.Ordinal) || x.StartsWith("team-", StringComparison.Ordinal), x));
        await RunsAll(c, Team, codes);
    }

    [Fact]
    public async Task Another_roles_tool_is_not_found()
    {
        var c = await As("demo.living.desk");
        Assert.Equal(HttpStatusCode.NotFound, (await Run(c, Team, "manager-duty-load")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Run(c, Team, "assistant-hours")).StatusCode);
    }

    [Fact]
    public async Task The_roommates_tools_run_and_other_audiences_are_refused()
    {
        var c = await As("demo.living.roommate");
        await RunsAll(c, Household, await Codes(c, Household));
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(Team)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.living.daily")).GetAsync(Household)).StatusCode);
    }

    private static decimal? Value(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    [Fact]
    public void Task_load_leaves_private_tasks_out()
    {
        HouseholdTaskData Task(int? no, bool done, bool isPrivate) => new(Guid.NewGuid(), "T", no, null, null, done, isPrivate, false, []);
        var w = new HouseholdWorkspaceData("ACTIVE", "H", "P", "B", Today, [new(1, "A", "Roommate", true, null), new(2, "B", "Roommate", false, null)],
            [Task(1, false, false), Task(1, false, true), Task(2, false, false), Task(null, false, false), Task(2, true, false)],
            [], [], [], new HouseholdMyArrivalData(null, null, false), [], null, [], new HouseholdSharingData(false, null), [], [], [], "");
        var r = ToolCalculators.HouseTaskLoad(w);
        Assert.Equal(3m, Value(r, "open"));
        Assert.Equal([1m, 1m, 1m], r.Table!.Rows.Select(x => x.Values[0]!.Value));
    }

    [Fact]
    public void A_stay_over_the_limit_is_longer_than_a_pass_covers()
    {
        var w = new DeskWorkspaceData("P", "S", [], [], [new("G", Today, 3, false)], [], [], [], [], [], [], [], [], [], new DeskSummaryData([], null, 0, 0, ""), [], [], [], [], [], [], [], "");
        Assert.Equal("3 nights is longer than a pass covers.", ToolCalculators.DeskGuestRule(w, 3).Summary);
        Assert.Equal(1m, Value(ToolCalculators.DeskGuestRule(w, 2), "over"));
    }

    [Fact]
    public void A_notice_with_no_time_that_names_a_room_has_two_points()
    {
        Assert.Equal(2m, Value(ToolCalculators.AssistantAnnouncementCheck("Please collect the box outside room 214."), "points"));
        Assert.Equal(0m, Value(ToolCalculators.AssistantAnnouncementCheck("Quiet hours start tonight."), "points"));
    }

    [Fact]
    public void Only_the_team_list_names_a_permission()
    {
        Assert.All(AppToolCatalog.For(AppToolAudiences.LivingTeam), t => Assert.Single(t.Permissions));
        Assert.All(AppToolCatalog.For(AppToolAudiences.Household), t => Assert.Empty(t.Permissions));
        Assert.Contains(AppToolCatalog.For(AppToolAudiences.LivingTeam), t => t.Permissions.Contains(PermissionCodes.LivingDeskUse));
    }
}
