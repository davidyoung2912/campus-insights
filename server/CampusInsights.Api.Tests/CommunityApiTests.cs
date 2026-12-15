using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL10 over the real pipeline with in-memory stores: introductions, the household agreement and chores, and who may reach them.</summary>
public class CommunityApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";

    private async Task<HttpClient> As(string who)
    {
        factory.Community.Reset();
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r, HttpStatusCode expected = HttpStatusCode.OK)
    {
        Assert.Equal(expected, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();
    }

    private static JsonContent Choices(string quiet = "22") =>
        JsonContent.Create(new { choices = new[] { new { topic = "QUIET", option = quiet }, new { topic = "GUESTS", option = "1" }, new { topic = "CLEANING", option = "ROTA" }, new { topic = "FOOD", option = "LABEL" } } });

    [Fact]
    public async Task Introductions_show_only_roommates_who_shared_and_count_the_rest()
    {
        var c = await As(Resident);
        var h = await Data(await c.GetAsync("/api/v1/living/household"));
        Assert.True(h.GetProperty("hasHousehold").GetBoolean());
        var shown = h.GetProperty("roommates");
        Assert.Equal(1, shown.GetArrayLength());
        Assert.Equal("Ines", shown[0].GetProperty("firstName").GetString());
        Assert.Equal(1, h.GetProperty("notShared").GetInt32());
        Assert.DoesNotContain("Tess", h.GetRawText());
        Assert.DoesNotContain("Hidden intro", h.GetRawText());
    }

    [Fact]
    public async Task A_resident_can_choose_to_share_and_stop_sharing()
    {
        var c = await As(Resident);
        var on = await Data(await c.PutAsJsonAsync("/api/v1/living/household/me", new { shared = true, intro = "Chemistry student.", interests = new[] { "MUSIC", "FILM" } }));
        Assert.True(on.GetProperty("mine").GetProperty("shared").GetBoolean());
        Assert.Equal(2, on.GetProperty("mine").GetProperty("interests").GetArrayLength());
        var off = await Data(await c.PutAsJsonAsync("/api/v1/living/household/me", new { shared = false, intro = "", interests = Array.Empty<string>() }));
        Assert.False(off.GetProperty("mine").GetProperty("shared").GetBoolean());
    }

    [Theory]
    [InlineData("Write me at someone@example.com")]
    [InlineData("see http://example.org")]
    public async Task An_intro_with_an_address_is_refused_with_422(string intro)
    {
        var c = await As(Resident);
        var r = await c.PutAsJsonAsync("/api/v1/living/household/me", new { shared = true, intro, interests = Array.Empty<string>() });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
    }

    [Fact]
    public async Task A_new_agreement_waits_for_the_others_and_is_in_force_once_they_confirm()
    {
        var c = await As(Resident);
        var none = await Data(await c.GetAsync("/api/v1/living/household/agreement"));
        Assert.Equal("NONE", none.GetProperty("status").GetString());

        var v1 = await Data(await c.PostAsync("/api/v1/living/household/agreement", Choices()));
        Assert.Equal(1, v1.GetProperty("version").GetInt32());
        Assert.Equal("WAITING", v1.GetProperty("status").GetString());
        Assert.False(v1.GetProperty("canConfirm").GetBoolean()); // the proposer has confirmed

        var done = await Data(await c.PostAsync("/api/v1/living/household/agreement/demo-confirm", null));
        Assert.Equal("IN_FORCE", done.GetProperty("status").GetString());
        // A change is a new version and asks everyone again.
        var v2 = await Data(await c.PostAsync("/api/v1/living/household/agreement", Choices("23")));
        Assert.Equal(2, v2.GetProperty("version").GetInt32());
        Assert.Equal("WAITING", v2.GetProperty("status").GetString());
    }

    [Fact]
    public async Task An_agreement_missing_a_topic_or_with_an_unknown_option_is_refused()
    {
        var c = await As(Resident);
        var r = await c.PostAsJsonAsync("/api/v1/living/household/agreement", new { choices = new[] { new { topic = "QUIET", option = "22" } } });
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r.StatusCode);
        var r2 = await c.PostAsync("/api/v1/living/household/agreement", Choices("7"));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, r2.StatusCode);
    }

    [Fact]
    public async Task Confirming_with_nothing_proposed_is_a_conflict()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync("/api/v1/living/household/agreement/confirm", null)).StatusCode);
    }

    [Fact]
    public async Task Every_chore_has_one_person_and_only_that_person_can_mark_it_done()
    {
        var c = await As(Resident);
        var chores = await Data(await c.GetAsync("/api/v1/living/household/chores"));
        var list = chores.GetProperty("chores").EnumerateArray().ToList();
        Assert.Equal(4, list.Count);
        Assert.Contains(list, x => x.GetProperty("mine").GetBoolean());
        var theirs = list.First(x => !x.GetProperty("mine").GetBoolean()).GetProperty("code").GetString();
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync($"/api/v1/living/household/chores/{theirs}/done", null)).StatusCode);

        var mine = list.First(x => x.GetProperty("mine").GetBoolean()).GetProperty("code").GetString();
        var after = await Data(await c.PostAsync($"/api/v1/living/household/chores/{mine}/done", null));
        Assert.True(after.GetProperty("chores").EnumerateArray().First(x => x.GetProperty("code").GetString() == mine).GetProperty("done").GetBoolean());
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/v1/living/household/chores/{mine}/done", null)).StatusCode);
    }

    [Fact]
    public async Task An_unknown_chore_is_not_found()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PostAsync("/api/v1/living/household/chores/NOPE/done", null)).StatusCode);
    }

    [Fact]
    public async Task A_staff_account_cannot_reach_the_household()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/living/household")).StatusCode);
    }
}
