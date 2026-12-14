using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace CampusInsights.Api.Tests;

/// <summary>
/// The Campus apps (CE4): each outside audience reaches only its own app's endpoints and sees only what its relationship allows, and staff and the other audiences reach none of them.
/// Runs the real pipeline over in-memory stores.
/// </summary>
public class ConstituentApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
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

    private static async Task<JsonElement> Data(HttpResponseMessage r)
    {
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        return (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();
    }

    public static IEnumerable<object[]> Accounts() =>
    [
        ["demo.family.guarantor", "FAMILY", "family", "GUARANTOR"],
        ["demo.crew.technician", "VENDOR", "crew", "TECHNICIAN"],
        ["demo.leasing.verified", "PROSPECT", "leasing", "VERIFIED"],
        ["demo.connect.director", "CONNECT", "connect", "DIRECTOR"],
    ];

    [Theory]
    [MemberData(nameof(Accounts))]
    public async Task Sign_in_names_the_access_domain_and_the_app_returns_the_relationship(string who, string domain, string product, string code)
    {
        var c = await As(who);
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(domain, (await Data(login)).GetProperty("user").GetProperty("accessDomain").GetString());
        var me = await Data(await c.GetAsync($"/api/v1/{product}/me"));
        Assert.Equal(product, me.GetProperty("product").GetString());
        Assert.Equal(code, me.GetProperty("relationship").GetProperty("code").GetString());
        Assert.Equal(ConstituentCatalog.Version, me.GetProperty("catalogVersion").GetInt32());
        // Business labels and public ids only: no internal key.
        Assert.DoesNotContain("Key\"", me.GetRawText());
    }

    [Fact]
    public async Task A_guarantor_reaches_money_documents_and_move_in_and_an_emergency_contact_only_the_notices()
    {
        var g = await Data(await (await As("demo.family.guarantor")).GetAsync("/api/v1/family/me"));
        Assert.Equal(["money", "documents", "move-in"], g.GetProperty("tabs").EnumerateArray().Select(t => t.GetString()!).ToArray());
        Assert.Equal("Harborstone", g.GetProperty("relationship").GetProperty("propertyName").GetString());
        var e = await Data(await (await As("demo.family.emergency")).GetAsync("/api/v1/family/me"));
        Assert.Equal(["move-in"], e.GetProperty("tabs").EnumerateArray().Select(t => t.GetString()!).ToArray());
        Assert.Equal(["notices"], e.GetProperty("pageAccess").GetProperty("move-in").EnumerateArray().Select(t => t.GetString()!).ToArray());
    }

    [Fact]
    public async Task A_technician_sees_only_their_own_jobs_pages_and_names_the_company()
    {
        var t = await Data(await (await As("demo.crew.technician")).GetAsync("/api/v1/crew/me"));
        Assert.Equal(["jobs"], t.GetProperty("tabs").EnumerateArray().Select(x => x.GetString()!).ToArray());
        Assert.Equal(["queue", "detail", "evidence"], t.GetProperty("pageAccess").GetProperty("jobs").EnumerateArray().Select(x => x.GetString()!).ToArray());
        Assert.Equal("Brightwork Field Services", t.GetProperty("relationship").GetProperty("organizationName").GetString());
    }

    [Theory]
    [InlineData("demo.family.guarantor", "crew")]
    [InlineData("demo.family.guarantor", "connect")]
    [InlineData("demo.crew.technician", "family")]
    [InlineData("demo.leasing.verified", "family")]
    [InlineData("demo.connect.director", "leasing")]
    [InlineData("demo.living.daily", "family")]
    [InlineData("demo.analyst", "family")]
    [InlineData("demo.analyst", "connect")]
    [InlineData("demo.partner", "connect")]
    public async Task An_account_cannot_open_another_audiences_app(string who, string product)
    {
        var c = await As(who);
        Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/{product}/me")).StatusCode);
    }

    [Theory]
    [InlineData("demo.family.guarantor")]
    [InlineData("demo.crew.technician")]
    [InlineData("demo.leasing.verified")]
    [InlineData("demo.connect.director")]
    public async Task An_outside_account_cannot_reach_staff_or_living_endpoints(string who)
    {
        var c = await As(who);
        foreach (var path in new[] { "/api/v1/living/me", "/api/v1/me/preferences", "/api/v1/dashboards/executive", "/api/v1/work/notifications" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(path)).StatusCode);
    }

    [Fact]
    public async Task A_relationship_the_person_does_not_hold_is_not_found_and_an_unknown_one_is_refused()
    {
        var c = await As("demo.family.guarantor");
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/family/me?relationshipId={Guid.NewGuid()}")).StatusCode);
        var own = await Data(await c.GetAsync("/api/v1/family/me"));
        var id = own.GetProperty("relationship").GetProperty("id").GetGuid();
        var again = await Data(await c.GetAsync($"/api/v1/family/me?relationshipId={id}"));
        Assert.Equal(id, again.GetProperty("relationship").GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task The_apps_need_a_sign_in()
    {
        foreach (var p in new[] { "family", "crew", "leasing", "connect" })
            Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync($"/api/v1/{p}/me")).StatusCode);
    }

    private IReadOnlyList<RouteEndpoint> Endpoints() =>
        factory.Services.GetRequiredService<EndpointDataSource>().Endpoints.OfType<RouteEndpoint>()
            .Where(e => e.RoutePattern.RawText?.StartsWith("/api/v1", StringComparison.Ordinal) == true).ToList();

    [Fact]
    public void Each_app_route_needs_exactly_its_own_permission_and_no_other_route_has_one()
    {
        foreach (var e in Endpoints())
        {
            var codes = e.Metadata.GetMetadata<PermissionMetadata>()?.Codes ?? [];
            var audience = AccessRules.AudienceOf(codes);
            var raw = e.RoutePattern.RawText!;
            var app = new[] { "family", "crew", "leasing", "connect" }.FirstOrDefault(p => raw.StartsWith($"/api/v1/{p}/", StringComparison.Ordinal));
            if (app is not null) Assert.Equal(ConstituentCatalog.PermissionFor(app), Assert.Single(codes));
            else Assert.True(audience is null || raw.StartsWith("/api/v1/living/", StringComparison.Ordinal), $"{raw} has an audience permission but is not an app route");
            Assert.All(e.RoutePattern.Parameters, p => Assert.False(app is not null && p.Name.EndsWith("Id", StringComparison.Ordinal), $"{raw} takes an identifier in the route"));
        }
    }

    [Fact]
    public void The_catalogue_lists_each_relationship_once_with_tabs_and_pages_that_exist_in_its_product()
    {
        Assert.Equal(ConstituentCatalog.All.Count, ConstituentCatalog.All.Select(r => (r.Product, r.Code)).Distinct().Count());
        Assert.All(ConstituentCatalog.All, r => Assert.Contains(r.Product, ConstituentCatalog.Products));
        Assert.All(ConstituentCatalog.All, r => Assert.All(r.PageAccess.Keys, k => Assert.Contains(k, r.Tabs)));
        Assert.All(ConstituentCatalog.Products, p => { Assert.NotNull(ConstituentCatalog.PermissionFor(p)); Assert.True(AccessRules.IsDomain(ConstituentCatalog.DomainFor(p))); });
    }
}
