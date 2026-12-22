using System.Text.Json;
using CampusInsights.Api.Domain;
using Xunit;

namespace CampusInsights.Api.Tests;

public sealed class SlackActionTests
{
    private static readonly DateTime Now = new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Subject = Guid.Parse("1a2b3c4d-0000-0000-0000-000000000001");

    private static string Press(string actionId = SlackActionIds.AssignToMe, string? value = null) => JsonSerializer.Serialize(new
    {
        type = "block_actions",
        team = new { id = "T1" },
        user = new { id = "U1" },
        container = new { channel_id = "C1", message_ts = "1.000001" },
        actions = new[] { new { action_id = actionId, value = value ?? Subject.ToString("D"), action_ts = "2.000002" } },
    });

    [Fact]
    public void Only_a_fresh_request_signed_with_the_secret_is_accepted()
    {
        var at = SlackSecurity.Seconds(Now).ToString(System.Globalization.CultureInfo.InvariantCulture);
        var signature = SlackSecurity.Sign("secret", at, "payload=1");
        Assert.StartsWith("v0=", signature);
        Assert.Equal(SlackSignatureResult.Ok, SlackSecurity.Verify("secret", at, signature, "payload=1", Now));
        Assert.Equal(SlackSignatureResult.Bad, SlackSecurity.Verify("secret", at, signature, "payload=2", Now));
        Assert.Equal(SlackSignatureResult.Bad, SlackSecurity.Verify("other", at, signature, "payload=1", Now));
        Assert.Equal(SlackSignatureResult.Stale, SlackSecurity.Verify("secret", at, signature, "payload=1", Now.AddSeconds(SlackSecurity.WindowSeconds + 1)));
        Assert.Equal(SlackSignatureResult.Missing, SlackSecurity.Verify("secret", null, signature, "payload=1", Now));
        Assert.Equal(SlackSignatureResult.Missing, SlackSecurity.Verify("", at, signature, "payload=1", Now));
    }

    [Fact]
    public void A_press_is_read_only_when_it_is_complete_and_known()
    {
        var press = SlackPayloads.Press(Press());
        Assert.Equal(("T1", "U1", "C1", "1.000001", Subject), (press!.WorkspaceRef, press.UserRef, press.ChannelRef, press.MessageTs, press.SubjectId));
        Assert.Equal(press.DedupText, SlackPayloads.Press(Press())!.DedupText);
        Assert.Null(SlackPayloads.Press(Press("drop_everything")));
        Assert.Null(SlackPayloads.Press(Press(SlackActionIds.Open)));
        Assert.Null(SlackPayloads.Press(Press(value: "12")));
        Assert.Null(SlackPayloads.Press("not json"));
        Assert.Null(SlackPayloads.Press("""{"type":"block_actions","actions":{}}"""));
    }

    [Fact]
    public void The_url_check_and_events_are_read()
    {
        Assert.Equal("abc", SlackPayloads.Event("""{"type":"url_verification","challenge":"abc"}""")!.Challenge);
        var revoked = SlackPayloads.Event("""{"type":"event_callback","event_id":"Ev1","team_id":"T1","event":{"type":"tokens_revoked"}}""")!;
        Assert.Equal(("Ev1", "T1", "tokens_revoked"), (revoked.EventId, revoked.WorkspaceRef, revoked.EventType));
    }

    [Fact]
    public void A_card_offers_only_what_still_makes_sense()
    {
        string Blocks(string kind, bool allow, string stage) => SlackRules.Compose(new SlackCardFacts(kind, "E-001", "Harborstone", "HIGH", Subject, Now), "", allow, stage).BlocksJson;
        Assert.DoesNotContain(SlackActionIds.AssignToMe, Blocks(SlackCardKinds.ExceptionRaised, false, SlackStates.Open));
        Assert.Contains(SlackActionIds.AcknowledgeException, Blocks(SlackCardKinds.ExceptionRaised, true, SlackStates.Open));
        Assert.DoesNotContain(SlackActionIds.AcknowledgeException, Blocks(SlackCardKinds.ExceptionRaised, true, SlackStates.Acknowledged));
        Assert.DoesNotContain(SlackActionIds.AssignToMe, Blocks(SlackCardKinds.ExceptionRaised, true, SlackStates.Closed));
        Assert.Contains(SlackActionIds.AcknowledgeFinding, Blocks(SlackCardKinds.Finding, true, SlackStates.Open));
        Assert.Contains(SlackActionIds.Evidence, Blocks(SlackCardKinds.Finding, false, SlackStates.Open));
    }

    [Fact]
    public void The_thread_is_told_what_changed_and_never_who()
    {
        var open = SlackStates.Text(SlackStates.Open, 1);
        Assert.Null(SlackStates.Reply(null, open));
        Assert.Null(SlackStates.Reply(open, open));
        Assert.Equal("Acknowledged.", SlackStates.Reply(open, SlackStates.Text(SlackStates.Acknowledged, 1)));
        Assert.Equal("The owner changed.", SlackStates.Reply(open, SlackStates.Text(SlackStates.Open, 2)));
        Assert.Equal("Closed in Campus One.", SlackStates.Reply(open, SlackStates.Text(SlackStates.Closed, 2)));
        Assert.Equal(SlackStates.Closed, SlackStates.ExceptionStage("DISMISSED", false));
        Assert.Equal(SlackStates.Acknowledged, SlackStates.FindingStage("ACTIVE", true));
    }
}
