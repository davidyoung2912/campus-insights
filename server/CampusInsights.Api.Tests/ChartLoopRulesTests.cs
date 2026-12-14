using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class ChartLoopRulesTests
{
    private static LoopCount C(string ev, string reason, int n) => new(ev, reason, n);

    [Fact]
    public void Empty_counts_give_no_ratios_not_zero()
    {
        var r = ChartLoopReportRules.Build([], null);
        Assert.Null(r.WatchesPerRecommendation);
        Assert.Null(r.RecoveryRate);
        Assert.Null(r.AverageDaysToRecovery);
        Assert.Null(r.UsefulRate);
        Assert.Equal(5, r.Verdicts.Count);
        Assert.Equal(6, r.Feedback.Count);
    }

    [Fact]
    public void Ratios_are_ratios_of_sums_and_unknown_is_left_out_of_recovery()
    {
        var r = ChartLoopReportRules.Build([
            C(ChartLoopEvents.Shown, "", 10), C(ChartLoopEvents.Shown, "", 10), C(ChartLoopEvents.Watched, "", 5),
            C(ChartLoopEvents.Verdict, "RECOVERED", 2), C(ChartLoopEvents.Verdict, "WORSE", 1), C(ChartLoopEvents.Verdict, "NO_CHANGE", 1), C(ChartLoopEvents.Verdict, "UNKNOWN", 4),
            C(ChartLoopEvents.Feedback, "HELPFUL", 1), C(ChartLoopEvents.Feedback, "TOO_VAGUE", 3)], 9.5);
        Assert.Equal(20, r.Shown);
        Assert.Equal(0.25, r.WatchesPerRecommendation);
        Assert.Equal(0.5, r.RecoveryRate);
        Assert.Equal(9.5, r.AverageDaysToRecovery);
        Assert.Equal(0.25, r.UsefulRate);
    }

    [Fact]
    public void Days_to_recovery_is_dropped_when_nothing_recovered()
        => Assert.Null(ChartLoopReportRules.Build([C(ChartLoopEvents.Verdict, "WORSE", 1)], 3.0).AverageDaysToRecovery);

    [Theory]
    [InlineData("RECOMMENDATION_SHOWN", "", true)]
    [InlineData("RECOMMENDATION_SHOWN", "X", false)]
    [InlineData("WATCH_STARTED", "", true)]
    [InlineData("VERDICT", "RECOVERED", true)]
    [InlineData("VERDICT", "HELPFUL", false)]
    [InlineData("FEEDBACK", "HELPFUL", true)]
    [InlineData("FEEDBACK", "free text", false)]
    [InlineData("OTHER", "", false)]
    public void Only_known_codes_are_counted(string ev, string reason, bool ok) => Assert.Equal(ok, ChartLoopReportRules.Accepts(ev, reason));

    [Fact]
    public void Every_event_has_a_way_in() => Assert.Equal(4, ChartLoopEvents.All.Count);
}
