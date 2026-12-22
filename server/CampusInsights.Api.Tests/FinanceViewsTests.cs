using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>The further finance and asset views (industry expansion V1), over the finance fixtures. See docs/kpi-fixtures.md for the figures.</summary>
public class FinanceViewsTests
{
    private static readonly OccupancyFilter All = new();
    private static readonly FinancePeriod Both = new(FinanceFixtures.Oct, FinanceFixtures.Nov);

    private sealed class FixedClock(DateTime now) : IClock
    {
        public DateTime UtcNow => now;
    }

    private static Task<FinanceResult> Result() => new FinanceService(new FixtureFinanceStore(), new FakeReferenceStore(), new FixedClock(new DateTime(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc)))
        .FinanceAsync(102, FinanceFixtures.AsOf, Both, All, CancellationToken.None);

    private static double?[] Values(Widget? w, int series = 0) => w!.Chart!.Series[series].Points.Select(p => p.Y).ToArray();

    [Fact]
    public async Task Net_revenue_by_month_is_net_of_concessions() => Assert.Equal([135_000d, 142_000d], Values(FinanceCharts.RevenueByMonth(await Result())));

    [Fact]
    public async Task Noi_against_budget_runs_from_the_furthest_behind()
    {
        var chart = FinanceCharts.NoiAgainstBudget(await Result());
        Assert.Equal(["Fixture B", "Fixture A"], chart!.Chart!.Series[0].Points.Select(p => p.X));
        Assert.Equal([2_000d, 9_000d], Values(chart));
    }

    [Fact]
    public async Task The_revenue_mix_is_by_account_and_the_expense_map_by_account_and_property()
    {
        var r = await Result();
        var mix = FinanceCharts.RevenueMix(r);
        Assert.Single(mix!.Chart!.Series);
        Assert.Equal([210_000d, 84_000d], Values(mix));
        Assert.Equal([82_000d, 30_000d, 20_000d, 10_000d], Values(FinanceCharts.ExpenseMap(r)));
    }

    [Fact]
    public async Task One_property_has_nothing_to_compare_with()
    {
        var keys = FinanceCharts.All(await Result(), null, singleProperty: true).Select(w => w.Key);
        Assert.Equal(["finance-revenue-month", "finance-expense-map"], keys);
    }

    [Fact]
    public void Cash_is_stacked_as_what_stayed_and_what_was_reversed()
    {
        var month = new CashMonth(FinanceFixtures.Oct, new CashTotals(1_000m, 20m, 0m, 0m, 3));
        var cash = new CashApplicationResult(FinanceFixtures.AsOf, Both, "USD", month.Totals, [month, new CashMonth(FinanceFixtures.Nov, CashTotals.None)], [], 1, 1,
            MetricStatus.Synthetic, null!, [], MetricRegistry.Version);
        var chart = FinanceCharts.CashByMonth(cash);
        Assert.Equal([980d, null], Values(chart));
        Assert.Equal([20d, null], Values(chart, 1));
    }

    [Fact]
    public async Task Growth_by_property_needs_as_many_months_in_both_periods()
    {
        var now = await Result();
        var prior = now with
        {
            Properties = now.Properties,
            PropertyAccounts = now.PropertyAccounts!.Select(p => p.Property.PropertyId == FinanceFixtures.B ? p with { Months = 1 } : p).ToList(),
        };
        var growth = AssetGrowth.ByProperty(now, prior);
        Assert.Equal([FinanceFixtures.A], growth.Keys);
        Assert.Equal(0m, growth[FinanceFixtures.A]);
    }

    [Fact]
    public void Value_change_shows_only_properties_valued_on_both_dates()
    {
        var result = AssetInvestmentCalculator.Compute(FinanceFixtures.Properties, AssetFixtures.Period,
            AssetInvestmentCalculator.FinalNoi(FinanceFixtures.Actuals, FinanceFixtures.ClosedPeriods), AssetFixtures.Facts);
        ValuationRow Row(Guid p, int month, decimal value) => new(p, new DateOnly(2026, month, 30), "INTERNAL_ESTIMATE", "USD", value);
        var answer = new AssetInvestmentAnswer(FinanceFixtures.AsOf, AssetFixtures.Period, "USD", result, null!, [],
            [Row(FinanceFixtures.A, 6, 100m), Row(FinanceFixtures.A, 9, 110m), Row(FinanceFixtures.B, 9, 50m)]);
        var chart = AssetCharts.ValueChange(answer);
        Assert.Equal([100d], Values(chart));
        Assert.Equal([110d], Values(chart, 1));
    }
}
