using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C8a, hand-calculated in docs/kpi-fixtures.md section 28g. Every threshold is an untuned starting value.</summary>
public class StageConversionTests
{
    private static FunnelRow Row(string code, int eligibleApps, int leases, int eligibleProspects = 100, int applied = 50) =>
        new(Guid.NewGuid(), code, "Property " + code, 200, 300, eligibleProspects, applied, eligibleApps, leases);

    [Fact]
    public void The_scope_rate_is_a_ratio_of_sums_and_the_shortfalls_reconcile()
    {
        // 40 of 100, 30 of 50 and 20 of 50: scope = 90 / 200 = 45%. Expected for A: 100 x 0.45 = 45, short 5; B: 50 x 0.45 = 22.5, ahead by 7.5; C: 22.5, short 2.5.
        var r = StageConversionCalculator.Calculate([Row("A", 100, 40), Row("B", 50, 30), Row("C", 50, 20)], ConversionStages.ApplicationToLease);
        Assert.Equal(0.45m, r.ScopeRate);
        Assert.Equal(200, r.Eligible);
        Assert.Equal(["A", "C"], r.Contributors.Select(c => c.PropertyCode).ToArray());
        Assert.Equal(5m, r.Contributors[0].ShortfallCases);
        Assert.Equal(2.5m, r.Contributors[1].ShortfallCases);
        Assert.Equal(0m, r.Unexplained);
    }

    [Fact]
    public void A_property_with_too_few_cases_is_left_out_and_listed_never_counted_as_zero()
    {
        var r = StageConversionCalculator.Calculate([Row("A", 100, 40), Row("B", 29, 0)], ConversionStages.ApplicationToLease);
        Assert.Equal(["B"], r.Excluded.ToArray());
        Assert.Equal(1, r.Counted);
        Assert.Equal(0.4m, r.ScopeRate);
    }

    [Fact]
    public void No_counted_property_means_no_rate()
    {
        var r = StageConversionCalculator.Calculate([Row("A", 10, 5)], ConversionStages.ApplicationToLease);
        Assert.Null(r.ScopeRate);
        Assert.Empty(r.Contributors);
    }

    [Fact]
    public void The_lead_stage_reads_prospects_not_applications()
    {
        var r = StageConversionCalculator.Calculate([Row("A", 0, 0, 100, 30), Row("B", 0, 0, 100, 50)], ConversionStages.LeadToApplication);
        Assert.Equal(0.4m, r.ScopeRate);
        Assert.Equal("A", r.Contributors.Single().PropertyCode);
        Assert.Equal(10m, r.Contributors[0].ShortfallCases);
    }

    [Theory]
    [InlineData("LEA-004", ConversionStages.LeadToApplication)]
    [InlineData("LEA-005", ConversionStages.ApplicationToLease)]
    [InlineData("LEA-012", null)]
    public void A_metric_maps_to_its_stage(string code, string? stage) => Assert.Equal(stage, ConversionStages.ForMetric(code));

    [Fact]
    public void Each_stage_has_its_own_condition_kind_and_only_the_pace_gap_can_be_watched()
    {
        Assert.Equal(ConditionKinds.StageLeadToApplication, ConditionKinds.ForMetric("LEA-004"));
        Assert.Equal(ConditionKinds.StageApplicationToLease, ConditionKinds.ForMetric("LEA-005"));
        Assert.True(ConditionKinds.CanWatch(ConditionKinds.ForMetric("LEA-012")));
        Assert.False(ConditionKinds.CanWatch(ConditionKinds.ForMetric("LEA-005")));
        Assert.False(ConditionKinds.CanWatch(null));
    }

    // --- LEAS-008 / LEAS-009 ---------------------------------------------------------------------------------------------------------------------------------------------

    private static StageFunnelRow Stage(string code, int eligibleApps, int leases, int eligibleProspects = 100, int applied = 50) =>
        new(Guid.NewGuid(), code, "Property " + code, 7, eligibleProspects, applied, eligibleApps, leases);

    private static readonly StageConversionParameters Lease = StageConversionParameters.Parse("{\"stage\":\"APPLICATION_TO_LEASE\"}");

    [Fact]
    public void A_property_reaches_a_rung_at_its_value()
    {
        // Peers A and B convert 50 of 100 each; C converts k of 100. Scope = (100 + k) / 300.
        string? At(int k) => StageConversion.Observe([Stage("A", 100, 50), Stage("B", 100, 50), Stage("C", 100, k)], Lease, "LEAS-009").SingleOrDefault(o => o.EntityKey == "C")?.Severity;
        Assert.Null(At(48));         // scope 49.3%, 1.3 points below
        Assert.Equal("MODERATE", At(25)); // scope 41.7%, C at 25% is 16.7 below
        Assert.Equal("HIGH", At(10));     // scope 36.7%, C at 10% is 26.7 below
        Assert.Equal("CRITICAL", At(0));  // scope 33.3%, C at 0% is 33.3 below
    }

    [Fact]
    public void One_property_has_no_peers_and_a_small_one_is_not_read()
    {
        Assert.Empty(StageConversion.Observe([Stage("A", 100, 0)], Lease, "LEAS-009"));
        Assert.Empty(StageConversion.Observe([Stage("A", 100, 50), Stage("B", 100, 50), Stage("C", 29, 0)], Lease, "LEAS-009"));
    }

    [Fact]
    public void The_signature_names_the_rule_property_and_stage_never_a_time()
    {
        var o = StageConversion.Observe([Stage("A", 100, 50), Stage("B", 100, 50), Stage("C", 100, 0)], Lease, "LEAS-009").Single();
        Assert.Equal("LEAS-009|STAGECONVERSION|C|APPLICATION_TO_LEASE", o.Signature);
        Assert.Contains("not why", o.Summary);
        Assert.Equal("StageConversion", o.EntityType);
    }

    [Fact]
    public void Parameters_default_safely_and_name_a_known_stage_only()
    {
        Assert.Equal(ConversionStages.ApplicationToLease, StageConversionParameters.Parse("not json").Stage);
        Assert.Equal(ConversionStages.LeadToApplication, StageConversionParameters.Parse("{\"stage\":\"LEAD_TO_APPLICATION\"}").Stage);
        Assert.Equal(30, StageConversionParameters.Parse("{}").MinimumEligible);
    }
}
