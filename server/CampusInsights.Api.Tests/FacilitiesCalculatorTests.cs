using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>The facilities and marketing arithmetic against the hand-calculated fixtures (docs/kpi-fixtures.md section 14).</summary>
public class FacilitiesCalculatorTests
{
    private static readonly FacilitiesFacts F = FacilitiesFixtures.Facts();

    [Fact]
    public void Work_order_measures_are_ratios_of_sums()
    {
        var m = FacilitiesCalculator.Metrics(F.Backlog, F.Completions, F.Turns);
        Assert.Equal(7m, m.OpenWorkOrders.Value);
        Assert.Equal(124m / 7m, m.BacklogAge.Value);
        Assert.Equal(0.6m, m.SlaCompliance.Value);
        Assert.Equal(3.7m, m.ResolutionTime.Value);
        Assert.Equal((6m, 10m), (m.SlaCompliance.Numerator!.Value, m.SlaCompliance.Denominator!.Value));
    }

    [Fact]
    public void Turn_measures_and_exposure_match_the_fixture()
    {
        var m = FacilitiesCalculator.Metrics(F.Backlog, F.Completions, F.Turns);
        Assert.Equal(10.6m, m.TurnCycleTime.Value);
        Assert.Equal(500m, m.TurnCostPerUnit.Value);
        Assert.Equal(0.9m, m.ReadyByDateRate.Value);
        Assert.Equal(2m, m.FutureAvailabilityExposure.Value);
        var e = FacilitiesCalculator.Exposure(F.Turns);
        Assert.Equal((2, 6, 1, 3, 1, 2, 5), (e.OpenTurns, e.OpenTurnBeds, e.OverdueTurns, e.OverdueBeds, e.DueSoonTurns, e.DueSoonBeds, e.ExposedBeds));
    }

    [Fact]
    public void Age_buckets_add_up_to_the_open_count()
    {
        var a = FacilitiesCalculator.Ages(F.Backlog);
        Assert.Equal((2, 1, 3, 1), (a.Age0To7, a.Age8To14, a.Age15To30, a.Age31Plus));
        Assert.Equal(7, a.Age0To7 + a.Age8To14 + a.Age15To30 + a.Age31Plus);
        Assert.Equal(6, F.Backlog.Sum(r => r.OverdueCount));
    }

    [Fact]
    public void Priorities_are_in_urgency_order_and_a_priority_with_no_completions_has_no_sla()
    {
        var p = FacilitiesCalculator.Priorities(F.Backlog, F.Completions);
        Assert.Equal(["CRITICAL", "HIGH", "MEDIUM", "LOW"], p.Select(x => x.PriorityCode));
        Assert.Equal(0.5m, p[0].SlaCompliance.Value);
        Assert.Equal(0m, p[1].SlaCompliance.Value);
        Assert.Equal(25m, p[1].BacklogAge.Value);
        Assert.Null(p[3].SlaCompliance.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, p[3].SlaCompliance.Reason);
        Assert.Equal(40m, p[3].BacklogAge.Value);
    }

    [Fact]
    public void Property_results_use_each_properties_own_sums()
    {
        var a = FacilitiesCalculator.PropertyResult(FacilitiesFixtures.PropA, F.Backlog, F.Completions, F.Turns);
        var b = FacilitiesCalculator.PropertyResult(FacilitiesFixtures.PropB, F.Backlog, F.Completions, F.Turns);
        Assert.Equal((4, 3, 8.5m, 0.75m, 0.75m), (a.Open, a.Overdue, a.BacklogAge.Value!.Value, a.SlaCompliance.Value!.Value, a.ReadyByDateRate.Value!.Value));
        Assert.Equal((3, 3, 30m, 0m, 1m), (b.Open, b.Overdue, b.BacklogAge.Value!.Value, b.SlaCompliance.Value!.Value, b.ReadyByDateRate.Value!.Value));
    }

    [Fact]
    public void Nothing_at_all_is_unavailable_not_zero_except_the_open_count()
    {
        var m = FacilitiesCalculator.Metrics([], [], []);
        Assert.Equal(0m, m.OpenWorkOrders.Value);
        Assert.Null(m.BacklogAge.Value);
        Assert.Null(m.SlaCompliance.Value);
        Assert.Null(m.TurnCycleTime.Value);
        Assert.Null(m.ReadyByDateRate.Value);
        var none = FacilitiesCalculator.PropertyResult(FacilitiesFixtures.PropA, [], [], [new TurnRow(FacilitiesFixtures.A, 0, 0, 0, 0m, 0, 0, 0, 0, 0, 0)]);
        Assert.False(none.HasData);
    }

    [Fact]
    public void Sla_targets_are_the_named_starting_values()
    {
        Assert.Equal([1, 3, 7, 14], FacilitiesParameters.Priorities.Select(FacilitiesParameters.TargetDays));
    }

    [Fact]
    public void Marketing_overall_costs_are_total_spend_over_total_outcomes()
    {
        var m = MarketingCalculator.Metrics(FacilitiesFixtures.Channels.ToList());
        Assert.Equal(1700m, m.Spend.Value);
        Assert.Equal(1700m / 95m, m.CostPerLead.Value);
        Assert.Equal(1700m / 38m, m.CostPerApplication.Value);
        Assert.Equal(85m, m.CostPerExecutedLease.Value);
        Assert.Equal(20m / 95m, m.LeadToLease.Value);
        Assert.Equal((95, 137, 38, 20), (m.Prospects, m.InquiryEvents, m.Applications, m.Leases));
    }

    [Fact]
    public void Marketing_channels_are_ordered_by_spend_with_their_own_ratios()
    {
        var c = MarketingCalculator.Channels(FacilitiesFixtures.Channels);
        Assert.Equal(["WEB", "REF"], c.Select(x => x.LeadSourceCode));
        Assert.Equal((1500m, 18.75m, 50m, 100m, 0.1875m), (c[0].Metrics.Spend.Value!.Value, c[0].Metrics.CostPerLead.Value!.Value, c[0].Metrics.CostPerApplication.Value!.Value,
            c[0].Metrics.CostPerExecutedLease.Value!.Value, c[0].Metrics.LeadToLease.Value!.Value));
        Assert.Equal(40m, c[1].Metrics.CostPerExecutedLease.Value);
        Assert.Equal(25m, c[1].Metrics.CostPerApplication.Value);
    }

    [Fact]
    public void Marketing_with_no_spend_has_no_cost_and_with_no_leases_has_no_cost_per_lease()
    {
        var noSpend = MarketingCalculator.Metrics([new ChannelRow(FacilitiesFixtures.A, "REF", "Referral", "COMMUNITY", "USD", 0m, 5, 5, 2, 1)]);
        Assert.Null(noSpend.Spend.Value);
        Assert.Null(noSpend.CostPerLead.Value);
        Assert.Equal(0.2m, noSpend.LeadToLease.Value);
        var noLeases = MarketingCalculator.Metrics([new ChannelRow(FacilitiesFixtures.A, "WEB", "Website", "DIGITAL", "USD", 300m, 10, 12, 4, 0)]);
        Assert.Equal(30m, noLeases.CostPerLead.Value);
        Assert.Null(noLeases.CostPerExecutedLease.Value);
        Assert.Equal(UnavailableReason.ZeroDenominator, noLeases.CostPerExecutedLease.Reason);
        Assert.Equal(0m, noLeases.LeadToLease.Value);
    }
}
