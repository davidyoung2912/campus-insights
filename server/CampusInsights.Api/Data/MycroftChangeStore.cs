using CampusInsights.Api.Mycroft.Live;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>One row of the change feed. <c>Key</c> is the feed's own sequence (internal; clients only ever see it wrapped in a <see cref="ChangeCursor"/>); the person and the finding are public ids.</summary>
public sealed class ChangeRow
{
    public long Key { get; set; }
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public Guid? FindingId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

/// <summary>Reads <c>mycroft.ChangeFeed</c> (plan 5.4): the hint worker reads every person's new rows to push; a person's own cursor read returns only their rows.</summary>
public interface IMycroftChangeStore
{
    /// <summary>The newest sequence in the whole feed (0 when empty): where a cursor taken "from now" starts.</summary>
    Task<long> HeadAsync(CancellationToken ct);
    Task<IReadOnlyList<ChangeRow>> AfterAsync(long afterKey, int limit, CancellationToken ct);
    Task<IReadOnlyList<ChangeRow>> ForUserAsync(long userKey, long afterKey, int limit, CancellationToken ct);
}

public sealed class DapperMycroftChangeStore(IDbConnectionFactory db) : IMycroftChangeStore
{
    public async Task<long> HeadAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COALESCE(MAX(ChangeFeedKey), 0) FROM mycroft.ChangeFeed", cancellationToken: ct));
    }

    public async Task<IReadOnlyList<ChangeRow>> AfterAsync(long afterKey, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ChangeRow>(new CommandDefinition("""
            SELECT TOP (@limit) f.ChangeFeedKey AS [Key], u.PublicId AS UserId, f.KindCode AS Kind, f.EntityPublicId AS FindingId, f.CreatedAtUtc
            FROM mycroft.ChangeFeed f JOIN app.AppUser u ON u.AppUserKey = f.AppUserKey
            WHERE f.ChangeFeedKey > @afterKey ORDER BY f.ChangeFeedKey
            """, new { afterKey, limit }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<ChangeRow>> ForUserAsync(long userKey, long afterKey, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ChangeRow>(new CommandDefinition("""
            SELECT TOP (@limit) f.ChangeFeedKey AS [Key], u.PublicId AS UserId, f.KindCode AS Kind, f.EntityPublicId AS FindingId, f.CreatedAtUtc
            FROM mycroft.ChangeFeed f JOIN app.AppUser u ON u.AppUserKey = f.AppUserKey
            WHERE f.AppUserKey = @userKey AND f.ChangeFeedKey > @afterKey ORDER BY f.ChangeFeedKey
            """, new { userKey, afterKey, limit }, cancellationToken: ct))).ToList();
    }
}
