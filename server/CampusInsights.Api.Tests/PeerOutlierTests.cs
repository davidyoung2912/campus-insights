using CampusInsights.Api.Metrics;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C8g (OCC-006, the peer-outlier monitor), hand-calculated in docs/kpi-fixtures.md section 28m. Every threshold is an untuned starting value.</summary>
public class PeerOutlierTests
{
    private static readonly Guid North = Guid.NewGuid(), South = Guid.NewGuid();
    private static readonly Guid P1 = Guid.NewGuid(), P2 = Guid.NewGuid(), P3 = Guid.NewGuid(), P4 = Guid.NewGuid(), P5 = Guid.NewGuid(), P6 = Guid.NewGuid();

    private static PeerSourceRow Row(Guid id, string code, Guid region, int? rentable, int? leased) => new(id, code, "Property " + code, 100, region, region == North ? "North" : "South", rentable, leased);

    private static IReadOnlyList<PeerSourceRow> Scope() =>
    [
        Row(P1, "P1", North, 600, 450),  // 75.0%
        Row(P2, "P2", North, 600, 540),  // 90.0%
        Row(P3, "P3", North, 600, 540),
        Row(P4, "P4", North, 600, 540),
        Row(P5, "P5", South, 600, 100),  // alone in its region and band: no peers
        Row(P6, "P6", North, null, null), // no snapshot
    ];

    [Fact]
    public void A_property_far_below_its_peers_is_flagged_at_the_rung_it_reaches()
    {
        // P1's peers are P2, P3 and P4: 1,620 of 1,800 beds, 90.0%. P1 is 75.0%, exactly 15.0 points below, the critical rung (reached at its value).
        var o = Assert.Single(PeerOutlierRule.Observe(Scope(), PeerOutlierParameters.Parse("{}")));
        Assert.Equal("P1", o.EntityKey);
        Assert.Equal(SeverityLadder.Critical, o.Severity);
        Assert.Contains("does not say why", o.Summary);
        Assert.Equal(15m, o.Evidence[0].Actual);
        Assert.Equal(0.9m, o.Evidence[0].Baseline);
        Assert.Equal(450m, o.Evidence[0].Numerator);
        Assert.Equal(600m, o.Evidence[0].Denominator);
    }

    [Fact]
    public void A_property_above_its_peers_a_lone_property_and_one_with_no_snapshot_give_no_finding()
    {
        var all = PeerOutlierRule.Observe(Scope(), PeerOutlierParameters.Parse("{}"));
        Assert.DoesNotContain(all, o => o.EntityKey is "P2" or "P3" or "P4" or "P5" or "P6");
    }

    [Fact]
    public void The_smallest_rung_is_reached_at_five_points()
    {
        // P1 at 90.0% against peers at 95.0% (570 of 600 each): 5.0 points below.
        var rows = new[] { Row(P1, "P1", North, 600, 540), Row(P2, "P2", North, 600, 570), Row(P3, "P3", North, 600, 570), Row(P4, "P4", North, 600, 570) };
        var o = Assert.Single(PeerOutlierRule.Observe(rows, PeerOutlierParameters.Parse("{}")));
        Assert.Equal(SeverityLadder.Moderate, o.Severity);
    }

    [Fact]
    public void Below_the_lowest_rung_is_not_a_finding()
    {
        var rows = new[] { Row(P1, "P1", North, 600, 546), Row(P2, "P2", North, 600, 570), Row(P3, "P3", North, 600, 570), Row(P4, "P4", North, 600, 570) }; // 91.0% against 95.0%: 4 points
        Assert.Empty(PeerOutlierRule.Observe(rows, PeerOutlierParameters.Parse("{}")));
    }

    [Fact]
    public void Two_properties_alone_are_below_the_minimum_peers()
    {
        var rows = new[] { Row(P1, "P1", North, 600, 100), Row(P2, "P2", North, 600, 570) };
        Assert.Empty(PeerOutlierRule.Observe(rows, PeerOutlierParameters.Parse("{}")));
    }

    [Fact]
    public void The_peer_rate_is_leased_over_rentable_across_the_peers_not_an_average_of_rates()
    {
        // Peers of 600 and 1,000 rentable beds would be in different bands; within one band (500 to 799) beds still differ: 520 at 100% and 790 at 50% give 915 of 1,310, not 75%.
        var rows = new[] { Row(P1, "P1", North, 600, 300), Row(P2, "P2", North, 520, 520), Row(P3, "P3", North, 790, 395), Row(P4, "P4", North, 600, 600) };
        var o = PeerOutlierRule.Observe(rows, PeerOutlierParameters.Parse("{}")).Single(x => x.EntityKey == "P1");
        Assert.Equal(Math.Round((520m + 395m + 600m) / (520m + 790m + 600m), 6), Math.Round(o.Evidence[0].Baseline!.Value, 6));
    }

    [Fact]
    public void The_monitor_reads_occupancy_and_is_watched_from_the_leased_occupancy_chart()
    {
        var e = new PeerOutlierEvaluator(null!);
        Assert.Equal("OCC006_PEER_OUTLIER", e.EvaluatorCode);
        Assert.Equal("PORTFOLIO.READ", e.RequiredPermission);
        Assert.True(e.ScansOnSchedule);
        Assert.Equal("PEER_LEASED_GAP_POINTS", e.MetricCode);
    }
}
