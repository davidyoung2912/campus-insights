using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Rule playbooks (V5b): every rule kind has one, it can be saved as an action, and its review exists.</summary>
public class RulePlanTests
{
    [Fact]
    public void Every_rule_kind_has_a_plan_that_fits_an_action()
    {
        Assert.Equal(ExceptionRules.Kinds.Order(), RulePlans.All.Keys.Order());
        foreach (var plan in RulePlans.All.Values)
        {
            Assert.InRange(plan.DueDays, 1, 60);
            Assert.InRange(plan.Steps.Count, 2, 6);
            Assert.All(plan.Steps, s => Assert.InRange(s.Length, 1, 200));
            if (plan.ReviewCode is { } code) Assert.NotNull(ReviewCatalog.Find(code));
        }
    }
}
