using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A saved analysis or story. <c>Mine</c> is worked out for the reader; no key or owner id leaves the server.</summary>
public sealed record AnalysisRow(Guid AnalysisId, string Name, string Kind, string Visibility, string? Address, string? StepsJson, string OwnerName, bool Mine, DateTime UpdatedAtUtc);

public sealed record AnalysisContent(string Name, string Kind, string Visibility, string? DatasetCode, string? Address, string? StepsJson);

public interface IAnalysisStore
{
    /// <summary>The person's own and every starter.</summary>
    Task<IReadOnlyList<AnalysisRow>> ListAsync(long userKey, CancellationToken ct);
    /// <summary>One the person may open: their own, or one that is shared or a starter.</summary>
    Task<AnalysisRow?> FindAsync(long userKey, Guid id, CancellationToken ct);
    Task<int> CountAsync(long userKey, CancellationToken ct);
    Task<Guid> AddAsync(long userKey, AnalysisContent content, DateTime nowUtc, CancellationToken ct);
    /// <summary>False where the person owns no such analysis.</summary>
    Task<bool> UpdateAsync(long userKey, Guid id, AnalysisContent content, DateTime nowUtc, CancellationToken ct);
    Task<bool> DeleteAsync(long userKey, Guid id, CancellationToken ct);
}

public sealed class DapperAnalysisStore(IDbConnectionFactory db) : IAnalysisStore
{
    private const string Columns = """
        SELECT a.PublicId AS AnalysisId, a.AnalysisName AS Name, a.KindCode AS Kind, a.VisibilityCode AS Visibility, a.AddressText AS Address, a.StepsJson,
          u.DisplayName AS OwnerName, CAST(CASE WHEN a.OwnerUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS Mine, a.UpdatedAtUtc
        FROM app.Analysis a JOIN app.AppUser u ON u.AppUserKey = a.OwnerUserKey
        """;

    public async Task<IReadOnlyList<AnalysisRow>> ListAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AnalysisRow>(new CommandDefinition(Columns + """

            WHERE a.OwnerUserKey = @userKey OR a.VisibilityCode = N'STARTER'
            ORDER BY a.AnalysisName, a.AnalysisKey
            """, new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<AnalysisRow?> FindAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<AnalysisRow>(new CommandDefinition(Columns + """

            WHERE a.PublicId = @id AND (a.OwnerUserKey = @userKey OR a.VisibilityCode <> N'PERSONAL')
            """, new { userKey, id }, cancellationToken: ct));
    }

    public async Task<int> CountAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.Analysis WHERE OwnerUserKey = @userKey", new { userKey }, cancellationToken: ct));
    }

    public async Task<Guid> AddAsync(long userKey, AnalysisContent content, DateTime nowUtc, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.Analysis(PublicId, OwnerUserKey, AnalysisName, KindCode, VisibilityCode, DatasetCode, AddressText, StepsJson, CreatedAtUtc, UpdatedAtUtc)
            VALUES(@id, @userKey, @Name, @Kind, @Visibility, @DatasetCode, @Address, @StepsJson, @nowUtc, @nowUtc)
            """, new { id, userKey, content.Name, content.Kind, content.Visibility, content.DatasetCode, content.Address, content.StepsJson, nowUtc }, cancellationToken: ct));
        return id;
    }

    public async Task<bool> UpdateAsync(long userKey, Guid id, AnalysisContent content, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.Analysis SET AnalysisName = @Name, KindCode = @Kind, VisibilityCode = @Visibility, DatasetCode = @DatasetCode, AddressText = @Address, StepsJson = @StepsJson, UpdatedAtUtc = @nowUtc
            WHERE PublicId = @id AND OwnerUserKey = @userKey
            """, new { id, userKey, content.Name, content.Kind, content.Visibility, content.DatasetCode, content.Address, content.StepsJson, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> DeleteAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.Analysis WHERE PublicId = @id AND OwnerUserKey = @userKey", new { id, userKey }, cancellationToken: ct)) > 0;
    }
}
