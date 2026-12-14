using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

/// <summary>Phase 27 C8e and C8f, hand-calculated in docs/kpi-fixtures.md sections 28k and 28l. Every threshold is an untuned starting value.</summary>
public class ChannelAndVendorValueTests
{
    private static ChannelCase Channel(string code, string name, decimal spend, int prospects, int leases) => new(code, name, "PAID", spend, prospects, prospects / 2, leases);

    private static IReadOnlyList<ChannelCase> Channels() =>
    [
        Channel("PAID", "Paid listings", 8000m, 100, 6),   // 80 a lead, 6.0% to lease
        Channel("REF", "Referral", 1000m, 50, 9),          // 20 a lead, 18.0%
        Channel("SEARCH", "Search", 3000m, 50, 5),         // 60 a lead, 10.0%
        Channel("TINY", "Tiny test", 500m, 10, 0),         // too few prospects
    ];

    [Fact]
    public void The_scope_rates_are_ratios_of_sums_and_the_excess_reconciles()
    {
        // Counted: 12,000 spend, 200 prospects, 20 leases -> 60 a lead, 10.0%. Paid listings expects 6,000 and has 8,000 (excess 2,000); it expects 10 leases and has 6 (4 short).
        var r = MarketingChannelCalculator.Calculate(Channels());
        Assert.Equal(60m, r.ScopeCostPerLead);
        Assert.Equal(0.10m, r.ScopeConversion);
        Assert.Equal(3, r.Counted);
        var c = Assert.Single(r.Contributors);
        Assert.Equal("PAID", c.Code);
        Assert.Equal(2000m, c.ExcessSpend);
        Assert.Equal(4m, c.LeaseShortfall);
        Assert.Equal(0m, r.Unexplained);
    }

    [Fact]
    public void A_channel_equal_to_the_scope_cost_is_not_a_contributor_and_a_small_channel_is_listed_not_zeroed()
    {
        var r = MarketingChannelCalculator.Calculate(Channels());
        Assert.DoesNotContain(r.Contributors, c => c.Code == "SEARCH");
        Assert.Equal(["Tiny test"], r.Excluded.ToArray());
    }

    [Fact]
    public void No_counted_channel_means_no_scope_rates()
    {
        var r = MarketingChannelCalculator.Calculate([Channel("TINY", "Tiny test", 500m, 10, 0)]);
        Assert.Null(r.ScopeCostPerLead);
        Assert.Null(r.ScopeConversion);
        Assert.Empty(r.Contributors);
    }

    private static VendorCase Vendor(string code, string name, decimal spend, int completed, int onTime) => new(code, name, "PLUMBING", spend, completed, onTime);

    private static IReadOnlyList<VendorCase> Vendors() =>
    [
        Vendor("ALPHA", "Alpha Repairs", 10000m, 20, 12),  // 500 a work order, 60% on time
        Vendor("BETA", "Beta Trades", 3000m, 20, 19),      // 150, 95%
        Vendor("GAMMA", "Gamma Co", 5000m, 20, 17),        // 250, 85%
        Vendor("SMALL", "Small Shop", 400m, 4, 4),         // too few completed
    ];

    [Fact]
    public void The_vendor_scope_rates_are_ratios_of_sums_and_the_excess_reconciles()
    {
        // Counted: 18,000 over 60 work orders -> 300 each; 48 of 60 on time -> 80%. Alpha expects 6,000 and spent 10,000 (excess 4,000); it expects 16 on time and has 12 (4 short).
        var r = VendorValueCalculator.Calculate(Vendors());
        Assert.Equal(300m, r.ScopeCostPerWorkOrder);
        Assert.Equal(0.8m, r.ScopeOnTime);
        var v = Assert.Single(r.Contributors);
        Assert.Equal("ALPHA", v.Code);
        Assert.Equal(4000m, v.ExcessSpend);
        Assert.Equal(4m, v.MissedOnTime);
        Assert.Equal(0m, r.Unexplained);
        Assert.Equal(["Small Shop"], r.Excluded.ToArray());
    }

    [Fact]
    public void A_vendor_that_costs_more_but_finishes_on_time_is_not_a_contributor()
    {
        var r = VendorValueCalculator.Calculate([Vendor("A", "A", 10000m, 20, 20), Vendor("B", "B", 3000m, 20, 10), Vendor("C", "C", 5000m, 20, 10)]);
        Assert.DoesNotContain(r.Contributors, v => v.Code == "A");
    }

    [Theory]
    [InlineData("MKT-002", ConditionKinds.MarketingChannel)]
    [InlineData("EXP-010", ConditionKinds.VendorValue)]
    [InlineData("MKT-003", null)]
    public void A_metric_maps_to_its_condition_kind(string code, string? kind) => Assert.Equal(kind, ConditionKinds.ForMetric(code));

    [Fact]
    public void Each_kind_needs_its_own_permission_and_cannot_be_watched()
    {
        Assert.Equal("LEASING.READ", ConditionKinds.PermissionFor(ConditionKinds.MarketingChannel));
        Assert.Equal("FINANCE.READ", ConditionKinds.PermissionFor(ConditionKinds.VendorValue));
        Assert.False(ConditionKinds.CanWatch(ConditionKinds.MarketingChannel));
        Assert.False(ConditionKinds.CanWatch(ConditionKinds.VendorValue));
    }

    [Fact]
    public void The_channel_scatter_puts_cost_across_and_conversion_up_and_carries_the_measure()
    {
        var prop = Guid.NewGuid();
        ChannelRow Row(string code, decimal spend, int prospects, int leases) => new(prop, code, code, "PAID", "USD", spend, prospects, prospects, prospects / 2, leases);
        var channels = MarketingCalculator.Channels([Row("A", 8000m, 100, 6), Row("B", 1000m, 50, 9), Row("C", 3000m, 50, 5), Row("D", 500m, 10, 0)]);
        var result = new MarketingResult(new DateOnly(2026, 12, 14), new DateOnly(2026, 9, 15), new DateOnly(2026, 12, 14), "USD", MarketingCalculator.Metrics([]), channels, 1, 1, default, default!, [], "v");
        var w = FacilitiesDashboardBuilder.ChannelScatter(result);
        Assert.NotNull(w);
        Assert.Equal("channel-scatter", w!.Key);
        Assert.Equal("MKT-002", w.Chart!.MetricCode);
        var s = Assert.Single(w.Chart.Series);
        Assert.Equal("CURRENCY", s.XUnit);
        Assert.Equal("PERCENT", s.Unit);
        Assert.Equal(3, s.Points.Count); // D has 10 prospects: not drawn
        var a = s.Points.Single(p => p.Label == "A");
        Assert.Equal(80d, (double)a.X);
        Assert.Equal(0.06d, a.Y!.Value, 6);
        Assert.Contains("not drawn", w.Chart.Description);
    }

    [Fact]
    public void The_vendor_scatter_puts_cost_across_and_on_time_up_and_carries_the_measure()
    {
        var prop = Guid.NewGuid();
        VendorSpendRow Row(string code, decimal spend, int completed, int onTime) => new(prop, code, code, "PLUMBING", "USD", completed, onTime, spend);
        var vendors = ExpenseCalculator.Vendors([Row("A", 10000m, 20, 12), Row("B", 3000m, 20, 19), Row("C", 5000m, 20, 17), Row("D", 400m, 4, 4)]);
        var result = new ProcurementResult(new DateOnly(2026, 12, 14), new DateOnly(2026, 9, 15), new DateOnly(2026, 12, 14), "USD", default!, vendors, 18400m, 0m, 0m, 0m, 0, [], 1, 1, default, default!, [], "v");
        var w = ProcurementDashboardBuilder.VendorScatter(result);
        Assert.NotNull(w);
        Assert.Equal("vendor-scatter", w!.Key);
        Assert.Equal("EXP-010", w.Chart!.MetricCode);
        var s = Assert.Single(w.Chart.Series);
        Assert.Equal("CURRENCY", s.XUnit);
        Assert.Equal(3, s.Points.Count); // D completed 4: not drawn
        var a = s.Points.Single(p => p.Label == "A");
        Assert.Equal(500d, (double)a.X);
        Assert.Equal(0.6d, a.Y!.Value, 6);
    }

    [Fact]
    public void Fewer_than_three_dots_draws_no_scatter()
    {
        var prop = Guid.NewGuid();
        var vendors = ExpenseCalculator.Vendors([new VendorSpendRow(prop, "A", "A", "X", "USD", 20, 12, 10000m), new VendorSpendRow(prop, "B", "B", "X", "USD", 20, 19, 3000m)]);
        var result = new ProcurementResult(new DateOnly(2026, 12, 14), new DateOnly(2026, 9, 15), new DateOnly(2026, 12, 14), "USD", default!, vendors, 13000m, 0m, 0m, 0m, 0, [], 1, 1, default, default!, [], "v");
        Assert.Null(ProcurementDashboardBuilder.VendorScatter(result));
    }
}
