using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class V3RuleTests
{
    [Fact]
    public void Each_V3_rule_kind_counts_takes_a_whole_number_and_has_a_duty()
    {
        string[] kinds = [ExceptionRules.TaxAppealsClosingAbove, ExceptionRules.ReservesShortAbove, ExceptionRules.DiligenceOverdueAbove, ExceptionRules.ServiceMeasuresMissedAbove, ExceptionRules.ContinuityLapsedAbove, ExceptionRules.EnergyFilingsOverdueAbove, ExceptionRules.LicencesExpiredAbove, ExceptionRules.UnitIssuesLateAbove, ExceptionRules.OpeningItemsLateAbove];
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
