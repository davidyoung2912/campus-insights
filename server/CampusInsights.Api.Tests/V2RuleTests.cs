using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class V2RuleTests
{
    [Fact]
    public void Each_V2_rule_kind_counts_takes_a_whole_number_and_has_a_duty()
    {
        string[] kinds = [ExceptionRules.LeadsUnansweredAbove, ExceptionRules.RenewalsLapsedAbove, ExceptionRules.RentUnbilledAbove, ExceptionRules.ChecksStaleAbove, ExceptionRules.ArrivalsUnconfirmedAbove, ExceptionRules.DepositsOverdueAbove, ExceptionRules.PaymentsReturnedAbove, ExceptionRules.AddOnsUnbilledAbove, ExceptionRules.StayConflictsAbove, ExceptionRules.ArrivalSlotsOverAbove];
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
