using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated expense and vendor fixtures (docs/kpi-fixtures.md section 22). As-of 2026-12-06, period 2026-09-07 to 2026-12-06. Two properties, A and B.</summary>
public static class ProcurementFixtures
{
    public static readonly IReadOnlyList<VendorSpendRow> Vendors =
    [
        new(FacilitiesFixtures.A, "V1", "Vendor One", "PLUMBING", "USD", 10, 8, 6000m),
        new(FacilitiesFixtures.A, "V2", "Vendor Two", "HVAC", "USD", 5, 5, 2000m),
        new(FacilitiesFixtures.B, "V2", "Vendor Two", "HVAC", "USD", 3, 1, 1000m),
        new(FacilitiesFixtures.B, "V3", "Vendor Three", "GROUNDS", "USD", 2, 2, 500m),
        new(FacilitiesFixtures.B, "V4", "Vendor Four", "ELECTRIC", "USD", 2, 1, 500m),
    ];

    public static readonly IReadOnlyList<ExpenseRow> Expenses =
    [
        new(FacilitiesFixtures.A, "USD", 120000m, 100000m, 30000m, 3000, 3),
        new(FacilitiesFixtures.B, "USD", 40000m, 50000m, 10000m, 1000, 3),
    ];
}

/// <summary>Expense fixture store: the analyst (100), COO (101), finance (102) and marketing user (105) see both properties; everyone else nothing.</summary>
public sealed class FixtureExpenseStore : IExpenseStore
{
    private static bool Visible(long userKey, Guid property, OccupancyFilter f) => userKey is 100 or 101 or 102 or 105 && (f.PropertyId is null || f.PropertyId == property);

    public Task<ExpenseFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new ExpenseFacts(new[] { PipelineFixtures.PropA, PipelineFixtures.PropB }.Where(p => Visible(userKey, p.PropertyId, f)).ToList(),
            ProcurementFixtures.Vendors.Where(r => Visible(userKey, r.PropertyId, f)).ToList(), ProcurementFixtures.Expenses.Where(r => Visible(userKey, r.PropertyId, f)).ToList()));
}

public class ExpenseCalculatorTests
{
    [Fact]
    public void Vendor_measures_are_ratios_of_sums()
    {
        var m = ExpenseCalculator.Metrics(ProcurementFixtures.Vendors, ProcurementFixtures.Expenses);
        Assert.Equal(0.95m, m.Concentration.Value);
        Assert.Equal(17m / 22m, m.VendorSla.Value);
        Assert.Equal(10m, m.UtilityCost.Value);
        Assert.Equal(10000m / 150000m, m.ControllableVariance.Value);
    }

    [Fact]
    public void Vendors_are_summed_across_properties_and_ordered_by_spend()
    {
        var v = ExpenseCalculator.Vendors(ProcurementFixtures.Vendors);
        Assert.Equal(["V1", "V2", "V3", "V4"], v.Select(x => x.VendorCode));
        Assert.Equal(3000m, v[1].Spend);
        Assert.Equal(0.3m, v[1].Share.Value);
        Assert.Equal(6m / 8m, v[1].SlaCompliance.Value);
    }

    [Fact]
    public void Nothing_to_divide_gives_no_value_never_zero()
    {
        var m = ExpenseCalculator.Metrics([], []);
        Assert.Null(m.Concentration.Value);
        Assert.Null(m.VendorSla.Value);
        Assert.Null(m.UtilityCost.Value);
        Assert.Null(m.ControllableVariance.Value);
    }

    [Fact]
    public void A_property_with_no_closed_month_has_no_data()
    {
        var p = ExpenseCalculator.Property(PipelineFixtures.PropA, [new(FacilitiesFixtures.A, "USD", 5m, 5m, 5m, 100, 0)]);
        Assert.False(p.HasData);
    }
}

public class ProcurementApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Query = "asOfDate=2026-12-06&fromDate=2026-09-07&toDate=2026-12-06";
    private static readonly string[] Paths = ["/api/v1/analytics/expenses/summary", "/api/v1/analytics/vendors/performance", "/api/v1/dashboards/procurement"];

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var token = (await Json(r)).GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Json(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.Clone();

    private static JsonElement Metric(JsonElement metrics, string code) => metrics.EnumerateArray().Single(m => m.GetProperty("code").GetString() == code);

    [Fact]
    public async Task Anonymous_gets_401_and_a_caller_without_finance_read_gets_403()
    {
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(p)).StatusCode);
        var c = await As("demo.facilities");
        foreach (var p in Paths) Assert.Equal(HttpStatusCode.Forbidden, (await c.GetAsync($"{p}?{Query}")).StatusCode);
    }

    [Fact]
    public async Task Expenses_and_vendors_return_the_hand_calculated_values()
    {
        var c = await As("demo.cfo");
        var e = (await Json(await c.GetAsync($"/api/v1/analytics/expenses/summary?{Query}"))).GetProperty("data");
        Assert.Equal(10m, Metric(e.GetProperty("metrics"), "EXP-006").GetProperty("value").GetDecimal());
        Assert.Equal(10000m / 150000m, Metric(e.GetProperty("metrics"), "EXP-008").GetProperty("value").GetDecimal());
        Assert.Equal(3, e.GetProperty("closedMonths").GetInt32());
        var v = (await Json(await c.GetAsync($"/api/v1/analytics/vendors/performance?{Query}"))).GetProperty("data");
        Assert.Equal(0.95m, Metric(v.GetProperty("metrics"), "EXP-003").GetProperty("value").GetDecimal());
        Assert.Equal(17m / 22m, Metric(v.GetProperty("metrics"), "EXP-010").GetProperty("value").GetDecimal());
        Assert.Equal(10000m, v.GetProperty("totalSpend").GetDecimal());
        Assert.Equal(["V1", "V2", "V3", "V4"], v.GetProperty("vendors").EnumerateArray().Select(x => x.GetProperty("vendorCode").GetString()));
    }

    [Fact]
    public async Task The_dashboard_carries_its_widgets()
    {
        var c = await As("demo.cfo");
        var d = (await Json(await c.GetAsync($"/api/v1/dashboards/procurement?{Query}"))).GetProperty("data");
        var keys = d.GetProperty("widgets").EnumerateArray().Select(w => w.GetProperty("key").GetString()).ToList();
        Assert.Equal("PROCUREMENT", d.GetProperty("dashboardCode").GetString());
        Assert.All(new[] { "procurement-kpis", "procurement-basis", "vendor-spend", "property-expenses" }, k => Assert.Contains(k, keys));
    }

    [Fact]
    public async Task A_bad_period_is_a_400_an_unknown_property_a_404_and_no_internal_key_is_returned()
    {
        var c = await As("demo.cfo");
        Assert.Equal(HttpStatusCode.BadRequest, (await c.GetAsync("/api/v1/analytics/vendors/performance?asOfDate=2026-12-06&fromDate=2026-12-01&toDate=2026-11-01")).StatusCode);
        foreach (var p in Paths)
        {
            Assert.Equal(HttpStatusCode.NotFound, (await c.GetAsync($"{p}?{Query}&propertyId={Guid.NewGuid()}")).StatusCode);
            Assert.DoesNotMatch(new Regex(@"""\w+Key""\s*:"), await (await c.GetAsync($"{p}?{Query}")).Content.ReadAsStringAsync());
        }
    }

    [Fact]
    public void The_procurement_persona_is_configured()
    {
        Assert.Equal(["home", "procurement", "work", "me"], WorkspaceCatalog.Procurement.Tabs);
        Assert.Same(WorkspaceCatalog.Procurement, WorkspaceCatalog.For("PROCUREMENT"));
        Assert.True(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Procurement, new HashSet<string> { "FINANCE.READ" }));
        Assert.False(WorkspaceCatalog.CanOpenHome(WorkspaceCatalog.Procurement, new HashSet<string> { "OPERATIONS.READ" }));
    }

    [Fact]
    public async Task The_dashboard_builder_never_invents_a_number()
    {
        var clock = new ProcurementClock();
        var r = await new ExpenseService(new FixtureExpenseStore(), new FakeReferenceStore(), clock).AnalyseAsync(102, new DateOnly(2026, 12, 6), new DateOnly(2026, 9, 7), new DateOnly(2026, 12, 6), new(), CancellationToken.None);
        var cards = ProcurementDashboardBuilder.Cards(r);
        Assert.Equal(5, cards.Count);
        Assert.Equal(0.95m, cards[0].Metric.Value);
        Assert.Equal("WARNING", cards[3].Severity);
        // The fixture holds no orders or invoices, so the commitment card has no value.
        Assert.Null(cards[4].Metric.Value);
    }
}

file sealed class ProcurementClock : IClock
{
    public DateTime UtcNow => new(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
}
