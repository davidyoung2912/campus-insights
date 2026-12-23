using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>The rules behind the fields added for the pictures (docs/visual-pages-plan.md, VP13).</summary>
public sealed class NewPictureFieldTests
{
    [Theory]
    [InlineData("MORNING", 480, 720)]
    [InlineData("AFTERNOON", 720, 1020)]
    [InlineData("ANYTIME", 480, 1020)]
    public void A_visit_window_has_fixed_minutes(string code, int start, int end) => Assert.Equal((start, end), CrewJobRules.WindowMinutes(code));

    [Fact]
    public void Stages_ahead_follow_the_usual_order_and_promise_no_decision()
    {
        Assert.Equal([LeasingApplicationRules.Approved, LeasingApplicationRules.LeasePreparation, LeasingApplicationRules.LeaseExecuted], LeasingApplicationRules.Ahead(LeasingApplicationRules.Awaiting));
        Assert.Empty(LeasingApplicationRules.Ahead(LeasingApplicationRules.Declined));
        Assert.Empty(LeasingApplicationRules.Ahead(LeasingApplicationRules.ActionRequired));
        Assert.Equal("Decision", LeasingApplicationRules.AheadLabel(LeasingApplicationRules.Approved));
    }

    [Fact]
    public void A_miss_history_groups_the_same_tries_by_period_and_names_no_year_key()
    {
        var misses = Predictions.Misses([new PastValue("a", 1, 10), new PastValue("a", 2, 14), new PastValue("b", 2, 5), new PastValue("b", 1, 5)]);
        Assert.Equal(new PeriodMiss(2, 2, 2 / 9.5), Assert.Single(misses));
        Assert.Equal("1 year earlier", PredictionCatalog.PeriodLabel(PredictionCatalog.Renewal, 7, 1));
        Assert.Equal("Mar 2026", PredictionCatalog.PeriodLabel(PredictionCatalog.Turns, 202603, 0));
    }
}
