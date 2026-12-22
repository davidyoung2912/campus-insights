using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Slack;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>An outbox row that is due. Keys stay inside the data layer and the delivery step.</summary>
public sealed class SlackDue
{
    public long Key { get; set; }
    public long InstallationKey { get; set; }
    public Guid OutboxId { get; set; }
    public string ChannelRef { get; set; } = "";
    public string FallbackText { get; set; } = "";
    public string BlocksJson { get; set; } = "";
    public string CardKindCode { get; set; } = "";
    public Guid? SubjectId { get; set; }
    public int AttemptCount { get; set; }
    /// <summary>POST, REPLY or UPDATE.</summary>
    public string MethodCode { get; set; } = "POST";
    public string? ThreadTs { get; set; }
    public string? TargetTs { get; set; }
    public string? StateText { get; set; }
    /// <summary>Set for a direct message; <see cref="ChannelRef"/> is then empty until it is opened.</summary>
    public string? DirectUserRef { get; set; }

    public SlackPost ToPost() => new(ChannelRef, OutboxId.ToString("D"), FallbackText, BlocksJson, ThreadTs);
}

public interface ISlackOutboxStore
{
    /// <summary>Rows to try now, oldest first, one per channel so a channel is never burst.</summary>
    Task<IReadOnlyList<SlackDue>> DueAsync(DateTime nowUtc, int max, CancellationToken ct);
    Task RecordAsync(SlackDue row, SlackNext next, string? messageTs, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSlackOutboxStore(IDbConnectionFactory connections) : ISlackOutboxStore
{
    public async Task<IReadOnlyList<SlackDue>> DueAsync(DateTime nowUtc, int max, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return (await c.QueryAsync<SlackDue>(new CommandDefinition("""
            SELECT TOP(@max) d.[Key], d.InstallationKey, d.OutboxId, d.ChannelRef, d.FallbackText, d.BlocksJson, d.CardKindCode, d.SubjectId, d.AttemptCount, d.MethodCode, d.ThreadTs, d.TargetTs, d.StateText, d.DirectUserRef
            FROM(SELECT o.SlackOutboxKey AS [Key], o.SlackInstallationKey AS InstallationKey, o.PublicId AS OutboxId, COALESCE(b.ChannelRef, N'') AS ChannelRef, o.DirectUserRef, o.FallbackText, o.BlocksJson, o.CardKindCode,
                   o.SubjectPublicId AS SubjectId, o.AttemptCount, o.MethodCode, o.ThreadTs, o.TargetTs, o.StateText, ROW_NUMBER() OVER(PARTITION BY o.SlackChannelBindingKey, o.DirectUserRef ORDER BY o.SlackOutboxKey) AS Turn
                 FROM comm.SlackOutbox o LEFT JOIN comm.SlackChannelBinding b ON b.SlackChannelBindingKey = o.SlackChannelBindingKey
                 WHERE o.StatusCode = N'PENDING' AND o.NextAttemptAtUtc <= @nowUtc AND (b.AllowExternal IS NULL OR b.AllowExternal = 0 OR b.ExpiresAtUtc > @nowUtc) AND (b.StatusCode = N'ACTIVE' OR (o.SlackChannelBindingKey IS NULL AND EXISTS(
                       SELECT 1 FROM comm.SlackUserLink k WHERE k.SlackUserRef = o.DirectUserRef AND k.StatusCode = N'ACTIVE')))
                   AND NOT EXISTS(SELECT 1 FROM comm.Switch s WHERE s.ScopeCode = N'CHANNEL' AND s.TargetCode = N'SLACK')) d
            WHERE d.Turn = 1 ORDER BY d.[Key]
            """, new { nowUtc, max }, cancellationToken: ct))).ToList();
    }

    public async Task RecordAsync(SlackDue row, SlackNext next, string? messageTs, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        await using var t = await c.BeginTransactionAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE comm.SlackOutbox SET StatusCode = @StatusCode, AttemptCount = @AttemptCount, NextAttemptAtUtc = COALESCE(@NextAttemptAtUtc, NextAttemptAtUtc), LastErrorCode = @ErrorCode,
              MessageTs = @messageTs, SentAtUtc = CASE WHEN @StatusCode = N'SENT' THEN @nowUtc END
            WHERE SlackOutboxKey = @Key AND StatusCode = N'PENDING'
            """, new { next.StatusCode, next.AttemptCount, next.NextAttemptAtUtc, next.ErrorCode, messageTs, nowUtc, row.Key }, t, cancellationToken: ct));
        // Only a card is remembered; a reply or a rewrite belongs to the card it answers.
        if (next.StatusCode == SlackStatuses.Sent && messageTs is not null && row.MethodCode == "POST"
            && row.CardKindCode is not (SlackCardKinds.Direct or SlackCardKinds.Digest or SlackCardKinds.Share or SlackCardKinds.Connect))
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT comm.SlackMessageReference(SlackInstallationKey, ChannelRef, MessageTs, SubjectTypeCode, SubjectPublicId, PurposeCode, StateText, CreatedAtUtc)
                SELECT @InstallationKey, @ChannelRef, @messageTs, @subjectType, @SubjectId, @CardKindCode, @StateText, @nowUtc
                WHERE NOT EXISTS(SELECT 1 FROM comm.SlackMessageReference WHERE SlackInstallationKey = @InstallationKey AND ChannelRef = @ChannelRef AND MessageTs = @messageTs)
                """, new { row.InstallationKey, row.ChannelRef, messageTs, subjectType = SlackRules.CategoryOf(row.CardKindCode), row.SubjectId, row.CardKindCode, row.StateText, nowUtc }, t, cancellationToken: ct));
        if (next.Revoked)
            await c.ExecuteAsync(new CommandDefinition(
                "UPDATE comm.SlackInstallation SET StatusCode = N'REVOKED', RevokedAtUtc = @nowUtc WHERE SlackInstallationKey = @InstallationKey AND StatusCode = N'INSTALLED'",
                new { row.InstallationKey, nowUtc }, t, cancellationToken: ct));
        await t.CommitAsync(ct);
    }
}
