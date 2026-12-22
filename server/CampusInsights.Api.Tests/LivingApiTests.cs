using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Campus Living CL2: the resident's own record, and the guard that keeps the two products apart. Runs the real pipeline over in-memory stores.
/// </summary>
public class LivingApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Resident = "demo.living.daily";

    private async Task<HttpClient> As(string who)
    {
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
    public async Task Sign_in_says_which_product_the_account_is_for()
    {
        var resident = factory.CreateClient();
        var r = await resident.PostAsJsonAsync("/api/v1/auth/login", new { identifier = Resident, password = ApiFactory.DemoPassword });
        Assert.Equal("RESIDENT", (await Data(r)).GetProperty("user").GetProperty("accessDomain").GetString());
        var staff = await staffLogin();
        Assert.Equal("EMPLOYEE", staff);

        async Task<string?> staffLogin()
        {
            var s = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { identifier = "demo.analyst", password = ApiFactory.DemoPassword });
            return (await Data(s)).GetProperty("user").GetProperty("accessDomain").GetString();
        }
    }

    [Fact]
    public async Task A_resident_reads_their_own_phase_and_navigation()
    {
        var c = await As(Resident);
        var me = await Data(await c.GetAsync("/api/v1/living/me"));
        Assert.Equal("DAILY", me.GetProperty("stage").GetProperty("code").GetString());
        Assert.Equal("COMMUNITY", me.GetProperty("stage").GetProperty("nextStageCode").GetString());
        var tabs = me.GetProperty("tabs").EnumerateArray().Select(t => t.GetProperty("key").GetString()).ToList();
        Assert.Equal(["home", "daily-pay", "daily-fix", "daily-building", "me"], tabs);
        Assert.Equal("Priya", me.GetProperty("profile").GetProperty("firstName").GetString());
        Assert.True(me.GetProperty("demoControls").GetBoolean());
        Assert.False(me.GetProperty("phaseChanged").GetBoolean());
        // Business codes only: no account code, no key, no id of any resident or lease.
        var raw = me.GetRawText();
        Assert.DoesNotContain("RA-", raw);
        Assert.DoesNotContain("Key\"", raw);
        Assert.DoesNotContain("residentId", raw, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Moving_to_the_next_phase_flags_the_change_until_the_resident_has_seen_it()
    {
        var c = await As(Resident);
        var moved = await Data(await c.PostAsync("/api/v1/living/demo/next-phase", null));
        Assert.Equal("COMMUNITY", moved.GetProperty("stage").GetProperty("code").GetString());
        Assert.True(moved.GetProperty("phaseChanged").GetBoolean());
        Assert.True((await Data(await c.GetAsync("/api/v1/living/me"))).GetProperty("phaseChanged").GetBoolean());
        var seen = await Data(await c.PostAsync("/api/v1/living/me/phase-seen", null));
        Assert.False(seen.GetProperty("phaseChanged").GetBoolean());
        Assert.False((await Data(await c.GetAsync("/api/v1/living/me"))).GetProperty("phaseChanged").GetBoolean());
        // Put the shared fixture back for the other tests.
        factory.Living.Reset();
    }

    [Fact]
    public async Task A_resident_can_reach_nothing_on_the_insights_side()
    {
        var c = await As(Resident);
        foreach (var path in new[] { "/api/v1/me", "/api/v1/workspace", "/api/v1/demo/date", "/api/v1/me/preferences", "/api/v1/notifications", "/api/v1/winston/pages", "/api/v1/dashboards/leasing", "/api/v1/analytics/occupancy/summary" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task Staff_cannot_reach_the_living_side()
    {
        var c = await As("demo.analyst");
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/living/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/v1/living/demo/next-phase", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsync("/api/v1/living/me/phase-seen", null)).StatusCode);
    }

    [Fact]
    public async Task The_living_side_needs_a_sign_in()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync("/api/v1/living/me")).StatusCode);
    }

    private IReadOnlyList<RouteEndpoint> Endpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api/v1", StringComparison.Ordinal) == true).ToList();

    /// <summary>A resident's route: under /living/, apart from the roommate's and the team's own (LVP1).</summary>
    private static bool IsResidentRoute(string raw) => raw.StartsWith("/api/v1/living/", StringComparison.Ordinal)
        && !raw.StartsWith("/api/v1/living/team/", StringComparison.Ordinal) && !raw.StartsWith("/api/v1/living/household-member/", StringComparison.Ordinal);

    [Fact]
    public void The_two_products_never_share_a_permission_on_one_endpoint()
    {
        foreach (var e in Endpoints())
        {
            var codes = e.Metadata.GetMetadata<PermissionMetadata>()?.Codes ?? [];
            var living = codes.Count(c => c.StartsWith(PermissionCodes.LivingPrefix, StringComparison.Ordinal));
            Assert.True(living == 0 || living == codes.Length, $"{e.RoutePattern.RawText} mixes LIVING.* with other permissions");
            var isLivingRoute = IsResidentRoute(e.RoutePattern.RawText!);
            Assert.True(isLivingRoute == (living > 0), $"{e.RoutePattern.RawText}: living routes need LIVING.* and only living routes may have it");
        }
    }

    [Fact]
    public void No_living_route_names_a_resident_or_takes_any_identifier_but_a_touchpoint()
    {
        var living = Endpoints().Where(e => IsResidentRoute(e.RoutePattern.RawText!)).ToList();
        Assert.NotEmpty(living);
        // The one identifier a Living route may carry is a touchpoint's public id (a guid), resolved against the resident's own items.
        Assert.All(living, e => Assert.All(e.RoutePattern.Parameters, p => Assert.Equal("touchpointId", p.Name)));
        Assert.All(living.Where(e => e.RoutePattern.Parameters.Count > 0), e => Assert.Contains("{touchpointId:guid}", e.RoutePattern.RawText));
    }

    [Fact]
    public void The_resident_domain_exists_and_a_permission_family_is_reserved_for_it()
    {
        Assert.True(AccessRules.IsDomain(AccessRules.Resident));
        Assert.Equal("LIVING.USE", PermissionCodes.LivingUse);
        Assert.StartsWith(PermissionCodes.LivingPrefix, PermissionCodes.LivingUse, StringComparison.Ordinal);
    }
}
