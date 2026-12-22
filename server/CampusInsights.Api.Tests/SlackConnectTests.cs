using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public class SlackConnectTests
{
    private static readonly DateOnly Today = new(2026, 12, 22);
    private static readonly DateTime Now = new(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Publication = Guid.Parse("11112222-3333-4444-5555-666677778888");

    [Fact]
    public void A_share_needs_a_scope_and_an_end_date_within_a_year()
    {
        Assert.Empty(SlackConnectRules.ProposeProblems(SlackConnectRules.Notice, Today.AddDays(SlackConnectRules.MaxDays), Today));
        Assert.Equal(["scope", "expiresOn"], SlackConnectRules.ProposeProblems("ALL", Today, Today).Keys);
        Assert.Contains("expiresOn", SlackConnectRules.ProposeProblems(SlackConnectRules.TextScope, Today.AddDays(SlackConnectRules.MaxDays + 1), Today).Keys);
    }

    [Fact]
    public void Only_a_second_person_approves_and_only_while_it_makes_sense()
    {
        Assert.Null(SlackConnectRules.ApprovalProblem(SlackConnectRules.Proposed, 1, 2, Today.AddDays(1), Today, true));
        Assert.NotNull(SlackConnectRules.ApprovalProblem(SlackConnectRules.Proposed, 1, 1, Today.AddDays(1), Today, true));
        Assert.NotNull(SlackConnectRules.ApprovalProblem(SlackConnectRules.Approved, 1, 2, Today.AddDays(1), Today, true));
        Assert.NotNull(SlackConnectRules.ApprovalProblem(SlackConnectRules.Proposed, 1, 2, Today, Today, true));
        Assert.NotNull(SlackConnectRules.ApprovalProblem(SlackConnectRules.Proposed, 1, 2, Today.AddDays(1), Today, false));
    }

    [Fact]
    public void A_share_is_off_until_approved_and_ends_on_its_date()
    {
        Assert.False(SlackConnectRules.InForce(SlackConnectRules.Proposed, Today, Today, true));
        Assert.True(SlackConnectRules.InForce(SlackConnectRules.Approved, Today, Today, true));
        Assert.False(SlackConnectRules.InForce(SlackConnectRules.Approved, Today.AddDays(-1), Today, true));
        Assert.False(SlackConnectRules.InForce(SlackConnectRules.Approved, Today, Today, false));
        Assert.Equal("ENDED", SlackConnectRules.Shown(SlackConnectRules.Approved, Today.AddDays(-1), Today));
    }

    [Theory]
    [InlineData(SlackConnectRules.Notice, false)]
    [InlineData(SlackConnectRules.TextScope, true)]
    public void The_words_are_posted_only_in_the_text_scope(string scope, bool carried)
    {
        var card = SlackConnectRules.Card(new SlackConnectFacts(PublicationRules.CrewJob, Publication, Today.AddDays(1), "Collect the <key> first.", Now), scope, "");
        Assert.Equal(carried, card.BlocksJson.Contains("Collect the", StringComparison.Ordinal));
        Assert.DoesNotContain("<key>", card.BlocksJson);
        Assert.DoesNotContain("Collect", card.FallbackText);
        Assert.Contains("/crew/jobs", card.BlocksJson);
    }

    [Fact]
    public void A_withdrawn_card_carries_no_words_no_date_and_no_button()
    {
        var card = SlackConnectRules.Card(new SlackConnectFacts(PublicationRules.ConnectPackage, Publication, Today, "Secret words", Now), SlackConnectRules.TextScope, "", withdrawn: true);
        Assert.DoesNotContain("Secret words", card.BlocksJson);
        Assert.DoesNotContain("Reply by", card.BlocksJson);
        Assert.DoesNotContain("\"actions\"", card.BlocksJson);
    }

    [Fact]
    public void Nothing_internal_is_routed_to_a_shared_channel()
    {
        var all = new HashSet<string> { SlackCategories.Exception, SlackCategories.Finding, SlackCategories.Announcement, SlackCategories.Work };
        SlackBinding[] bindings =
        [
            new(1, SlackPurposes.Triage, null, null, all, null, null, true, External: true),
            new(2, SlackPurposes.Announce, null, null, all, null, null, true, External: true),
        ];
        foreach (var kind in new[] { SlackCardKinds.ExceptionRaised, SlackCardKinds.Finding, SlackCardKinds.Announcement, SlackCardKinds.HeadsUp })
            Assert.Empty(SlackRules.Choose(kind, "CRITICAL", null, null, bindings, Now));
    }

    [Fact]
    public void A_channel_name_is_made_from_the_organisation() => Assert.Equal("ext-brightwork-field-services", SlackConnectRules.ChannelName("Brightwork Field Services"));
}
