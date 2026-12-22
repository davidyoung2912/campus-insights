using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class LeasingDiscoveryRulesTests
{
    private static readonly DateOnly Day = new(2026, 11, 20);

    private static LeasingFact Fact(string topic, string code, decimal? amount = null, string? period = null, DateOnly? on = null) =>
        new(topic, code, "Label " + code, "Detail.", amount, period, on ?? Day);

    [Fact]
    public void Answers_come_only_from_the_facts_and_are_dated_by_the_oldest()
    {
        var answers = LeasingDiscoveryRules.Answers([Fact("PETS", "NO_PETS"), Fact("FEE", "APPLICATION_FEE", 35m, "ONCE"), Fact("FEE", "AMENITY_FEE", 75m, "ONCE", new DateOnly(2026, 10, 1))]);
        Assert.Equal(["FEE", "PETS"], answers.Select(a => a.Topic).ToArray());
        Assert.Contains("($35 once)", answers[0].Answer);
        Assert.Equal(new DateOnly(2026, 10, 1), answers[0].ReviewedOn);
        Assert.Empty(LeasingDiscoveryRules.Answers([]));
    }

    [Fact]
    public void Lease_lengths_are_listed_shortest_first() => Assert.Equal([5, 12], LeasingDiscoveryRules.LeaseMonths(true, false, true).ToArray());

    [Fact]
    public void A_party_and_access_need_are_checked()
    {
        Assert.Empty(LeasingDiscoveryRules.CheckParty(null, null));
        Assert.Empty(LeasingDiscoveryRules.CheckParty(LeasingDiscoveryRules.MaxParty, "STEP_FREE"));
        Assert.Equal(["partySize", "accessNeed"], LeasingDiscoveryRules.CheckParty(0, "NONSENSE").Keys.ToArray());
        Assert.Contains("partySize", LeasingDiscoveryRules.CheckParty(5, "").Keys);
    }

    [Fact]
    public void A_label_and_note_have_limits_and_a_note_may_have_lines()
    {
        Assert.Empty(LeasingDiscoveryRules.CheckPlaceNote("Favourite", "Near the bus.\nQuiet."));
        Assert.Equal(["label", "note"], LeasingDiscoveryRules.CheckPlaceNote(new string('a', 41), new string('b', 301)).Keys.ToArray());
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("", true)]
    [InlineData("FALL", true)]
    [InlineData("SUMMER", false)]
    public void Only_a_listed_term_is_preferred(string? term, bool ok) => Assert.Equal(ok, LeasingDiscoveryRules.CheckPreferences(term).Count == 0);
}
