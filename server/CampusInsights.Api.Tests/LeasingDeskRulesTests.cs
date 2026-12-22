using CampusInsights.Api.Domain;
using R = CampusInsights.Api.Domain.LeasingDeskRules;

namespace CampusInsights.Api.Tests;

/// <summary>Hand-worked cases for docs/kpi-fixtures.md section 71.</summary>
public class LeasingDeskRulesTests
{
    private static readonly DateTime Now = new(2026, 12, 21, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 21);
    private static readonly Guid Property = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static DeskLead Lead(string email, string name, double hoursAgo, string followUp = "EMAIL", string? phone = null, DateTime? contacted = null) =>
        new(1, Property, "North Hall", email, name, Guid.NewGuid(), phone, followUp, "FALL_2027", "LSG-CONSENT-1", Now.AddHours(-hoursAgo), "PUBLIC_SITE", contacted is null ? "NEW" : "CONTACTED", Now.AddHours(-hoursAgo), contacted, 0);

    private static DeskTour Tour(string email, string name, int daysAhead, double hoursAgo = 2) =>
        new(1, Property, "North Hall", email, name, Guid.NewGuid(), null, "EMAIL", "LSG-CONSENT-1", Now.AddHours(-hoursAgo), "BOOKED", Today.AddDays(daysAhead), TimeSpan.FromHours(10), 2, null, null, Now.AddHours(-hoursAgo));

    private static DeskData Data(IReadOnlyList<DeskLead>? leads = null, IReadOnlyList<DeskTour>? tours = null, IReadOnlyList<DeskInteraction>? contacts = null, IReadOnlyList<DeskHistory>? history = null, IReadOnlyList<DeskWork>? work = null) =>
        new(leads ?? [], tours ?? [], [], [], [], [], work ?? [], history ?? [], contacts ?? [], [], []);

    [Fact]
    public void Records_of_one_address_at_one_property_are_one_lead_named_by_its_first_record()
    {
        var lead = Lead("a@x.test", "Ana", 30);
        var cases = R.Cases(Data([lead, Lead("b@x.test", "Ben", 1)], [Tour("a@x.test", "Ana", 5)]));
        Assert.Equal(2, cases.Count);
        var ana = cases.Single(c => c.Email == "a@x.test");
        Assert.Equal(lead.Id, ana.Id);
        Assert.Single(ana.Tours);
    }

    [Fact]
    public void The_queue_takes_the_first_rule_that_fits()
    {
        DeskRank? Rank(DeskData d) => R.Rank(R.Cases(d).Single(), Now, Today);
        Assert.Equal("OVERDUE_RESPONSE", Rank(Data([Lead("a@x.test", "Ana", 25)]))!.Code);
        Assert.Equal("NEW", Rank(Data([Lead("a@x.test", "Ana", 3)]))!.Code);
        Assert.Equal("TOUR_SOON", Rank(Data([Lead("a@x.test", "Ana", 3)], [Tour("a@x.test", "Ana", 2)]))!.Code);
        Assert.Equal("TOUR_PASSED", Rank(Data([Lead("a@x.test", "Ana", 3, contacted: Now.AddHours(-1))], [Tour("a@x.test", "Ana", -1)]))!.Code);
        Assert.Equal("NEXT_STEP_DUE", Rank(Data([Lead("a@x.test", "Ana", 3, contacted: Now.AddHours(-1))], work: [new DeskWork(1, "a@x.test", 7, Guid.NewGuid(), "Alex", "CALL_BACK", Today, 1)]))!.Code);
        Assert.Null(Rank(Data([Lead("a@x.test", "Ana", 3, contacted: Now.AddHours(-1))])));
        Assert.Null(Rank(Data([Lead("a@x.test", "Ana", 99, followUp: "NONE")])));
    }

    [Fact]
    public void The_follow_up_choice_limits_outbound_contact()
    {
        Assert.Equal(["EMAIL", "APP"], R.AllowedChannels("EMAIL"));
        Assert.Equal(["CALL", "SMS"], R.AllowedChannels("PHONE"));
        Assert.Empty(R.AllowedChannels("NONE"));
        Assert.Empty(R.CheckInteraction("EMAIL", "OUT", "OTHER", null, Guid.NewGuid(), "EMAIL"));
        Assert.Contains("channel", R.CheckInteraction("CALL", "OUT", "OTHER", null, Guid.NewGuid(), "EMAIL").Keys);
        Assert.Contains("channel", R.CheckInteraction("EMAIL", "OUT", "OTHER", null, Guid.NewGuid(), "NONE").Keys);
        // They may still get in touch with us.
        Assert.Empty(R.CheckInteraction("CALL", "IN", "OTHER", null, Guid.NewGuid(), "NONE"));
    }

    [Fact]
    public void A_possible_match_shares_a_name_or_number_but_not_an_address()
    {
        var cases = R.Cases(Data([Lead("a@x.test", "Ana", 1), Lead("ana.b@x.test", "ana", 2), Lead("c@x.test", "Cy", 3, "PHONE", "555-0100"), Lead("d@x.test", "Dee", 4, "PHONE", "555-0100")]));
        var of = (string email) => R.PossibleMatches(cases.Single(c => c.Email == email), cases);
        Assert.Equal("ana.b@x.test", of("a@x.test").Single().Other.Email);
        Assert.Equal("The same phone number.", of("c@x.test").Single().Why);
    }

    [Fact]
    public void A_next_step_is_due_from_today_to_the_limit()
    {
        Assert.Empty(R.CheckNextStep("CALL_BACK", Today, Today));
        Assert.Empty(R.CheckNextStep("CALL_BACK", Today.AddDays(R.MaxNextStepDays), Today));
        Assert.Contains("dueOn", R.CheckNextStep("CALL_BACK", Today.AddDays(-1), Today).Keys);
        Assert.Contains("code", R.CheckNextStep("NOPE", Today, Today).Keys);
    }

    [Fact]
    public void Quality_is_a_count_over_a_count_with_no_value_when_there_is_nothing_to_divide()
    {
        var empty = R.Quality(R.Cases(Data()), 7, Now, Today);
        Assert.All(empty, m => Assert.Null(m.Value));

        // Two first replies by me: one after 2 hours, one after 30. One step finished on its date and one I own that is overdue.
        DeskInteraction Reply(string email, double hoursAgo) => new(1, email, Guid.NewGuid(), 7, "Alex", "EMAIL", "OUT", "INQUIRY_REPLY", null, "RECORDED_NOT_SENT", Now.AddHours(-hoursAgo));
        var data = Data([Lead("a@x.test", "Ana", 10), Lead("b@x.test", "Ben", 40)], contacts: [Reply("a@x.test", 8), Reply("b@x.test", 10)],
            history: [new DeskHistory(1, "a@x.test", "DONE", "x", 7, "Alex", Now, Today, Today)], work: [new DeskWork(1, "b@x.test", 7, Guid.NewGuid(), "Alex", "CALL_BACK", Today.AddDays(-1), 1)]);
        var q = R.Quality(R.Cases(data), 7, Now, Today).ToDictionary(m => m.Code);
        Assert.Equal(50m, q["REPLY_IN_TIME"].Value);
        Assert.Equal(2, q["REPLY_IN_TIME"].Denominator);
        Assert.Equal(50m, q["STEPS_ON_TIME"].Value);
        Assert.Null(q["TOURS_ATTENDED"].Value);
        Assert.True(q["REPLY_IN_TIME"].SmallSample);
    }
}
