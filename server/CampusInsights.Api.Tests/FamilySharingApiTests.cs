using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace CampusInsights.Api.Tests;

/// <summary>FAM6: the resident decides, a supporter reads only their own access, and nobody else reaches either route.</summary>
public class FamilySharingApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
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
    [InlineData("demo.family.supporter")]
    [InlineData("demo.family.guarantor")]
    [InlineData("demo.analyst")]
    public async Task Only_a_resident_reaches_the_residents_family_page(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/living/family")).StatusCode);

    [Theory]
    [InlineData("demo.living.daily")]
    [InlineData("demo.analyst")]
    public async Task Only_a_family_account_reaches_the_scope_view(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/family/sharing")).StatusCode);

    [Fact]
    public async Task A_family_member_with_no_access_from_a_resident_is_refused() =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.family.guarantor")).GetAsync("/api/v1/family/sharing")).StatusCode);

    [Fact]
    public async Task A_supporter_sees_what_is_and_is_not_shared_and_no_internal_key()
    {
        var r = await (await As("demo.family.supporter")).GetAsync("/api/v1/family/sharing");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var body = await r.Content.ReadAsStringAsync();
        var data = JsonDocument.Parse(body).RootElement.GetProperty("data");
        Assert.Equal(["MOVE_IN_STATUS"], data.GetProperty("shared").EnumerateArray().Select(t => t.GetProperty("code").GetString()!).ToArray());
        Assert.DoesNotContain("MOVE_IN_PICKUP", body);
        Assert.DoesNotContain("Key\"", body);
    }

    [Fact]
    public async Task An_invitation_needs_a_purpose_and_an_end_and_keeps_only_the_hash_of_its_token()
    {
        var c = await As("demo.living.daily");
        var bad = await c.PostAsJsonAsync("/api/v1/living/family/invitations", new { relationshipCode = "SUPPORTER", email = "a@example.com", topics = Array.Empty<string>() });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        var lastDay = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(30).ToString("yyyy-MM-dd");
        var ok = await c.PostAsJsonAsync("/api/v1/living/family/invitations",
            new { relationshipCode = "SUPPORTER", email = "A@Example.com", topics = new[] { "MOVE_IN_STATUS" }, purpose = "Help with the move", lastDay, endsAtMoveIn = false });
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        var token = JsonDocument.Parse(await ok.Content.ReadAsStringAsync()).RootElement.GetProperty("data").GetProperty("token").GetString()!;
        Assert.Equal("a@example.com", factory.FamilySharing.Invited!.Email);
        Assert.Equal(CampusInsights.Api.Domain.FamilyInvitationRules.HashToken(token), factory.FamilySharing.Invited.TokenHash);
    }

    [Fact]
    public async Task A_resident_cannot_stop_an_access_that_is_not_theirs() =>
        Assert.Equal(HttpStatusCode.NotFound, (await (await As("demo.living.daily")).PostAsync($"/api/v1/living/family/{Guid.NewGuid()}/revoke", null)).StatusCode);
}
