using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using Xunit;

namespace CampusInsights.Api.Tests;

public class SeasonTests
{
    private static readonly DateOnly From = new(2027, 1, 4);
    private static readonly DateOnly To = new(2027, 1, 11);

    // Ten weeks in which the seeded path signs 200 beds, 20 a week.
    private static readonly IReadOnlyList<SeededPace> History = [new(From, 100, 400, 200), new(From.AddDays(70), 300, 800, 400)];

    private static SeasonWeekResult Week(SeasonLevers levers, int shock = 15) => SeasonRules.Week(History, From, To, levers, shock, 7, "N-001", 1);

    [Fact]
    public void The_seeded_path_is_read_between_snapshots()
    {
        Assert.Equal(120, SeasonRules.At(History, To).Net, 6);
        Assert.Equal(100, SeasonRules.At(History, From.AddDays(-30)).Net, 6);
        Assert.Equal(300, SeasonRules.At(History, From.AddDays(400)).Net, 6);
        Assert.Equal(20, Week(SeasonLevers.None).Seeded);
    }

    [Fact]
    public void The_same_choices_give_the_same_week()
    {
        Assert.Equal(Week(SeasonLevers.None), Week(SeasonLevers.None));
        Assert.InRange(SeasonRules.Noise(7, "N-001", 1), -1, 1);
    }

    [Fact]
    public void A_crunch_with_no_action_signs_fewer_than_the_seeded_path()
    {
        var week = Week(SeasonLevers.None);
        // 20 x 0.85 = 17, within ten per cent either way.
        Assert.InRange(week.Simulated, 15, 19);
        Assert.Equal(week.Simulated - week.Seeded, week.LeaseChange);
        Assert.Equal(0, week.ConcessionCost);
        Assert.Equal(0, week.LeasingCost);
        Assert.True(week.LeadChange < 0);
    }

    [Fact]
    public void Effort_lifts_signings_and_costs_money()
    {
        var effort = Week(new SeasonLevers(-3, 300, 2, 20));
        Assert.True(effort.Simulated > Week(SeasonLevers.None).Simulated);
        Assert.Equal(effort.Simulated * 300m, effort.ConcessionCost);
        Assert.Equal((20 + SeasonRules.FastFollowUpHours) * SeasonRules.HourlyCost, effort.LeasingCost);
    }

    [Fact]
    public void A_higher_rent_signs_fewer() =>
        Assert.True(Week(new SeasonLevers(8, 0, 1, 0)).Simulated < Week(SeasonLevers.None).Simulated);

    [Fact]
    public void Hours_and_crews_get_through_more_storm_work()
    {
        var alone = SeasonRules.Work(SeasonCatalog.Storm, SeasonLevers.None, 7, "N-001", 1);
        var helped = SeasonRules.Work(SeasonCatalog.Storm, SeasonLevers.None with { ExtraHours = 20, Crews = 1 }, 7, "N-001", 1);
        Assert.Equal(alone.WorkOrders, helped.WorkOrders);
        Assert.Equal(SeasonRules.BaseOrderCapacity + 20 / SeasonRules.HoursPerOrder + SeasonRules.CrewOrderCapacity, helped.WorkCapacity);
        Assert.Equal(SeasonRules.CrewWeeklyCost, helped.CrewCost);
    }

    [Fact]
    public void A_work_season_offers_only_staffing_choices()
    {
        Assert.Equal([SeasonCatalog.Hours, SeasonCatalog.Crews], SeasonCatalog.LeversFor(SeasonCatalog.Turns).Select(l => l.Code));
        Assert.DoesNotContain(SeasonCatalog.LeversFor(SeasonCatalog.RateShock), l => l.Code == SeasonCatalog.Crews);
    }
}
