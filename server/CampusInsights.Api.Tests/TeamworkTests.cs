using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class TeamworkTests
{
    [Fact]
    public void A_change_is_material_at_a_point_of_occupancy_or_a_tenth_of_a_count()
    {
        Assert.False(TeamworkRules.IsMaterial("PHYSICAL_OCCUPANCY", 0.900m, 0.909m));
        Assert.True(TeamworkRules.IsMaterial("PHYSICAL_OCCUPANCY", 0.900m, 0.910m));
        Assert.False(TeamworkRules.IsMaterial("OPEN_WORK_ORDERS", 40m, 43m));
        Assert.True(TeamworkRules.IsMaterial("OPEN_WORK_ORDERS", 40m, 44m));
        Assert.False(TeamworkRules.IsMaterial("OPEN_WORK_ORDERS", null, 44m));
    }

    [Fact]
    public void Fewer_balances_and_work_orders_are_better_and_more_occupancy_is()
    {
        Assert.True(TeamworkRules.Improved("OPEN_WORK_ORDERS", 10m, 9m));
        Assert.False(TeamworkRules.Improved("RESIDENT_PAST_DUE", 10m, 10m));
        Assert.True(TeamworkRules.Improved("LEASED_OCCUPANCY", 0.8m, 0.81m));
    }

    [Fact]
    public void A_group_is_a_ratio_of_sums_and_nothing_is_not_zero()
    {
        Assert.Equal(0.8m, TeamworkRules.RollUp(true, [(90m, 100m), (150m, 200m)]));
        Assert.Equal(240m, TeamworkRules.RollUp(false, [(90m, null), (150m, null)]));
        Assert.Null(TeamworkRules.RollUp(true, [(null, null)]));
        Assert.Null(TeamworkRules.RollUp(false, []));
    }

    [Fact]
    public void Every_builder_measure_names_a_permission_and_a_unit()
    {
        Assert.All(TeamworkRules.BuilderMeasures, m => Assert.Contains(m.Permission, new[] { "PORTFOLIO.READ", "FINANCE.READ" }));
        Assert.All(TeamworkRules.BuilderMeasures, m => Assert.Contains(m.Unit, new[] { "PERCENT", "COUNT", "CURRENCY" }));
    }
}
