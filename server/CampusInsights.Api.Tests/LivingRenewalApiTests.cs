using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL11 over the real pipeline with in-memory stores: the offer, the answer, the household, the counts staff see, and who may reach them.</summary>
public class LivingRenewalApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";

    private async Task<HttpClient> As(string who)
    {
        factory.LivingRenewal.Reset();
        factory.Touchpoints.Reset();
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();
    }

    private static object Answer(string answer, bool confirmed = true, string? reason = null) => new { answer, reason, confirmed, wordingVersion = "1" };

    [Fact]
    public async Task The_offer_is_open_with_the_early_rate()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync("/api/v1/living/renewal/offer"));
        Assert.Equal("OPEN", d.GetProperty("status").GetString());
        Assert.Equal(9, d.GetProperty("offer").GetProperty("earlyDaysLeft").GetInt32());
        Assert.Equal(40, d.GetProperty("offer").GetProperty("daysLeft").GetInt32());
        Assert.Equal(816m, d.GetProperty("options")[0].GetProperty("monthlyRent").GetDecimal());
    }

    [Fact]
    public async Task An_answer_is_recorded_at_the_server_rent_and_can_be_changed()
    {
        var c = await As(Resident);
        var first = await Data(await c.PostAsJsonAsync("/api/v1/living/renewal/decision", Answer("STAY")));
        Assert.Equal("DECIDED", first.GetProperty("status").GetString());
        Assert.Equal(816m, first.GetProperty("decision").GetProperty("monthlyRent").GetDecimal());
        var second = await Data(await c.PostAsJsonAsync("/api/v1/living/renewal/decision", Answer("LEAVE", reason: "PRICE")));
        Assert.Equal("LEAVE", second.GetProperty("decision").GetProperty("answer").GetString());
    }

    [Fact]
    public async Task No_tick_no_answer_and_a_closed_offer_takes_none()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PostAsJsonAsync("/api/v1/living/renewal/decision", Answer("STAY", confirmed: false))).StatusCode);
        factory.LivingRenewal.DaysSinceOffer = 46;
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/living/renewal/decision", Answer("STAY"))).StatusCode);
        factory.LivingRenewal.HasOffer = false;
        Assert.Equal("NONE", (await Data(await c.GetAsync("/api/v1/living/renewal/offer"))).GetProperty("status").GetString());
    }

    [Fact]
    public async Task The_household_sees_who_answered_never_what_and_hides_an_unshared_name()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync("/api/v1/living/renewal/group"));
        Assert.Equal(1, d.GetProperty("answered").GetInt32());
        Assert.DoesNotContain("Hidden", d.GetRawText());
        Assert.DoesNotContain("LEAVE", d.GetRawText());
    }

    [Fact]
    public async Task Staff_see_counts_only_and_neither_side_reaches_the_other()
    {
        var staff = await As("demo.coo");
        var d = await Data(await staff.GetAsync("/api/v1/analytics/renewals/intentions"));
        Assert.Equal(5, d.GetProperty("total").GetInt32());
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/living/renewal/offer")).StatusCode);
        var resident = await As(Resident);
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync("/api/v1/analytics/renewals/intentions")).StatusCode);
    }
}
