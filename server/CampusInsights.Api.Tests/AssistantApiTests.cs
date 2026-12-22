using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class AssistantApiTests : IClassFixture<ApiFactory>
{
    private const string Route = "/api/v1/living/team/assistant";
    private readonly ApiFactory factory;
    public AssistantApiTests(ApiFactory factory) => this.factory = factory;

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
    [InlineData("demo.living.manager")]
    [InlineData("demo.analyst")]
    public async Task Only_the_community_assistant_reaches_the_workspace(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync($"{Route}/workspace")).StatusCode);

    [Fact]
    public async Task The_workspace_blocks_a_duty_without_current_training_and_shows_no_key()
    {
        var c = await As("demo.living.assistant");
        var d = await Data(await c.GetAsync($"{Route}/workspace"));
        Assert.Contains("expired", d.GetProperty("duties")[0].GetProperty("blocked").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain("Key\"", d.GetRawText(), StringComparison.Ordinal);
        var r = await c.PostAsJsonAsync($"{Route}/duties/{factory.Assistant.BlockedDutyId}/complete", new { });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
    }

    [Fact]
    public async Task A_duty_that_needs_evidence_is_refused_without_it()
    {
        var c = await As("demo.living.assistant");
        var url = $"{Route}/duties/{factory.Assistant.DutyId}/complete";
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync(url, new { })).StatusCode);
        await Data(await c.PostAsJsonAsync(url, new { evidenceReference = "SIGN-12" }));
    }

    [Fact]
    public async Task An_inspection_must_answer_every_item_on_the_current_list()
    {
        var c = await As("demo.living.assistant");
        var url = $"{Route}/inspections";
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync(url, new { area = "COURTYARD", listVersion = 1, passed = new[] { "PATHS" }, failed = Array.Empty<string>() })).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync(url, new { area = "COURTYARD", listVersion = 0, passed = new[] { "PATHS", "LIGHTS", "BINS" }, failed = Array.Empty<string>() })).StatusCode);
        await Data(await c.PostAsJsonAsync(url, new { area = "COURTYARD", listVersion = 1, passed = new[] { "PATHS", "LIGHTS" }, failed = new[] { "BINS" } }));
        Assert.Contains("inspection-filed", factory.Assistant.Writes);
    }

    [Fact]
    public async Task An_ended_appointment_is_refused()
    {
        var c = await As("demo.living.assistant");
        factory.Assistant.Appointed = false;
        try { Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{Route}/workspace")).StatusCode); }
        finally { factory.Assistant.Appointed = true; }
    }

    [Fact]
    public async Task A_resident_checks_in_only_with_the_current_code()
    {
        var c = await As("demo.living.daily");
        var url = $"/api/v1/living/community/events/{factory.Assistant.EventId}/check-in";
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync(url, new { code = "WRONG1" })).StatusCode);
        await Data(await c.PostAsJsonAsync(url, new { code = "abc234" }));
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.living.assistant")).PostAsJsonAsync(url, new { code = "abc234" })).StatusCode);
    }
}
