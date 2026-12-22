using CampusInsights.Api.Contracts;
using R = CampusInsights.Api.Domain.LeasingManagerRules;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-worked cases for docs/kpi-fixtures.md section 73.</summary>
public class LeasingManagerRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);

    [Fact]
    public void Business_hours_skip_nights_and_sundays()
    {
        // Friday 16:00 to Monday 10:00: two hours on Friday, four on Saturday, one on Monday.
        Assert.Equal(7, R.BusinessHours(new(2026, 12, 18, 16, 0, 0), new(2026, 12, 21, 10, 0, 0)));
        Assert.Equal(0, R.BusinessHours(new(2026, 12, 20, 9, 0, 0), new(2026, 12, 20, 17, 0, 0)));
        Assert.False(R.Overdue(8));
        Assert.True(R.Overdue(8.5));
    }

    [Fact]
    public void Utilisation_of_nothing_is_unknown_and_a_spike_needs_three()
    {
        Assert.Null(R.Utilisation(2, 0));
        Assert.Equal(25m, R.Utilisation(3, 12));
        Assert.True(R.IsSpike(5, 4, 2));
        Assert.False(R.IsSpike(4, 4, 2));
        Assert.False(R.IsSpike(2, 0, 2));
    }

    [Fact]
    public void A_programme_is_flagged_for_each_way_it_is_outside_policy()
    {
        Assert.Empty(R.PolicyFlags(200m, 100, 50, 200m, 100));
        Assert.Equal(["Above the approved amount per bed", "Used more than its own cap"], R.PolicyFlags(250m, 100, 112, 200m, 100));
        Assert.Equal(["No approved policy"], R.PolicyFlags(100m, 100, 10, null, null));
    }

    [Fact]
    public void A_verdict_is_unknown_without_a_value_and_reads_the_direction()
    {
        Assert.Equal("UNKNOWN", R.Verdict(50m, null, 80m, false));
        Assert.Equal("TARGET_MET", R.Verdict(50m, 80m, 80m, false));
        Assert.Equal("IMPROVING", R.Verdict(50m, 52m, 80m, false));
        Assert.Equal("NO_CHANGE", R.Verdict(50m, 51.9m, 80m, false));
        Assert.Equal("WORSE", R.Verdict(20m, 22m, 10m, true));
        Assert.Equal("UNKNOWN", R.Verdict(null, 40m, 80m, false));
    }

    [Fact]
    public void A_plan_and_a_review_say_what_is_missing()
    {
        var plan = R.CheckPlan(new LeasingPlanRequest(null, "NOPE", 500m, null, Today, [], [new("write to a@b.c", Today)]), Today);
        Assert.Equal(["measureCode", "milestones", "ownerId", "propertyId", "reviewOn", "tactics", "target"], plan.Keys.Order());
        var defer = R.CheckReview(new LeasingFindingReviewRequest("DEFERRED", null, null, Today.AddDays(61)), Today);
        Assert.Equal(["deferUntil", "reason"], defer.Keys.Order());
        Assert.Empty(R.CheckReview(new LeasingFindingReviewRequest("ACKNOWLEDGED", null, null, null), Today));
    }
}
