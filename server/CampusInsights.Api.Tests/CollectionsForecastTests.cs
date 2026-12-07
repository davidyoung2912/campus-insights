using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated in docs/kpi-fixtures.md section 26. Last closed month is November 2026; history is June to November.</summary>
public class CollectionsForecastTests
{
    private static readonly DateOnly Nov = new(2026, 11, 1);
    private static CashApplicationRow R(int month, string type, decimal amount) => new(FinanceFixtures.A, new DateOnly(2026, month, 1), type, "USD", amount, 1);

    private static readonly IReadOnlyList<CashApplicationRow> Rows =
    [
        R(6, CashTypes.RentReceipt, 1000m), R(7, CashTypes.RentReceipt, 1200m), R(8, CashTypes.RentReceipt, 1100m), R(9, CashTypes.RentReceipt, 1300m),
        R(10, CashTypes.RentReceipt, 1200m), R(10, CashTypes.Reversal, 200m), R(11, CashTypes.RentReceipt, 1500m),
    ];

    [Fact]
    public void History_is_six_closed_months_of_net_received()
    {
        var h = CollectionsCalculator.History(Nov, Rows);
        Assert.Equal(6, h.Count);
        Assert.Equal(new DateOnly(2026, 6, 1), h[0].Month);
        Assert.Equal([1000m, 1200m, 1100m, 1300m, 1000m, 1500m], h.Select(p => p.Net));
        Assert.All(h, p => Assert.True(p.HasData));
    }

    [Fact]
    public void The_baseline_is_the_last_three_months_average_and_is_held_flat()
    {
        var h = CollectionsCalculator.History(Nov, Rows);
        var b = CollectionsCalculator.Baseline(h);
        Assert.Equal(3800m / 3m, b);
        var f = CollectionsCalculator.Project(Nov, b, 3);
        Assert.Equal([new DateOnly(2026, 12, 1), new DateOnly(2027, 1, 1), new DateOnly(2027, 2, 1)], f.Select(x => x.Month));
        Assert.All(f, x => Assert.Equal(1266.67m, x.Amount));
    }

    [Fact]
    public void The_backtest_predicts_each_month_from_the_three_before_and_wape_is_a_ratio_of_sums()
    {
        var bt = CollectionsCalculator.Backtest(CollectionsCalculator.History(Nov, Rows));
        Assert.Equal([1100m, 1200m, 1133.33m], bt.Select(x => x.Predicted));
        Assert.Equal([1300m, 1000m, 1500m], bt.Select(x => x.Actual));
        Assert.Equal(0.2018m, CollectionsCalculator.Wape(bt)); // (200 + 200 + 366.67) / 3,800
    }

    [Fact]
    public void Too_little_history_gives_no_forecast_instead_of_a_zero()
    {
        var h = CollectionsCalculator.History(Nov, [R(10, CashTypes.RentReceipt, 500m), R(11, CashTypes.RentReceipt, 600m)]);
        Assert.Null(CollectionsCalculator.Baseline(h));
        Assert.Empty(CollectionsCalculator.Project(Nov, null, 3));
    }

    [Fact]
    public void A_gap_month_counts_as_nothing_received_but_three_months_with_cash_still_qualify()
    {
        var h = CollectionsCalculator.History(Nov, [R(8, CashTypes.RentReceipt, 900m), R(9, CashTypes.RentReceipt, 900m), R(11, CashTypes.RentReceipt, 900m)]);
        Assert.False(h[4].HasData);
        Assert.Equal(600m, CollectionsCalculator.Baseline(h)); // window Sep, Oct, Nov: (900 + 0 + 900) / 3
    }

    [Fact]
    public void Wape_has_no_value_without_actuals()
    {
        Assert.Null(CollectionsCalculator.Wape([]));
        Assert.Null(CollectionsCalculator.Wape([new CollectionsBacktest(Nov, 10m, 0m)]));
    }

    [Fact]
    public void Past_due_share_is_a_ratio_of_sums_and_empty_without_a_balance()
    {
        Assert.Equal(0.25m, CollectionsCalculator.PastDueShare(400m, 100m));
        Assert.Null(CollectionsCalculator.PastDueShare(0m, 0m));
    }

    [Theory]
    [InlineData(null, 3)]
    [InlineData(1, 1)]
    [InlineData(6, 6)]
    public void Horizon_defaults_to_three_and_accepts_one_to_six(int? asked, int expected) => Assert.Equal(expected, CollectionsCalculator.ClampHorizon(asked));

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    public void A_horizon_outside_the_range_is_refused(int asked) => Assert.Throws<ApiException>(() => CollectionsCalculator.ClampHorizon(asked));
}
