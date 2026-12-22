using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Tests;

public class SlackDirectTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 23, 30, 0, DateTimeKind.Utc);
    private static readonly QuietHours Night = new(22 * 60, 7 * 60);

    private static IReadOnlyList<CommDelivery> Route(string code, CommRecipient person)
        => CommRouting.Route(CommCatalog.Find(code)!, [person], null, CommSwitches.None, Now.Hour * 60);

    private static CommDelivery? Slack(IReadOnlyList<CommDelivery> deliveries) => deliveries.SingleOrDefault(d => d.Channel == NotificationChannels.Slack);

    [Fact]
    public void ALinkedPersonGetsAnAssignmentAsADirectMessageUnlessTheyChoseOtherwise()
    {
        var person = new CommRecipient { UserKey = 1, SlackLinked = true };
        Assert.Equal(DeliveryOutcomes.Sent, Slack(Route("ACTION_ASSIGNED", person))!.Outcome);
        Assert.Null(Slack(Route("ACTION_ASSIGNED", person with { SlackLinked = false })));
        Assert.Null(Slack(Route("ACTION_COMMENT", person)));
        var daily = person with { Modes = new Dictionary<string, string> { [NotificationChannels.Slack] = CommModes.Daily } };
        Assert.Equal(CommOutcomes.Queued, Slack(Route("ACTION_ASSIGNED", daily))!.Outcome);
        var off = person with { Modes = new Dictionary<string, string> { [NotificationChannels.Slack] = CommModes.Off } };
        Assert.Null(Slack(Route("ACTION_ASSIGNED", off)));
    }

    [Fact]
    public void QuietHoursHoldADirectMessageUntilTheyEnd()
    {
        var person = new CommRecipient { UserKey = 1, SlackLinked = true, Quiet = Night };
        Assert.Equal(DeliveryOutcomes.HeldQuietHours, Slack(Route("ACTION_ASSIGNED", person))!.Outcome);
        Assert.Equal(new DateTime(2026, 12, 23, 7, 0, 0, DateTimeKind.Utc), SlackRules.AfterQuiet(Now, Night));
        Assert.Equal(Now, SlackRules.AfterQuiet(Now, null));
    }

    [Fact]
    public void ADirectMessageSaysWhatKindAndWhereToLookOnly()
    {
        var card = SlackRules.Direct(CommCatalog.Find("THREAD_QUESTION")!, Guid.Parse("11111111-2222-3333-4444-555555555555"), "/findings/x", "", Now);
        Assert.Equal("A question for you in a conversation.", card.FallbackText);
        Assert.Contains("11111111", card.BlocksJson);
        Assert.Contains("/findings/x", card.BlocksJson);
    }

    [Fact]
    public void TheDailySummaryCountsByKind()
    {
        var card = SlackRules.Digest([("An action was assigned to you", 2), ("A question for you", 1)], "", Now);
        Assert.Equal("Daily summary: 3 waiting.", card.FallbackText);
        Assert.Contains("assigned to you: 2", card.BlocksJson);
    }
}
