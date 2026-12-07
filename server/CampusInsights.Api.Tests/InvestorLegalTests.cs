using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated investor and legal fixtures (docs/kpi-fixtures.md section 18). As-of 2026-12-06, legal due-soon horizon 30 days.</summary>
public static class InvestorFixtures
{
    public static readonly DateOnly AsOf = new(2026, 12, 6);
    public static readonly Guid Fund = Guid.Parse("e1000000-0000-0000-0000-0000000000e1");
    public static readonly Guid Joint = Guid.Parse("e2000000-0000-0000-0000-0000000000e2");
    public static readonly Guid Third = Guid.Parse("e3000000-0000-0000-0000-0000000000e3");
    public static readonly Guid Single = Guid.Parse("e4000000-0000-0000-0000-0000000000e4");

    // Fund: 250M committed, 180M contributed, 7.5M income + 12M capital distributed. JV: 60M of 60M, 2.4M income. P3: 45M of 90M, nothing distributed. Single: no commitment snapshot yet.
    public static readonly IReadOnlyList<VehicleFact> Vehicles =
    [
        new(Fund, "OV-FUND", "Fund I", "FUND", new DateOnly(2026, 9, 30), 250_000_000m, 180_000_000m, "USD", 7_500_000m, 12_000_000m),
        new(Joint, "OV-JV", "JV Portfolio", "JOINT_VENTURE", new DateOnly(2026, 9, 30), 60_000_000m, 60_000_000m, "USD", 2_400_000m, 0m),
        new(Third, "OV-P3", "P3 Vehicle", "P3", new DateOnly(2026, 9, 30), 90_000_000m, 45_000_000m, "USD", 0m, 0m),
        new(Single, "OV-SGL", "Single Asset", "SINGLE_ASSET", null, null, null, null, 0m, 0m),
    ];

    // Fund: L-1 done and evidenced, L-2 work done but no evidence (overdue), L-3 due in 14 days. JV: L-9 done, L-4 overdue, L-5 next quarter. P3: L-6 accepted, L-7 next quarter. Single: L-8 not due yet.
    public static readonly LegalFacts Legal = new(
    [
        new(Fund, "OV-FUND", "Fund I", "FUND", 2, 1, 2, 1, 1, 2),
        new(Joint, "OV-JV", "JV Portfolio", "JOINT_VENTURE", 2, 1, 2, 1, 0, 2),
        new(Third, "OV-P3", "P3 Vehicle", "P3", 1, 1, 1, 0, 0, 1),
        new(Single, "OV-SGL", "Single Asset", "SINGLE_ASSET", 0, 0, 1, 0, 0, 1),
    ],
    [
        new(Fund, "L-1", "Audited statements", "REPORTING", new DateOnly(2026, 10, 31), "COMPLETE", "COMPLETE", "FINANCE"),
        new(Fund, "L-2", "Investor tax package", "TAX", new DateOnly(2026, 11, 15), "COMPLETE", "INCOMPLETE", "INVESTOR_REPORTING"),
        new(Fund, "L-3", "Compliance certificate", "COMPLIANCE", new DateOnly(2026, 12, 20), "OPEN", "NOT_STARTED", "LEGAL_RISK"),
        new(Joint, "L-9", "Prior covenant certificate", "FINANCING", new DateOnly(2026, 10, 15), "COMPLETE", "COMPLETE", "FINANCE"),
        new(Joint, "L-4", "Covenant certificate", "FINANCING", new DateOnly(2026, 11, 30), "IN_PROGRESS", "NOT_STARTED", "FINANCE"),
        new(Joint, "L-5", "Insurance renewal", "INSURANCE", new DateOnly(2027, 2, 28), "OPEN", "NOT_STARTED", "LEGAL_RISK"),
        new(Third, "L-6", "Ground lease estoppel", "PROPERTY", new DateOnly(2026, 9, 30), "ACCEPTED", "ACCEPTED", "LEGAL_RISK"),
        new(Third, "L-7", "Annual attestation", "COMPLIANCE", new DateOnly(2027, 3, 31), "OPEN", "NOT_STARTED", "LEGAL_RISK"),
        new(Single, "L-8", "Good standing", "ENTITY", new DateOnly(2027, 6, 30), "OPEN", "NOT_STARTED", "LEGAL_RISK"),
    ]);
}

/// <summary>Only the user keys listed in <see cref="Granted"/> see a vehicle, and only the vehicles listed for them; everyone else sees nothing, whatever else they may read.</summary>
public sealed class FixtureInvestorStore : IInvestorStore
{
    public Dictionary<long, HashSet<Guid>> Granted { get; } = [];

    public Task<IReadOnlyList<VehicleFact>> FactsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<VehicleFact>>(Granted.TryGetValue(userKey, out var ids) ? InvestorFixtures.Vehicles.Where(v => ids.Contains(v.VehicleId)).ToList() : []);
}

public sealed class FixtureLegalStore : ILegalStore
{
    public Dictionary<long, HashSet<Guid>> Granted { get; } = [];

    public Task<LegalFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct)
    {
        if (!Granted.TryGetValue(userKey, out var ids)) return Task.FromResult(new LegalFacts([], []));
        var f = InvestorFixtures.Legal;
        return Task.FromResult(new LegalFacts(f.Vehicles.Where(v => ids.Contains(v.VehicleId)).ToList(), f.Obligations.Where(o => ids.Contains(o.VehicleId)).ToList()));
    }
}

public class InvestorCalculatorTests
{
    private static readonly IReadOnlyList<VehicleResult> Vehicles = InvestorCalculator.Vehicles(InvestorFixtures.Vehicles);

    [Fact]
    public void Vehicles_are_ordered_by_code()
    {
        Assert.Equal(["OV-FUND", "OV-JV", "OV-P3", "OV-SGL"], Vehicles.Select(v => v.Vehicle.VehicleCode));
    }

    [Fact]
    public void Contributed_share_and_distributions_to_paid_in_are_ratios_of_the_vehicle_amounts()
    {
        Assert.Equal(180m / 250m, Vehicles[0].ContributedShare.Value);
        Assert.Equal(19_500_000m / 180_000_000m, Vehicles[0].DistributionsToPaidIn.Value);   // income and return of capital both count
        Assert.Equal(1m, Vehicles[1].ContributedShare.Value);
        Assert.Equal(0.5m, Vehicles[2].ContributedShare.Value);
        Assert.Equal(0m, Vehicles[2].DistributionsToPaidIn.Value);                           // a real zero, not a missing value
    }

    [Fact]
    public void A_vehicle_without_a_snapshot_has_no_value_never_zero()
    {
        var v = Vehicles[3];
        Assert.False(v.ContributedShare.HasValue);
        Assert.Equal(UnavailableReason.NoData, v.ContributedShare.Reason);
        Assert.False(v.DistributionsToPaidIn.HasValue);
    }

    [Fact]
    public void Nothing_committed_or_contributed_is_a_zero_denominator_not_a_percentage()
    {
        var nothing = new VehicleFact(Guid.NewGuid(), "X", "x", "FUND", new DateOnly(2026, 9, 30), 0m, 0m, "USD", 100m, 0m);
        Assert.Equal(UnavailableReason.ZeroDenominator, InvestorCalculator.ContributedShare(nothing).Reason);
        Assert.Equal(UnavailableReason.ZeroDenominator, InvestorCalculator.DistributionsToPaidIn(nothing).Reason);
    }

    [Fact]
    public void Totals_are_a_ratio_of_sums_over_the_vehicles_with_a_position()
    {
        var t = InvestorCalculator.Totals(Vehicles);
        Assert.Equal(285m / 400m, t.ContributedShare.Value);                 // 0.7125, not the mean of 0.72, 1 and 0.5
        Assert.Equal(21_900_000m / 285_000_000m, t.DistributionsToPaidIn.Value);
        Assert.Equal(400_000_000m, t.Committed);
        Assert.Equal(285_000_000m, t.Contributed);
        Assert.Equal(21_900_000m, t.Distributed);
        Assert.Equal("USD", t.CurrencyCode);
        Assert.Equal((4, 3), (t.VehicleCount, t.VehiclesWithPosition));
    }

    [Fact]
    public void A_vehicle_with_distributions_but_no_snapshot_does_not_inflate_the_total()
    {
        var stray = new VehicleFact(Guid.NewGuid(), "OV-ZZ", "Stray", "FUND", null, null, null, null, 50_000_000m, 0m);
        var t = InvestorCalculator.Totals(InvestorCalculator.Vehicles([.. InvestorFixtures.Vehicles, stray]));
        Assert.Equal(21_900_000m, t.Distributed);
    }

    [Fact]
    public void Currencies_are_never_added_together()
    {
        var euro = new VehicleFact(Guid.NewGuid(), "OV-EU", "Euro", "FUND", new DateOnly(2026, 9, 30), 10m, 5m, "EUR", 0m, 0m);
        var t = InvestorCalculator.Totals(InvestorCalculator.Vehicles([.. InvestorFixtures.Vehicles, euro]));
        Assert.True(t.MixedCurrency);
        Assert.False(t.ContributedShare.HasValue);
        Assert.Null(t.Committed);
        Assert.False(InvestorCalculator.Totals([]).ContributedShare.HasValue);
    }
}

public class LegalCalculatorTests
{
    private static readonly IReadOnlyList<LegalVehicleResult> Vehicles = LegalCalculator.Vehicles(InvestorFixtures.Legal, InvestorFixtures.AsOf);

    [Fact]
    public void Vehicles_are_ordered_by_overdue_count_then_code()
    {
        Assert.Equal(["OV-FUND", "OV-JV", "OV-P3", "OV-SGL"], Vehicles.Select(v => v.Vehicle.VehicleCode));
    }

    [Fact]
    public void Completion_is_a_ratio_and_a_vehicle_with_nothing_due_has_no_value()
    {
        Assert.Equal(0.5m, Vehicles[0].Completion.Value);    // Fund 1 of 2 (L-2 has no evidence)
        Assert.Equal(0.5m, Vehicles[1].Completion.Value);    // JV 1 of 2
        Assert.Equal(1m, Vehicles[2].Completion.Value);
        Assert.False(Vehicles[3].Completion.HasValue);
        Assert.Equal(UnavailableReason.ZeroDenominator, Vehicles[3].Completion.Reason);
    }

    [Fact]
    public void Totals_are_a_ratio_of_sums_not_a_mean_of_rates()
    {
        var t = LegalCalculator.Totals(Vehicles);
        Assert.Equal(3m / 5m, t.Completion.Value);           // not (0.5 + 0.5 + 1) / 3
        Assert.Equal((4, 6, 2, 1, 6), (t.VehicleCount, t.OpenCount, t.OverdueCount, t.DueSoonCount, t.EvidenceIncompleteCount));
        Assert.False(LegalCalculator.Totals([]).Completion.HasValue);
    }

    [Fact]
    public void Obligations_are_classified_by_the_same_evidence_rule_as_partnerships()
    {
        var fund = Vehicles[0].Obligations;
        Assert.Equal(["L-1", "L-2", "L-3"], fund.Select(o => o.Code));
        Assert.Equal([true, false, false], fund.Select(o => o.IsComplete));       // L-2: work done, evidence missing
        Assert.Equal([false, true, false], fund.Select(o => o.IsOverdue));
        Assert.Equal([false, false, true], fund.Select(o => o.IsDueSoon));
    }
}

public class InvestorLegalApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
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
    public async Task An_investor_sees_only_the_vehicle_granted_and_the_hand_calculated_figures()
    {
        var c = await As("demo.investor");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/investor/vehicles?{Query}"))).GetProperty("data");
        Assert.Equal(1, data.GetProperty("vehicles").GetArrayLength());
        Assert.Equal("OV-FUND", data.GetProperty("vehicles")[0].GetProperty("vehicleCode").GetString());
        Assert.Equal(0.72m, data.GetProperty("totals").GetProperty("contributedShare").GetProperty("value").GetDecimal());
        Assert.Equal(HttpStatusCode.OK, (await c.GetAsync($"/api/v1/analytics/investor/vehicles/{InvestorFixtures.Fund}?{Query}")).StatusCode);
        // A vehicle outside the grant is indistinguishable from one that does not exist.
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/investor/vehicles/{InvestorFixtures.Joint}?{Query}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/investor/vehicles/{Guid.NewGuid()}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task Investor_access_without_a_vehicle_grant_sees_no_vehicle()
    {
        var c = await As("demo.asset");   // holds INVESTOR.READ and PORTFOLIO.READ but no OWNERSHIP_VEHICLE grant
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/investor/vehicles?{Query}"))).GetProperty("data");
        Assert.Equal(0, data.GetProperty("vehicles").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("totals").GetProperty("contributedShare").GetProperty("value").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/investor/vehicles/{InvestorFixtures.Fund}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task A_vehicle_without_a_snapshot_is_listed_with_no_value()
    {
        var data = (await Json(await (await As("demo.legal")).GetAsync($"/api/v1/analytics/investor/vehicles?{Query}"))).GetProperty("data");
        Assert.Equal(4, data.GetProperty("vehicles").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("vehicles")[3].GetProperty("contributedShare").GetProperty("value").ValueKind);
        Assert.Equal(0.7125m, data.GetProperty("totals").GetProperty("contributedShare").GetProperty("value").GetDecimal());
    }

    [Fact]
    public async Task The_permissions_are_needed()
    {
        foreach (var who in new[] { "demo.cfo", "demo.marketing", "demo.partner", "demo.development" })
        {
            var c = await As(who);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/analytics/investor/vehicles?{Query}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/dashboards/investor?{Query}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/analytics/legal/obligations?{Query}")).StatusCode);
            Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"/api/v1/dashboards/legal?{Query}")).StatusCode);
        }
        // Investor access alone is not legal access.
        var investor = await As("demo.investor");
        Assert.Equal(HttpStatusCode.Forbidden, (await investor.GetAsync($"/api/v1/analytics/legal/obligations?{Query}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await investor.GetAsync($"/api/v1/dashboards/legal?{Query}")).StatusCode);
    }

    [Fact]
    public async Task The_legal_register_shows_the_hand_calculated_figures_and_hides_vehicles_outside_the_grant()
    {
        var c = await As("demo.legal");
        var data = (await Json(await c.GetAsync($"/api/v1/analytics/legal/obligations?{Query}"))).GetProperty("data");
        Assert.Equal(0.6m, data.GetProperty("totals").GetProperty("completion").GetProperty("value").GetDecimal());
        Assert.Equal(4, data.GetProperty("vehicles").GetArrayLength());
        Assert.Equal("OV-FUND", data.GetProperty("vehicles")[0].GetProperty("vehicleCode").GetString());
        Assert.Equal(3, data.GetProperty("vehicles")[0].GetProperty("obligations").GetArrayLength());
        var detail = (await Json(await c.GetAsync($"/api/v1/analytics/legal/obligations/{InvestorFixtures.Joint}?{Query}"))).GetProperty("data");
        Assert.Equal(3, detail.GetProperty("obligations").GetArrayLength());
        Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/legal/obligations/{Guid.NewGuid()}?{Query}")).StatusCode);

        factory.Legal.Granted[106L] = [InvestorFixtures.Fund];   // narrow the grant: the other vehicles vanish
        try
        {
            var narrow = (await Json(await c.GetAsync($"/api/v1/analytics/legal/obligations?{Query}"))).GetProperty("data");
            Assert.Equal(1, narrow.GetProperty("vehicles").GetArrayLength());
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"/api/v1/analytics/legal/obligations/{InvestorFixtures.Joint}?{Query}")).StatusCode);
        }
        finally
        {
            factory.Legal.Granted[106L] = [InvestorFixtures.Fund, InvestorFixtures.Joint, InvestorFixtures.Third, InvestorFixtures.Single];
        }
    }

    [Fact]
    public async Task The_dashboards_are_exportable_as_tables_and_the_personas_open_on_them()
    {
        var investor = await As("demo.investor");
        var d = (await Json(await investor.GetAsync($"/api/v1/dashboards/investor?{Query}"))).GetProperty("data");
        Assert.Equal(["investor-kpis", "investor-basis", "ownership-vehicles"], d.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()));
        var csv = await investor.GetAsync($"/api/v1/exports/table?dashboard=investor&widget=ownership-vehicles&format=CSV&{Query}");
        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        var text = await csv.Content.ReadAsStringAsync();
        Assert.Contains("Fund I", text);
        Assert.DoesNotContain("JV Portfolio", text);
        Assert.Equal("investor", (await Json(await investor.GetAsync("/api/v1/workspace"))).GetProperty("data").GetProperty("homeDashboard").GetString());

        var legal = await As("demo.legal");
        var l = (await Json(await legal.GetAsync($"/api/v1/dashboards/legal?{Query}"))).GetProperty("data");
        Assert.Equal(["legal-kpis", "legal-basis", "legal-vehicles", "legal-open-obligations"], l.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()));
        // Export needs REPORTS.EXPORT as well: the legal role does not hold it, and the investor role does not hold LEGAL.READ.
        Assert.Equal(HttpStatusCode.Forbidden, (await legal.GetAsync($"/api/v1/exports/table?dashboard=legal&widget=legal-open-obligations&{Query}")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await investor.GetAsync($"/api/v1/exports/table?dashboard=legal&widget=legal-open-obligations&{Query}")).StatusCode);
        Assert.Equal("legal", (await Json(await legal.GetAsync("/api/v1/workspace"))).GetProperty("data").GetProperty("homeDashboard").GetString());
    }
}
