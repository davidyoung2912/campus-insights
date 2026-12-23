using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain.DataScope;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CampusInsights.Api.Tests;

/// <summary>DataScope DS11: Campus Crew's and Campus Connect's own datasets. Every cross-organisation path must fail closed.</summary>
public class DataScopePartnerTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Crew = "/api/v1/crew/datascope";
    private const string Connect = "/api/v1/connect/datascope";

    private static readonly Guid Mine = Guid.Parse("aaaa0000-0000-0000-0000-000000000001");
    private static readonly Guid Ended = Guid.Parse("aaaa0000-0000-0000-0000-000000000002");
    private static readonly Guid Theirs = Guid.Parse("bbbb0000-0000-0000-0000-000000000001");

    private sealed class Company(string role) : IVendorStore
    {
        public Task<VendorRows?> LoadOwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) =>
            Task.FromResult<VendorRows?>(new(new VendorOrgRow { PublicId = Guid.NewGuid(), Name = "Fixture Services", StatusCode = "ACTIVE" }, role, [], [], [], []));
        public Task<IReadOnlyList<VendorAdminRows>> ListAllAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> SetOrganizationStatusAsync(Guid organizationId, string status, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> SetWorkerStatusAsync(Guid workerId, string status, CancellationToken ct) => throw new NotSupportedException();
    }

    /// <summary>One agreement in force and one that has ended, both of the person's organization.</summary>
    private sealed class Partner(string role, params string[] products) : IConnectStore
    {
        public Task<ConnectOwnRows?> LoadOwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
        {
            ConnectAgreementRow Row(Guid id, DateTime? end)
            {
                var row = new ConnectAgreementRow { PublicId = id, StatusCode = "ACTIVE", AgreementEndDate = end, NextReviewDate = new DateTime(2030, 1, 1) };
                row.Entitlements.AddRange(products.Select(p => (p, "VIEW")));
                return row;
            }
            return Task.FromResult<ConnectOwnRows?>(new("Fixture University", role, [Row(Mine, null), Row(Ended, new DateTime(2020, 1, 1))]));
        }

        public Task<ConnectSummaryRows?> SummaryAsync(Guid agreementId, DateOnly asOf, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<ConnectAgreementRow>> ListAllAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<ConnectAgreementRow>> ListScopedAsync(long userKey, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> SetStatusAsync(Guid agreementId, string status, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> RecordReviewAsync(Guid agreementId, long reviewerUserKey, DateTime reviewedUtc, DateOnly nextReview, CancellationToken ct) => throw new NotSupportedException();
    }

    private async Task<HttpClient> As(string who, IVendorStore? company = null, IConnectStore? partner = null)
    {
        var c = factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
        {
            s.RemoveAll<IVendorStore>();
            s.AddSingleton(company ?? new Company("ADMIN"));
            s.RemoveAll<IConnectStore>();
            s.AddSingleton(partner ?? new Partner("DIRECTOR", "REPORT_PACKAGE", "OBLIGATIONS"));
        })).CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private static async Task<string[]> Codes(HttpClient c, string root) =>
        (await Json(await c.GetAsync($"{root}/datasets"))).GetProperty("data").GetProperty("datasets").EnumerateArray().Select(d => d.GetProperty("code").GetString()!).ToArray();

    [Fact]
    public async Task Only_a_company_manager_explores_its_jobs()
    {
        Assert.Equal(["CREW_JOBS"], await Codes(await As("demo.crew.technician", new Company("DISPATCHER")), Crew));
        var technician = await As("demo.crew.technician", new Company("TECHNICIAN"));
        Assert.Equal(HttpStatusCode.Forbidden, (await technician.GetAsync($"{Crew}/datasets")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await technician.PostAsJsonAsync($"{Crew}/query", new { dataset = "CREW_JOBS", measures = new[] { "JOBS" } })).StatusCode);
    }

    [Fact]
    public async Task A_partner_is_offered_only_what_its_agreements_and_role_permit()
    {
        Assert.Equal(["CONNECT_PACKAGES", "CONNECT_OBLIGATIONS"], await Codes(await As("demo.connect.director"), Connect));
        Assert.Equal(["CONNECT_OBLIGATIONS"], await Codes(await As("demo.connect.director", partner: new Partner("DIRECTOR", "OBLIGATIONS")), Connect));
        var facilities = await As("demo.connect.director", partner: new Partner("FACILITIES", "REPORT_PACKAGE", "OBLIGATIONS"));
        Assert.Empty(await Codes(facilities, Connect));
        Assert.Equal(HttpStatusCode.Forbidden, (await facilities.PostAsJsonAsync($"{Connect}/query", new { dataset = "CONNECT_PACKAGES", measures = new[] { "LEASED_BEDS" } })).StatusCode);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("bbbb0000-0000-0000-0000-000000000001")]
    [InlineData("aaaa0000-0000-0000-0000-000000000002")]
    public async Task A_query_is_narrowed_to_the_agreements_in_force(string? asked)
    {
        var c = await As("demo.connect.director");
        var filters = asked is null ? [] : new[] { new { dimension = "AGREEMENT", values = new[] { asked } } };
        var r = await c.PostAsJsonAsync($"{Connect}/query", new { dataset = "CONNECT_OBLIGATIONS", measures = new[] { "OBLIGATIONS" }, filters });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var sent = factory.DataScope.Queries.Last(q => q.Spec.Dataset == DataScopeRegistry.ConnectObligations).Spec.Filters.Single(f => f.Dimension.Code == "AGREEMENT");
        // Another organization's agreement, or an ended one, leaves an id that matches nothing.
        Assert.Equal(asked is null ? [Mine] : [Guid.Empty], sent.Ids);
        Assert.DoesNotContain(Theirs, sent.Ids);
        Assert.DoesNotContain(Ended, sent.Ids);
    }

    [Fact]
    public async Task Neither_reaches_the_other_or_a_staff_or_team_dataset()
    {
        var crew = await As("demo.crew.technician");
        var partner = await As("demo.connect.director");
        Assert.Equal(HttpStatusCode.Forbidden, (await crew.GetAsync($"{Connect}/datasets")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await partner.GetAsync($"{Crew}/datasets")).StatusCode);
        foreach (var c in new[] { crew, partner })
        {
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/datascope/datasets")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync("/api/v1/living/team/datascope/datasets")).StatusCode);
        }
        foreach (var dataset in new[] { "WORK", "RESULTS", "SERVICE", "CONNECT_PACKAGES" })
            Assert.Equal(HttpStatusCode.BadRequest, (await crew.PostAsJsonAsync($"{Crew}/query", new { dataset, measures = new[] { "JOBS" } })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await partner.PostAsJsonAsync($"{Connect}/query", new { dataset = "CREW_JOBS", measures = new[] { "JOBS" } })).StatusCode);
    }

    [Fact]
    public void No_outside_dataset_is_a_staff_one_or_names_a_person()
    {
        foreach (var d in TeamDatasets.Crew.Concat(TeamDatasets.Connect).Select(t => t.Def))
        {
            Assert.Null(DataScopeRegistry.Dataset(d.Code));
            Assert.DoesNotContain(d.Dimensions, x => x.Code is "REGION" or "MARKET" or "CAMPUS" or "WORKER" or "VENDOR");
        }
    }
}
