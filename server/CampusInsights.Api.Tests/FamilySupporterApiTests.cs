using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>FAM7: only a family supporter reaches these routes, and only what is granted comes back.</summary>
public class FamilySupporterApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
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
    [InlineData("demo.family.guarantor")]
    public async Task Nobody_else_reaches_the_supporter_routes(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/family/supporter/progress")).StatusCode);

    [Fact]
    public async Task An_appointment_that_is_not_shared_is_not_returned()
    {
        var r = await (await As("demo.family.supporter")).GetAsync("/api/v1/family/supporter/arrival");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadAsStringAsync();
        var data = JsonDocument.Parse(body).RootElement.GetProperty("data");
        Assert.False(data.GetProperty("appointmentShared").GetBoolean());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("appointment").ValueKind);
        Assert.DoesNotContain("Key\"", body);
    }

    [Fact]
    public async Task A_supporter_completes_their_own_task_only()
    {
        var c = await As("demo.family.supporter");
        Assert.Equal(HttpStatusCode.OK, (await c.PostAsync($"/api/v1/family/supporter/tasks/{factory.FamilySupporter.TaskId}/done", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await c.PostAsync($"/api/v1/family/supporter/tasks/{Guid.NewGuid()}/done", null)).StatusCode);
        Assert.Contains("MOVE_IN_TASKS", factory.FamilySupporter.Logged);
    }

    [Fact]
    public async Task A_question_needs_a_topic_and_words() =>
        Assert.Equal(HttpStatusCode.BadRequest,
            (await (await As("demo.family.supporter")).PostAsJsonAsync("/api/v1/family/supporter/cases", new { topicCode = "NOPE", message = "hi" })).StatusCode);
}
