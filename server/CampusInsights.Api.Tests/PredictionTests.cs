using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

public class PredictionTests
{
    private static readonly PredictionKind Kind = new("k", "K", "Owner", "P", "PERCENT", "Mean.", 0.05, false);

    private static List<PastValue> Series(string subject, params double[] values) => values.Select((v, i) => new PastValue(subject, 2020 + i, v)).ToList();

    [Fact]
    public void The_next_value_is_the_mean_of_the_last_few()
    {
        var next = Assert.Single(Predictions.Next(Series("A", 9, 1, 2, 3, 4)));
        Assert.Equal(2.5, next.Value, 9);
        Assert.Equal(5, next.HistoryCount);
    }

    [Fact]
    public void The_backtest_uses_only_the_past_and_withholds_a_poor_method()
    {
        var steady = Predictions.Test(Series("A", 0.10, 0.12, 0.11, 0.11), Kind);
        Assert.True(steady.Shown);
        Assert.Equal(3, steady.Tests);
        // 0.02 from the first value, 0 from the mean of two, 0 from the mean of three.
        Assert.Equal(0.02 / 3, steady.TypicalMiss!.Value, 9);

        var wild = Predictions.Test(Series("A", 0.1, 0.5, 0.1, 0.6), Kind);
        Assert.False(wild.Shown);
        Assert.NotNull(wild.WithheldReason);
    }

    [Fact]
    public void Too_little_history_is_withheld() => Assert.False(Predictions.Test(Series("A", 0.1, 0.1, 0.1), Kind).Shown);

    [Fact]
    public void A_relative_limit_compares_the_miss_with_the_size_of_the_values()
    {
        var test = Predictions.Test(Series("A", 1000, 1100, 1000, 1100), Kind with { Limit = 0.15, RelativeLimit = true });
        Assert.True(test.Shown);
        Assert.True(test.RelativeMiss < 0.1);
    }
}
