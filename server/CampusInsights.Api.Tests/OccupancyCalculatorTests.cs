using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Asserts the OCC formulas against the hand-calculated values in docs/kpi-fixtures.md sections 2 and 3.</summary>
public class OccupancyCalculatorTests
{
    private const int Places = 6;

    private static void Equal(decimal expected, MetricValue actual)
    {
        Assert.True(actual.HasValue, $"{actual.MetricCode} should have a value but was unavailable ({actual.Reason}).");
        Assert.Equal(expected, Math.Round(actual.Value!.Value, Places));
    }

    private static void Unavailable(UnavailableReason reason, MetricValue actual)
    {
        Assert.Null(actual.Value);
        Assert.Equal(reason, actual.Reason);
    }

    [Fact]
    public void Strong_property_matches_the_hand_calculation()
    {
        var m = OccupancyCalculator.Compute(KpiFixtures.Strong);
        Equal(500, m.TotalPhysicalInventory);
        Equal(500, m.RentableBeds);
        Equal(0, m.OfflineBeds);
        Equal(0.98m, m.LeasedOccupancy);
        Equal(0.97m, m.PhysicalOccupancy);
        Equal(10, m.AvailableBeds);
    }

    [Fact]
    public void Average_property_reproduces_the_dictionary_validation_case()
    {
        // docs/02 OCC-005: 740 physically occupied beds / 800 rentable beds = 92.5%.
        var m = OccupancyCalculator.Compute(KpiFixtures.Average);
        Equal(0.925m, m.PhysicalOccupancy);
        Equal(0.95m, m.LeasedOccupancy);
        Equal(40, m.AvailableBeds);
    }

    [Fact]
    public void Weak_property_has_offline_beds_outside_the_rentable_denominator()
    {
        var m = OccupancyCalculator.Compute(KpiFixtures.Weak);
        Equal(300, m.TotalPhysicalInventory);
        Equal(270, m.RentableBeds);
        Equal(30, m.OfflineBeds);
        Equal(0.70m, m.PhysicalOccupancy);   // 189 / 270, not 189 / 300
        Equal(0.80m, m.LeasedOccupancy);     // 216 / 270
        Equal(54, m.AvailableBeds);
    }

    [Fact]
    public void Zero_rentable_beds_make_ratios_unavailable_never_zero_but_counts_stay_real()
    {
        var m = OccupancyCalculator.Compute(KpiFixtures.FullyOffline);
        Unavailable(UnavailableReason.ZeroDenominator, m.PhysicalOccupancy);
        Unavailable(UnavailableReason.ZeroDenominator, m.LeasedOccupancy);
        Equal(100, m.TotalPhysicalInventory);
        Equal(0, m.RentableBeds);
        Equal(100, m.OfflineBeds);
        Equal(0, m.AvailableBeds);
    }

    [Fact]
    public void A_property_with_no_snapshot_is_unavailable_with_reason_no_data()
    {
        var m = OccupancyCalculator.Compute(KpiFixtures.NoData);
        foreach (var v in new[] { m.TotalPhysicalInventory, m.RentableBeds, m.OfflineBeds, m.LeasedOccupancy, m.PhysicalOccupancy, m.AvailableBeds })
            Unavailable(UnavailableReason.NoData, v);
    }

    [Fact]
    public void Portfolio_is_a_ratio_of_sums_and_ignores_properties_without_data()
    {
        var m = OccupancyCalculator.Compute(KpiFixtures.InventoryRows);
        Equal(1700, m.TotalPhysicalInventory);
        Equal(1570, m.RentableBeds);
        Equal(130, m.OfflineBeds);
        Equal(0.933758m, m.LeasedOccupancy);    // 1,466 / 1,570
        Equal(0.900637m, m.PhysicalOccupancy);  // 1,414 / 1,570
        Equal(104, m.AvailableBeds);
        Assert.Equal(1414m, m.PhysicalOccupancy.Numerator);
        Assert.Equal(1570m, m.PhysicalOccupancy.Denominator);
    }

    [Fact]
    public void Portfolio_percentage_is_not_the_average_of_property_percentages()
    {
        var m = OccupancyCalculator.Compute(KpiFixtures.InventoryRows);
        var withRatio = new[] { KpiFixtures.Strong, KpiFixtures.Average, KpiFixtures.Weak }
            .Select(r => OccupancyCalculator.Compute(r).PhysicalOccupancy.Value!.Value).ToList();
        var naive = withRatio.Average(); // 0.865 (hand calculation in docs/kpi-fixtures.md)
        Assert.Equal(0.865m, Math.Round(naive, Places));
        Assert.NotEqual(Math.Round(naive, Places), Math.Round(m.PhysicalOccupancy.Value!.Value, Places));
    }

    [Fact]
    public void Inventory_bridge_reconciles_for_every_fixture_row()
    {
        foreach (var r in KpiFixtures.InventoryRows.Where(r => r.HasSnapshot))
        {
            Assert.Equal(r.TotalBedCapacity, r.RentableBeds + r.OfflineBeds);
            Assert.Equal(r.AvailableBeds, r.RentableBeds - r.LeasedBeds); // stored available equals the OCC-007 definition (no held beds)
        }
    }

    [Fact]
    public void Leased_and_physical_occupancy_are_separate_quantities()
    {
        var m = OccupancyCalculator.Compute(KpiFixtures.Strong);
        Assert.Equal(490m, m.LeasedOccupancy.Numerator);
        Assert.Equal(485m, m.PhysicalOccupancy.Numerator);
        Assert.NotEqual(m.LeasedOccupancy.Value, m.PhysicalOccupancy.Value);
    }

    [Fact]
    public void No_rows_at_all_is_no_data_not_zero()
    {
        var m = OccupancyCalculator.Compute(Array.Empty<OccupancyInventoryRow>());
        Unavailable(UnavailableReason.NoData, m.PhysicalOccupancy);
        Unavailable(UnavailableReason.NoData, m.RentableBeds);
    }

    [Theory]
    [InlineData("FX-S", 0.90)]
    [InlineData("FX-A", 0.70)]
    [InlineData("FX-W", 0.40)]
    public void Preleasing_by_property(string code, double expected)
    {
        var row = KpiFixtures.PreleasingRows.Single(r => r.PropertyCode == code);
        Equal((decimal)expected, OccupancyCalculator.Preleasing(row));
    }

    [Fact]
    public void Preleasing_with_zero_rentable_beds_or_no_pace_data_is_unavailable()
    {
        Unavailable(UnavailableReason.ZeroDenominator, OccupancyCalculator.Preleasing(KpiFixtures.PreleasingRows.Single(r => r.PropertyCode == "FX-Z")));
        Unavailable(UnavailableReason.NoData, OccupancyCalculator.Preleasing(KpiFixtures.PreleasingRows.Single(r => r.PropertyCode == "FX-N")));
    }

    [Fact]
    public void Portfolio_preleasing_is_a_ratio_of_sums()
    {
        var v = OccupancyCalculator.Preleasing(KpiFixtures.PreleasingRows);
        Equal(0.712102m, v);                     // 1,118 / 1,570
        Assert.Equal(1118m, v.Numerator);
        Assert.Equal(1570m, v.Denominator);
        Assert.NotEqual(Math.Round(2.0m / 3, Places), Math.Round(v.Value!.Value, Places)); // not the 0.6667 average of 0.90, 0.70, 0.40
    }
}
