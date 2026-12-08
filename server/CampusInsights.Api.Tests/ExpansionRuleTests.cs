using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-calculated fixtures for pricing, resident collections and turns (docs/kpi-fixtures.md sections 29 to 31), and the sharing rules.</summary>
public class ExpansionRuleTests
{
    private static readonly DateOnly AsOf = new(2026, 12, 1);

    [Fact]
    public void Pricing_position_needs_both_the_price_gap_and_the_signing_gap()
    {
        Assert.Equal(10.0m, PricingPosition.Premium(1100m, 1000m));
        Assert.Null(PricingPosition.Premium(1100m, null));
        Assert.Equal(PricingPosition.AboveAndSlow, PricingPosition.Position(10m, 20m, 30m));
        Assert.Equal(PricingPosition.BelowAndFast, PricingPosition.Position(-8m, 40m, 30m));
        Assert.Equal(PricingPosition.InLine, PricingPosition.Position(5m, 10m, 30m));
        Assert.Equal(PricingPosition.Unknown, PricingPosition.Position(null, 10m, 30m));
        Assert.True(PricingPosition.WithinChangeLimit(1000m, 1150m));
        Assert.False(PricingPosition.WithinChangeLimit(1000m, 1151m));
        Assert.Null(PricingPosition.Percent(1m, 0m));
    }

    [Fact]
    public void Sell_out_follows_last_cycles_timing_scaled_by_this_cycles_lead()
    {
        var start = AsOf.AddDays(200);
        SigningDay[] last = [new(250, 5), new(220, 5), new(150, 20), new(100, 20), new(30, 10)];
        Assert.Equal(new SellOutProjection(start.AddDays(-100), 100m), SellOutProjection.Project(100, 20, AsOf, start, last));
        Assert.Equal(new SellOutProjection(null, 48.0m), SellOutProjection.Project(100, 8, AsOf, start, last));
        Assert.Equal(SellOutProjection.None, SellOutProjection.Project(100, 20, AsOf, start, [new(250, 4)]));
        Assert.Equal(SellOutProjection.None, SellOutProjection.Project(100, 20, AsOf, null, last));
    }

    private static readonly ResidentChargeFact[] Charges =
    [
        new(1, "RENT", new(2026, 10, 1), 1000m, 400m, new DateOnly(2026, 10, 3), 0m),
        new(1, "RENT", new(2026, 12, 1), 1000m, 0m, null, 0m),
        new(2, "RENT", new(2026, 11, 1), 1000m, 1000m, new DateOnly(2026, 11, 20), 0m),
    ];

    [Fact]
    public void An_account_sits_in_the_bucket_of_its_oldest_open_charge()
    {
        var p = Assert.Single(ResidentCollectionsCalculator.Positions(Charges, AsOf));
        Assert.Equal((1600m, 600m, 61, ResidentCollectionsCalculator.Days90), (p.OpenBalance, p.PastDue, p.OldestDays, p.BucketCode));
    }

    [Fact]
    public void Roll_rates_compare_the_bucket_thirty_days_ago_with_now()
        => Assert.Equal([("CURRENT", "CURRENT", 1), ("31_60", "61_90", 1)], ResidentCollectionsCalculator.RollRates(Charges, AsOf));

    [Fact]
    public void A_collection_window_that_has_not_finished_has_no_value()
    {
        var curve = ResidentCollectionsCalculator.Curve(Charges, AsOf);
        Assert.Equal((40.0m, 40.0m, 40.0m), (curve[0].Day5, curve[0].Day30, curve[0].ToDate));
        Assert.Equal((0.0m, 100.0m, 100.0m), (curve[1].Day5, curve[1].Day30, curve[1].ToDate));
        Assert.Equal(((decimal?)null, (decimal?)null, (decimal?)0.0m), (curve[2].Day5, curve[2].Day30, curve[2].ToDate));
        Assert.True(ResidentCollectionsCalculator.PromiseBroken(new DateOnly(2026, 11, 30), 1m, AsOf));
        Assert.False(ResidentCollectionsCalculator.PromiseBroken(AsOf, 1m, AsOf));
    }

    [Fact]
    public void A_turn_is_at_risk_when_the_stages_left_need_more_days_than_remain()
    {
        Assert.Equal(TurnRisk.OnTrack, TurnRisk.Risk("PAINT", new(2026, 12, 9), AsOf));
        Assert.Equal(TurnRisk.AtRisk, TurnRisk.Risk("PAINT", new(2026, 12, 8), AsOf));
        Assert.Equal(TurnRisk.Late, TurnRisk.Risk("PAINT", new(2026, 11, 30), AsOf));
        Assert.Equal(TurnRisk.Ready, TurnRisk.Risk("READY", new(2026, 11, 30), AsOf));
        Assert.Equal("READY", TurnRisk.Next("SIGN_OFF"));
        Assert.Null(TurnRisk.Next("READY"));
    }

    [Fact]
    public void Ready_units_are_known_only_up_to_today()
    {
        var curve = TurnRisk.Curve([(new(2026, 12, 4), new DateOnly(2026, 11, 28)), (new(2026, 12, 7), null)], AsOf);
        Assert.Equal([new DateOnly(2026, 11, 28), new(2026, 12, 1), new(2026, 12, 4), new(2026, 12, 7)], curve.Select(p => p.Date));
        Assert.Equal([0, 0, 1, 2], curve.Select(p => p.MoveInsDue));
        Assert.Equal([1, 1, null, null], curve.Select(p => p.Ready));
    }

    [Fact]
    public void Equipment_is_watched_for_condition_or_age()
    {
        Assert.True(TurnRisk.Watch(2, 2020, 15, 2026));
        Assert.True(TurnRisk.Watch(4, 2011, 15, 2026));
        Assert.False(TurnRisk.Watch(3, 2020, 15, 2026));
        Assert.Equal(2026, TurnRisk.ReplacementYear(2010, 15, 2026));
        Assert.Equal(2035, TurnRisk.ReplacementYear(2020, 15, 2026));
    }

    [Fact]
    public void A_measured_check_waits_for_its_day()
    {
        Assert.Equal(AsOf, FollowThroughRules.CheckDate(AsOf.AddDays(-30), 30, AsOf));
        Assert.Null(FollowThroughRules.CheckDate(AsOf.AddDays(-29), 30, AsOf));
        Assert.DoesNotContain("investor", FollowThroughRules.SnapshotDashboards);
        Assert.All(FollowThroughRules.SnapshotDashboards, d => Assert.True(ExportCatalog.Dashboards.ContainsKey(d)));
    }

    [Theory]
    [InlineData("/pricing", true)]
    [InlineData("/performance/properties/3f2b", true)]
    [InlineData("//evil.test", false)]
    [InlineData("/work?x=1", false)]
    [InlineData("/work/../me", false)]
    [InlineData("/me/access", false)]
    public void Only_a_plain_path_in_an_allowed_area_can_be_shared(string route, bool allowed) => Assert.Equal(allowed, CollaborationRules.IsShareRoute(route));
}
