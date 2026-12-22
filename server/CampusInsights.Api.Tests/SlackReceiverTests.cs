using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Slack;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace CampusInsights.Api.Tests;

/// <summary>The door Slack knocks on, and the checks made before anyone's permissions are looked at.</summary>
public sealed class SlackReceiverTests
{
    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 22, 10, 0, 0, DateTimeKind.Utc);
        public DateOnly Today => new(2026, 12, 22);
    }

    private sealed class FakeInbound : ISlackInboundStore
    {
        public readonly Dictionary<string, string> Stored = [];
        public SlackPressedCard? Card;
        public long? Linked = null;

        public Task<bool> AddAsync(string kind, string dedup, string payloadJson, DateTime nowUtc, CancellationToken ct) => Task.FromResult(Stored.TryAdd(dedup, payloadJson));
        public Task<IReadOnlyList<SlackInboxItem>> PendingAsync(int max, CancellationToken ct) => Task.FromResult<IReadOnlyList<SlackInboxItem>>([]);
        public Task DoneAsync(long inboxKey, SlackReceiptRow? receipt, DateTime nowUtc, CancellationToken ct) => Task.CompletedTask;
        public Task FailAsync(long inboxKey, string error, bool giveUp, DateTime nowUtc, CancellationToken ct) => Task.CompletedTask;
        public Task<SlackPressedCard?> CardAsync(SlackPress press, CancellationToken ct) => Task.FromResult(Card);
        public Task<long?> LinkedUserAsync(string workspaceRef, string userRef, CancellationToken ct) => Task.FromResult(Linked);
        public Task RevokeAsync(string workspaceRef, DateTime nowUtc, CancellationToken ct) => Task.CompletedTask;
    }

    private const string Secret = "test-secret";
    private static readonly FixedClock Clock = new();
    private static string At => SlackSecurity.Seconds(Clock.UtcNow).ToString(System.Globalization.CultureInfo.InvariantCulture);

    private static SlackReceiver Receiver(FakeInbound store, bool simulated = true)
        => new(store, new SlackOptions(simulated, "") { SigningSecret = Secret }, Clock, NullLogger<SlackReceiver>.Instance);

    private const string PressJson = """{"type":"block_actions","team":{"id":"T1"},"user":{"id":"U1"},"container":{"channel_id":"C1","message_ts":"1.000001"},"actions":[{"action_id":"exception_acknowledge","value":"1a2b3c4d-0000-0000-0000-000000000001","action_ts":"2"}]}""";

    [Fact]
    public async Task A_signed_press_is_kept_once_however_often_it_arrives()
    {
        var store = new FakeInbound();
        var body = "payload=" + Uri.EscapeDataString(PressJson);
        var signature = SlackSecurity.Sign(Secret, At, body);
        for (var i = 0; i < 2; i++) Assert.Equal(200, (await Receiver(store).InteractionAsync(body, At, signature, default)).Status);
        Assert.Single(store.Stored);
    }

    [Fact]
    public async Task A_bad_signature_or_a_server_without_Slack_keeps_nothing()
    {
        var store = new FakeInbound();
        var body = "payload=" + Uri.EscapeDataString(PressJson);
        Assert.Equal(401, (await Receiver(store).InteractionAsync(body, At, SlackSecurity.Sign("other", At, body), default)).Status);
        Assert.Equal(404, (await Receiver(store, simulated: false).InteractionAsync(body, At, SlackSecurity.Sign(Secret, At, body), default)).Status);
        Assert.Empty(store.Stored);
    }

    [Fact]
    public async Task The_url_check_is_answered()
    {
        const string body = """{"type":"url_verification","challenge":"abc"}""";
        var answer = await Receiver(new FakeInbound()).EventAsync(body, At, SlackSecurity.Sign(Secret, At, body), default);
        Assert.Equal((200, "abc"), (answer.Status, answer.Challenge));
    }

    [Theory]
    [InlineData(false, true, SlackResults.UnknownMessage)]
    [InlineData(true, false, SlackResults.NotAllowedHere)]
    [InlineData(true, true, SlackResults.NotLinked)]
    public async Task A_press_is_refused_before_any_account_is_looked_at(bool known, bool allowed, string expected)
    {
        var store = new FakeInbound { Card = known ? new SlackPressedCard("ops-triage", allowed, SlackStates.Open) : null };
        // None of the account services is reached on these paths.
        var handler = new SlackActionHandler(store, null!, null!, null!, null!, null!, Clock);
        var outcome = await handler.HandleAsync(SlackPayloads.Press(PressJson)!, default);
        Assert.Equal(expected, outcome.ResultCode);
    }
}
