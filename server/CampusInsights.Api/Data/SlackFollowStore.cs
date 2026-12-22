using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public interface ISlackFollowStore
{
    /// <summary>
    /// Compares every card with its record and, where it moved on, queues a thread reply and a rewrite of the card (SLK-023). It catches a change from any screen
    /// without each writer knowing about Slack. Returns how many cards were told.
    /// </summary>
    Task<int> FollowAsync(SlackOptions options, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSlackFollowStore(IDbConnectionFactory connections) : ISlackFollowStore
{
    /// <summary>Untuned: the most changed cards one pass tells.</summary>
    public const int Limit = 20;

    private sealed class CardRow
    {
        public long ReferenceKey { get; set; }
        public long InstallationKey { get; set; }
        public long BindingKey { get; set; }
        public long EventKey { get; set; }
        public bool AllowActions { get; set; }
        public string MessageTs { get; set; } = "";
        public string CardKindCode { get; set; } = "";
        public Guid SubjectId { get; set; }
        public string? StateText { get; set; }
        public int UpdateCount { get; set; }
        public string? PropertyCode { get; set; }
        public string? PropertyName { get; set; }
        public string? SeverityCode { get; set; }
        public string StatusCode { get; set; } = "";
        public long OwnerMark { get; set; }
        public bool Acknowledged { get; set; }
    }

    public async Task<int> FollowAsync(SlackOptions options, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        // The same facts as SlackStateSql, for every card at once.
        var cards = await c.QueryAsync<CardRow>(new CommandDefinition("""
            SELECT r.SlackMessageReferenceKey AS ReferenceKey, r.SlackInstallationKey AS InstallationKey, o.SlackChannelBindingKey AS BindingKey, o.EventKey, b.AllowActions,
              r.MessageTs, o.CardKindCode, r.SubjectPublicId AS SubjectId, r.StateText, r.UpdateCount, p.PropertyCode, p.PropertyName, s.SeverityCode, s.StatusCode, s.OwnerMark, s.Acknowledged
            FROM comm.SlackMessageReference r
            JOIN comm.SlackChannelBinding b ON b.SlackInstallationKey = r.SlackInstallationKey AND b.ChannelRef = r.ChannelRef AND b.StatusCode = N'ACTIVE'
            JOIN comm.SlackOutbox o ON o.SlackChannelBindingKey = b.SlackChannelBindingKey AND o.MessageTs = r.MessageTs AND o.MethodCode = N'POST'
            CROSS APPLY(
              SELECT e.PropertyKey, e.SeverityCode, e.StatusCode, COALESCE(a.ExceptionAssignmentKey, 0) AS OwnerMark,
                CAST(CASE WHEN a.AcknowledgedAtUtc IS NULL THEN 0 ELSE 1 END AS BIT) AS Acknowledged
              FROM app.Exception e LEFT JOIN app.ExceptionAssignment a ON a.ExceptionKey = e.ExceptionKey AND a.EndedAtUtc IS NULL
              WHERE r.SubjectTypeCode = N'EXCEPTION' AND e.PublicId = r.SubjectPublicId
              UNION ALL
              SELECT f.PropertyKey, f.SeverityCode, f.StateCode, CAST(0 AS BIGINT),
                CAST(CASE WHEN EXISTS(SELECT 1 FROM mycroft.FindingInteraction i WHERE i.FindingKey = f.FindingKey AND i.InteractionCode = N'ACKNOWLEDGED') THEN 1 ELSE 0 END AS BIT)
              FROM mycroft.Finding f WHERE r.SubjectTypeCode = N'FINDING' AND f.PublicId = r.SubjectPublicId) s
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            """, cancellationToken: ct));

        var told = 0;
        foreach (var card in cards)
        {
            var category = SlackRules.CategoryOf(card.CardKindCode);
            var stage = new SlackSubject { StatusCode = card.StatusCode, Acknowledged = card.Acknowledged }.Stage(category);
            var state = SlackStates.Text(stage, card.OwnerMark);
            if (state == card.StateText) continue;
            var reply = SlackStates.Reply(card.StateText, state);

            await using var t = await c.BeginTransactionAsync(ct);
            // Claim the change first, so it is told once.
            if (await c.ExecuteAsync(new CommandDefinition(
                    "UPDATE comm.SlackMessageReference SET StateText = @state, UpdateCount = UpdateCount + 1 WHERE SlackMessageReferenceKey = @ReferenceKey AND UpdateCount = @UpdateCount",
                    new { state, card.ReferenceKey, card.UpdateCount }, t, cancellationToken: ct)) == 0)
                continue;
            if (reply is not null)
            {
                var composed = SlackRules.Compose(new SlackCardFacts(card.CardKindCode, card.PropertyCode, card.PropertyName, card.SeverityCode, card.SubjectId, nowUtc),
                    options.AppBaseUrl, card.AllowActions, stage);
                var blocks = System.Text.Json.JsonSerializer.Serialize(new object[] { new { type = "section", text = new { type = "mrkdwn", text = reply } } });
                const string insert = """
                    INSERT comm.SlackOutbox(SlackInstallationKey, SlackChannelBindingKey, EventKey, CardKindCode, SubjectPublicId, DedupText, FallbackText, BlocksJson, TemplateVersion,
                      MethodCode, ThreadTs, TargetTs, NextAttemptAtUtc, CreatedAtUtc)
                    VALUES(@InstallationKey, @BindingKey, @EventKey, @CardKindCode, @SubjectId, @dedup, @text, @blocks, @version, @method, @threadTs, @targetTs, @nowUtc, @nowUtc)
                    """;
                var turn = card.UpdateCount + 1;
                await c.ExecuteAsync(new CommandDefinition(insert, new
                {
                    card.InstallationKey, card.BindingKey, card.EventKey, card.CardKindCode, card.SubjectId, dedup = $"REPLY:{card.ReferenceKey}:{turn}", text = reply, blocks,
                    version = SlackRules.TemplateVersion, method = "REPLY", threadTs = (string?)card.MessageTs, targetTs = (string?)null, nowUtc,
                }, t, cancellationToken: ct));
                await c.ExecuteAsync(new CommandDefinition(insert, new
                {
                    card.InstallationKey, card.BindingKey, card.EventKey, card.CardKindCode, card.SubjectId, dedup = $"UPDATE:{card.ReferenceKey}:{turn}", text = composed.FallbackText, blocks = composed.BlocksJson,
                    version = SlackRules.TemplateVersion, method = "UPDATE", threadTs = (string?)null, targetTs = (string?)card.MessageTs, nowUtc,
                }, t, cancellationToken: ct));
            }
            await t.CommitAsync(ct);
            if (reply is not null && ++told >= Limit) break;
        }
        return told;
    }
}
