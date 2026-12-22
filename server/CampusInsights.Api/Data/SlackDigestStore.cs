using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public interface ISlackDigestStore
{
    /// <summary>
    /// Sends each linked person one summary of what was held for it (collaboration SL3, MYW-07): counts by kind, at most once a day. Returns how many summaries were queued.
    /// </summary>
    Task<int> QueueAsync(SlackOptions options, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSlackDigestStore(IDbConnectionFactory connections) : ISlackDigestStore
{
    private sealed class HeldRow
    {
        public long UserKey { get; set; }
        public string UserRef { get; set; } = "";
        public long DeliveryKey { get; set; }
        public string EventCode { get; set; } = "";
    }

    public async Task<int> QueueAsync(SlackOptions options, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var day = nowUtc.ToString("yyyyMMdd", System.Globalization.CultureInfo.InvariantCulture);
        var held = (await c.QueryAsync<HeldRow>(new CommandDefinition("""
            SELECT d.AppUserKey AS UserKey, k.SlackUserRef AS UserRef, d.DeliveryKey, e.EventCode
            FROM comm.Delivery d JOIN comm.Event e ON e.EventKey = d.EventKey
            JOIN comm.SlackUserLink k ON k.AppUserKey = d.AppUserKey AND k.StatusCode = N'ACTIVE'
            JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey AND u.UserStatusCode = N'ACTIVE'
            WHERE d.ChannelCode = N'SLACK' AND d.OutcomeCode = N'QUEUED_DIGEST' AND d.CreatedAtUtc <= @nowUtc
              AND NOT EXISTS(SELECT 1 FROM comm.SlackOutbox o WHERE o.DedupText = N'DIGEST:' + k.SlackUserRef + N':' + @day)
              AND NOT EXISTS(SELECT 1 FROM comm.Switch s WHERE s.ScopeCode = N'CHANNEL' AND s.TargetCode = N'SLACK')
            """, new { nowUtc, day }, cancellationToken: ct))).ToList();

        var sent = 0;
        foreach (var person in held.GroupBy(h => h.UserRef, StringComparer.Ordinal))
        {
            var kinds = person.GroupBy(h => h.EventCode, StringComparer.Ordinal)
                .Select(g => (Label: CommCatalog.Find(g.Key)?.Label ?? g.Key, Count: g.Count())).ToList();
            var card = SlackRules.Digest(kinds, options.AppBaseUrl, nowUtc);
            var keys = person.Select(h => h.DeliveryKey).ToArray();
            await using var t = await c.BeginTransactionAsync(ct);
            var added = await c.ExecuteAsync(new CommandDefinition("""
                INSERT comm.SlackOutbox(SlackInstallationKey, CardKindCode, DedupText, FallbackText, BlocksJson, TemplateVersion, DirectUserRef, NextAttemptAtUtc, CreatedAtUtc)
                SELECT TOP(1) SlackInstallationKey, @kind, @dedup, @FallbackText, @BlocksJson, @version, @userRef, @nowUtc, @nowUtc
                FROM comm.SlackInstallation
                WHERE NOT EXISTS(SELECT 1 FROM comm.SlackOutbox WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup)
                ORDER BY SlackInstallationKey
                """, new { kind = SlackCardKinds.Digest, dedup = $"DIGEST:{person.Key}:{day}", card.FallbackText, card.BlocksJson, version = SlackRules.TemplateVersion, userRef = person.Key, nowUtc },
                t, cancellationToken: ct));
            if (added == 0) continue;
            foreach (var chunk in keys.Chunk(500))
                await c.ExecuteAsync(new CommandDefinition("UPDATE comm.Delivery SET OutcomeCode = N'SENT' WHERE DeliveryKey IN @chunk", new { chunk }, t, cancellationToken: ct));
            await t.CommitAsync(ct);
            sent++;
        }
        return sent;
    }
}
