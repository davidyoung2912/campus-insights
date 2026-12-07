using CampusInsights.Api.Contracts;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class NavigationRulesTests
{
    [Fact]
    public void No_permissions_still_gets_home_and_me()
        => Assert.Equal(["home", "me"], NavigationRules.For(new HashSet<string>()).Select(i => i.Key));

    [Fact]
    public void Portfolio_read_adds_performance_and_analysis_but_not_work()
        => Assert.Equal(["home", "performance", "analysis", "me"], NavigationRules.For(new HashSet<string> { "PORTFOLIO.READ" }).Select(i => i.Key));

    [Fact]
    public void Default_year_prefers_the_current_then_next_then_latest()
    {
        var y1 = new AcademicYear(Guid.NewGuid(), "AY2425", null, new DateOnly(2024, 8, 1), new DateOnly(2025, 7, 31));
        var y2 = new AcademicYear(Guid.NewGuid(), "AY2526", null, new DateOnly(2025, 8, 1), new DateOnly(2026, 7, 31));
        var y3 = new AcademicYear(Guid.NewGuid(), "AY2627", null, new DateOnly(2026, 8, 1), new DateOnly(2027, 7, 31));
        var years = new[] { y1, y2, y3 };
        Assert.Equal(y3, FilterDefaults.DefaultYear(years, new DateOnly(2026, 12, 6)));
        Assert.Equal(y2, FilterDefaults.DefaultYear([y1, y2], new DateOnly(2026, 12, 6)));
        Assert.Equal(y2, FilterDefaults.DefaultYear([y1, y2], new DateOnly(2025, 8, 15)));
        Assert.Equal(y3, FilterDefaults.DefaultYear([y1, y3], new DateOnly(2025, 12, 1)));
        Assert.Null(FilterDefaults.DefaultYear([], new DateOnly(2026, 1, 1)));
    }
}
