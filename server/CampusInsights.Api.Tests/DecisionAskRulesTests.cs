using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public sealed class DecisionAskRulesTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);
    private static readonly Guid Me = Guid.NewGuid();

    private static DecisionAskRules.Draft Draft() => new("Parts for turns", "Which supplier?", ["Keep", "Change"], 1, null, Guid.NewGuid(), [], null, false, Today.AddDays(7), null);

    [Fact]
    public void A_complete_draft_has_no_problems() => Assert.Empty(DecisionAskRules.Problems(Draft(), Me, Today));

    [Fact]
    public void The_requester_cannot_decide() => Assert.Contains("deciderId", DecisionAskRules.Problems(Draft() with { DeciderId = Me }, Me, Today).Keys);

    [Fact]
    public void Options_differ_and_one_is_recommended()
    {
        var p = DecisionAskRules.Problems(Draft() with { Options = ["Keep", "keep"], RecommendedOption = 3 }, Me, Today);
        Assert.Contains("options", p.Keys);
        Assert.Contains("recommendedOption", p.Keys);
    }

    [Fact]
    public void A_committee_needs_three_voters() =>
        Assert.Contains("voterIds", DecisionAskRules.Problems(Draft() with { IsCommittee = true, VoterIds = [Guid.NewGuid(), Guid.NewGuid()] }, Me, Today).Keys);

    [Fact]
    public void A_committee_is_decided_after_more_than_half_have_voted()
    {
        Assert.Equal(3, DecisionAskRules.VotesNeeded(4));
        Assert.NotNull(DecisionAskRules.CannotDecide(DecisionAskRules.Open, true, 4, 2));
        Assert.Null(DecisionAskRules.CannotDecide(DecisionAskRules.Open, true, 4, 3));
    }

    [Fact]
    public void Silence_from_consulted_people_does_not_block() => Assert.Null(DecisionAskRules.CannotDecide(DecisionAskRules.Open, false, 0, 0));

    [Fact]
    public void A_returned_request_waits_for_the_answer() => Assert.NotNull(DecisionAskRules.CannotDecide(DecisionAskRules.Returned, false, 0, 0));

    [Fact]
    public void The_answer_date_is_never_in_the_past()
    {
        Assert.Equal(Today.AddDays(5), DecisionAskRules.RespondBy(Today.AddDays(7), Today));
        Assert.Equal(Today, DecisionAskRules.RespondBy(Today.AddDays(1), Today));
    }

    [Theory]
    [InlineData("VOTER", "VOTE", 2, true)]
    [InlineData("VOTER", "VOTE", null, false)]
    [InlineData("VOTER", "AGREE", null, false)]
    [InlineData("CONSULTED", "DISAGREE", null, true)]
    [InlineData("CONSULTED", "VOTE", 1, false)]
    public void Responses_fit_the_role(string role, string response, int? option, bool valid) => Assert.Equal(valid, DecisionAskRules.ValidResponse(role, response, option, 2));

    [Fact]
    public void Suggestions_skip_what_is_already_on_the_list()
    {
        var known = Guid.NewGuid();
        var other = new MeetingRules.Suggestion(MeetingRules.Case, Guid.NewGuid(), "B", "/b");
        var found = MeetingRules.Suggest([new(MeetingRules.Case, known, "A", "/a"), other, other], new HashSet<Guid> { known });
        Assert.Equal(other, Assert.Single(found));
    }
}
