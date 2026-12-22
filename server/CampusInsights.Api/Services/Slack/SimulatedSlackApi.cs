using System.Data.Common;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Services.Slack;

/// <summary>
/// The pretend Slack: it keeps messages in the slacksim schema and answers with Slack's shapes and error names. The faults set there (SIM-05) are used up one call at a time.
/// It makes no network call of any kind.
/// </summary>
public sealed class SimulatedSlackApi(IDbConnectionFactory connections, IClock clock) : ISlackApi
{
    private sealed class ChannelRow
    {
        public bool IsArchived { get; set; }
        public bool HasApp { get; set; }
    }

    public async Task<string?> CreateChannelAsync(string name, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var channelRef = "C" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();
        var made = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO slacksim.Channel(ChannelRef, ChannelName)
            SELECT @channelRef, @name WHERE NOT EXISTS(SELECT 1 FROM slacksim.Channel WHERE ChannelName = @name AND IsArchived = 0)
            """, new { channelRef, name }, cancellationToken: ct));
        return made > 0 ? channelRef : null;
    }

    public async Task<bool> OpenViewAsync(string triggerId, string viewJson, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var now = clock.UtcNow;
        // A trigger opens one view, within three seconds of being given out.
        var userRef = await c.ExecuteScalarAsync<string?>(new CommandDefinition("""
            UPDATE slacksim.OpenTrigger SET UsedAtUtc = @now OUTPUT inserted.SlackUserRef WHERE TriggerRef = @triggerId AND UsedAtUtc IS NULL AND IssuedAtUtc > DATEADD(SECOND, -3, @now)
            """, new { triggerId, now }, cancellationToken: ct));
        if (userRef is null) return false;
        await KeepViewAsync(c, userRef, "MODAL", viewJson, ct);
        return true;
    }

    public async Task PublishHomeAsync(string userRef, string viewJson, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await KeepViewAsync(c, userRef, "HOME", viewJson, ct);
    }

    public async Task<bool> UnfurlAsync(string channelRef, string ts, string unfurlsJson, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition(
            "UPDATE slacksim.Message SET UnfurlJson = @unfurlsJson WHERE ChannelRef = @channelRef AND MessageTs = @ts", new { channelRef, ts, unfurlsJson }, cancellationToken: ct)) > 0;
    }

    private Task KeepViewAsync(DbConnection c, string userRef, string kind, string viewJson, CancellationToken ct)
        => c.ExecuteAsync(new CommandDefinition("""
            DELETE slacksim.Screen WHERE SlackUserRef = @userRef AND KindCode = @kind;
            INSERT slacksim.Screen(ViewRef, SlackUserRef, KindCode, ViewJson, UpdatedAtUtc) VALUES(@viewRef, @userRef, @kind, @viewJson, @now);
            """, new { viewRef = "V" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant(), userRef, kind, viewJson, now = clock.UtcNow }, cancellationToken: ct));

    public async Task ArchiveChannelAsync(string channelRef, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE slacksim.Channel SET IsArchived = 1 WHERE ChannelRef = @channelRef", new { channelRef }, cancellationToken: ct));
    }

    public async Task<SlackReply> PostMessageAsync(SlackPost post, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var fault = await TakeFaultAsync(c, ct);
        if (Refusal(fault) is { } refused) return refused;
        if (await ChannelProblemAsync(c, post.ChannelRef, ct) is { } problem) return new SlackReply(false, Error: problem);
        var ts = await InsertAsync(c, post, null, ct);
        // An ambiguous timeout: it arrived, but the answer did not.
        return fault == "TIMEOUT" ? new SlackReply(false, TimedOut: true) : new SlackReply(true, ts);
    }

    public async Task<SlackReply> UpdateMessageAsync(SlackPost post, string ts, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var fault = await TakeFaultAsync(c, ct);
        if (Refusal(fault) is { } refused) return refused;
        if (await ChannelProblemAsync(c, post.ChannelRef, ct) is { } problem) return new SlackReply(false, Error: problem);
        var changed = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE slacksim.Message SET FallbackText = @FallbackText, BlocksJson = @BlocksJson, UpdatedAtUtc = @now WHERE ChannelRef = @ChannelRef AND MessageTs = @ts
            """, new { post.ChannelRef, ts, post.FallbackText, post.BlocksJson, now = clock.UtcNow }, cancellationToken: ct));
        if (changed == 0) return new SlackReply(false, Error: "message_not_found");
        return fault == "TIMEOUT" ? new SlackReply(false, TimedOut: true) : new SlackReply(true, ts);
    }

    public async Task<SlackReply> PostEphemeralAsync(SlackPost post, string userRef, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        if (await ChannelProblemAsync(c, post.ChannelRef, ct) is { } problem) return new SlackReply(false, Error: problem);
        return new SlackReply(true, await InsertAsync(c, post, userRef, ct));
    }

    public async Task<SlackIdentity?> ExchangeCodeAsync(string code, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        // A code is good once.
        var userRef = await c.ExecuteScalarAsync<string?>(new CommandDefinition("""
            UPDATE slacksim.AuthCode SET UsedAtUtc = @now OUTPUT inserted.SlackUserRef WHERE CodeHash = @hash AND UsedAtUtc IS NULL AND ExpiresAtUtc > @now
            """, new { hash = SHA256.HashData(Encoding.UTF8.GetBytes(code)), now = clock.UtcNow }, cancellationToken: ct));
        return userRef is null ? null : new SlackIdentity(DapperSlackSimStore.WorkspaceRef, userRef);
    }

    public async Task<string?> OpenDirectAsync(string userRef, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteScalarAsync<string?>(new CommandDefinition("""
            DECLARE @ref NVARCHAR(64) = N'D' + @userRef;
            INSERT slacksim.Channel(ChannelRef, ChannelName, DirectUserRef)
            SELECT @ref, N'direct-' + m.SlackUserRef, m.SlackUserRef FROM slacksim.Member m
            WHERE m.SlackUserRef = @userRef AND NOT EXISTS(SELECT 1 FROM slacksim.Channel WHERE ChannelRef = @ref);
            SELECT ChannelRef FROM slacksim.Channel WHERE ChannelRef = @ref;
            """, new { userRef }, cancellationToken: ct));
    }

    private static SlackReply? Refusal(string? fault) => fault switch
    {
        "REVOKED_TOKEN" => new SlackReply(false, Error: "token_revoked"),
        "RATE_LIMIT" => new SlackReply(false, Error: "ratelimited", RetryAfterSeconds: SlackRules.DefaultRetryAfterSeconds),
        "OUTAGE" => new SlackReply(false, Error: "service_unavailable"),
        _ => null,
    };

    private static async Task<string?> ChannelProblemAsync(DbConnection c, string channelRef, CancellationToken ct)
    {
        var channel = await c.QuerySingleOrDefaultAsync<ChannelRow>(new CommandDefinition(
            "SELECT IsArchived, HasApp FROM slacksim.Channel WHERE ChannelRef = @channelRef", new { channelRef }, cancellationToken: ct));
        return channel is null ? "channel_not_found" : channel.IsArchived ? "is_archived" : channel.HasApp ? null : "not_in_channel";
    }

    private async Task<string> InsertAsync(DbConnection c, SlackPost post, string? onlyFor, CancellationToken ct)
    {
        // A message sent again with the same client id is the same message.
        var ts = await c.ExecuteScalarAsync<string?>(new CommandDefinition(
            "SELECT MessageTs FROM slacksim.Message WHERE ClientMessageId = @ClientMessageId AND ChannelRef = @ChannelRef", post, cancellationToken: ct));
        if (ts is not null) return ts;
        var now = clock.UtcNow;
        var micros = (now - DateTime.UnixEpoch).Ticks / 10;
        ts = string.Create(CultureInfo.InvariantCulture, $"{micros / 1_000_000}.{micros % 1_000_000:D6}");
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT slacksim.Message(ChannelRef, MessageTs, ThreadTs, OnlyForUserRef, ClientMessageId, FallbackText, BlocksJson, PostedAtUtc)
            VALUES(@ChannelRef, @ts, @ThreadTs, @onlyFor, @ClientMessageId, @FallbackText, @BlocksJson, @now)
            """, new { post.ChannelRef, ts, post.ThreadTs, onlyFor, post.ClientMessageId, post.FallbackText, post.BlocksJson, now }, cancellationToken: ct));
        return ts;
    }

    public async Task<SlackReply> AuthTestAsync(CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var revoked = await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM slacksim.Fault WHERE FaultCode = N'REVOKED_TOKEN'", cancellationToken: ct));
        return revoked > 0 ? new SlackReply(false, Error: "token_revoked") : new SlackReply(true);
    }

    private static Task<string?> TakeFaultAsync(DbConnection c, CancellationToken ct)
        => c.ExecuteScalarAsync<string?>(new CommandDefinition("""
            DECLARE @taken TABLE(FaultCode NVARCHAR(20), Remaining INT);
            UPDATE TOP (1) slacksim.Fault SET Remaining = Remaining - 1 OUTPUT inserted.FaultCode, inserted.Remaining INTO @taken
              WHERE (Remaining IS NULL OR Remaining > 0) AND FaultCode IN(N'RATE_LIMIT', N'OUTAGE', N'TIMEOUT', N'REVOKED_TOKEN');
            DELETE slacksim.Fault WHERE Remaining <= 0;
            SELECT TOP (1) FaultCode FROM @taken;
            """, cancellationToken: ct));
}
