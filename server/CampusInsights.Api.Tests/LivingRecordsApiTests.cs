using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL13b: the resident's own data as a CSV, over the real pipeline with in-memory stores.</summary>
public class LivingRecordsApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        factory.Touchpoints.Reset();
        factory.MoveOut.Reset();
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task A_resident_downloads_their_own_record()
    {
        var c = await As("demo.living.daily");
        var r = await c.GetAsync("/api/v1/living/my-data");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        Assert.Equal("text/csv", r.Content.Headers.ContentType!.MediaType);
        Assert.Contains("no-store", r.Headers.CacheControl!.ToString());
        var text = await r.Content.ReadAsStringAsync();
        Assert.Contains("Section,Item,Date,Status,Detail", text);
        Assert.Contains("Your details,Home", text);
        Assert.DoesNotContain("UserKey", text);
        Assert.False(Regex.IsMatch(text, "[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}"), "no identifier is written");
    }

    [Fact]
    public async Task Staff_are_refused()
    {
        var c = await As("demo.coo");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/living/my-data")).StatusCode);
    }
}
