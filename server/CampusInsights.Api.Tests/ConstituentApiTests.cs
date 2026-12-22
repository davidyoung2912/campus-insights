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
        ["demo.family.payer", "FAMILY", "family", "PAYER"],
        ["demo.family.supporter", "FAMILY", "family", "SUPPORTER"],
        ["demo.family.delegate", "FAMILY", "family", "DELEGATE"],
        ["demo.crew.technician", "VENDOR", "crew", "TECHNICIAN"],
        ["demo.leasing.verified", "PROSPECT", "leasing", "VERIFIED"],
        ["demo.leasing.applicant", "PROSPECT", "leasing", "APPLICANT"],
        ["demo.leasing.coapplicant", "PROSPECT", "leasing", "CO_APPLICANT"],
        ["demo.leasing.supporter", "PROSPECT", "leasing", "SUPPORTER"],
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

    [Theory]
    [InlineData("demo.living.roommate", "household-member", "ROOMMATE", "HOUSEHOLD")]
    [InlineData("demo.living.assistant", "team", "COMMUNITY_ASSISTANT", "LIVING_STAFF")]
    [InlineData("demo.living.manager", "team", "COMMUNITY_MANAGER", "LIVING_STAFF")]
    [InlineData("demo.living.desk", "team", "FRONT_DESK", "LIVING_STAFF")]
    public async Task A_campus_living_persona_reads_only_their_own_role(string who, string route, string code, string domain)
    {
        var login = await factory.CreateClient().PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(domain, (await Data(login)).GetProperty("user").GetProperty("accessDomain").GetString());
        var c = await As(who);
        var me = await Data(await c.GetAsync($"/api/v1/living/{route}/me"));
        Assert.Equal(code, me.GetProperty("relationship").GetProperty("code").GetString());
        var other = route == "team" ? "household-member" : "team";
        foreach (var path in new[] { $"/api/v1/living/{other}/me", "/api/v1/living/me", "/api/v1/living/balance", "/api/v1/living/household/bills", "/api/v1/dashboards/executive", "/api/v1/me/preferences", "/api/v1/leasing/team/me" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("demo.living.daily")]
    [InlineData("demo.analyst")]
    [InlineData("demo.leasing.manager")]
    public async Task Nobody_else_reaches_the_campus_living_persona_routes(string who)
    {
        var c = await As(who);
        foreach (var route in new[] { "household-member", "team" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/living/{route}/me")).StatusCode);
    }

    public static IEnumerable<object[]> Team() =>
    [
        ["demo.leasing.consultant", "CONSULTANT"], ["demo.leasing.tours", "TOUR_COORDINATOR"], ["demo.leasing.manager", "LEASING_MANAGER"], ["demo.leasing.marketing", "MARKETING_MANAGER"],
    ];

    [Theory]
    [MemberData(nameof(Team))]
    public async Task Leasing_staff_read_their_role_and_assigned_properties_and_nothing_of_anyone_elses(string who, string code)
    {
        var c = await As(who);
        var me = await Data(await c.GetAsync("/api/v1/leasing/team/me"));
        Assert.Equal(code, me.GetProperty("relationship").GetProperty("code").GetString());
        Assert.NotEmpty(me.GetProperty("assignedProperties").EnumerateArray());
        foreach (var path in new[] { "/api/v1/leasing/me", "/api/v1/leasing/me/prospect", "/api/v1/leasing/funnel/work", "/api/v1/dashboards/executive", "/api/v1/me/preferences", "/api/v1/living/me", "/api/v1/family/me" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(path)).StatusCode);
    }

    [Theory]
    [InlineData("demo.leasing.verified")]
    [InlineData("demo.leasing.applicant")]
    [InlineData("demo.leasing.supporter")]
    [InlineData("demo.analyst")]
    public async Task Nobody_outside_the_leasing_team_reaches_the_team_route(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/leasing/team/me")).StatusCode);

    [Theory]
    [InlineData("demo.leasing.tours")]
    [InlineData("demo.leasing.manager")]
    [InlineData("demo.leasing.marketing")]
    [InlineData("demo.leasing.verified")]
    [InlineData("demo.leasing.applicant")]
    [InlineData("demo.leasing.supporter")]
    [InlineData("demo.analyst")]
    public async Task Only_the_consultant_reaches_the_lead_desk(string who)
    {
        var c = await As(who);
        foreach (var path in new[] { "leads", $"leads/{Guid.NewGuid()}", $"leads/{Guid.NewGuid()}/share-card", "tours", "escalations", "activity", "quality" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/leasing/team/" + path)).StatusCode);
    }

    [Theory]
    [InlineData("demo.leasing.supporter")]
    [InlineData("demo.leasing.coapplicant")]
    public async Task A_supporter_and_a_co_applicant_have_no_saved_places_or_application_of_their_own(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/leasing/me/prospect")).StatusCode);

    [Theory]
    [InlineData("demo.leasing.verified")]
    [InlineData("demo.leasing.coapplicant")]
    [InlineData("demo.leasing.supporter")]
    [InlineData("demo.leasing.consultant")]
    [InlineData("demo.analyst")]
    public async Task Only_an_applicant_reaches_the_application_workspace(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/leasing/me/application-workspace")).StatusCode);

    [Theory]
    [InlineData("demo.leasing.verified")]
    [InlineData("demo.leasing.applicant")]
    [InlineData("demo.leasing.supporter")]
    [InlineData("demo.leasing.consultant")]
    [InlineData("demo.analyst")]
    public async Task Only_an_invited_party_reaches_the_party_workspace(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/leasing/me/party-workspace")).StatusCode);

    [Theory]
    [InlineData("demo.leasing.verified")]
    [InlineData("demo.leasing.applicant")]
    [InlineData("demo.leasing.coapplicant")]
    [InlineData("demo.leasing.consultant")]
    [InlineData("demo.analyst")]
    public async Task Only_a_supporter_reaches_the_support_pages(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/leasing/support")).StatusCode);

    [Theory]
    [InlineData("demo.leasing.supporter")]
    [InlineData("demo.leasing.coapplicant")]
    [InlineData("demo.leasing.manager")]
    public async Task Only_a_prospect_shares(string who) =>
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).GetAsync("/api/v1/leasing/me/shares")).StatusCode);

    [Theory]
    [InlineData("demo.leasing.coapplicant")]
    [InlineData("demo.leasing.supporter")]
    [InlineData("demo.leasing.manager")]
    public async Task Only_an_applicant_invites_pays_or_signs_on_the_application(string who)
    {
        var c = await As(who);
        foreach (var path in new[] { "parties", "parties/00000000-0000-0000-0000-000000000001/revoke", "fees/APPLICATION_FEE/pay", "signature/report" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.PostAsJsonAsync($"/api/v1/leasing/me/application-workspace/{path}", new { })).StatusCode);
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

    [Theory]
    [InlineData("demo.family.supporter", "journey,resources,contact,sharing")]
    [InlineData("demo.family.delegate", "arrival,contacts,changes,pass")]
    public async Task A_supporter_and_a_delegate_reach_none_of_the_money_document_or_guarantor_move_in_routes(string who, string tabs)
    {
        var c = await As(who);
        var me = await Data(await c.GetAsync("/api/v1/family/me"));
        Assert.Equal(tabs.Split(','), me.GetProperty("tabs").EnumerateArray().Select(t => t.GetString()!).ToArray());
        foreach (var path in new[] { "/api/v1/family/charges", "/api/v1/family/tasks", "/api/v1/family/move-in" })
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync(path)).StatusCode);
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
    public void An_audience_permission_is_used_only_under_its_own_app_address()
    {
        var home = new Dictionary<string, string> { ["LIVING"] = "living/", ["FAMILY"] = "family/", ["CREW"] = "crew/", ["LEASING"] = "leasing/", ["LEASING_TEAM"] = "leasing/team/", ["CONNECT"] = "connect/", ["HOUSEHOLD"] = "living/household-member/", ["LIVING_TEAM"] = "living/team/" };
        foreach (var e in Endpoints())
        {
            var codes = e.Metadata.GetMetadata<PermissionMetadata>()?.Codes ?? [];
            var raw = e.RoutePattern.RawText!;
            var audience = AccessRules.AudienceOf(codes);
            // Staff and anonymous routes may sit under an app's address (the Connect and leasing funnel staff routes do); an outside audience's permission may not sit anywhere else.
            if (audience is not null) Assert.StartsWith("/api/v1/" + home[audience], raw, StringComparison.Ordinal);
            if (raw.StartsWith("/api/v1/leasing/team/", StringComparison.Ordinal)) Assert.Equal("LEASING_TEAM", audience);
        }
    }

    [Fact]
    public void The_catalogue_lists_each_relationship_once_with_tabs_and_pages_that_exist_in_its_product()
    {
        Assert.Equal(ConstituentCatalog.All.Count, ConstituentCatalog.All.Select(r => (r.Product, r.Code)).Distinct().Count());
        // "living" holds Campus Living's non-resident personas; it has two access domains, so it is not one of the four single-domain apps.
        Assert.All(ConstituentCatalog.All, r => Assert.Contains(r.Product, ConstituentCatalog.Products.Append("living")));
        Assert.All(ConstituentCatalog.All, r => Assert.All(r.PageAccess.Keys, k => Assert.Contains(k, r.Tabs)));
        Assert.All(ConstituentCatalog.Products, p => { Assert.NotNull(ConstituentCatalog.PermissionFor(p)); Assert.True(AccessRules.IsDomain(ConstituentCatalog.DomainFor(p))); });
    }
}
