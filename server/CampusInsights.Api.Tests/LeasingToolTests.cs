using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Leasing TA4: the visitor's and prospects' tools. The hand-worked cases are in docs/tool-fixtures.md.</summary>
public class LeasingToolTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Mine = "/api/v1/leasing/me/tools";
    private const string Public = "/api/v1/leasing/public/tools-calc";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<List<string>> Codes(HttpClient c, string route)
    {
        var r = await c.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("items").EnumerateArray().Select(t => t.GetProperty("code").GetString()!).ToList();
    }

    private static Task<HttpResponseMessage> Run(HttpClient c, string route, string code) => c.PostAsJsonAsync($"{route}/{code}/run", new { });

    [Theory]
    [InlineData("demo.leasing.verified", LeasingToolSpecs.Verified)]
    [InlineData("demo.leasing.applicant", LeasingToolSpecs.Applicant)]
    [InlineData("demo.leasing.coapplicant", LeasingToolSpecs.CoApplicant)]
    [InlineData("demo.leasing.supporter", LeasingToolSpecs.Supporter)]
    public async Task Each_relationship_is_listed_its_own_tools_and_each_runs(string who, string role)
    {
        var c = await As(who);
        var codes = await Codes(c, Mine);
        Assert.Equal(AppToolCatalog.For(AppToolAudiences.Leasing).Where(t => t.Personas.Contains(role)).Select(t => t.Code), codes);
        foreach (var code in codes)
        {
            var r = await Run(c, Mine, code);
            Assert.True(r.StatusCode == HttpStatusCode.OK, $"{code}: {r.StatusCode}");
        }
    }

    [Fact]
    public async Task A_visitor_runs_the_public_tools_and_no_other()
    {
        var c = factory.CreateClient();
        var codes = await Codes(c, Public);
        Assert.Equal(AppToolCatalog.For(AppToolAudiences.LeasingVisitor).Select(t => t.Code), codes);
        foreach (var code in codes) Assert.Equal(HttpStatusCode.OK, (await Run(c, Public, code)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Run(c, Public, "lease-next-step")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Run(await As("demo.leasing.supporter"), Mine, "lease-status-summary")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.living.daily")).GetAsync(Mine)).StatusCode);
    }

    private static decimal? Value(ToolResultData r, string key) => r.Facts.Single(f => f.Key == key).Value;

    private static IReadOnlyList<PublicPropertySummary> Listed() => new FakeLeasingPages().ListAsync(default).Result.Properties;

    [Fact]
    public void A_lease_estimate_keeps_the_deposit_apart()
    {
        var r = ToolCalculators.LsgCost(Listed(), FakeLeasingPages.Detail(), null, 10, true, false);
        Assert.Equal(10650m, Value(r, "total"));
        Assert.Equal(1065m, Value(r, "month"));
        Assert.Equal(300m, Value(r, "deposit"));
    }

    [Fact]
    public void A_length_the_plan_does_not_offer_falls_back_to_the_longest()
    {
        var r = ToolCalculators.LsgCost(Listed(), FakeLeasingPages.Detail(), null, 6, false, false);
        Assert.Equal(12150m, Value(r, "total"));
    }

    [Fact]
    public void Shared_bills_are_split_between_the_beds()
    {
        var r = ToolCalculators.LsgRoommateSplit(Listed(), FakeLeasingPages.Detail(), null, null, 90m);
        Assert.Equal(45m, Value(r, "bills"));
        Assert.Equal(1045m, Value(r, "each"));
    }

    [Fact]
    public void A_budget_below_every_rent_fits_nothing()
    {
        var r = ToolCalculators.LsgBudget(ToolCalculators.LsgPlans(FakeLeasingPages.Detail()), 900m);
        Assert.Equal(0m, Value(r, "count"));
    }

    [Fact]
    public async Task A_morning_search_leaves_an_afternoon_time_out()
    {
        var offer = await new FakeLeasingPages().TourSlotsAsync(FakeLeasingPages.Property, default);
        var r = ToolCalculators.LsgSlotFinder(Listed(), FakeLeasingPages.Property, offer, "ANY", "AM");
        Assert.Equal(0m, Value(r, "count"));
    }

    [Fact]
    public void A_callback_note_with_an_address_is_not_written()
    {
        Assert.Null(ToolCalculators.LsgCallbackDraft([], null, "VISIT", "Write to me at a@b.test").Draft);
    }
}
