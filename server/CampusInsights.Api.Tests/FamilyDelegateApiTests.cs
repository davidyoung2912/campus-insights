using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>FAM8: who reaches the delegate, contact and desk pickup routes, and what comes back.</summary>
public class FamilyDelegateApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r) =>
        (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data");

    [Theory]
    [InlineData("demo.living.daily")]
    [InlineData("demo.analyst")]
    [InlineData("demo.family.guarantor")]
    [InlineData("demo.family.supporter")]
    public async Task Nobody_else_reaches_the_delegate_routes(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/family/delegate/pickups")).StatusCode);

    [Fact]
    public async Task An_appointment_that_is_not_shared_gives_no_pass()
    {
        var r = await (await As("demo.family.delegate")).GetAsync("/api/v1/family/delegate/arrival");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var data = await Data(r);
        Assert.False(data.GetProperty("appointmentShared").GetBoolean());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("pass").ValueKind);
    }

    [Fact]
    public async Task A_delay_cannot_be_reported_without_the_appointment() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.family.delegate"))
            .PostAsJsonAsync("/api/v1/family/delegate/delay", new { reasonCode = "TRAFFIC", expectedDate = DateTime.UtcNow.ToString("yyyy-MM-dd"), expectedMinute = 600 })).StatusCode);

    [Fact]
    public async Task An_emergency_contact_reaches_the_contact_routes_only()
    {
        var c = await As("demo.family.emergency");
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync("/api/v1/family/contacts/verification")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/family/delegate/tasks")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await c.PutAsJsonAsync("/api/v1/family/contacts/notices/EMERGENCY", new { enabled = false, channel = "EMAIL" })).StatusCode);
    }

    [Fact]
    public async Task The_desk_releases_by_code_and_nobody_else_does()
    {
        var desk = await As("demo.living.desk");
        Assert.Equal(HttpStatusCode.OK, (await desk.PostAsJsonAsync("/api/v1/living/team/desk/delegate-pickups/release", new { code = "pu-demo42" })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await desk.PostAsJsonAsync("/api/v1/living/team/desk/delegate-pickups/release", new { code = "PU-NOPE00" })).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.family.delegate")).GetAsync("/api/v1/living/team/desk/delegate-pickups")).StatusCode);
    }
}
