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

    private static AcademicYear Year(string code, int startYear) => new(Guid.NewGuid(), code, null, new DateOnly(startYear, 8, 1), new DateOnly(startYear + 1, 7, 31));

    private static AcademicTerm Fall(AcademicYear y, string campus, DateOnly start, string type = "FALL")
        => new(Guid.NewGuid(), $"{y.AcademicYearCode}-{type}-{campus}", null, y.AcademicYearId, y.AcademicYearCode, Guid.NewGuid(), campus, type, start, start.AddMonths(4), null, null, start);

    [Fact]
    public void Default_term_is_the_next_fall_to_start_not_the_one_already_under_way()
    {
        var y26 = Year("2026-27", 2026);
        var y27 = Year("2027-28", 2027);
        var f26 = Fall(y26, "North", new DateOnly(2026, 8, 20));
        var f27 = Fall(y27, "North", new DateOnly(2027, 8, 20));
        var terms = new[] { f26, f27 };
        // December 2026: the 2026 Fall started in August and has no pace snapshots after its start, so the default is the 2027 Fall.
        Assert.Equal(f27, FilterDefaults.DefaultTerm(terms, new DateOnly(2026, 12, 6)));
        Assert.Equal(y27, FilterDefaults.DefaultYear([y26, y27], f27, new DateOnly(2026, 12, 6)));
        // Before the 2026 Fall starts, that is the next one.
        Assert.Equal(f26, FilterDefaults.DefaultTerm(terms, new DateOnly(2026, 6, 1)));
    }

    [Fact]
    public void Default_term_picks_the_soonest_start_and_breaks_ties_by_campus_name_and_ignores_other_term_types()
    {
        var y = Year("2026-27", 2026);
        var late = Fall(y, "Alpha", new DateOnly(2026, 8, 25));
        var soonB = Fall(y, "Beta", new DateOnly(2026, 8, 12));
        var soonA = Fall(y, "Alpha2", new DateOnly(2026, 8, 12));
        var spring = Fall(y, "Aardvark", new DateOnly(2026, 8, 5), "SPRING");
        Assert.Equal(soonA, FilterDefaults.DefaultTerm([late, soonB, soonA, spring], new DateOnly(2026, 7, 1)));
    }

    [Fact]
    public void Default_term_falls_back_to_the_latest_fall_once_none_is_coming_and_is_null_without_one()
    {
        var y = Year("2027-28", 2027);
        var first = Fall(y, "North", new DateOnly(2027, 8, 20));
        var last = Fall(y, "South", new DateOnly(2027, 8, 22));
        Assert.Equal(last, FilterDefaults.DefaultTerm([first, last], new DateOnly(2028, 3, 1)));
        Assert.Null(FilterDefaults.DefaultTerm([], new DateOnly(2026, 12, 6)));
        Assert.Null(FilterDefaults.DefaultTerm([Fall(y, "North", new DateOnly(2027, 1, 10), "SPRING")], new DateOnly(2026, 12, 6)));
    }

    [Fact]
    public void Default_year_follows_the_default_term_else_the_current_then_next_then_latest()
    {
        var y1 = new AcademicYear(Guid.NewGuid(), "AY2425", null, new DateOnly(2024, 8, 1), new DateOnly(2025, 7, 31));
        var y2 = new AcademicYear(Guid.NewGuid(), "AY2526", null, new DateOnly(2025, 8, 1), new DateOnly(2026, 7, 31));
        var y3 = new AcademicYear(Guid.NewGuid(), "AY2627", null, new DateOnly(2026, 8, 1), new DateOnly(2027, 7, 31));
        var term = Fall(y1, "North", new DateOnly(2024, 8, 20));
        Assert.Equal(y1, FilterDefaults.DefaultYear([y1, y2, y3], term, new DateOnly(2026, 12, 6)));
        Assert.Equal(y3, FilterDefaults.DefaultYear([y1, y2, y3], null, new DateOnly(2026, 12, 6)));
        Assert.Equal(y2, FilterDefaults.DefaultYear([y1, y2], null, new DateOnly(2026, 12, 6)));
        Assert.Equal(y2, FilterDefaults.DefaultYear([y1, y2], null, new DateOnly(2025, 8, 15)));
        Assert.Equal(y3, FilterDefaults.DefaultYear([y1, y3], null, new DateOnly(2025, 12, 1)));
        Assert.Null(FilterDefaults.DefaultYear([], null, new DateOnly(2026, 1, 1)));
    }
}
