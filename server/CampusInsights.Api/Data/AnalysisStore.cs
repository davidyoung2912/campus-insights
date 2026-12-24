using CampusInsights.Api.Domain.DataScope;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A saved analysis or story. <c>Mine</c> is worked out for the reader; no key or owner id leaves the server.</summary>
public sealed record AnalysisRow(Guid AnalysisId, string Name, string Kind, string Visibility, string? Address, string? StepsJson, string OwnerName, bool Mine, DateTime UpdatedAtUtc,
    string? Description = null, string? IntendedUse = null, string? Notes = null, string? TeamRoleCode = null);

public sealed record AnalysisContent(string Name, string Kind, string Visibility, string? DatasetCode, string? Address, string? StepsJson,
    string? Description = null, string? IntendedUse = null, string? Notes = null, string? TeamRoleCode = null);

/// <summary>An arrangement a saved item held before a change replaced it.</summary>
public sealed record AnalysisVersionRow(int VersionNumber, string? Address, string? StepsJson, DateTime ReplacedAtUtc);

public interface IAnalysisStore
{
    /// <summary>The person's own, every starter and those shared with a role they hold.</summary>
    Task<IReadOnlyList<AnalysisRow>> ListAsync(long userKey, string[] roles, CancellationToken ct);
    /// <summary>One the person may open: their own, one shared with a role they hold, or one that is shared or a starter.</summary>
    Task<AnalysisRow?> FindAsync(long userKey, string[] roles, Guid id, CancellationToken ct);
    /// <summary>Newest first; empty where the person does not own the item.</summary>
    Task<IReadOnlyList<AnalysisVersionRow>> VersionsAsync(long userKey, Guid id, CancellationToken ct);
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
          u.DisplayName AS OwnerName, CAST(CASE WHEN a.OwnerUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS Mine, a.UpdatedAtUtc,
          a.DescriptionText AS Description, a.IntendedUseText AS IntendedUse, a.NotesText AS Notes, a.TeamRoleCode
        FROM app.Analysis a JOIN app.AppUser u ON u.AppUserKey = a.OwnerUserKey
        """;

    public async Task<IReadOnlyList<AnalysisRow>> ListAsync(long userKey, string[] roles, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AnalysisRow>(new CommandDefinition(Columns + """

            WHERE a.OwnerUserKey = @userKey OR a.VisibilityCode = N'STARTER' OR (a.VisibilityCode = N'TEAM' AND a.TeamRoleCode IN @roles)
            ORDER BY a.AnalysisName, a.AnalysisKey
            """, new { userKey, roles }, cancellationToken: ct))).ToList();
    }

    public async Task<AnalysisRow?> FindAsync(long userKey, string[] roles, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<AnalysisRow>(new CommandDefinition(Columns + """

            WHERE a.PublicId = @id AND (a.OwnerUserKey = @userKey OR a.VisibilityCode IN (N'SHARED', N'STARTER') OR (a.VisibilityCode = N'TEAM' AND a.TeamRoleCode IN @roles))
            """, new { userKey, roles, id }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<AnalysisVersionRow>> VersionsAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AnalysisVersionRow>(new CommandDefinition("""
            SELECT v.VersionNumber, v.AddressText AS Address, v.StepsJson, v.ReplacedAtUtc
            FROM app.AnalysisVersion v JOIN app.Analysis a ON a.AnalysisKey = v.AnalysisKey
            WHERE a.PublicId = @id AND a.OwnerUserKey = @userKey
            ORDER BY v.VersionNumber DESC
            """, new { userKey, id }, cancellationToken: ct))).ToList();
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
            INSERT INTO app.Analysis(PublicId, OwnerUserKey, AnalysisName, KindCode, VisibilityCode, DatasetCode, AddressText, StepsJson, DescriptionText, IntendedUseText, NotesText, TeamRoleCode, CreatedAtUtc, UpdatedAtUtc)
            VALUES(@id, @userKey, @Name, @Kind, @Visibility, @DatasetCode, @Address, @StepsJson, @Description, @IntendedUse, @Notes, @TeamRoleCode, @nowUtc, @nowUtc)
            """, new { id, userKey, content.Name, content.Kind, content.Visibility, content.DatasetCode, content.Address, content.StepsJson, content.Description, content.IntendedUse, content.Notes, content.TeamRoleCode, nowUtc }, cancellationToken: ct));
        return id;
    }

    public async Task<bool> UpdateAsync(long userKey, Guid id, AnalysisContent content, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The replaced arrangement is kept in the same transaction, and only where the arrangement itself changes.
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SET XACT_ABORT ON;
            BEGIN TRANSACTION;
            DECLARE @key BIGINT = (SELECT AnalysisKey FROM app.Analysis WITH (UPDLOCK, HOLDLOCK) WHERE PublicId = @id AND OwnerUserKey = @userKey);
            INSERT INTO app.AnalysisVersion(AnalysisKey, VersionNumber, AddressText, StepsJson, ReplacedAtUtc)
            SELECT a.AnalysisKey, ISNULL((SELECT MAX(v.VersionNumber) FROM app.AnalysisVersion v WHERE v.AnalysisKey = a.AnalysisKey), 0) + 1, a.AddressText, a.StepsJson, @nowUtc
            FROM app.Analysis a
            WHERE a.AnalysisKey = @key AND (ISNULL(a.AddressText, N'') <> ISNULL(@Address, N'') OR ISNULL(a.StepsJson, N'') <> ISNULL(@StepsJson, N''));
            DELETE FROM app.AnalysisVersion
            WHERE AnalysisKey = @key AND VersionNumber <= (SELECT MAX(VersionNumber) FROM app.AnalysisVersion WHERE AnalysisKey = @key) - @keep;
            UPDATE app.Analysis SET AnalysisName = @Name, KindCode = @Kind, VisibilityCode = @Visibility, DatasetCode = @DatasetCode, AddressText = @Address, StepsJson = @StepsJson,
              DescriptionText = @Description, IntendedUseText = @IntendedUse, NotesText = @Notes, TeamRoleCode = @TeamRoleCode, UpdatedAtUtc = @nowUtc
            WHERE AnalysisKey = @key;
            SELECT @@ROWCOUNT;
            COMMIT TRANSACTION;
            """, new { id, userKey, content.Name, content.Kind, content.Visibility, content.DatasetCode, content.Address, content.StepsJson, content.Description, content.IntendedUse, content.Notes, content.TeamRoleCode, keep = SavedLimits.MaxVersions, nowUtc }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> DeleteAsync(long userKey, Guid id, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.Analysis WHERE PublicId = @id AND OwnerUserKey = @userKey", new { id, userKey }, cancellationToken: ct)) > 0;
    }
}
