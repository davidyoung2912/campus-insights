using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using Xunit;

namespace CampusInsights.Api.Tests;

public class DataScopeWatchTests
{
    private static readonly DateOnly Today = new(2026, 12, 23);
    private const string Address = "d=WORK&m=COST_PER_ORDER";

    private static AutomationWatch Request(string measure = "COST_PER_ORDER", string direction = WatchRules.Above, decimal? limit = 500, params SpecFilter[] filters) =>
        new("WORK", measure, filters, null, direction, limit, Address);

    [Fact]
    public void A_watch_is_checked_against_the_registry()
    {
        var (watch, address) = WatchRules.Read(Request(), Today);
        Assert.Equal(Address, address);
        Assert.Equal("Cost per completed order above 500", WatchRules.Label(watch));
        Assert.Throws<ApiException>(() => WatchRules.Read(Request(measure: "NOTHING"), Today));
        Assert.Throws<ApiException>(() => WatchRules.Read(Request(direction: "NEAR"), Today));
        Assert.Throws<ApiException>(() => WatchRules.Read(Request(limit: null), Today));
        // A figure as it stands today has no month to be read over.
        Assert.Throws<ApiException>(() => WatchRules.Read(Request(measure: "OPEN"), Today));
    }

    [Fact]
    public void It_reads_each_property_over_a_whole_month()
    {
        var (watch, _) = WatchRules.Read(Request(), Today);
        Assert.Equal([new DateOnly(2026, 11, 1), new DateOnly(2026, 10, 1)], WatchRules.Months(Today, 2));
        var spec = WatchRules.Spec(watch, new DateOnly(2026, 11, 1));
        Assert.Equal(new[] { "PROPERTY" }, spec.Rows!);
        Assert.Equal(new DateOnly(2026, 11, 30), spec.Period!.To);
    }

    [Fact]
    public void A_figure_with_no_value_never_fires()
    {
        var (watch, _) = WatchRules.Read(Request(), Today);
        Assert.True(WatchRules.Breached(watch, 501));
        Assert.False(WatchRules.Breached(watch, 500));
        Assert.False(WatchRules.Breached(watch, null));
        Assert.True(WatchRules.Breached(watch with { Direction = WatchRules.Below }, 499));
    }

    [Fact]
    public void Reading_it_needs_what_the_figure_needs()
    {
        var (watch, _) = WatchRules.Read(Request(), Today);
        var needed = WatchRules.Required(watch)!;
        Assert.Contains("FINANCE.READ", needed);
        Assert.True(WatchRules.Allowed(watch, needed.ToHashSet()));
        Assert.False(WatchRules.Allowed(watch, needed.Where(p => p != "FINANCE.READ").ToHashSet()));
    }
}
