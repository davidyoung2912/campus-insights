using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>The lease-phase rules and the navigation catalogue (Campus Living CL2). Pure: no database.</summary>
public class LivingStageTests
{
    private static LivingOffsets T(int start, int end, int moveIn, params (string Code, int Off)[] ms) =>
        new(start, end, moveIn, ms.ToDictionary(m => m.Code, m => m.Off, StringComparer.Ordinal));

    /// <summary>The six seeded demonstration timelines (db/seed/09-living.sql), by the phase each is meant to be in.</summary>
    public static IEnumerable<object[]> Seeded() =>
    [
        [LivingStages.PreArrival, T(12, 342, 12, ("SIGNED", -21))],
        [LivingStages.MoveIn, T(-2, 328, -2, ("SIGNED", -35), ("READINESS_COMPLETE", -6), ("KEYS_ISSUED", -2))],
        [LivingStages.Daily, T(-20, 310, -20, ("SIGNED", -60), ("KEYS_ISSUED", -20), ("INSPECTION_SUBMITTED", -19))],
        [LivingStages.Community, T(-120, 210, -120, ("SIGNED", -160), ("KEYS_ISSUED", -120), ("INSPECTION_SUBMITTED", -118))],
        [LivingStages.Renewal, T(-240, 90, -240, ("INSPECTION_SUBMITTED", -238), ("RENEWAL_OFFERED", -5))],
        [LivingStages.MoveOut, T(-312, 18, -312, ("INSPECTION_SUBMITTED", -310), ("RENEWAL_OFFERED", -90), ("RENEWAL_DECIDED", -70))],
    ];

    [Theory, MemberData(nameof(Seeded))]
    public void Each_seeded_resident_is_in_the_intended_phase(string expected, LivingOffsets o) => Assert.Equal(expected, LivingStageRules.Resolve(o));

    [Fact]
    public void Before_move_in_the_resident_is_in_pre_arrival_even_with_a_short_lease()
    {
        Assert.Equal(LivingStages.PreArrival, LivingStageRules.Resolve(T(3, 20, 3)));
        Assert.Equal(LivingStages.PreArrival, LivingStageRules.Resolve(T(3, 90, 3, ("RENEWAL_OFFERED", -1))));
    }

    [Fact]
    public void Move_in_lasts_a_week_or_two_weeks_until_the_inspection_is_submitted()
    {
        Assert.Equal(LivingStages.MoveIn, LivingStageRules.Resolve(T(0, 300, 0)));
        Assert.Equal(LivingStages.MoveIn, LivingStageRules.Resolve(T(-6, 300, -6, ("INSPECTION_SUBMITTED", -5))));
        Assert.Equal(LivingStages.Daily, LivingStageRules.Resolve(T(-7, 300, -7, ("INSPECTION_SUBMITTED", -5))));
        // Not inspected: stretched to 14 days.
        Assert.Equal(LivingStages.MoveIn, LivingStageRules.Resolve(T(-13, 300, -13)));
        Assert.Equal(LivingStages.Daily, LivingStageRules.Resolve(T(-14, 300, -14)));
        // An inspection that is still in the future does not count yet.
        Assert.Equal(LivingStages.MoveIn, LivingStageRules.Resolve(T(-10, 300, -10, ("INSPECTION_SUBMITTED", 1))));
    }

    [Fact]
    public void Daily_runs_thirty_days_after_the_move_in_week_then_community()
    {
        var inspected = ("INSPECTION_SUBMITTED", -1);
        Assert.Equal(LivingStages.Daily, LivingStageRules.Resolve(T(-36, 300, -36, inspected)));
        Assert.Equal(LivingStages.Community, LivingStageRules.Resolve(T(-37, 300, -37, inspected)));
    }

    [Fact]
    public void Move_out_wins_from_thirty_days_before_the_lease_ends_or_from_a_notice()
    {
        var inspected = ("INSPECTION_SUBMITTED", -100);
        Assert.Equal(LivingStages.Community, LivingStageRules.Resolve(T(-200, 31, -200, inspected)));
        Assert.Equal(LivingStages.MoveOut, LivingStageRules.Resolve(T(-200, 30, -200, inspected)));
        Assert.Equal(LivingStages.MoveOut, LivingStageRules.Resolve(T(-200, 120, -200, inspected, ("MOVE_OUT_NOTICE", 0))));
        Assert.Equal(LivingStages.Community, LivingStageRules.Resolve(T(-200, 120, -200, inspected, ("MOVE_OUT_NOTICE", 1))));
        // Move-out also beats an open renewal.
        Assert.Equal(LivingStages.MoveOut, LivingStageRules.Resolve(T(-300, 20, -300, inspected, ("RENEWAL_OFFERED", -10))));
    }

    [Fact]
    public void Renewal_is_open_from_the_offer_until_it_is_decided_then_the_resident_returns_to_their_phase()
    {
        var inspected = ("INSPECTION_SUBMITTED", -100);
        Assert.Equal(LivingStages.Renewal, LivingStageRules.Resolve(T(-200, 120, -200, inspected, ("RENEWAL_OFFERED", 0))));
        Assert.Equal(LivingStages.Community, LivingStageRules.Resolve(T(-200, 120, -200, inspected, ("RENEWAL_OFFERED", 1))));
        Assert.Equal(LivingStages.Community, LivingStageRules.Resolve(T(-200, 120, -200, inspected, ("RENEWAL_OFFERED", -9), ("RENEWAL_DECIDED", -2))));
    }

    [Fact]
    public void Dates_convert_to_offsets_from_today()
    {
        var today = new DateOnly(2026, 12, 13);
        var o = LivingStageRules.FromDates(today, today.AddDays(-20), today.AddDays(310), today.AddDays(-20), [("INSPECTION_SUBMITTED", today.AddDays(-19))]);
        Assert.Equal(-20, o.MoveIn);
        Assert.Equal(310, o.LeaseEnd);
        Assert.Equal(-19, o.Milestones["INSPECTION_SUBMITTED"]);
        Assert.Equal(LivingStages.Daily, LivingStageRules.Resolve(o));
    }

    [Theory, MemberData(nameof(Seeded))]
    public void Moving_on_reaches_each_next_phase_in_order_and_ends_in_move_out(string start, LivingOffsets o)
    {
        var seen = new List<string> { start };
        for (var step = 0; step < 10; step++)
        {
            var plan = LivingStageRules.PlanNext(o);
            if (plan is null) break;
            Assert.True(plan.ShiftDays >= 0);
            o = LivingStageRules.Apply(o, plan);
            Assert.Equal(plan.TargetStage, LivingStageRules.Resolve(o));
            seen.Add(plan.TargetStage);
        }
        Assert.Equal(LivingStages.MoveOut, seen[^1]);
        var journey = LivingStages.Journey.ToList();
        Assert.Equal(journey.Skip(journey.IndexOf(start)).ToList(), seen);
        Assert.Null(LivingStageRules.PlanNext(o));
    }

    [Fact]
    public void The_last_phase_has_no_next()
    {
        Assert.Null(LivingStageRules.Next(LivingStages.MoveOut));
        Assert.Equal(LivingStages.MoveIn, LivingStageRules.Next(LivingStages.PreArrival));
        Assert.Null(LivingStageRules.Next("NOT_A_STAGE"));
    }

    [Fact]
    public void Every_stage_has_a_catalogue_entry_in_journey_order()
    {
        Assert.Equal(LivingStages.Journey, LivingStageCatalog.Stages.Select(s => s.Code).ToList());
        Assert.All(LivingStages.Journey, s => Assert.Equal(s, LivingStageCatalog.For(s).Code));
    }

    [Fact]
    public void The_phone_bar_never_exceeds_five_tabs_and_starts_with_home_and_ends_with_me()
    {
        foreach (var s in LivingStages.Journey)
        {
            var tabs = LivingStageCatalog.TabsFor(s);
            Assert.InRange(tabs.Count, 3, 5);
            Assert.Equal("home", tabs[0].Key);
            Assert.Equal("me", tabs[^1].Key);
            Assert.Equal(3, LivingStageCatalog.For(s).Tabs.Count);
        }
    }

    [Fact]
    public void Tab_keys_and_routes_are_unique_and_pages_live_under_their_tab()
    {
        var tabs = LivingStageCatalog.Stages.SelectMany(s => s.Tabs).ToList();
        Assert.Equal(tabs.Count, tabs.Select(t => t.Key).Distinct().Count());
        var routes = tabs.Select(t => t.Route).Concat(tabs.SelectMany(t => t.Pages.Select(p => p.Route))).Append(LivingStageCatalog.HomeRoute).Append(LivingStageCatalog.MeRoute).ToList();
        Assert.Equal(routes.Count, routes.Distinct().Count());
        var areas = new HashSet<string> { "blue", "teal", "pink", "gold", "plum" };
        foreach (var t in tabs)
        {
            Assert.Contains(t.Area, areas);
            Assert.StartsWith("/living/", t.Route);
            Assert.NotEmpty(t.Pages);
            Assert.Equal(t.Route, t.Pages[0].Route); // the tab opens its first page
            Assert.All(t.Pages, p => Assert.StartsWith(t.Route, p.Route));
        }
    }

    [Fact]
    public void Each_stage_has_one_page_that_is_a_preview_or_working_to_open_in_the_first_testing_round()
    {
        // The first two phases have working pages from CL8 (their landing page is not flagged a preview any more); every later phase still has exactly one preview.
        foreach (var s in LivingStageCatalog.Stages)
        {
            var pages = s.Tabs.SelectMany(t => t.Pages).ToList();
            Assert.Equal(s.Code is LivingStages.PreArrival or LivingStages.MoveIn ? 0 : 1, pages.Count(p => p.Preview));
            Assert.Contains(pages, p => p.Preview || LivingStageCatalog.LivePages.Contains(p.Key));
        }
    }

    [Fact]
    public void Live_pages_are_real_pages_of_the_catalogue_and_are_reported_live()
    {
        var keys = LivingStageCatalog.Stages.SelectMany(s => s.Tabs).SelectMany(t => t.Pages).ToList();
        Assert.All(LivingStageCatalog.LivePages, k => Assert.Contains(keys, p => p.Key == k));
        Assert.All(keys.Where(p => LivingStageCatalog.LivePages.Contains(p.Key)), p => Assert.Equal("LIVE", LivingStageCatalog.Availability(p)));
        Assert.Equal("PREVIEW", LivingStageCatalog.Availability(keys.Single(p => p.Key == "self-audit")));
        Assert.Equal("PLANNED", LivingStageCatalog.Availability(keys.Single(p => p.Key == "tracker")));
    }
}
