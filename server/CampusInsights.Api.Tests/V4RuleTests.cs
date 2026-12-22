using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class V4RuleTests
{
    [Fact]
    public void Each_V4_rule_kind_counts_takes_a_whole_number_and_has_a_duty()
    {
        string[] kinds = [ExceptionRules.ListingsMissingFeesAbove, ExceptionRules.RequestsUnrepliedAbove, ExceptionRules.ProgrammeThinAbove, ExceptionRules.LowReviewsUnansweredAbove, ExceptionRules.NetworkBreachDaysAbove, ExceptionRules.LiveFobsAbove, ExceptionRules.ServiceWorkLateAbove, ExceptionRules.UrgentPartWaitsAbove, ExceptionRules.LargeEventsAheadAbove];
        Assert.All(kinds, k =>
        {
            Assert.True(ExceptionRules.IsKind(k));
            Assert.Equal("COUNT", ExceptionRules.Unit(k));
            Assert.Null(ExceptionRules.ThresholdProblem(k, 3));
            Assert.NotNull(ExceptionRules.ThresholdProblem(k, 1.5m));
            Assert.NotEqual(ResponsibilityRules.General, ResponsibilityRules.DutyFor("OTHER", k));
        });
    }
}
