using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class ConnectSuppressionTests
{
    [Fact]
    public void A_group_smaller_than_the_floor_shows_nothing()
    {
        var g = ConnectSuppression.Apply(4, 4);
        Assert.Null(g.Rentable); Assert.Null(g.Leased); Assert.Null(g.Vacant); Assert.Null(g.Occupancy);
    }

    [Theory]
    [InlineData(100, 3)]   // few leased
    [InlineData(100, 97)]  // few vacant
    [InlineData(100, 100)] // none vacant
    [InlineData(100, 0)]
    public void A_small_leased_or_vacant_count_hides_both_and_the_ratio_but_keeps_inventory(int rentable, int leased)
    {
        var g = ConnectSuppression.Apply(rentable, leased);
        Assert.Equal(rentable, g.Rentable);
        Assert.Null(g.Leased); Assert.Null(g.Vacant); Assert.Null(g.Occupancy);
    }

    [Fact]
    public void A_large_group_shows_every_count_and_the_ratio_of_sums()
    {
        var g = ConnectSuppression.Apply(200, 150);
        Assert.Equal(200, g.Rentable); Assert.Equal(150, g.Leased); Assert.Equal(50, g.Vacant); Assert.Equal(0.75m, g.Occupancy);
    }

    [Fact]
    public void The_floor_itself_is_shown()
    {
        var g = ConnectSuppression.Apply(10, 5);
        Assert.Equal(5, g.Leased); Assert.Equal(5, g.Vacant);
    }

    [Fact]
    public void One_hidden_building_also_hides_the_smallest_visible_one_so_it_cannot_be_subtracted()
    {
        var all = ConnectSuppression.ApplyAll([(100, 80), (60, 2), (50, 20)], totalLeasedShown: true);
        Assert.Equal(80, all[0].Leased);
        Assert.Null(all[1].Leased);
        Assert.Null(all[2].Leased); // the smallest visible leased count
        Assert.Equal(50, all[2].Rentable);
    }

    [Fact]
    public void Two_hidden_buildings_need_no_extra_hiding_and_a_hidden_total_needs_none()
    {
        var two = ConnectSuppression.ApplyAll([(100, 80), (60, 2), (50, 1)], totalLeasedShown: true);
        Assert.Equal(80, two[0].Leased);
        var hiddenTotal = ConnectSuppression.ApplyAll([(100, 80), (60, 2)], totalLeasedShown: false);
        Assert.Equal(80, hiddenTotal[0].Leased);
    }

    [Fact]
    public void The_summary_contracts_carry_counts_only_never_a_person()
    {
        var banned = new[] { "resident", "student", "email", "phone", "conduct", "wellness", "note", "roster" };
        foreach (var t in new[] { typeof(ConnectPropertySummaryData), typeof(ConnectBuildingData), typeof(ConnectCountData) })
            foreach (var p in t.GetProperties())
                Assert.DoesNotContain(banned.Where(b => !(t == typeof(ConnectPropertySummaryData) && p.Name == "SuppressionNote")), b => p.Name.Contains(b, StringComparison.OrdinalIgnoreCase));
    }
}
