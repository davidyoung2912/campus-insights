using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>CRW4: the pure rules of the property's review of a Campus Crew job (docs/kpi-fixtures.md section 54d).</summary>
public class CrewReviewRulesTests
{
    private static readonly DateTime Done = new(2026, 12, 10, 11, 0, 0, DateTimeKind.Utc);

    [Theory]
    [InlineData("COMPLETED", null, false, "AWAITING")]
    [InlineData("COMPLETED", "ACCEPTED", true, "CLOSED")]
    [InlineData("COMPLETED", "REJECTED", true, "CLOSED")]
    [InlineData("COMPLETED", "REWORK", false, "AWAITING")]
    [InlineData("ARRIVED", "REWORK", true, "WITH_VENDOR")]
    [InlineData("ARRIVED", null, false, "NOT_READY")]
    [InlineData("BLOCKED", "REWORK", true, "NOT_READY")]
    [InlineData(null, null, false, "NOT_READY")]
    public void State_follows_the_visit_and_the_last_decision(string? visit, string? decision, bool reviewedAfter, string expected) =>
        Assert.Equal(expected, CrewReviewRules.State(visit, decision, Done, decision is null ? null : reviewedAfter ? Done.AddHours(1) : Done.AddHours(-1)));

    [Fact]
    public void A_decision_made_before_the_job_was_handed_over_again_does_not_count()
    {
        // Sent back, redone and handed over again later: the old acceptance of an earlier round is not a decision on this handover.
        Assert.Equal("AWAITING", CrewReviewRules.State("COMPLETED", "REWORK", Done.AddDays(2), Done));
        Assert.Equal("CLOSED", CrewReviewRules.State("COMPLETED", "ACCEPTED", Done, Done));
    }

    [Theory]
    [InlineData("ACCEPTED", null, 0)]
    [InlineData("ACCEPTED", "QUALITY", 1)]
    [InlineData("REWORK", "EVIDENCE", 0)]
    [InlineData("REWORK", "WRONG_WORK", 1)]
    [InlineData("REWORK", null, 1)]
    [InlineData("REJECTED", "WRONG_WORK", 0)]
    [InlineData("REJECTED", "CLEANUP", 1)]
    [InlineData("MAYBE", null, 1)]
    [InlineData(null, null, 1)]
    public void A_decision_needs_one_of_its_own_reasons(string? decision, string? reason, int problems) =>
        Assert.Equal(problems, CrewReviewRules.Check(decision, reason).Count);

    [Fact]
    public void Only_a_job_waiting_for_review_can_be_decided()
    {
        Assert.Null(CrewReviewRules.DecideBlock("AWAITING", "ACCEPTED", 0));
        Assert.NotNull(CrewReviewRules.DecideBlock("CLOSED", "ACCEPTED", 0));
        Assert.NotNull(CrewReviewRules.DecideBlock("WITH_VENDOR", "REJECTED", 1));
        Assert.NotNull(CrewReviewRules.DecideBlock("NOT_READY", "ACCEPTED", 0));
    }

    [Fact]
    public void A_job_is_sent_back_only_so_many_times()
    {
        Assert.Null(CrewReviewRules.DecideBlock("AWAITING", "REWORK", CrewReviewRules.MaxReworkRounds - 1));
        Assert.NotNull(CrewReviewRules.DecideBlock("AWAITING", "REWORK", CrewReviewRules.MaxReworkRounds));
        // Accepting or rejecting is always open.
        Assert.Null(CrewReviewRules.DecideBlock("AWAITING", "ACCEPTED", CrewReviewRules.MaxReworkRounds));
        Assert.Null(CrewReviewRules.DecideBlock("AWAITING", "REJECTED", CrewReviewRules.MaxReworkRounds));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(5, true)]
    public void A_job_is_late_after_the_starting_value(int days, bool late) => Assert.Equal(late, CrewReviewRules.IsLate(days));

    [Fact]
    public void Days_waiting_are_whole_days_and_never_negative()
    {
        Assert.Equal(4, CrewReviewRules.DaysWaiting(Done, Done.AddDays(4).AddHours(10)));
        Assert.Equal(0, CrewReviewRules.DaysWaiting(Done, Done.AddHours(5)));
        Assert.Equal(0, CrewReviewRules.DaysWaiting(Done, Done.AddDays(-1)));
    }

    [Fact]
    public void Every_reason_has_a_plain_title_and_the_lists_have_no_overlap_surprises()
    {
        foreach (var c in CrewReviewRules.ReworkReasons.Concat(CrewReviewRules.RejectReasons)) Assert.NotEqual(c, CrewReviewRules.ReasonTitle(c));
        Assert.Empty(CrewReviewRules.ReasonsFor(CrewReviewRules.Accepted));
    }

    [Fact]
    public void The_vendor_is_told_where_the_job_stands()
    {
        Assert.Null(CrewReviewRules.VendorNote("NOT_READY", null, null));
        Assert.Contains("not reviewed", CrewReviewRules.VendorNote("AWAITING", null, null));
        Assert.Contains("rework", CrewReviewRules.VendorNote("WITH_VENDOR", "REWORK", "EVIDENCE"));
        Assert.Contains("pictures do not show the work", CrewReviewRules.VendorNote("WITH_VENDOR", "REWORK", "EVIDENCE"));
        Assert.Contains("accepted", CrewReviewRules.VendorNote("CLOSED", "ACCEPTED", null));
        Assert.Contains("rejected", CrewReviewRules.VendorNote("CLOSED", "REJECTED", "WRONG_WORK"));
    }
}
