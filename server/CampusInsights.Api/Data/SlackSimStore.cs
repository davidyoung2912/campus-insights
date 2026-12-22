using CampusInsights.Api.Contracts;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>Reading and steering the pretend workspace, for the demonstration screen. Demonstration databases only.</summary>
public interface ISlackSimStore
{
    /// <summary>Only the named channels, and only the member's own "only you" messages unless <paramref name="seeAll"/>.</summary>
    Task<(IReadOnlyList<SlackChannelData> Channels, string? Channel, IReadOnlyList<SlackMessageData> Messages, IReadOnlyList<SlackFaultData> Faults)> WorkspaceAsync(
        string? channel, IReadOnlySet<string> visible, Guid viewerId, bool seeAll, CancellationToken ct);
    /// <summary>The member signed in to the pretend Slack as this person, or null.</summary>
    Task<string?> MemberAsync(Guid userId, CancellationToken ct);
    Task<IReadOnlyList<SlackMemberData>> MembersAsync(CancellationToken ct);
    /// <summary>A consent code for this person's member; false when they are not a member.</summary>
    Task<bool> IssueCodeAsync(Guid userId, byte[] codeHash, DateTime expiresAtUtc, CancellationToken ct);
    Task<SlackSimMessage?> MessageAsync(Guid messageId, CancellationToken ct);
    /// <summary>Uses up one fault on the way in (duplicate delivery, bad signature, old timestamp).</summary>
    Task<string?> TakeInboundFaultAsync(CancellationToken ct);
    Task SetFaultAsync(string code, int? remaining, DateTime nowUtc, CancellationToken ct);
    Task ClearFaultsAsync(string? code, CancellationToken ct);
}

public sealed record SlackSimMessage(string ChannelRef, string ChannelName, string MessageTs, string BlocksJson);

public sealed class DapperSlackSimStore(IDbConnectionFactory connections) : ISlackSimStore
{
    /// <summary>The one pretend workspace, as seed 62 names it.</summary>
    public const string WorkspaceRef = "T0CAMPUSDEMO";

    /// <summary>Untuned: the newest messages shown for a channel.</summary>
    public const int MessageLimit = 50;
    /// <summary>What a member's own direct messages are called on the screen.</summary>
    public const string DirectName = "direct-messages";

    private sealed class ChannelRow
    {
        public string ChannelRef { get; set; } = "";
        public string ChannelName { get; set; } = "";
        public bool HasApp { get; set; }
        public bool IsArchived { get; set; }
        public int Messages { get; set; }
        public string? DirectUserRef { get; set; }
    }

    private sealed class MessageRow
    {
        public Guid PublicId { get; set; }
        public DateTime PostedAtUtc { get; set; }
        public string FallbackText { get; set; } = "";
        public string BlocksJson { get; set; } = "";
        public Guid? ReplyTo { get; set; }
        public bool OnlyYou { get; set; }
        public bool Edited { get; set; }
    }

    public async Task<(IReadOnlyList<SlackChannelData> Channels, string? Channel, IReadOnlyList<SlackMessageData> Messages, IReadOnlyList<SlackFaultData> Faults)> WorkspaceAsync(
        string? channel, IReadOnlySet<string> visible, Guid viewerId, bool seeAll, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var viewer = await c.ExecuteScalarAsync<string?>(new CommandDefinition("SELECT SlackUserRef FROM slacksim.Member WHERE AppUserPublicId = @viewerId", new { viewerId }, cancellationToken: ct));
        var channels = (await c.QueryAsync<ChannelRow>(new CommandDefinition("""
            SELECT h.ChannelRef, h.ChannelName, h.HasApp, h.IsArchived, h.DirectUserRef, (SELECT COUNT(*) FROM slacksim.Message m WHERE m.ChannelRef = h.ChannelRef AND m.OnlyForUserRef IS NULL) AS Messages
            FROM slacksim.Channel h ORDER BY h.ChannelName
            """, cancellationToken: ct))).Where(h => h.DirectUserRef is null ? visible.Contains(h.ChannelName) : h.DirectUserRef == viewer).ToList();
        // A direct message is only its member's, whoever else may see every channel.
        foreach (var own in channels.Where(h => h.DirectUserRef is not null)) own.ChannelName = DirectName;
        // The busiest channel first, so the screen opens on something to see.
        var chosen = channels.FirstOrDefault(h => h.ChannelName == channel) ?? channels.OrderByDescending(h => h.Messages).ThenBy(h => h.ChannelName, StringComparer.Ordinal).FirstOrDefault();
        List<MessageRow> messages = chosen is null ? [] : (await c.QueryAsync<MessageRow>(new CommandDefinition("""
            SELECT TOP(@MessageLimit) m.PublicId, m.PostedAtUtc, m.FallbackText, m.BlocksJson, p.PublicId AS ReplyTo,
              CAST(CASE WHEN m.OnlyForUserRef IS NULL THEN 0 ELSE 1 END AS BIT) AS OnlyYou, CAST(CASE WHEN m.UpdatedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Edited
            FROM slacksim.Message m LEFT JOIN slacksim.Message p ON p.ChannelRef = m.ChannelRef AND p.MessageTs = m.ThreadTs
            WHERE m.ChannelRef = @ChannelRef AND (m.OnlyForUserRef IS NULL OR m.OnlyForUserRef = @viewer OR @seeAll = 1)
            ORDER BY m.MessageKey DESC
            """, new { MessageLimit, chosen.ChannelRef, viewer, seeAll }, cancellationToken: ct))).ToList();
        var faults = await c.QueryAsync<(string FaultCode, int? Remaining)>(new CommandDefinition("SELECT FaultCode, Remaining FROM slacksim.Fault ORDER BY FaultCode", cancellationToken: ct));
        return (
            channels.Select(h => new SlackChannelData(h.ChannelName, h.HasApp, h.IsArchived, h.Messages)).ToList(),
            chosen?.ChannelName,
            messages.Select(m => new SlackMessageData(m.PublicId, m.PostedAtUtc, m.FallbackText, m.BlocksJson, m.ReplyTo, m.OnlyYou, m.Edited)).ToList(),
            faults.Select(f => new SlackFaultData(f.FaultCode, f.Remaining)).ToList());
    }

    public async Task<string?> MemberAsync(Guid userId, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteScalarAsync<string?>(new CommandDefinition("SELECT SlackUserRef FROM slacksim.Member WHERE AppUserPublicId = @userId", new { userId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<SlackMemberData>> MembersAsync(CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return (await c.QueryAsync<(Guid UserId, string Name)>(new CommandDefinition(
            "SELECT AppUserPublicId, DisplayName FROM slacksim.Member ORDER BY DisplayName", cancellationToken: ct))).Select(m => new SlackMemberData(m.UserId, m.Name)).ToList();
    }

    public async Task<bool> IssueCodeAsync(Guid userId, byte[] codeHash, DateTime expiresAtUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT slacksim.AuthCode(CodeHash, SlackUserRef, ExpiresAtUtc) SELECT @codeHash, SlackUserRef, @expiresAtUtc FROM slacksim.Member WHERE AppUserPublicId = @userId
            """, new { userId, codeHash, expiresAtUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<SlackSimMessage?> MessageAsync(Guid messageId, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SlackSimMessage>(new CommandDefinition("""
            SELECT m.ChannelRef, h.ChannelName, m.MessageTs, m.BlocksJson FROM slacksim.Message m JOIN slacksim.Channel h ON h.ChannelRef = m.ChannelRef WHERE m.PublicId = @messageId
            """, new { messageId }, cancellationToken: ct));
    }

    public async Task<string?> TakeInboundFaultAsync(CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteScalarAsync<string?>(new CommandDefinition("""
            DECLARE @taken TABLE(FaultCode NVARCHAR(20));
            UPDATE TOP (1) slacksim.Fault SET Remaining = Remaining - 1 OUTPUT inserted.FaultCode INTO @taken
              WHERE (Remaining IS NULL OR Remaining > 0) AND FaultCode IN(N'BAD_SIGNATURE', N'OLD_TIMESTAMP', N'DUPLICATE_DELIVERY');
            DELETE slacksim.Fault WHERE Remaining <= 0;
            SELECT TOP (1) FaultCode FROM @taken;
            """, cancellationToken: ct));
    }

    public async Task SetFaultAsync(string code, int? remaining, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            DELETE slacksim.Fault WHERE FaultCode = @code;
            INSERT slacksim.Fault(FaultCode, Remaining, SetAtUtc) VALUES(@code, @remaining, @nowUtc);
            """, new { code, remaining, nowUtc }, cancellationToken: ct));
    }

    public async Task ClearFaultsAsync(string? code, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("DELETE slacksim.Fault WHERE @code IS NULL OR FaultCode = @code", new { code }, cancellationToken: ct));
    }
}
