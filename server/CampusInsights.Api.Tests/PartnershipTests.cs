using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated partnership fixture (docs/kpi-fixtures.md section 17). As-of 2026-12-06, period 2026-09-07 to 2026-12-06, due-soon horizon 30 days.</summary>
public static class PartnershipFixtures
{
    public static readonly DateOnly AsOf = new(2026, 12, 6);
    public static readonly Guid Juniper = Guid.Parse("d1000000-0000-0000-0000-0000000000d1");
    public static readonly Guid Cedar = Guid.Parse("d2000000-0000-0000-0000-0000000000d2");
    public static readonly Guid Quiet = Guid.Parse("d3000000-0000-0000-0000-0000000000d3");
    public static readonly Guid PropA = Guid.Parse("a0000000-0000-0000-0000-00000000000a");

    // Juniper: three due in period, two complete; one more open and overdue (the incomplete one), one due in 10 days, one due next quarter. Cedar: two due, none complete (one has the work done but no evidence).
    // Quiet: nothing due in the period.
    public static readonly PartnershipFacts Facts = new(
    [
        new(Juniper, "P3-JUN", "Juniper University", PropA, "FX-A", "Fixture A", "P3", "ACTIVE", new DateOnly(2020, 1, 1), null, 3, 2, 3, 1, 1, 3),
        new(Cedar, "P3-CED", "Cedar University", PropA, "FX-A", "Fixture A", "JV", "ACTIVE", new DateOnly(2020, 1, 1), null, 2, 0, 2, 2, 0, 2),
        new(Quiet, "P3-QUI", "Quiet University", PropA, "FX-A", "Fixture A", "P3", "ACTIVE", new DateOnly(2020, 1, 1), null, 0, 0, 1, 0, 0, 1),
    ],
    [
        new(Juniper, "J-1", "Q1 report", new DateOnly(2026, 9, 30), "COMPLETE", "COMPLETE", "UNIVERSITY_PARTNERSHIP"),
        new(Juniper, "J-2", "Q2 report", new DateOnly(2026, 10, 15), "ACCEPTED", "ACCEPTED", "UNIVERSITY_PARTNERSHIP"),
        new(Juniper, "J-3", "Q3 report", new DateOnly(2026, 11, 20), "IN_PROGRESS", "INCOMPLETE", "UNIVERSITY_PARTNERSHIP"),
        new(Juniper, "J-4", "Insurance certificate", new DateOnly(2026, 12, 16), "OPEN", "NOT_STARTED", "FINANCE"),
        new(Juniper, "J-5", "Annual audit", new DateOnly(2027, 3, 31), "OPEN", "NOT_STARTED", "FINANCE"),
        new(Cedar, "C-1", "Q3 report", new DateOnly(2026, 10, 31), "COMPLETE", "INCOMPLETE", "UNIVERSITY_PARTNERSHIP"),
        new(Cedar, "C-2", "Capital evidence", new DateOnly(2026, 11, 30), "IN_PROGRESS", "NOT_STARTED", "DEVELOPMENT"),
        new(Quiet, "Q-1", "Annual audit", new DateOnly(2027, 3, 31), "OPEN", "NOT_STARTED", "FINANCE"),
    ]);
}

public sealed class FixturePartnershipStore : IPartnershipStore
{
    /// <summary>Internal user keys holding a PARTNERSHIP grant; everyone else sees nothing, whatever else they may read.</summary>
    public HashSet<long> Granted { get; } = [];

    public Task<PartnershipFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        if (!Granted.Contains(userKey)) return Task.FromResult(new PartnershipFacts([], []));
        var f = PartnershipFixtures.Facts;
        var agreements = f.Agreements.Where(a => filter.PropertyId is null || a.PropertyId == filter.PropertyId).ToList();
        return Task.FromResult(new PartnershipFacts(agreements, f.Obligations.Where(o => agreements.Any(a => a.AgreementId == o.AgreementId)).ToList()));
    }
}

public class PartnershipCalculatorTests
{
    private static readonly IReadOnlyList<AgreementResult> Agreements = PartnershipCalculator.Agreements(PartnershipFixtures.Facts, PartnershipFixtures.AsOf);

    [Fact]
    public void Work_without_its_evidence_is_not_complete()
    {
        Assert.True(PartnershipCalculator.IsComplete("COMPLETE", "COMPLETE"));
        Assert.True(PartnershipCalculator.IsComplete("ACCEPTED", "ACCEPTED"));
        Assert.True(PartnershipCalculator.IsComplete("COMPLETE", "ACCEPTED"));
        Assert.False(PartnershipCalculator.IsComplete("COMPLETE", "INCOMPLETE"));
        Assert.False(PartnershipCalculator.IsComplete("IN_PROGRESS", "COMPLETE"));
    }

    [Fact]
    public void Agreements_are_ordered_by_overdue_count_then_code()
    {
        Assert.Equal(["P3-CED", "P3-JUN", "P3-QUI"], Agreements.Select(a => a.Agreement.AgreementCode));
    }

    [Fact]
    public void Completion_is_a_ratio_and_an_agreement_with_nothing_due_has_no_value()
    {
        Assert.Equal(0m, Agreements[0].Completion.Value);                       // Cedar 0 of 2
        Assert.Equal(2m / 3m, Agreements[1].Completion.Value);                  // Juniper 2 of 3
        Assert.False(Agreements[2].Completion.HasValue);                        // Quiet: nothing due
        Assert.Equal(UnavailableReason.ZeroDenominator, Agreements[2].Completion.Reason);
    }

    [Fact]
    public void Totals_are_a_ratio_of_sums_not_a_mean_of_rates()
    {
        var t = PartnershipCalculator.Totals(Agreements);
        Assert.Equal(2m / 5m, t.Completion.Value);   // not (0 + 2/3) / 2 = 1/3
        Assert.Equal((3, 6, 3, 1, 6), (t.AgreementCount, t.OpenCount, t.OverdueCount, t.DueSoonCount, t.EvidenceIncompleteCount));
        Assert.False(PartnershipCalculator.Totals([]).Completion.HasValue);
    }

    [Fact]
    public void Obligations_are_classified_open_overdue_or_due_soon_on_the_as_of_date()
    {
        var juniper = Agreements[1].Obligations;
        Assert.Equal(["J-1", "J-2", "J-3", "J-4", "J-5"], juniper.Select(o => o.Code));
        Assert.Equal([true, true, false, false, false], juniper.Select(o => o.IsComplete));
        Assert.Equal([false, false, true, false, false], juniper.Select(o => o.IsOverdue));
        Assert.Equal([false, false, false, true, false], juniper.Select(o => o.IsDueSoon));
    }

    [Fact]
    public void An_obligation_due_on_the_as_of_date_is_due_soon_not_overdue()
    {
        var o = PartnershipCalculator.Obligation(new(PartnershipFixtures.Juniper, "X", "x", PartnershipFixtures.AsOf, "OPEN", "NOT_STARTED", "FINANCE"), PartnershipFixtures.AsOf);
        Assert.False(o.IsOverdue);
        Assert.True(o.IsDueSoon);
    }
}

public class PartnershipApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Query = "asOfDate=2026-12-06";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    [Fact]
    public async Task A_partnership_grant_shows_the_hand_calculated_figures()
    {
        var r = await (await As("demo.partner")).GetAsync($"/api/v1/partnerships?{Query}");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var data = (await Json(r)).GetProperty("data");
        Assert.Equal(0.4m, data.GetProperty("totals").GetProperty("completion").GetProperty("value").GetDecimal());
        Assert.Equal(3, data.GetProperty("agreements").GetArrayLength());
        Assert.Equal("P3-CED", data.GetProperty("agreements")[0].GetProperty("agreementCode").GetString());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("agreements")[2].GetProperty("completion").GetProperty("value").ValueKind);
    }

    [Fact]
    public async Task Partner_access_without_an_agreement_grant_sees_no_agreement()
    {
        var c = await As("demo.asset");   // holds PARTNER.READ and PORTFOLIO.READ but no PARTNERSHIP grant
        var data = (await Json(await c.GetAsync($"/api/v1/partnerships?{Query}"))).GetProperty("data");
        Assert.Equal(0, data.GetProperty("agreements").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/partnerships/{PartnershipFixtures.Juniper}?{Query}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/partnerships/{PartnershipFixtures.Juniper}/obligations?{Query}")).StatusCode);
    }

    [Fact]
    public async Task The_permission_is_needed()
    {
        foreach (var who in new[] { "demo.cfo", "demo.facilities", "demo.marketing", "demo.development" })
        {
            var c = await As(who);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/partnerships?{Query}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/dashboards/partnerships?{Query}")).StatusCode);
        }
    }

    [Fact]
    public async Task The_detail_and_obligation_list_use_public_ids_and_hide_nothing_else()
    {
        var c = await As("demo.partner");
        var detail = (await Json(await c.GetAsync($"/api/v1/partnerships/{PartnershipFixtures.Juniper}?{Query}"))).GetProperty("data");
        Assert.Equal(5, detail.GetProperty("obligations").GetArrayLength());
        Assert.Equal(PartnershipFixtures.Juniper, detail.GetProperty("agreement").GetProperty("agreementId").GetGuid());
        var list = (await Json(await c.GetAsync($"/api/v1/partnerships/{PartnershipFixtures.Cedar}/obligations?{Query}"))).GetProperty("data");
        Assert.Equal(2, list.GetArrayLength());
        Assert.False(list[0].GetProperty("isComplete").GetBoolean());   // work done, evidence missing
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/partnerships/{Guid.NewGuid()}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task A_period_after_the_as_of_date_is_refused()
    {
        var r = await (await As("demo.partner")).GetAsync($"/api/v1/partnerships?{Query}&toDate=2026-12-20");
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }

    [Fact]
    public async Task The_dashboard_is_exportable_as_a_table_and_the_persona_opens_on_it()
    {
        var c = await As("demo.partner");
        var d = (await Json(await c.GetAsync($"/api/v1/dashboards/partnerships?{Query}"))).GetProperty("data");
        Assert.Equal(["partnership-kpis", "partnership-basis", "partnership-agreements", "open-obligations"], d.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()));
        var csv = await c.GetAsync($"/api/v1/exports/table?dashboard=partnerships&widget=open-obligations&format=CSV&{Query}");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.Contains("Q3 report", await csv.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.marketing")).GetAsync($"/api/v1/exports/table?dashboard=partnerships&widget=open-obligations&{Query}")).StatusCode);
        var w = (await Json(await c.GetAsync("/api/v1/workspace"))).GetProperty("data");
        Assert.Equal("partnerships", w.GetProperty("homeDashboard").GetString());
    }
}
