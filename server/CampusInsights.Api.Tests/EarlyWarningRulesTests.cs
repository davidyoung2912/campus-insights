using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class EarlyWarningRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    private static HorizonFact Fact(int days, bool willMiss = false, bool? activity = null) =>
        new("TURN", 1, Today.AddDays(days), 1, null, willMiss, activity);

    [Theory]
    [InlineData(-1, false, true, null, "AT_RISK")]
    [InlineData(5, true, true, null, "AT_RISK")]
    [InlineData(5, false, false, null, "NO_OWNER")]
    [InlineData(5, false, true, false, "NO_ACTIVITY")]
    [InlineData(5, false, true, null, "ON_TRACK")]
    public void Readiness_takes_the_first_rule_that_applies(int days, bool willMiss, bool hasOwner, bool? activity, string expected) =>
        Assert.Equal(expected, EarlyWarningRules.Readiness(Fact(days, willMiss, activity), hasOwner, Today).Code);

    [Fact]
    public void Load_counts_by_duty_and_week_and_keeps_late_things_in_this_week()
    {
        var load = EarlyWarningRules.Load([("TURNS", Today.AddDays(-10), 2), ("TURNS", Today, 1), ("TURNS", Today.AddDays(7), 4)], Today);
        Assert.Equal([3, 4], load.Select(l => l.Count));
        Assert.Equal(new DateOnly(2026, 12, 21), load[0].Week);
    }

    [Fact]
    public void Only_the_listed_windows_are_used()
    {
        Assert.Equal(90, EarlyWarningRules.Window(90));
        Assert.Equal(EarlyWarningRules.DefaultWindow, EarlyWarningRules.Window(45));
        Assert.Equal(EarlyWarningRules.DefaultWindow, EarlyWarningRules.Window(null));
    }

    [Fact]
    public void Every_knock_on_says_may_affect_and_is_told_to_somebody_or_is_the_feed_rule()
    {
        foreach (var rule in EarlyWarningRules.KnockOns)
        {
            Assert.Contains("may affect", EarlyWarningRules.What(rule.Code, "Vendor", 2), StringComparison.Ordinal);
            Assert.True(rule.Duties.Count > 0 || rule.Regional || rule.Code == "DATA_STALE");
            Assert.All(rule.Duties, d => Assert.True(ResponsibilityRules.IsDuty(d)));
        }
    }

    [Fact]
    public void More_than_the_cap_becomes_one_summary()
    {
        var keys = Enumerable.Repeat(1L, EarlyWarningRules.SummaryCap + 1).Concat(Enumerable.Repeat(2L, EarlyWarningRules.SummaryCap));
        Assert.Equal([1L], EarlyWarningRules.Summarised(keys));
    }

    [Fact]
    public void A_share_with_nothing_answered_is_unavailable()
    {
        Assert.Null(EarlyWarningRules.NotRelevantPercent(0, 0));
        Assert.Equal(33.3m, EarlyWarningRules.NotRelevantPercent(3, 1));
    }

    [Fact]
    public void A_heads_up_needs_a_duty_words_and_a_date_ahead()
    {
        Assert.Null(EarlyWarningRules.HeadsUpProblem("MAINTENANCE", "The riser may leak again.", Today, Today));
        Assert.Equal("dutyCode", EarlyWarningRules.HeadsUpProblem("NOPE", "The riser may leak again.", Today, Today)?.Field);
        Assert.Equal("text", EarlyWarningRules.HeadsUpProblem("MAINTENANCE", "short", Today, Today)?.Field);
        Assert.Equal("expectedDate", EarlyWarningRules.HeadsUpProblem("MAINTENANCE", "The riser may leak again.", Today.AddDays(-1), Today)?.Field);
    }
}
