using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class LivingManagerApiTests : IClassFixture<ApiFactory>
{
    private const string Route = "/api/v1/living/team/manager";
    private readonly ApiFactory factory;
    public LivingManagerApiTests(ApiFactory factory) => this.factory = factory;

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();
    }

    [Theory]
    [InlineData("demo.living.daily")]
    [InlineData("demo.living.desk")]
    [InlineData("demo.living.assistant")]
    [InlineData("demo.analyst")]
    public async Task Only_the_community_manager_reaches_the_workspace(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync($"{Route}/workspace")).StatusCode);

    [Fact]
    public async Task Small_groups_are_not_shown_as_numbers_and_no_key_is_sent()
    {
        var d = await Data(await (await As("demo.living.manager")).GetAsync($"{Route}/workspace"));
        Assert.Equal("Fewer than 5", d.GetProperty("patterns")[0].GetProperty("count").GetString());
        Assert.False(d.GetProperty("pulses")[0].TryGetProperty("averageRating", out _)); // nulls are left out of the JSON
        Assert.Equal(33, d.GetProperty("pulses")[0].GetProperty("responsePercent").GetInt32());
        Assert.Contains(d.GetProperty("measures").EnumerateArray(), m => m.GetProperty("value").GetString() == "Unavailable");
        Assert.DoesNotContain("Key\"", d.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Another_property_is_not_found()
    {
        var c = await As("demo.living.manager");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"{Route}/workspace?propertyId={Guid.NewGuid()}")).StatusCode);
        await Data(await c.GetAsync($"{Route}/workspace?propertyId={factory.Manager.PropertyId}"));
    }

    [Fact]
    public async Task A_finding_is_handed_only_when_it_exists()
    {
        var c = await As("demo.living.manager");
        await Data(await c.PostAsJsonAsync($"{Route}/findings/RECOVERY_OVERDUE/handoff", new { owner = "DESK" }));
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsJsonAsync($"{Route}/findings/REPAIR_NONE/handoff", new { owner = "DESK" })).StatusCode);
    }

    [Fact]
    public async Task A_recovery_reply_needs_words_and_an_open_case()
    {
        var c = await As("demo.living.manager");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"{Route}/recovery/{factory.Manager.CaseId}/reply", new { reply = "", close = true })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"{Route}/recovery/{Guid.NewGuid()}/reply", new { reply = "We checked it.", close = true })).StatusCode);
        await Data(await c.PostAsJsonAsync($"{Route}/recovery/{factory.Manager.CaseId}/reply", new { reply = "We checked it.", close = true }));
    }

    [Fact]
    public async Task A_task_needs_an_appointed_assistant()
    {
        var c = await As("demo.living.manager");
        var body = new { title = "Check chairs", purpose = "Make sure the chairs are sound.", place = "Lounge", due = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2).ToString("yyyy-MM-dd"), dueMinute = 600 };
        factory.Manager.HasAssistant = false;
        try { Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync($"{Route}/duties", body)).StatusCode); }
        finally { factory.Manager.HasAssistant = true; }
        await Data(await c.PostAsJsonAsync($"{Route}/duties", body));
    }

    [Fact]
    public async Task The_measures_download_as_csv()
    {
        var r = await (await As("demo.living.manager")).GetAsync($"{Route}/export");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Contains("Measure,Value,Definition", await r.Content.ReadAsStringAsync(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_lifecycle_contact_falls_due_inside_the_window_only()
    {
        var rule = CampusInsights.Api.Domain.LivingManagerRules.Rule("RENEWAL")!;
        var today = new DateOnly(2026, 12, 1);
        Assert.True(CampusInsights.Api.Domain.LivingManagerRules.Due(rule, today, today.AddDays(130), today));
        Assert.False(CampusInsights.Api.Domain.LivingManagerRules.Due(rule, today, today.AddDays(200), today));
        Assert.Null(CampusInsights.Api.Domain.LivingManagerRules.Percent(0, 0));
    }
}
