using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

/// <summary>Campus Living CL10 household rules: sharing, the agreement and the weekly chore rota.</summary>
public class CommunityRulesTests
{
    private static readonly (string, string)[] Good = [("QUIET", "22"), ("GUESTS", "1"), ("CLEANING", "ROTA"), ("FOOD", "LABEL")];

    [Fact]
    public void Someone_who_has_not_shared_is_only_a_numbered_roommate()
    {
        Assert.Equal("Roommate 3", HouseholdRules.DisplayName("Tess", false, 3));
        Assert.Equal("Ines", HouseholdRules.DisplayName("Ines", true, 2));
    }

    [Theory]
    [InlineData("Hello there", 0, false)]
    [InlineData("Write to me at a@b.com", 0, true)]
    [InlineData("See www.example.org", 0, true)]
    [InlineData("Fine", 5, true)]
    public void Sharing_is_plain_words_and_a_few_interests(string intro, int extraInterests, bool refused)
    {
        var interests = HouseholdRules.Interests.Take(extraInterests).Select(i => i.Code).ToList();
        Assert.Equal(refused, HouseholdRules.CheckSharing(intro, interests) is not null);
    }

    [Fact]
    public void An_intro_over_the_limit_or_a_repeated_or_unknown_interest_is_refused()
    {
        Assert.NotNull(HouseholdRules.CheckSharing(new string('x', CommunityParameters.MaxIntro + 1), []));
        Assert.NotNull(HouseholdRules.CheckSharing("", ["MUSIC", "MUSIC"]));
        Assert.NotNull(HouseholdRules.CheckSharing("", ["SKYDIVING"]));
        Assert.Null(HouseholdRules.CheckSharing(null, null));
    }

    [Fact]
    public void An_agreement_needs_every_topic_once_with_its_own_option()
    {
        Assert.Null(HouseholdRules.CheckChoices(Good));
        Assert.NotNull(HouseholdRules.CheckChoices(Good.Take(3).ToArray()));
        Assert.NotNull(HouseholdRules.CheckChoices([.. Good.Take(3), ("QUIET", "21")]));
        Assert.NotNull(HouseholdRules.CheckChoices([.. Good.Take(3), ("FOOD", "22")]));
    }

    [Fact]
    public void Choices_survive_encoding_in_topic_order()
    {
        var text = HouseholdRules.Encode(Good.Reverse().ToArray());
        Assert.Equal("QUIET=22,GUESTS=1,CLEANING=ROTA,FOOD=LABEL", text);
        Assert.Equal(Good, HouseholdRules.Decode(text));
    }

    [Theory]
    [InlineData(false, 0, 3, "NONE")]
    [InlineData(true, 1, 3, "WAITING")]
    [InlineData(true, 3, 3, "IN_FORCE")]
    public void An_agreement_is_in_force_only_when_everyone_has_confirmed(bool has, int confirmed, int members, string expected) =>
        Assert.Equal(expected, HouseholdRules.AgreementStatus(has, confirmed, members));

    [Fact]
    public void A_week_starts_on_Monday()
    {
        Assert.Equal(new DateOnly(2026, 12, 14), HouseholdRules.WeekStart(new DateOnly(2026, 12, 15))); // Tuesday
        Assert.Equal(new DateOnly(2026, 12, 14), HouseholdRules.WeekStart(new DateOnly(2026, 12, 20))); // Sunday
        Assert.Equal(new DateOnly(2026, 12, 14), HouseholdRules.WeekStart(new DateOnly(2026, 12, 14))); // Monday
    }

    [Fact]
    public void The_rota_turns_one_place_each_week_and_gives_every_member_every_chore_in_turn()
    {
        var week = new DateOnly(2026, 12, 14);
        for (var chore = 0; chore < 4; chore++)
        {
            var seen = Enumerable.Range(0, 3).Select(w => HouseholdRules.Assignee(chore, week.AddDays(7 * w), 3)).ToList();
            Assert.Equal(3, seen.Distinct().Count());
            Assert.Equal((seen[0] + 1) % 3, seen[1]);
        }
        Assert.Equal(0, HouseholdRules.Assignee(2, week, 1));
        Assert.Equal(-1, HouseholdRules.Assignee(0, week, 0));
    }
}
