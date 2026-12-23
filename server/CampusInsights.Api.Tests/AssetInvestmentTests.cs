using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// The asset investment fixture (docs/kpi-fixtures.md section 13d), over the finance fixture's October and November 2026. Property NOI actual: FX-A 45,000 and 48,000, FX-B 20,000 and 22,000.
/// Original underwriting: FX-A 44,000 and 50,000, FX-B 21,000 and 19,000. Plan milestones due: FX-A 4 (3 done), FX-B 2 (2 done). FX-A value 1,200,000; FX-B has none. FX-A debt service
/// 30,000 a month with a 2,000 reserve; FX-B has no debt. Two completed projects.
/// </summary>
public static class AssetFixtures
{
    private static readonly string Usd = "USD";

    public static readonly AssetInvestmentFacts Facts = new(
        [new(FinanceFixtures.A, FinanceFixtures.Oct, "UW-ORIG", Usd, 44_000m), new(FinanceFixtures.A, FinanceFixtures.Nov, "UW-ORIG", Usd, 50_000m),
         new(FinanceFixtures.B, FinanceFixtures.Oct, "UW-ORIG", Usd, 21_000m), new(FinanceFixtures.B, FinanceFixtures.Nov, "UW-ORIG", Usd, 19_000m)],
        [new(FinanceFixtures.A, 4, 3), new(FinanceFixtures.B, 2, 2)],
        [new(FinanceFixtures.A, new DateOnly(2026, 6, 30), "INTERNAL_ESTIMATE", Usd, 1_200_000m)],
        [new(FinanceFixtures.A, FinanceFixtures.Oct, Usd, 30_000m, 2_000m), new(FinanceFixtures.A, FinanceFixtures.Nov, Usd, 30_000m, 2_000m)],
        [new(Guid.Parse("f2000000-0000-0000-0000-000000000001"), "PRJ-1", "Refresh one", FinanceFixtures.A, 150_000m, 195_000m, new DateOnly(2026, 9, 30), Usd, 450_000m),
         new(Guid.Parse("f2000000-0000-0000-0000-000000000002"), "PRJ-2", "Refresh two", null, 100_000m, 90_000m, new DateOnly(2026, 9, 30), Usd, 50_000m)]);

    public static readonly FinancePeriod Period = new(FinanceFixtures.Oct, FinanceFixtures.Nov);
}

public sealed class FixtureAssetInvestmentStore : IAssetInvestmentStore
{
    public Task<AssetInvestmentFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly fromMonth, DateOnly toMonth, OccupancyFilter f, CancellationToken ct)
    {
        if (userKey != 102) return Task.FromResult(new AssetInvestmentFacts([], [], [], [], []));
        bool Visible(Guid p) => f.PropertyId is null || f.PropertyId == p;
        var facts = AssetFixtures.Facts;
        return Task.FromResult(new AssetInvestmentFacts(facts.Underwriting.Where(x => Visible(x.PropertyId)).ToList(), facts.Milestones.Where(x => Visible(x.PropertyId)).ToList(),
            facts.Valuations.Where(x => Visible(x.PropertyId)).ToList(), facts.Debt.Where(x => Visible(x.PropertyId)).ToList(),
            f.PropertyId is null ? facts.Projects : facts.Projects.Where(x => x.PropertyId == f.PropertyId).ToList()));
    }
}

public class AssetInvestmentCalculatorTests
{
    private static AssetInvestmentResult Run(IReadOnlyDictionary<(Guid, DateOnly), decimal>? noi = null, AssetInvestmentFacts? facts = null) =>
        AssetInvestmentCalculator.Compute(FinanceFixtures.Properties, AssetFixtures.Period, noi ?? AssetInvestmentCalculator.FinalNoi(FinanceFixtures.Actuals, FinanceFixtures.ClosedPeriods), facts ?? AssetFixtures.Facts);

    [Fact]
    public void Final_NOI_is_each_closed_property_month_and_leaves_out_a_month_that_is_not_closed()
    {
        var closed = AssetInvestmentCalculator.FinalNoi(FinanceFixtures.Actuals, FinanceFixtures.ClosedPeriods);
        Assert.Equal(4, closed.Count);
        Assert.Equal(45_000m, closed[(FinanceFixtures.A, FinanceFixtures.Oct)]);
        Assert.Equal(22_000m, closed[(FinanceFixtures.B, FinanceFixtures.Nov)]);
        Assert.Equal(2, AssetInvestmentCalculator.FinalNoi(FinanceFixtures.Actuals, FinanceFixtures.OpenPeriods).Count);
    }

    [Fact]
    public void Underwriting_variance_is_the_sum_of_actual_less_the_sum_of_underwriting()
    {
        var r = Run();
        Assert.Equal(1_000m, r.UnderwritingVariance.Value);   // (93,000 + 42,000) - (94,000 + 40,000)
        Assert.Equal(0.007463m, Math.Round(r.UnderwritingVariancePercent!.Value, 6));
        Assert.Equal(2, r.UnderwritingProperties);
        Assert.Equal(-1_000m, r.Properties[0].UnderwritingVariance.Value);
        Assert.Equal(2_000m, r.Properties[1].UnderwritingVariance.Value);
    }

    [Fact]
    public void A_month_without_closed_actuals_or_without_underwriting_is_not_compared()
    {
        var open = Run(AssetInvestmentCalculator.FinalNoi(FinanceFixtures.Actuals, FinanceFixtures.OpenPeriods));
        Assert.Equal(0m, open.UnderwritingVariance.Value);   // October only: (45,000 + 20,000) - (44,000 + 21,000)
        Assert.Null(Run(new Dictionary<(Guid, DateOnly), decimal>()).UnderwritingVariance.Value);
    }

    [Fact]
    public void Milestone_completion_is_completed_over_due_across_properties()
    {
        var r = Run();
        Assert.Equal(5m, r.MilestoneCompletion.Numerator);
        Assert.Equal(6m, r.MilestoneCompletion.Denominator);
        Assert.Equal(0.833333m, Math.Round(r.MilestoneCompletion.Value!.Value, 6));   // not the mean of 75% and 100%
        Assert.Equal(0.75m, r.Properties[0].MilestoneCompletion.Value);
        var none = Run(facts: AssetFixtures.Facts with { Milestones = [new(FinanceFixtures.A, 0, 0)] });
        Assert.Null(none.MilestoneCompletion.Value);   // nothing due is not 100%
        Assert.Equal(UnavailableReason.ZeroDenominator, none.MilestoneCompletion.Reason);
    }

    [Fact]
    public void Debt_service_coverage_uses_NOI_less_the_reserve_and_skips_a_property_with_no_debt()
    {
        var r = Run();
        Assert.Equal(89_000m, r.Dscr.Numerator);   // (45,000 - 2,000) + (48,000 - 2,000)
        Assert.Equal(60_000m, r.Dscr.Denominator);
        Assert.Equal(1.483333m, Math.Round(r.Dscr.Value!.Value, 6));
        Assert.Equal(1, r.DscrProperties);
        Assert.Null(r.Properties[1].Dscr.Value);
        Assert.Equal(0, r.PropertiesBelowCovenant);
    }

    [Fact]
    public void A_property_below_the_coverage_threshold_is_flagged()
    {
        var thin = AssetFixtures.Facts with { Debt = [new(FinanceFixtures.A, FinanceFixtures.Oct, "USD", 40_000m, 2_000m), new(FinanceFixtures.A, FinanceFixtures.Nov, "USD", 40_000m, 2_000m)] };
        var r = Run(facts: thin);
        Assert.Equal(89_000m / 80_000m, r.Dscr.Value);   // 1.1125
        Assert.True(r.Properties[0].BelowDscrCovenant);
        Assert.Equal(1, r.PropertiesBelowCovenant);
    }

    [Fact]
    public void Cap_rate_needs_twelve_closed_months_and_a_value_estimate()
    {
        Assert.Null(Run().CapRate.Value);   // the fixture ledger has two months
        var noi = new Dictionary<(Guid, DateOnly), decimal>();
        for (var m = new DateOnly(2025, 12, 1); m <= FinanceFixtures.Nov; m = m.AddMonths(1)) noi[(FinanceFixtures.A, m)] = 40_000m;
        var priced = AssetFixtures.Facts with { Valuations = [new(FinanceFixtures.A, new DateOnly(2026, 6, 30), "INTERNAL_ESTIMATE", "USD", 8_000_000m)] };
        var r = Run(noi, priced);
        Assert.Equal(480_000m, r.CapRate.Numerator);
        Assert.Equal(8_000_000m, r.CapRate.Denominator);
        Assert.Equal(0.06m, r.CapRate.Value);
        Assert.Equal(1, r.CapRateProperties);
        noi.Remove((FinanceFixtures.A, new DateOnly(2026, 3, 1)));
        Assert.Null(Run(noi, priced).CapRate.Value);   // one missing month: no trailing twelve months
    }

    [Fact]
    public void Return_on_capital_is_the_ratio_of_summed_benefit_to_summed_investment()
    {
        var r = Run();
        Assert.Equal(35_000m, r.ReturnOnCapital.Numerator);   // 45,000 - 10,000
        Assert.Equal(500_000m, r.ReturnOnCapital.Denominator);
        Assert.Equal(0.07m, r.ReturnOnCapital.Value);   // not the mean of 10% and -20%
        Assert.Equal(0.1m, r.Projects[0].Return.Value);
        Assert.Equal(-0.2m, r.Projects[1].Return.Value);
        Assert.Null(Run(facts: AssetFixtures.Facts with { Projects = [] }).ReturnOnCapital.Value);
        var free = Run(facts: AssetFixtures.Facts with { Projects = [AssetFixtures.Facts.Projects[0] with { InvestedCapital = 0m }] });
        Assert.Equal(UnavailableReason.ZeroDenominator, free.ReturnOnCapital.Reason);
    }
}

public class AssetInvestmentApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/v1/analytics/asset/investment";
    private const string Period = "asOfDate=2026-12-06&fromDate=2026-10-01&toDate=2026-11-30";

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

    [Fact]
    public async Task The_route_needs_a_sign_in_and_finance_read_and_hides_an_unknown_property()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await (await As("demo.marketing")).GetAsync($"{Path}?{Period}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await (await As("demo.cfo")).GetAsync($"{Path}?{Period}&propertyId={Guid.NewGuid()}")).StatusCode);
    }

    [Fact]
    public async Task It_returns_the_hand_values_and_says_the_data_is_synthetic()
    {
        var body = await Json(await (await As("demo.cfo")).GetAsync($"{Path}?{Period}"));
        var data = body.GetProperty("data");
        JsonElement Metric(string code) => data.GetProperty("metrics").EnumerateArray().Single(m => m.GetProperty("code").GetString() == code);
        Assert.Equal(1_000m, Metric("AST-002").GetProperty("value").GetDecimal());
        Assert.Equal(0.833333m, Math.Round(Metric("AST-003").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(0.07m, Metric("AST-004").GetProperty("value").GetDecimal());
        Assert.False(Metric("AST-005").TryGetProperty("value", out _));
        Assert.Equal(1.483333m, Math.Round(Metric("AST-006").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(2, data.GetProperty("properties").GetArrayLength());
        Assert.Equal(2, data.GetProperty("projects").GetArrayLength());
        Assert.Contains("synthetic", data.GetProperty("dataBasis").GetString());
        var warnings = string.Join(" ", body.GetProperty("meta").GetProperty("warnings").EnumerateArray().Select(w => w.GetString()));
        Assert.Contains("synthetic demonstration data", warnings);
        Assert.Contains("DSCR covers 1 of 2", warnings);
    }

    [Fact]
    public async Task One_property_narrows_every_measure_and_the_project_list()
    {
        var data = (await Json(await (await As("demo.cfo")).GetAsync($"{Path}?{Period}&propertyId={FinanceFixtures.A}"))).GetProperty("data");
        Assert.Equal(1, data.GetProperty("properties").GetArrayLength());
        Assert.Equal(1, data.GetProperty("projects").GetArrayLength());
        Assert.Equal(-1_000m, data.GetProperty("metrics").EnumerateArray().Single(m => m.GetProperty("code").GetString() == "AST-002").GetProperty("value").GetDecimal());
    }
}
