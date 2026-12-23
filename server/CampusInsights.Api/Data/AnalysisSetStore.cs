using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>One property of a person's saved set, as their scope now shows it.</summary>
public sealed record AnalysisSetRow(Guid SetId, string Name, Guid PropertyId, string PropertyName);

public interface IAnalysisSetStore
{
    /// <summary>The person's own sets, holding only the properties they may see now.</summary>
    Task<IReadOnlyList<AnalysisSetRow>> ListAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>How many sets the person has, and whether one already has the name.</summary>
    Task<(int Count, bool NameTaken)> CountAsync(long userKey, string name, CancellationToken ct);
    /// <summary>Saves a set, or returns nothing and saves nothing where any property is outside the person's scope.</summary>
    Task<Guid?> AddAsync(long userKey, string name, IReadOnlyList<Guid> propertyIds, DateTime nowUtc, CancellationToken ct);
    /// <summary>False where the person has no such set.</summary>
    Task<bool> DeleteAsync(long userKey, Guid setId, CancellationToken ct);
}

public sealed class DapperAnalysisSetStore(IDbConnectionFactory db) : IAnalysisSetStore
{
    public async Task<IReadOnlyList<AnalysisSetRow>> ListAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AnalysisSetRow>(new CommandDefinition("""
            SELECT s.PublicId AS SetId, s.SetName AS Name, p.PublicId AS PropertyId, p.PropertyName
            FROM app.AnalysisSet s
            JOIN app.AnalysisSetProperty m ON m.AnalysisSetKey = s.AnalysisSetKey
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) a ON a.PropertyKey = m.PropertyKey
            JOIN dw.DimProperty p ON p.PropertyKey = m.PropertyKey AND p.IsActive = 1
            WHERE s.OwnerUserKey = @userKey
            ORDER BY s.SetName, p.PropertyName
            """, new { userKey, nowUtc }, cancellationToken: ct))).ToList();
    }

    public async Task<(int Count, bool NameTaken)> CountAsync(long userKey, string name, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<(int, bool)>(new CommandDefinition("""
            SELECT COUNT(*), CAST(ISNULL(MAX(CASE WHEN SetName = @name THEN 1 ELSE 0 END), 0) AS BIT) FROM app.AnalysisSet WHERE OwnerUserKey = @userKey
            """, new { userKey, name }, cancellationToken: ct));
    }

    public async Task<Guid?> AddAsync(long userKey, string name, IReadOnlyList<Guid> propertyIds, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var id = Guid.NewGuid();
        var key = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO app.AnalysisSet(PublicId, OwnerUserKey, SetName, CreatedAtUtc) VALUES(@id, @userKey, @name, @nowUtc);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);
            """, new { id, userKey, name, nowUtc }, tx, cancellationToken: ct));
        var added = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.AnalysisSetProperty(AnalysisSetKey, PropertyKey)
            SELECT @key, p.PropertyKey
            FROM dw.DimProperty p
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) a ON a.PropertyKey = p.PropertyKey
            WHERE p.IsActive = 1 AND p.PublicId IN @propertyIds
            """, new { key, userKey, nowUtc, propertyIds }, tx, cancellationToken: ct));
        if (added != propertyIds.Count) return null;
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<bool> DeleteAsync(long userKey, Guid setId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.AnalysisSet WHERE PublicId = @setId AND OwnerUserKey = @userKey",
            new { setId, userKey }, cancellationToken: ct)) > 0;
    }
}
