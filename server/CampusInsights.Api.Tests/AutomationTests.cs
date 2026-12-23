using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class AutomationTests
{
    [Fact]
    public void It_composes_only_from_listed_parts()
    {
        Assert.Empty(AutomationRules.Problems("T", "EXCEPTION", "OCCUPANCY_BELOW", "Act", ["One"], "FINANCE"));
        Assert.Contains("triggerCode", AutomationRules.Problems("T", "EXCEPTION", "ANYTHING", "Act", [], "FINANCE").Keys);
        Assert.Contains("notifyRole", AutomationRules.Problems("T", "KNOCKON", "DATA_STALE", "Act", [], "EVERYONE").Keys);
    }

    [Fact]
    public void A_second_person_switches_it_on()
    {
        Assert.NotNull(AutomationRules.CannotSwitchOn(1, 1, AutomationRules.Draft));
        Assert.Null(AutomationRules.CannotSwitchOn(2, 1, AutomationRules.Draft));
        Assert.Equal(["a", "b"], AutomationRules.Steps("a\n\n b \n"));
    }
}
