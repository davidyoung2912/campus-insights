using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>FAM9: only a guarantor reaches the guaranty record, history and cases.</summary>
public class FamilyGuarantorApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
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

    [Theory]
    [InlineData("demo.living.daily")]
    [InlineData("demo.analyst")]
    [InlineData("demo.family.supporter")]
    [InlineData("demo.family.emergency")]
    public async Task Nobody_else_reaches_the_guaranty(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/family/guaranty")).StatusCode);

    [Fact]
    public async Task The_record_keeps_the_earlier_version_and_no_key()
    {
        var r = await (await As("demo.family.guarantor")).GetAsync("/api/v1/family/guaranty");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadAsStringAsync();
        var data = JsonDocument.Parse(body).RootElement.GetProperty("data");
        Assert.Equal("MATCHED", data.GetProperty("match").GetString());
        Assert.Equal(2, data.GetProperty("changes").GetArrayLength());
        Assert.DoesNotContain("Key\"", body);
    }

    [Fact]
    public async Task A_question_needs_a_topic_and_words() =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await (await As("demo.family.guarantor")).PostAsJsonAsync("/api/v1/family/guaranty/cases", new { topicCode = "NOPE", message = "hi" })).StatusCode);
}
