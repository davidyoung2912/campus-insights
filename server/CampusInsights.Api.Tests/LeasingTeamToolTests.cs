using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Leasing TA5: the team's tools. The hand-worked cases are in docs/tool-fixtures.md.</summary>
public class LeasingTeamToolTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Route = "/api/v1/leasing/team/tools";

    private async Task<HttpClient> As(string who)
    {
        var team = new FakeLeasingTeam();
        var c = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<ILeasingDeskService>(); s.AddSingleton<ILeasingDeskService>(team);
            s.RemoveAll<ILeasingTourDayService>(); s.AddSingleton<ILeasingTourDayService>(team);
            s.RemoveAll<ILeasingManagerService>(); s.AddSingleton<ILeasingManagerService>(team);
            s.RemoveAll<ILeasingMarketingService>(); s.AddSingleton<ILeasingMarketingService>(team);
            s.RemoveAll<ILeasingManagerStore>(); s.AddSingleton<ILeasingManagerStore>(team);
            s.RemoveAll<ILeasingFunnelStore>(); s.AddSingleton<ILeasingFunnelStore>(team);
        })).CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<List<string>> Codes(HttpClient c)
    {
        var r = await c.GetAsync(Route);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("items").EnumerateArray().Select(t => t.GetProperty("code").GetString()!).ToList();
    }

    private static Task<HttpResponseMessage> Run(HttpClient c, string code) => c.PostAsJsonAsync($"{Route}/{code}/run", new { });

    [Theory]
    [InlineData("demo.leasing.consultant", "leasing-desk-", 8)]
    [InlineData("demo.leasing.tours", "leasing-day-", 7)]
    [InlineData("demo.leasing.manager", "leasing-lead-", 7)]
    [InlineData("demo.leasing.marketing", "leasing-mkt-", 9)]
    public async Task Each_role_is_listed_its_own_tools_and_each_runs(string who, string prefix, int count)
    {
        var c = await As(who);
        var codes = await Codes(c);
        Assert.Equal(count, codes.Count(x => x.StartsWith(prefix, StringComparison.Ordinal)));
        Assert.Equal(count + 1, codes.Count);
        foreach (var code in codes)
        {
            var r = await Run(c, code);
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{code}: {r.StatusCode}");
        }
    }

    [Fact]
    public async Task Another_roles_tool_is_not_found()
    {
        var consultant = await As("demo.leasing.consultant");
        Assert.Equal(HttpStatusCode.NotFound, (await Run(consultant, "leasing-mkt-pacing")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Run(consultant, "leasing-lead-overdue")).StatusCode);
    }

    private static decimal? Value(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    [Fact]
    public void A_lease_target_is_solved_back_through_the_rates()
    {
        var r = ToolCalculators.LtBackSolver(FakeLeasingTeam.Recovery(), null, 20);
        Assert.Equal(40m, Value(r, "applications"));
        Assert.Equal(160m, Value(r, "leads"));
    }

    [Fact]
    public void Leads_are_grouped_by_how_long_the_reply_took()
    {
        var r = ToolCalculators.LtResponseBands(FakeLeasingTeam.Recovery().Properties, FakeLeasingTeam.Facts(), null);
        Assert.Equal(1m, r.Table!.Rows.Single(x => x.Key == "band0-rate").Values[0]);
        Assert.Null(r.Table.Rows.Single(x => x.Key == "band2-rate").Values[0]);
    }

    [Fact]
    public void A_cost_per_lead_divides_spend_by_attributed_leads()
    {
        var r = ToolCalculators.LtCostPer(FakeLeasingTeam.Workspace());
        Assert.Equal(160m, Value(r, "lead"));
        Assert.Equal(250m, r.Table!.Rows[0].Values[0]);
        Assert.Null(r.Table.Rows[0].Values[1]);
    }

    [Fact]
    public void Money_moved_to_a_cheaper_campaign_is_a_what_if()
    {
        var r = ToolCalculators.LtBudgetMove(FakeLeasingTeam.Workspace(), null, null, 500m);
        Assert.Equal(3m, Value(r, "change"));
    }

    [Fact]
    public void A_route_counts_open_stops_and_walking()
    {
        var r = ToolCalculators.LtRouteTimer(FakeLeasingTeam.Day(), null, null, null);
        Assert.Equal(18m, Value(r, "minutes"));
    }

    [Fact]
    public void A_promise_and_a_figure_are_both_pointed_out()
    {
        var r = ToolCalculators.LtCopyCheck("Guaranteed room from 900");
        Assert.Equal(2m, Value(r, "points"));
    }

    [Fact]
    public async Task A_call_brief_carries_no_address()
    {
        var card = await ((ILeasingDeskService)new FakeLeasingTeam()).CardAsync(null!, FakeLeasingTeam.Lead, default);
        Assert.DoesNotContain("@", ToolCalculators.LtCallBrief(FakeLeasingTeam.Inbox(), card, null).Draft!);
    }
}
