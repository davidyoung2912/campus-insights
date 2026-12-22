using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A change-feed row. The key stays inside the server; a client only ever holds it wrapped in a cursor.</summary>
public sealed class CommChange
{
    public long Key { get; set; }
    public Guid UserId { get; set; }
    public string Kind { get; set; } = "";
    public Guid? SubjectId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public interface ICommChangeStore
{
    Task<long> HeadAsync(CancellationToken ct);
    Task<IReadOnlyList<CommChange>> AfterAsync(long afterKey, int limit, CancellationToken ct);
    Task<IReadOnlyList<CommChange>> ForUserAsync(long userKey, long afterKey, int limit, CancellationToken ct);
}

/// <summary>
/// Reads `comm.ChangeFeed`. Writers insert inside their own transactions, so a lower key can commit after a higher one. READCOMMITTEDLOCK makes a read wait for
/// an uncommitted row instead of stepping over it, so a cursor cannot move past a change it never saw (LIV-03).
/// </summary>
public sealed class DapperCommChangeStore(IDbConnectionFactory db) : ICommChangeStore
{
    private const string Columns = "f.ChangeFeedKey AS [Key], u.PublicId AS UserId, f.KindCode AS Kind, f.SubjectPublicId AS SubjectId, f.CreatedAtUtc";

    public async Task<long> HeadAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<long>(new CommandDefinition("SELECT COALESCE(MAX(ChangeFeedKey), 0) FROM comm.ChangeFeed WITH (READCOMMITTEDLOCK)", cancellationToken: ct));
    }

    public async Task<IReadOnlyList<CommChange>> AfterAsync(long afterKey, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CommChange>(new CommandDefinition($"""
            SELECT TOP (@limit) {Columns}
            FROM comm.ChangeFeed f WITH (READCOMMITTEDLOCK) JOIN app.AppUser u ON u.AppUserKey = f.AppUserKey
            WHERE f.ChangeFeedKey > @afterKey ORDER BY f.ChangeFeedKey
            """, new { afterKey, limit }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<CommChange>> ForUserAsync(long userKey, long afterKey, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<CommChange>(new CommandDefinition($"""
            SELECT TOP (@limit) {Columns}
            FROM comm.ChangeFeed f WITH (READCOMMITTEDLOCK) JOIN app.AppUser u ON u.AppUserKey = f.AppUserKey
            WHERE f.AppUserKey = @userKey AND f.ChangeFeedKey > @afterKey ORDER BY f.ChangeFeedKey
            """, new { userKey, afterKey, limit }, cancellationToken: ct))).ToList();
    }
}
