using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C6: the verdict rules. Pure. The thresholds are untuned starting values (docs/kpi-fixtures.md section 28e).</summary>
public class OutcomeRulesTests
{
    [Theory]
    [InlineData(-4.0, -0.4, "RECOVERED")]   // back within half a point of last year
    [InlineData(-4.0, 1.2, "RECOVERED")]    // ahead of last year
    [InlineData(-4.0, -2.9, "IMPROVING")]   // narrowed by 1.1
    [InlineData(-4.0, -3.0, "IMPROVING")]   // exactly the move threshold counts
    [InlineData(-4.0, -3.1, "NO_CHANGE")]   // narrowed by 0.9
    [InlineData(-4.0, -4.9, "NO_CHANGE")]
    [InlineData(-4.0, -5.0, "WORSE")]       // widened by exactly 1.0
    [InlineData(-4.0, -7.5, "WORSE")]
    public void Verdict_is_read_from_the_gap_now_against_the_baseline(double baseline, double now, string expected) =>
        Assert.Equal(expected, OutcomeRules.Verdict((decimal)baseline, (decimal)now));

    [Fact]
    public void Recovered_edge_is_half_a_point()
    {
        Assert.True(OutcomeRules.IsRecovered(-0.5m));
        Assert.False(OutcomeRules.IsRecovered(-0.51m));
        Assert.True(OutcomeRules.IsRecovered(0m));
    }

    [Fact]
    public void A_watch_is_only_worth_starting_behind_last_year()
    {
        Assert.True(OutcomeRules.NeedsWatch(-3m));
        Assert.False(OutcomeRules.NeedsWatch(-0.5m));
        Assert.False(OutcomeRules.NeedsWatch(2m));
    }

    [Fact]
    public void Observation_date_is_the_window_after_the_baseline_and_the_window_is_clamped()
    {
        var d = new DateOnly(2026, 12, 14);
        Assert.Equal(new DateOnly(2026, 12, 28), OutcomeRules.ObserveOn(d, 14));
        Assert.Equal(new DateOnly(2026, 12, 15), OutcomeRules.ObserveOn(d, 0));
        Assert.Equal(d.AddDays(90), OutcomeRules.ObserveOn(d, 500));
    }

    [Fact]
    public void An_unreadable_check_waits_for_the_grace_then_gives_up_to_unknown()
    {
        var due = new DateOnly(2026, 12, 28);
        Assert.False(OutcomeRules.GraceOver(due, due));
        Assert.False(OutcomeRules.GraceOver(due, due.AddDays(OutcomeParameters.GraceDays)));
        Assert.True(OutcomeRules.GraceOver(due, due.AddDays(OutcomeParameters.GraceDays + 1)));
    }

    [Fact]
    public void Feedback_reasons_are_a_fixed_list_of_codes()
    {
        Assert.True(OutcomeFeedback.IsReason("HELPFUL"));
        Assert.True(OutcomeFeedback.IsReason("TOO_VAGUE"));
        Assert.False(OutcomeFeedback.IsReason("helpful"));
        Assert.False(OutcomeFeedback.IsReason("It was great, thanks Dana"));
        Assert.False(OutcomeFeedback.IsReason(null));
    }

    [Fact]
    public void The_description_says_what_moved_and_never_why()
    {
        foreach (var v in new[] { "RECOVERED", "IMPROVING", "WORSE", "NO_CHANGE", "UNKNOWN" })
        {
            var text = OutcomeRules.Describe(v, -4m, -2m).ToLowerInvariant();
            Assert.DoesNotContain("because", text);
            Assert.DoesNotContain("caused", text);
            Assert.DoesNotContain("thanks to", text);
        }
        Assert.Contains("unknown", OutcomeRules.Describe("UNKNOWN", -4m, -4m));
    }
}
