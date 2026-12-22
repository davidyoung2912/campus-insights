using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A channel with its public id and name, for offering as a target.</summary>
public sealed record SlackTarget(Guid Id, string Name, SlackBinding Binding);

/// <summary>Where a record is. Keys stay inside the data layer and the service.</summary>
public sealed record SlackPlace(long RegionKey, string PropertyCode, string PropertyName);

public interface ISlackShareStore
{
    Task<IReadOnlyList<SlackTarget>> ChannelsAsync(CancellationToken ct);
    Task<SlackPlace?> PlaceAsync(long propertyKey, CancellationToken ct);
    /// <summary>Queues the card once for this request id. False when there is no installation.</summary>
    Task<bool> QueueAsync(long bindingKey, string subjectType, Guid subjectId, Guid requestId, SlackCard card, long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>The cards and shares about a record, newest first, in the named channels only.</summary>
    Task<IReadOnlyList<SlackReferenceData>> ReferencesAsync(Guid subjectId, IReadOnlyCollection<string> channels, CancellationToken ct);
}

public sealed class DapperSlackShareStore(IDbConnectionFactory connections) : ISlackShareStore
{
    private sealed class ChannelRow
    {
        public Guid PublicId { get; set; }
        public string ChannelName { get; set; } = "";
        public long Key { get; set; }
        public string PurposeCode { get; set; } = "";
        public long? RegionKey { get; set; }
        public long? PropertyKey { get; set; }
        public DateTime? ExpiresAtUtc { get; set; }
        public string StatusCode { get; set; } = "";
    }

    public async Task<IReadOnlyList<SlackTarget>> ChannelsAsync(CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var rows = await c.QueryAsync<ChannelRow>(new CommandDefinition("""
            SELECT b.PublicId, b.ChannelName, b.SlackChannelBindingKey AS [Key], b.PurposeCode, b.RegionKey, b.PropertyKey, b.ExpiresAtUtc, b.StatusCode
            FROM comm.SlackChannelBinding b JOIN comm.SlackInstallation i ON i.SlackInstallationKey = b.SlackInstallationKey AND i.StatusCode = N'INSTALLED'
            WHERE b.AllowExternal = 0
            ORDER BY b.ChannelName
            """, cancellationToken: ct));
        return rows.Select(r => new SlackTarget(r.PublicId, r.ChannelName,
            new SlackBinding(r.Key, r.PurposeCode, r.RegionKey, r.PropertyKey, new HashSet<string>(), null, r.ExpiresAtUtc, r.StatusCode == "ACTIVE"))).ToList();
    }

    public async Task<SlackPlace?> PlaceAsync(long propertyKey, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SlackPlace>(new CommandDefinition(
            "SELECT RegionKey, PropertyCode, PropertyName FROM dw.DimProperty WHERE PropertyKey = @propertyKey", new { propertyKey }, cancellationToken: ct));
    }

    public async Task<bool> QueueAsync(long bindingKey, string subjectType, Guid subjectId, Guid requestId, SlackCard card, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await connections.OpenAsync(ct);
        var dedup = $"SHARE:{userKey}:{requestId:N}";
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT comm.SlackOutbox(SlackInstallationKey, SlackChannelBindingKey, CardKindCode, SubjectPublicId, DedupText, FallbackText, BlocksJson, TemplateVersion,
              SharedByUserKey, SharedSubjectType, NextAttemptAtUtc, CreatedAtUtc)
            SELECT b.SlackInstallationKey, b.SlackChannelBindingKey, @kind, @subjectId, @dedup, @FallbackText, @BlocksJson, @version, @userKey, @subjectType, @nowUtc, @nowUtc
            FROM comm.SlackChannelBinding b
            WHERE b.SlackChannelBindingKey = @bindingKey AND NOT EXISTS(SELECT 1 FROM comm.SlackOutbox WITH (UPDLOCK, HOLDLOCK) WHERE DedupText = @dedup)
            """, new { bindingKey, kind = SlackCardKinds.Share, subjectId, dedup, card.FallbackText, card.BlocksJson, version = SlackRules.TemplateVersion, userKey, subjectType, nowUtc },
            cancellationToken: ct));
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM comm.SlackOutbox WHERE DedupText = @dedup", new { dedup }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<SlackReferenceData>> ReferencesAsync(Guid subjectId, IReadOnlyCollection<string> channels, CancellationToken ct)
    {
        if (channels.Count == 0) return [];
        await using var c = await connections.OpenAsync(ct);
        var rows = await c.QueryAsync<(string Channel, bool Shared, string? SharedBy, string Status, DateTime At)>(new CommandDefinition("""
            SELECT TOP(20) b.ChannelName AS Channel, CAST(CASE WHEN o.SharedByUserKey IS NULL THEN 0 ELSE 1 END AS BIT) AS Shared, u.DisplayName AS SharedBy,
              o.StatusCode AS Status, COALESCE(o.SentAtUtc, o.CreatedAtUtc) AS At
            FROM comm.SlackOutbox o
            JOIN comm.SlackChannelBinding b ON b.SlackChannelBindingKey = o.SlackChannelBindingKey
            LEFT JOIN app.AppUser u ON u.AppUserKey = o.SharedByUserKey
            WHERE o.SubjectPublicId = @subjectId AND o.MethodCode = N'POST' AND b.ChannelName IN @channels
            ORDER BY o.SlackOutboxKey DESC
            """, new { subjectId, channels }, cancellationToken: ct));
        return rows.Select(r => new SlackReferenceData(r.Channel, r.Shared, r.SharedBy, r.Status, DateTime.SpecifyKind(r.At, DateTimeKind.Utc))).ToList();
    }
}
