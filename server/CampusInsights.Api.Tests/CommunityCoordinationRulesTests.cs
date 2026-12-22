using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>Collaboration C4: place pages, announcements and the site team's day.</summary>
public class CommunityCoordinationRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);

    [Fact]
    public void A_place_conversation_needs_a_kind_and_a_title()
    {
        Assert.Null(RoomRules.ThreadProblem("QUESTION", "Anyone fixed this boiler fault?"));
        Assert.NotNull(RoomRules.ThreadProblem("QUESTION", " "));
        Assert.NotNull(RoomRules.ThreadProblem("CHAT", "Anyone fixed this boiler fault?"));
        Assert.True(RoomRules.CanArchive(RoomRules.Project));
        Assert.False(RoomRules.CanArchive(RoomRules.Property));
    }

    [Theory]
    [InlineData("STAFF", "PROPERTY", false)]
    [InlineData("STAFF", "COMPANY", true)]
    [InlineData("RESIDENTS", "PROPERTY", true)]
    [InlineData("FAMILIES", "REGION", true)]
    public void Company_wide_and_outward_announcements_need_a_second_person(string audience, string scope, bool needs) =>
        Assert.Equal(needs, AnnouncementRules.NeedsApproval(audience, scope));

    [Fact]
    public void Only_staff_are_asked_to_confirm_or_reached_in_Slack()
    {
        string? Check(string audience, bool confirm, bool slack) =>
            AnnouncementRules.Problem(audience, "PROPERTY", "Fire door checks", "Check the fire doors this week.", Today, Today.AddDays(7), Today, confirm, slack, null, null, null);
        Assert.Null(Check("STAFF", true, true));
        Assert.NotNull(Check("RESIDENTS", true, false));
        Assert.NotNull(Check("FAMILIES", false, true));
        Assert.Equal(66, AnnouncementRules.Percent(2, 3));
        Assert.Equal(0, AnnouncementRules.Percent(0, 0));
    }

    [Fact]
    public void A_promise_needs_its_unit()
    {
        Assert.NotNull(DayRules.EntryProblem("PROMISE", "MAINTENANCE", null, "Heater looked at today", Today, Today));
        Assert.Null(DayRules.EntryProblem("PROMISE", "MAINTENANCE", "B-214", "Heater looked at today", Today, Today));
        Assert.NotNull(DayRules.EntryProblem("NOTE", "MAINTENANCE", null, "Yesterday", Today.AddDays(-1), Today));
    }

    [Fact]
    public void A_missed_check_is_the_last_finished_period()
    {
        var none = new HashSet<DateOnly>();
        Assert.Equal(Today.AddDays(-1), DayRules.Missed(DayRules.Daily, Today.AddDays(-5), Today, none));
        Assert.Null(DayRules.Missed(DayRules.Daily, Today, Today, none));
        Assert.Null(DayRules.Missed(DayRules.Daily, Today.AddDays(-5), Today, new HashSet<DateOnly> { Today.AddDays(-1) }));
        Assert.Equal(new DateOnly(2026, 12, 14), DayRules.Missed(DayRules.Weekly, new DateOnly(2026, 12, 1), Today, none));
    }
}
