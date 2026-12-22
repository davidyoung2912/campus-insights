using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL12 over the real pipeline with in-memory stores.</summary>
public class MoveOutApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";

    private async Task<HttpClient> As(string who)
    {
        factory.MoveOut.Reset();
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

    [Fact]
    public async Task The_deposit_holds_open_and_disputed_lines()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync("/api/v1/living/move-out"));
        Assert.Equal(145m, d.GetProperty("deposit").GetProperty("onHold").GetDecimal());
        Assert.Equal(455m, d.GetProperty("deposit").GetProperty("toReturn").GetDecimal());
        Assert.Equal(7, d.GetProperty("days").GetArrayLength());
    }

    [Fact]
    public async Task Keys_are_booked_then_returned_then_the_deposit()
    {
        var c = await As(Resident);
        var d = await Data(await c.GetAsync("/api/v1/living/move-out"));
        var last = d.GetProperty("days")[6].GetProperty("date").GetString();
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync("/api/v1/living/move-out/demo-advance", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PutAsJsonAsync("/api/v1/living/move-out/bookings/keys", new { date = last, startMinute = 540 })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PutAsJsonAsync("/api/v1/living/move-out/bookings/keys", new { date = last, startMinute = 545 })).StatusCode);
        await Data(await c.PutAsJsonAsync("/api/v1/living/move-out/bookings/keys", new { date = last, startMinute = 660 }));
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsJsonAsync("/api/v1/living/move-out/pulse", new { score = 4, alumniUpdates = false })).StatusCode);
    }

    [Fact]
    public async Task Unknown_items_and_bad_addresses_are_refused()
    {
        var c = await As(Resident);
        Assert.Equal(HttpStatusCode.NotFound, (await c.PutAsJsonAsync("/api/v1/living/move-out/checks/nothing", new { done = true })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await c.PutAsJsonAsync("/api/v1/living/move-out/forwarding", new { line = "1 Example Way", city = "Testville", state = "PA", zip = "x" })).StatusCode);
    }

    [Fact]
    public async Task Staff_see_units_only_and_neither_side_reaches_the_other()
    {
        var staff = await As("demo.coo");
        var d = await Data(await staff.GetAsync("/api/v1/turns/move-outs?propertyId=" + Guid.NewGuid()));
        Assert.Equal("U-101", d.GetProperty("items")[0].GetProperty("unitCode").GetString());
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/v1/living/move-out")).StatusCode);
        var resident = await As(Resident);
        Assert.Equal(HttpStatusCode.Forbidden, (await resident.GetAsync("/api/v1/turns/move-outs?propertyId=" + Guid.NewGuid())).StatusCode);
    }
}
