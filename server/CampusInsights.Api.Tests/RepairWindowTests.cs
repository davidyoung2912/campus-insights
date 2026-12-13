using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The repairs window of the maintenance page (F4): 12, 24 or 36 months, nothing else.</summary>
public class RepairWindowTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public void The_choices_hold_the_default() => Assert.Contains(TurnParameters.RepairMonths, TurnParameters.RepairMonthChoices);

    [Fact]
    public async Task A_window_outside_the_choices_is_refused_before_anything_is_read()
    {
        var c = await As("demo.facilities");
        var id = Guid.NewGuid();
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/v1/maintenance?propertyId={id}&repairMonths=18")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync($"/api/v1/maintenance?propertyId={id}&repairMonths=0")).StatusCode);
        // A listed window passes the check and reaches the property lookup, which finds nothing for a made-up id.
        foreach (var months in TurnParameters.RepairMonthChoices)
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/maintenance?propertyId={id}&repairMonths={months}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/maintenance?propertyId={id}")).StatusCode);
    }
}
