using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class SlackInboxItem
{
    public long Key { get; set; }
    public string KindCode { get; set; } = "";
    public string PayloadJson { get; set; } = "";
    public int AttemptCount { get; set; }
}

/// <summary>The card a press came from, as this side remembers it.</summary>
public sealed record SlackPressedCard(string ChannelName, bool AllowActions, string Stage);

/// <summary>What a press did, kept once per received press.</summary>
public sealed record SlackReceiptRow(long InboxKey, SlackPress Press, long? UserKey, string ResultCode);

/// <summary>Received callbacks and what became of them. Internal keys stay in the data layer and the handler.</summary>
public interface ISlackInboundStore
{
    /// <summary>False when it was already here (SLK-032).</summary>
    Task<bool> AddAsync(string kind, string dedup, string payloadJson, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<SlackInboxItem>> PendingAsync(int max, CancellationToken ct);
    Task DoneAsync(long inboxKey, SlackReceiptRow? receipt, DateTime nowUtc, CancellationToken ct);
    Task FailAsync(long inboxKey, string error, bool giveUp, DateTime nowUtc, CancellationToken ct);
    /// <summary>Null unless this workspace's message is a card Campus One posted about this record.</summary>
    Task<SlackPressedCard?> CardAsync(SlackPress press, CancellationToken ct);
    /// <summary>The person actively linked to a member, or null.</summary>
    Task<long?> LinkedUserAsync(string workspaceRef, string userRef, CancellationToken ct);
    /// <summary>The app was removed or its token revoked (SLK-005).</summary>
    Task RevokeAsync(string workspaceRef, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSlackInboundStore(IDbConnectionFactory connections) : ISlackInboundStore
{
    public async Task<bool> AddAsync(string kind, string dedup, string payloadJson, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT comm.SlackInbox(KindCode, DedupText, PayloadJson, ReceivedAtUtc)
            SELECT @kind, @dedup, @payloadJson, @nowUtc WHERE NOT EXISTS(SELECT 1 FROM comm.SlackInbox WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup)
            """, new { kind, dedup, payloadJson, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<SlackInboxItem>> PendingAsync(int max, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return (await c.QueryAsync<SlackInboxItem>(new CommandDefinition(
            "SELECT TOP(@max) SlackInboxKey AS [Key], KindCode, PayloadJson, AttemptCount FROM comm.SlackInbox WHERE StatusCode = N'PENDING' ORDER BY SlackInboxKey",
            new { max }, cancellationToken: ct))).ToList();
    }

    public async Task DoneAsync(long inboxKey, SlackReceiptRow? receipt, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE comm.SlackInbox SET StatusCode = N'DONE', AttemptCount = AttemptCount + 1, ProcessedAtUtc = @nowUtc WHERE SlackInboxKey = @inboxKey",
            new { inboxKey, nowUtc }, t, cancellationToken: ct));
        if (receipt is { Press: var press })
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT comm.SlackInteractionReceipt(SlackInboxKey, SlackUserRef, ChannelRef, MessageTs, ActionCode, AppUserKey, SubjectPublicId, ResultCode, CompletedAtUtc)
                SELECT @InboxKey, @UserRef, @ChannelRef, @MessageTs, @ActionId, @UserKey, @SubjectId, @ResultCode, @nowUtc
                WHERE NOT EXISTS(SELECT 1 FROM comm.SlackInteractionReceipt WHERE SlackInboxKey = @InboxKey)
                """, new { receipt.InboxKey, press.UserRef, press.ChannelRef, press.MessageTs, press.ActionId, receipt.UserKey, press.SubjectId, receipt.ResultCode, nowUtc }, t, cancellationToken: ct));
        await t.CommitAsync(ct);
    }

    public async Task FailAsync(long inboxKey, string error, bool giveUp, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE comm.SlackInbox SET StatusCode = CASE WHEN @giveUp = 1 THEN N'FAILED' ELSE N'PENDING' END, AttemptCount = AttemptCount + 1, LastErrorCode = @error,
              ProcessedAtUtc = CASE WHEN @giveUp = 1 THEN @nowUtc END
            WHERE SlackInboxKey = @inboxKey
            """, new { inboxKey, error, giveUp, nowUtc }, cancellationToken: ct));
    }

    public async Task<SlackPressedCard?> CardAsync(SlackPress press, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<(string ChannelName, bool AllowActions, string SubjectType)?>(new CommandDefinition("""
            SELECT b.ChannelName, b.AllowActions, r.SubjectTypeCode AS SubjectType
            FROM comm.SlackMessageReference r
            JOIN comm.SlackInstallation i ON i.SlackInstallationKey = r.SlackInstallationKey AND i.WorkspaceRef = @WorkspaceRef AND i.StatusCode = N'INSTALLED'
            JOIN comm.SlackChannelBinding b ON b.SlackInstallationKey = r.SlackInstallationKey AND b.ChannelRef = r.ChannelRef AND b.StatusCode = N'ACTIVE'
            WHERE r.ChannelRef = @ChannelRef AND r.MessageTs = @MessageTs AND r.SubjectPublicId = @SubjectId
            """, press, cancellationToken: ct));
        if (row is not { } found) return null;
        var subject = await SlackStateSql.ReadAsync(c, null, found.SubjectType, press.SubjectId, ct);
        return new SlackPressedCard(found.ChannelName, found.AllowActions, subject?.Stage(found.SubjectType) ?? SlackStates.Closed);
    }

    public async Task<long?> LinkedUserAsync(string workspaceRef, string userRef, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.ExecuteScalarAsync<long?>(new CommandDefinition("""
            SELECT l.AppUserKey FROM comm.SlackUserLink l JOIN comm.SlackInstallation i ON i.SlackInstallationKey = l.SlackInstallationKey
            WHERE i.WorkspaceRef = @workspaceRef AND l.SlackUserRef = @userRef AND l.StatusCode = N'ACTIVE'
            """, new { workspaceRef, userRef }, cancellationToken: ct));
    }

    public async Task RevokeAsync(string workspaceRef, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE comm.SlackInstallation SET StatusCode = N'REVOKED', RevokedAtUtc = @nowUtc WHERE WorkspaceRef = @workspaceRef AND StatusCode = N'INSTALLED'",
            new { workspaceRef, nowUtc }, cancellationToken: ct));
    }
}
