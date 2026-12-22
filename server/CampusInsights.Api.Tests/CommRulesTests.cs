using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class CommRulesTests
{
    private static CommEventType Type(string code) => CommCatalog.Find(code)!;
    private static DateTime Utc(int day, int hour) => new(2026, 12, day, hour, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void The_catalogue_has_unique_codes_that_fit_the_column()
    {
        Assert.Equal(CommCatalog.Events.Count, CommCatalog.Events.Select(e => e.Code).Distinct().Count());
        Assert.All(CommCatalog.Events, e => Assert.True(e.Code.Length <= 40 && Attention.All.Contains(e.AttentionCode)));
        Assert.All(CommCatalog.Events.Where(e => e.DutyCode is not null), e => Assert.True(ResponsibilityRules.IsDuty(e.DutyCode)));
    }

    // 22 December 2026 is a Tuesday.
    [Theory]
    [InlineData("CRITICAL", 22, 10, 22, 14)]
    [InlineData("CRITICAL", 22, 16, 23, 12)]
    [InlineData("CRITICAL", 26, 7, 26, 13)]
    [InlineData("HIGH", 22, 10, 23, 10)]
    [InlineData("HIGH", 25, 16, 28, 16)]
    [InlineData("MEDIUM", 24, 20, 29, 17)]
    public void A_response_time_counts_working_hours(string severity, int fromDay, int fromHour, int dueDay, int dueHour) =>
        Assert.Equal(Utc(dueDay, dueHour), ResponseTargets.DueAt(severity, Utc(fromDay, fromHour)));

    [Fact]
    public void Low_severity_has_no_target_and_an_acknowledged_item_is_never_missed()
    {
        Assert.Null(ResponseTargets.DueAt("LOW", Utc(22, 10)));
        Assert.True(ResponseTargets.IsMissed(Utc(22, 10), null, Utc(22, 11)));
        Assert.False(ResponseTargets.IsMissed(Utc(22, 10), Utc(22, 9), Utc(22, 11)));
        Assert.False(ResponseTargets.IsMissed(null, null, Utc(22, 11)));
    }

    private static readonly Dictionary<string, string> Email = new() { [NotificationChannels.Email] = CommModes.AsItHappens };

    [Fact]
    public void Nobody_is_told_of_their_own_action_or_of_what_they_cannot_see()
    {
        var got = CommRouting.Route(Type("ACTION_ASSIGNED"), [new CommRecipient { UserKey = 1 }, new CommRecipient { UserKey = 2, CanSee = false }], 1, CommSwitches.None, 600);
        var only = Assert.Single(got);
        Assert.Equal((2L, CommOutcomes.Suppressed, CommReasons.NoAccess), (only.UserKey, only.Outcome, only.ReasonCode));
    }

    [Fact]
    public void An_urgent_item_cannot_be_muted_or_switched_off_in_the_app()
    {
        var off = new CommSwitches(new HashSet<string> { "EVENT:EXCEPTION_OWNER", "EVENT:ACTION_COMMENT" });
        var person = new CommRecipient { UserKey = 1, Muted = true };
        Assert.Equal(DeliveryOutcomes.Sent, CommRouting.Route(Type("EXCEPTION_OWNER"), [person], null, off, 600).Single().Outcome);
        Assert.Equal(CommReasons.SwitchedOff, CommRouting.Route(Type("ACTION_COMMENT"), [person], null, off, 600).Single().ReasonCode);
    }

    [Fact]
    public void Only_one_channel_is_loud_and_quiet_hours_hold_the_outward_one()
    {
        var person = new CommRecipient { UserKey = 1, Modes = Email, Quiet = NotificationRules.DefaultQuiet };
        var urgent = CommRouting.Route(Type("EXCEPTION_OWNER"), [person], null, CommSwitches.None, 600);
        Assert.Equal(CommOutcomes.Suppressed, urgent.Single(d => d.Channel == NotificationChannels.Email).Outcome);
        var night = CommRouting.Route(Type("ACTION_ASSIGNED"), [person], null, CommSwitches.None, 23 * 60);
        Assert.Equal(DeliveryOutcomes.Sent, night.Single(d => d.Channel == NotificationChannels.InApp).Outcome);
        Assert.Equal(DeliveryOutcomes.HeldQuietHours, night.Single(d => d.Channel == NotificationChannels.Email).Outcome);
        Assert.True(night.Single(d => d.Channel == NotificationChannels.Email).Simulated);
    }

    [Fact]
    public void Work_goes_to_the_cover_only_when_the_cover_can_see_it_and_information_does_not()
    {
        var away = new CommRecipient { UserKey = 1, CoverUserKey = 2, CoverCanSee = true };
        var got = CommRouting.Route(Type("ACTION_ASSIGNED"), [away], null, CommSwitches.None, 600);
        Assert.Contains(got, d => d is { UserKey: 2, ReasonCode: CommReasons.Cover, CoveringForUserKey: 1 });
        Assert.Contains(got, d => d is { UserKey: 1, Outcome: CommOutcomes.Suppressed });
        Assert.Equal(1L, CommRouting.Route(Type("ACTION_COMMENT"), [away], null, CommSwitches.None, 600).Single().UserKey);
        Assert.Equal(1L, CommRouting.Route(Type("ACTION_ASSIGNED"), [away with { CoverCanSee = false }], null, CommSwitches.None, 600).Single().UserKey);
    }
}
