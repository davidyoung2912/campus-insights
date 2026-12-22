using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingTourDayRules;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-worked cases for docs/kpi-fixtures.md section 72.</summary>
public class LeasingTourDayRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 21);
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private static readonly TimeSpan Ten = TimeSpan.FromHours(10);

    private static RosterFacts Tour(string? host = "Jordan", int capacity = 2, int booked = 1, int moved = 0, string status = "BOOKED") =>
        new(Guid.NewGuid(), Today, Ten, status, host, capacity, booked, moved);

    [Fact]
    public void A_tour_is_flagged_for_no_host_a_full_time_a_host_clash_and_a_change()
    {
        var a = Tour(booked: 3, capacity: 2);
        var b = Tour(moved: 1);
        var c = Tour(host: null);
        var flags = R.Flags([a, b, c]);
        Assert.Equal(["More tours than the time allows", "Host has two tours at this time"], flags[a.Id]);
        Assert.Equal(["Host has two tours at this time", "Time changed"], flags[b.Id]);
        Assert.Equal(["No host assigned"], flags[c.Id]);
        var cancelled = Tour(host: null, status: "CANCELLED");
        Assert.Empty(R.Flags([cancelled])[cancelled.Id]);
    }

    [Fact]
    public void A_code_is_at_least_the_first_eight_characters_of_the_reference()
    {
        var id = Guid.Parse("abcdef12-3456-7890-abcd-ef1234567890");
        Assert.True(R.CodeMatches(id, "ABCDEF12"));
        Assert.True(R.CodeMatches(id, id.ToString()));
        Assert.False(R.CodeMatches(id, "abcdef1"));
        Assert.False(R.CodeMatches(id, "abcdef13"));
    }

    [Fact]
    public void Every_check_must_pass_for_a_credential()
    {
        var ok = new SelfGuidedFacts(true, "BOOKED", Today, Ten, true, null, 2, true);
        Assert.All(R.Eligibility(ok, Today), c => Assert.True(c.Passed));
        string[] Failed(SelfGuidedFacts f) => R.Eligibility(f, Today).Where(c => !c.Passed).Select(c => c.Code).ToArray();
        Assert.Equal(["SITE"], Failed(ok with { SiteApproved = false }));
        Assert.Equal(["TOUR"], Failed(ok with { SlotDate = Today.AddDays(2) }));
        Assert.Equal(["VERIFIED"], Failed(ok with { EmailVerified = false }));
        Assert.Equal(["HOURS"], Failed(ok with { Start = TimeSpan.FromHours(17) }));
        Assert.Equal(["PARTY"], Failed(ok with { PartySize = 3 }));
        Assert.Equal(["NEEDS"], Failed(ok with { AccessNeed = "STEP_FREE" }));
        Assert.Equal(["READY"], Failed(ok with { ReadyThatDay = false }));
    }

    [Fact]
    public void A_credential_expires_with_its_day_or_its_booking()
    {
        Assert.Equal("ACTIVE", R.CredentialState(false, "BOOKED", Today, Today));
        Assert.Equal("UPCOMING", R.CredentialState(false, "BOOKED", Today.AddDays(1), Today));
        Assert.Equal("EXPIRED", R.CredentialState(false, "BOOKED", Today.AddDays(-1), Today));
        Assert.Equal("EXPIRED", R.CredentialState(false, "CANCELLED", Today, Today));
        Assert.Equal("REVOKED", R.CredentialState(true, "BOOKED", Today, Today));
    }

    [Fact]
    public void Messages_follow_the_choice_the_status_and_the_limits()
    {
        IReadOnlyList<string> Kinds(string status, string followUp = "EMAIL", int offers = 0, params (string, DateTime)[] sent) =>
            R.AllowedMessages(status, Today, Today, followUp, sent, offers, Now);
        Assert.Equal(["REMINDER", "MEETING_POINT", "ROUTE_CHANGE"], Kinds("BOOKED"));
        Assert.Equal(["MEETING_POINT", "ROUTE_CHANGE"], Kinds("BOOKED", sent: ("REMINDER", Now.AddHours(-1))));
        Assert.Equal(["RESCHEDULE_OFFER"], Kinds("NO_SHOW"));
        Assert.Empty(Kinds("NO_SHOW", offers: 2));
        Assert.Empty(Kinds("BOOKED", followUp: "NONE"));
        Assert.Empty(Kinds("ATTENDED"));
    }

    [Fact]
    public void A_day_closes_once_when_every_tour_has_an_outcome()
    {
        Assert.True(R.CanClose(Today, Today, 0, false));
        Assert.False(R.CanClose(Today, Today, 1, false));
        Assert.False(R.CanClose(Today, Today, 0, true));
        Assert.False(R.CanClose(Today.AddDays(1), Today, 0, false));
    }
}
