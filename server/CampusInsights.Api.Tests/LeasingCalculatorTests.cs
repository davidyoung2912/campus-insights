using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Asserts the LEA formulas against the hand-calculated values in docs/kpi-fixtures.md sections 6 to 10.</summary>
public class LeasingCalculatorTests
{
    private static void Equal(decimal expected, MetricValue actual, int places = 6)
    {
        Assert.True(actual.HasValue, $"{actual.MetricCode} should have a value but was unavailable ({actual.Reason}).");
        Assert.Equal(expected, Math.Round(actual.Value!.Value, places));
    }

    private static void Unavailable(UnavailableReason reason, MetricValue actual)
    {
        Assert.Null(actual.Value);
        Assert.Equal(reason, actual.Reason);
    }

    [Fact]
    public void Strong_property_pace_matches_the_hand_calculation()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeaseStrong);
        Equal(120m, m.ExecutedLeaseAgreements);
        Equal(400m, m.GrossLeasedBeds);
        Equal(10m, m.CancelledLeasedBeds);
        Equal(390m, m.NetLeasedBeds);
        Equal(0.78m, m.LeasingPace);                 // 390 / 500 rentable basis
        Equal(0.821053m, m.TargetAttainment);        // 390 / 475 target, a different denominator
        Equal(0.66m, m.PriorYear.PriorYearPace);     // 330 / 500
        Equal(12.0m, m.PriorYear.Delta);             // +12.0 percentage points
        Assert.Equal(1, m.PriorYear.MatchedProperties);
    }

    [Fact]
    public void Average_property_pace_matches_the_hand_calculation()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeaseAverage);
        Equal(500m, m.NetLeasedBeds);
        Equal(0.625m, m.LeasingPace);
        Equal(0.657895m, m.TargetAttainment);
        Equal(2.5m, m.PriorYear.Delta);
    }

    [Fact]
    public void Gross_leases_and_net_beds_are_separate_quantities()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeaseWeak);
        Equal(30m, m.ExecutedLeaseAgreements);   // agreements
        Equal(90m, m.GrossLeasedBeds);           // beds before cancellations
        Equal(80m, m.NetLeasedBeds);             // gross less cancelled
        Assert.Equal(m.GrossLeasedBeds.Value - m.CancelledLeasedBeds.Value, m.NetLeasedBeds.Value);
    }

    [Fact]
    public void A_property_without_a_prior_year_snapshot_has_no_comparison_not_a_zero_delta()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeaseWeak);
        Equal(0.296296m, m.LeasingPace);                 // 80 / 270
        Equal(0.3125m, m.TargetAttainment);              // 80 / 256
        Unavailable(UnavailableReason.NoData, m.PriorYear.Delta);
        Unavailable(UnavailableReason.NoData, m.PriorYear.PriorYearPace);
        Assert.Equal(0, m.PriorYear.MatchedProperties);
    }

    [Fact]
    public void A_zero_basis_has_no_ratio_but_its_counts_are_real_values()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeaseZeroBasis);
        Equal(0m, m.NetLeasedBeds);
        Unavailable(UnavailableReason.ZeroDenominator, m.LeasingPace);
        Unavailable(UnavailableReason.ZeroDenominator, m.TargetAttainment);
        Unavailable(UnavailableReason.ZeroDenominator, m.PriorYear.Delta);
    }

    [Fact]
    public void A_property_with_no_pace_snapshot_is_unknown_not_zero()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeaseNoData);
        foreach (var v in new[] { m.ExecutedLeaseAgreements, m.GrossLeasedBeds, m.CancelledLeasedBeds, m.NetLeasedBeds, m.LeasingPace, m.TargetAttainment, m.PriorYear.Delta })
            Unavailable(UnavailableReason.NoData, v);
    }

    [Fact]
    public void Portfolio_pace_is_a_ratio_of_sums()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeasePaceRows);
        Equal(310m, m.ExecutedLeaseAgreements);
        Equal(1010m, m.GrossLeasedBeds);
        Equal(40m, m.CancelledLeasedBeds);
        Equal(970m, m.NetLeasedBeds);
        Equal(0.617834m, m.LeasingPace);          // 970 / 1,570
        Equal(0.650570m, m.TargetAttainment);     // 970 / 1,491
        Assert.Equal(970m, m.LeasingPace.Numerator);
        Assert.Equal(1570m, m.LeasingPace.Denominator);
    }

    [Fact]
    public void Portfolio_delta_is_over_the_matched_cohort_and_is_not_an_average_of_property_deltas()
    {
        var m = LeasingCalculator.Pace(KpiFixtures.LeasePaceRows);
        Assert.Equal(3, m.PriorYear.MatchedProperties);   // FX-S, FX-A and FX-Z; FX-W has no prior snapshot, FX-N no data
        Equal(0.684615m, m.PriorYear.CurrentPace);        // 890 / 1,300
        Equal(0.623077m, m.PriorYear.PriorYearPace);      // 810 / 1,300
        Equal(6.153846m, m.PriorYear.Delta);              // 80 / 1,300 as points
        Assert.NotEqual(7.25m, Math.Round(m.PriorYear.Delta.Value!.Value, 2)); // (12.0 + 2.5) / 2
    }

    [Fact]
    public void The_dictionary_validation_case_is_points_not_a_relative_change()
    {
        var c = LeasingCalculator.Compare(currentNet: 88, priorNet: 84, basis: 100, matchedProperties: 1);
        Equal(4.0m, c.Delta);   // 88% against 84% is +4.0 pp, not +4.76%
    }

    [Fact]
    public void Pace_curve_has_one_point_per_reached_milestone_earliest_first()
    {
        var points = LeasingCalculator.Curve(KpiFixtures.PaceCurve);
        Assert.Equal([365, 270], points.Select(p => p.DaysBeforeTermStart));

        var early = points[0];
        Assert.Equal(2, early.PropertiesWithData);
        Equal(0.257692m, early.CurrentPace);            // 335 / 1,300
        Equal(0.192308m, early.PriorYear.PriorYearPace); // 250 / 1,300
        Equal(6.538462m, early.PriorYear.Delta);         // 85 / 1,300 as points
    }

    [Fact]
    public void Pace_curve_current_covers_every_property_and_the_comparison_only_the_matched_ones()
    {
        var late = LeasingCalculator.Curve(KpiFixtures.PaceCurve)[1];
        Assert.Equal(3, late.PropertiesWithData);
        Equal(0.617834m, late.CurrentPace);              // (390 + 500 + 80) / 1,570
        Assert.Equal(2, late.PriorYear.MatchedProperties); // FX-W has no prior-year snapshot at 270
        Equal(0.684615m, late.PriorYear.CurrentPace);    // 890 / 1,300
        Equal(6.153846m, late.PriorYear.Delta);
    }

    [Fact]
    public void Pace_curve_with_no_prior_year_has_current_pace_and_unavailable_comparison()
    {
        var points = LeasingCalculator.Curve(new PaceCurveData(KpiFixtures.PaceCurve.Current, []));
        Assert.All(points, p => { Assert.True(p.CurrentPace.HasValue); Unavailable(UnavailableReason.NoData, p.PriorYear.Delta); });
    }

    [Fact]
    public void Funnel_portfolio_uses_summed_numerators_over_summed_denominators()
    {
        var m = LeasingCalculator.Funnel(KpiFixtures.FunnelRows);
        Equal(300m, m.UniqueProspects);
        Equal(670m, m.InquiryEvents);
        Equal(0.217391m, m.LeadToApplication);   // 50 / 230, not (25% + 20%) / 2
        Equal(0.40m, m.ApplicationToLease);      // 40 / 100, not (50% + 25%) / 2
    }

    [Fact]
    public void Funnel_properties_match_the_hand_calculation()
    {
        var s = LeasingCalculator.Funnel(KpiFixtures.FunnelStrong);
        Equal(0.25m, s.LeadToApplication);
        Equal(0.5m, s.ApplicationToLease);
        var a = LeasingCalculator.Funnel(KpiFixtures.FunnelAverage);
        Equal(0.2m, a.LeadToApplication);
        Equal(0.25m, a.ApplicationToLease);
    }

    [Fact]
    public void Funnel_without_activity_has_zero_counts_and_no_conversion()
    {
        var m = LeasingCalculator.Funnel(KpiFixtures.FunnelQuiet);
        Equal(0m, m.UniqueProspects);
        Unavailable(UnavailableReason.ZeroDenominator, m.LeadToApplication);
        Unavailable(UnavailableReason.ZeroDenominator, m.ApplicationToLease);
        Unavailable(UnavailableReason.NoData, LeasingCalculator.Funnel([]).LeadToApplication);
    }

    [Fact]
    public void Funnel_dictionary_validation_cases_are_reproduced()
    {
        var m = LeasingCalculator.Funnel(new FunnelRow(Guid.NewGuid(), "FX-D", "Dictionary", 100, 100, 100, 22, 80, 44));
        Equal(0.22m, m.LeadToApplication);       // 100 eligible prospects, 22 applications
        Equal(0.55m, m.ApplicationToLease);      // 80 eligible applications, 44 executed
    }

    [Fact]
    public void Stage_average_is_summed_days_over_completed_transitions()
    {
        Equal(2.333333m, LeasingCalculator.AverageDays(KpiFixtures.StageRows[0]));   // 7.0 / 3
        Equal(28.166667m, LeasingCalculator.AverageDays(KpiFixtures.StageRows[1])); // 84.5 / 3: the 75-day outlier is why the median is reported too
        Equal(10.0m, LeasingCalculator.AverageDays(KpiFixtures.StageRows[2]));
        Unavailable(UnavailableReason.NoData, LeasingCalculator.AverageDays(KpiFixtures.StageRows[3]));
    }

    [Fact]
    public void Cancellation_rate_uses_the_mature_cohort_only()
    {
        var s = LeasingCalculator.Cancellations(KpiFixtures.CancelStrong);
        Equal(0.05m, s.CancellationRate);        // 20 / 400, the dictionary's 5.0%
        Assert.Equal(30, s.ImmatureExecuted);    // inside the window: in neither numerator nor denominator
        Equal(0.10m, LeasingCalculator.Cancellations(KpiFixtures.CancelAverage).CancellationRate);
    }

    [Fact]
    public void Cancellation_portfolio_is_a_ratio_of_sums_and_counts_agreements_not_beds()
    {
        var m = LeasingCalculator.Cancellations(KpiFixtures.CancellationRows);
        Equal(0.06m, m.CancellationRate);        // 30 / 500, not (5% + 10%) / 2
        Assert.Equal(500, m.MatureExecuted);
        Assert.Equal(30, m.MatureCancelled);
        Assert.Equal(55, m.ImmatureExecuted);
        Assert.Equal(950, m.MatureExecutedBeds);
        Assert.Equal(55, m.MatureCancelledBeds);
        Assert.NotEqual(Math.Round(55m / 950m, 6), Math.Round(m.CancellationRate.Value!.Value, 6)); // the bed ratio is a different quantity
    }

    [Fact]
    public void A_cohort_still_inside_the_window_has_no_rate()
    {
        Unavailable(UnavailableReason.ZeroDenominator, LeasingCalculator.Cancellations(KpiFixtures.CancelImmature).CancellationRate);
        Unavailable(UnavailableReason.NoData, LeasingCalculator.Cancellations([]).CancellationRate);
    }

    [Fact]
    public void Occupancy_trend_adds_properties_on_each_date_and_never_across_dates()
    {
        var t = OccupancyCalculator.Trend(KpiFixtures.TrendRows);
        Assert.Equal([new DateOnly(2026, 9, 30), new DateOnly(2026, 10, 31)], t.Select(p => p.SnapshotDate));

        Assert.Equal(2, t[0].PropertiesWithData);
        Assert.Equal(1300m, t[0].Metrics.RentableBeds.Value);
        Equal(0.923077m, t[0].Metrics.LeasedOccupancy);    // 1,200 / 1,300
        Equal(0.9m, t[0].Metrics.PhysicalOccupancy);       // 1,170 / 1,300
        Assert.Equal(100m, t[0].Metrics.AvailableBeds.Value);

        Assert.Equal(1, t[1].PropertiesWithData);          // FX-A has no snapshot on 2026-10-31
        Equal(0.98m, t[1].Metrics.LeasedOccupancy);        // 490 / 500
        Equal(0.97m, t[1].Metrics.PhysicalOccupancy);
        Assert.Empty(OccupancyCalculator.Trend([]));
    }
}
