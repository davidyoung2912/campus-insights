using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class HouseholdApiTests : IClassFixture<ApiFactory>
{
    private const string Route = "/api/v1/living/household-member";
    private readonly ApiFactory factory;
    public HouseholdApiTests(ApiFactory factory) => this.factory = factory;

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
    [InlineData("demo.analyst")]
    public async Task Only_a_roommate_reaches_the_workspace(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync($"{Route}/workspace")).StatusCode);

    [Fact]
    public async Task A_member_who_has_not_shared_is_not_named_and_no_key_appears()
    {
        var data = await Data(await (await As("demo.living.roommate")).GetAsync($"{Route}/workspace"));
        Assert.DoesNotContain("Hidden", data.GetRawText());
        Assert.DoesNotContain("Key\"", data.GetRawText());
        Assert.Equal("Roommate 1", data.GetProperty("members")[0].GetProperty("name").GetString());
    }

    [Fact]
    public async Task Typed_words_and_choices_are_checked()
    {
        var c = await As("demo.living.roommate");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"{Route}/tasks", new { title = "x", @private = false })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PostAsJsonAsync($"{Route}/tasks", new { title = "Buy a mop", assigneeNo = 1, @private = true })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.PutAsJsonAsync($"{Route}/observations/KITCHEN", new { condition = "DEFECT" })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PutAsJsonAsync($"{Route}/observations/ROOF", new { condition = "OK" })).StatusCode);
    }

    [Fact]
    public async Task Leaving_ends_access_at_once_until_the_demonstration_return()
    {
        var c = await As("demo.living.roommate");
        var left = await Data(await c.PostAsync($"{Route}/leave", null));
        Assert.Equal("LEFT", left.GetProperty("state").GetString());
        Assert.Equal(0, left.GetProperty("members").GetArrayLength());
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync($"{Route}/tasks", new { title = "Buy a mop", @private = false })).StatusCode);
        var back = await Data(await c.PostAsync($"{Route}/return", null));
        Assert.Equal("ACTIVE", back.GetProperty("state").GetString());
    }

    [Theory]
    [InlineData(null, "OK", true)]
    [InlineData("A scratch", "DEFECT", true)]
    [InlineData("x", "DEFECT", false)]
    [InlineData(null, "OTHER", false)]
    public void An_observation_needs_words_only_for_a_defect(string? note, string condition, bool ok) => Assert.Equal(ok, RoommateRules.ObservationOk(condition, note));
}
