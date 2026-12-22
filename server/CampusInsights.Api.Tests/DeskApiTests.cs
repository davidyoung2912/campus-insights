using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class DeskApiTests : IClassFixture<ApiFactory>
{
    private const string Route = "/api/v1/living/team/desk";
    private readonly ApiFactory factory;
    public DeskApiTests(ApiFactory factory) => this.factory = factory;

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
    [InlineData("demo.living.roommate")]
    [InlineData("demo.living.assistant")]
    [InlineData("demo.living.manager")]
    [InlineData("demo.analyst")]
    public async Task Only_the_front_desk_reaches_the_workspace(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync($"{Route}/workspace")).StatusCode);

    [Fact]
    public async Task The_workspace_queues_high_priority_first_and_shows_no_key()
    {
        var d = await Data(await (await As("demo.living.desk")).GetAsync($"{Route}/workspace"));
        Assert.Equal("High", d.GetProperty("queue")[0].GetProperty("priority").GetString());
        Assert.DoesNotContain("Key\"", d.GetRawText(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_lookup_is_logged_and_shows_only_name_unit_and_state()
    {
        var d = await Data(await (await As("demo.living.desk")).PostAsJsonAsync($"{Route}/lookup", new { term = "Maya" }));
        var r = d.GetProperty("residents")[0];
        Assert.Equal("Current resident", r.GetProperty("state").GetString());
        Assert.Contains("RESIDENT_LOOKUP", factory.Desk.Log);
        Assert.False(r.TryGetProperty("balance", out _));
    }

    [Fact]
    public async Task A_parcel_is_released_only_against_its_code()
    {
        var c = await As("demo.living.desk");
        var url = $"{Route}/packages/{factory.Desk.PackageId}/release";
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync(url, new { pickupCode = "PK-WRONG1" })).StatusCode);
        await Data(await c.PostAsJsonAsync(url, new { pickupCode = "pk-test01" }));
    }

    [Fact]
    public async Task No_detail_is_kept_for_a_safety_question()
    {
        var r = await (await As("demo.living.desk")).PostAsJsonAsync($"{Route}/questions", new { category = "SAFETY", summary = "Something happened" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task A_guest_pass_must_be_valid_today()
    {
        var c = await As("demo.living.desk");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"{Route}/guests/check", new { passCode = "GP-NOPE99" })).StatusCode);
        await Data(await c.PostAsJsonAsync($"{Route}/guests/check", new { passCode = "GP-TODAY1" }));
    }
}
