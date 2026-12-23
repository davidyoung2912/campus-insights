using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// FIN-014 and FIN-016 to 018 against the finance fixture (docs/kpi-fixtures.md section 13c). Property-month NOI actual / forecast: FX-A October 45,000 / 44,000, FX-A November 48,000 / 44,000,
/// FX-B October 20,000 / 20,000, FX-B November 22,000 / 20,000. Absolute error 7,000 over actual 135,000.
/// </summary>
public class ForecastQualityCalculatorTests
{
    private static IReadOnlyList<FinanceMonth> Months(IReadOnlyList<FinancePeriodRow> periods) =>
        FinanceCalculator.Months(FinanceFixtures.Oct, FinanceFixtures.Nov, FinanceFixtures.Actuals, FinanceFixtures.Budget, FinanceFixtures.Forecast, periods);

    [Fact]
    public void Accuracy_and_bias_are_ratios_of_sums_over_the_closed_property_months()
    {
        var m = FinanceForecastCalculator.Compute(FinanceFixtures.Nov, FinanceFixtures.Actuals, FinanceFixtures.Forecast, Months(FinanceFixtures.ClosedPeriods));
        Assert.Equal(7_000m, m.ForecastAccuracy.Numerator);
        Assert.Equal(135_000m, m.ForecastAccuracy.Denominator);
        Assert.Equal(0.051852m, Math.Round(m.ForecastAccuracy.Value!.Value, 6));
        Assert.Equal(-7_000m, m.ForecastBias.Numerator);
        Assert.Equal(-0.051852m, Math.Round(m.ForecastBias.Value!.Value, 6));
        Assert.Equal(4, m.ComparedPropertyMonths);
        Assert.Equal(2, m.ComparedMonths);
        Assert.Equal(1m, m.ActualizedShare.Value);
    }

    [Fact]
    public void A_month_that_is_not_closed_is_not_compared_and_is_not_actualized()
    {
        var m = FinanceForecastCalculator.Compute(FinanceFixtures.Nov, FinanceFixtures.Actuals, FinanceFixtures.Forecast, Months(FinanceFixtures.OpenPeriods));
        Assert.Equal(1_000m, m.ForecastAccuracy.Numerator);
        Assert.Equal(65_000m, m.ForecastAccuracy.Denominator);
        Assert.Equal(0.015385m, Math.Round(m.ForecastAccuracy.Value!.Value, 6));
        Assert.Equal(2, m.ComparedPropertyMonths);
        Assert.Equal(0.5m, m.ActualizedShare.Value);
    }

    [Fact]
    public void Without_a_forecast_or_a_closed_month_there_is_no_value_never_zero()
    {
        var none = FinanceForecastCalculator.Compute(FinanceFixtures.Nov, FinanceFixtures.Actuals, [], Months(FinanceFixtures.ClosedPeriods));
        Assert.Null(none.ForecastAccuracy.Value);
        Assert.Equal(UnavailableReason.NoData, none.ForecastAccuracy.Reason);
        Assert.Null(none.ForecastBias.Value);
        Assert.Null(none.ActualizedShare.Value);
        var openOnly = FinanceForecastCalculator.Compute(FinanceFixtures.Nov, FinanceFixtures.Actuals, FinanceFixtures.Forecast, Months([new(FinanceFixtures.Oct, PeriodStatuses.Open), new(FinanceFixtures.Nov, PeriodStatuses.Open)]));
        Assert.Null(openOnly.ForecastAccuracy.Value);
        Assert.Equal(0m, openOnly.ActualizedShare.Value);
    }

    private static FinanceMonth M(DateOnly month, decimal? expenses) => new(month, PeriodStatuses.Closed, null, expenses, null, null, null);

    [Fact]
    public void Run_rate_is_the_last_three_months_average_times_the_months_left_in_the_year()
    {
        var sep = new DateOnly(2026, 9, 1);
        var run = FinanceForecastCalculator.RunRate(FinanceFixtures.Nov, [M(sep, 68_000m), M(FinanceFixtures.Oct, 71_000m), M(FinanceFixtures.Nov, 71_000m)]);
        Assert.Equal(210_000m, run.Numerator);
        Assert.Equal(3, run.Denominator);
        Assert.Equal(70_000m, run.Value);   // 210,000 / 3 x 1 month left (December)

        var june = new DateOnly(2026, 6, 1);
        Assert.Equal(360_000m, FinanceForecastCalculator.RunRate(june, [M(new DateOnly(2026, 4, 1), 60_000m), M(new DateOnly(2026, 5, 1), 60_000m), M(june, 60_000m)]).Value);   // x 6 months left
        Assert.Equal(0m, FinanceForecastCalculator.RunRate(new DateOnly(2026, 12, 1), [M(new DateOnly(2026, 10, 1), 1m), M(new DateOnly(2026, 11, 1), 1m), M(new DateOnly(2026, 12, 1), 1m)]).Value);   // nothing left to project
    }

    [Fact]
    public void Run_rate_has_no_value_with_fewer_than_three_months_or_a_month_without_ledger_lines()
    {
        Assert.Null(FinanceForecastCalculator.RunRate(FinanceFixtures.Nov, [M(FinanceFixtures.Oct, 71_000m), M(FinanceFixtures.Nov, 71_000m)]).Value);
        var sep = new DateOnly(2026, 9, 1);
        var gap = FinanceForecastCalculator.RunRate(FinanceFixtures.Nov, [M(sep, null), M(FinanceFixtures.Oct, 71_000m), M(FinanceFixtures.Nov, 71_000m)]);
        Assert.Null(gap.Value);
        Assert.Equal(UnavailableReason.NoData, gap.Reason);
    }
}

public class ForecastQualityApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Period = "asOfDate=2026-12-06&fromDate=2026-10-01&toDate=2026-11-30";
    private const string Path = "/api/v1/analytics/finance/forecast-quality";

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
    public async Task It_returns_the_hand_values_names_the_forecast_basis_and_explains_a_missing_run_rate()
    {
        var c = await As("demo.cfo");
        var body = await Json(await c.GetAsync($"{Path}?{Period}"));
        var data = body.GetProperty("data");
        JsonElement Metric(string code) => data.GetProperty("metrics").EnumerateArray().Single(m => m.GetProperty("code").GetString() == code);
        Assert.Equal(0.051852m, Math.Round(Metric("FIN-016").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(-0.051852m, Math.Round(Metric("FIN-017").GetProperty("value").GetDecimal(), 6));
        Assert.Equal(1m, Metric("FIN-018").GetProperty("value").GetDecimal());
        Assert.False(Metric("FIN-014").TryGetProperty("value", out _));   // two months: a run rate needs three
        Assert.Equal(4, data.GetProperty("comparedPropertyMonths").GetInt32());
        Assert.Contains("not a forecast frozen", data.GetProperty("forecastBasis").GetString());
        Assert.Contains("no seasonality adjustment", data.GetProperty("runRateMethod").GetString());
        var warnings = string.Join(" ", body.GetProperty("meta").GetProperty("warnings").EnumerateArray().Select(w => w.GetString()));
        Assert.Contains("flatters the forecast", warnings);
        Assert.Contains("no expense run rate", warnings);
    }
}

/// <summary>AST-001 over two property results: FX-A 93,000 now and 80,000 a year earlier, FX-B 42,000 and 40,000 (docs/kpi-fixtures.md section 13c).</summary>
public class NoiGrowthTests
{
    private static FinancePropertyResult P(Guid id, string code, decimal? noi) =>
        new(new FinanceProperty(id, code, code), noi is not null, MetricValue.Count("FIN-001", 1m), noi is null ? MetricValue.Unavailable("FIN-003", UnavailableReason.NoData) : MetricValue.Count("FIN-003", noi.Value),
            MetricValue.Count("FIN-004", 0m), FinanceCalculator.Compare(Direction.HigherIsFavorable, null, null));

    [Fact]
    public void Growth_is_the_change_in_total_same_store_NOI_over_the_absolute_prior_total()
    {
        var g = AssetGrowth.NoiGrowth([P(FinanceFixtures.A, "A", 93_000m), P(FinanceFixtures.B, "B", 42_000m)], [P(FinanceFixtures.A, "A", 80_000m), P(FinanceFixtures.B, "B", 40_000m)]);
        Assert.Equal(15_000m, g.Growth.Numerator);
        Assert.Equal(120_000m, g.Growth.Denominator);
        Assert.Equal(0.125m, g.Growth.Value);   // not the mean of 16.25% and 5%
        Assert.Equal(2, g.SameStoreProperties);
        Assert.Equal(0, g.LeftOutProperties);
    }

    [Fact]
    public void A_property_without_NOI_in_both_periods_is_left_out_of_the_cohort()
    {
        var g = AssetGrowth.NoiGrowth([P(FinanceFixtures.A, "A", 93_000m), P(FinanceFixtures.B, "B", 42_000m)], [P(FinanceFixtures.A, "A", 80_000m), P(FinanceFixtures.B, "B", null)]);
        Assert.Equal(13_000m, g.Growth.Numerator);
        Assert.Equal(80_000m, g.Growth.Denominator);
        Assert.Equal(1, g.SameStoreProperties);
        Assert.Equal(1, g.LeftOutProperties);
    }

    [Fact]
    public void No_cohort_or_a_zero_prior_total_has_no_value_never_zero()
    {
        var none = AssetGrowth.NoiGrowth([P(FinanceFixtures.A, "A", 93_000m)], []);
        Assert.Null(none.Growth.Value);
        Assert.Equal(UnavailableReason.NoData, none.Growth.Reason);
        var zero = AssetGrowth.NoiGrowth([P(FinanceFixtures.A, "A", 5m)], [P(FinanceFixtures.A, "A", 0m)]);
        Assert.Null(zero.Growth.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, zero.Growth.Reason);
    }
}
