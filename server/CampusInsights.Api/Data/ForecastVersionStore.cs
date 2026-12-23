using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

/// <summary>A stored forecast version. <see cref="AuthorKey"/> is the author's internal key: it stays on the server so the reviewer can be checked against the author, and is never serialised.</summary>
public sealed record ForecastVersionRow(Guid VersionId, string ModelCode, string SubjectCode, int VersionNumber, string StatusCode, DateOnly AsOfDate, int? HorizonMonths, string? NoteText, string ResultJson,
    DateTime CreatedAtUtc, DateTime? ReviewedAtUtc, DateTime? PublishedAtUtc, DateTime? SupersededAtUtc, long AuthorKey);

public sealed record NewForecastVersion(string ModelCode, string SubjectCode, string ScopeSignature, DateOnly AsOfDate, int? HorizonMonths, string ResultJson, string? NoteText, IReadOnlyList<Guid> PropertyIds);

/// <summary>
/// Forecast versions. A version is readable only when every property it covers is inside the reader's own scope (<c>app.fnAllowedProperty</c>), so a narrower reader never sees a wider total.
/// A discarded version is its author's alone. Transitions are conditional updates, so two people cannot both move the same version.
/// </summary>
public interface IForecastVersionStore
{
    Task<IReadOnlyList<ForecastVersionRow>> ListAsync(long userKey, DateTime now, string? modelCode, string? statusCode, int take, CancellationToken ct);

    Task<ForecastVersionRow?> GetAsync(long userKey, DateTime now, Guid versionId, CancellationToken ct);

    /// <summary>Creates a DRAFT covering the listed properties that are in the author's scope; returns the stored row, or null when none of them is.</summary>
    Task<ForecastVersionRow?> CreateAsync(long userKey, DateTime now, NewForecastVersion v, CancellationToken ct);

    /// <summary>Moves a version from <paramref name="from"/> to <paramref name="to"/>; false when it is not visible to the caller or not in that state. Publishing supersedes earlier published versions of the same forecast.</summary>
    Task<bool> TransitionAsync(long userKey, DateTime now, Guid versionId, string from, string to, CancellationToken ct);

    /// <summary>Published versions in the caller's scope, newest first (the accuracy report's input).</summary>
    Task<IReadOnlyList<ForecastVersionRow>> PublishedAsync(long userKey, DateTime now, int take, CancellationToken ct);

    /// <summary>The newest published version in the caller's scope that covers exactly the signed set of properties and was made on or before the date.</summary>
    Task<ForecastVersionRow?> LatestPublishedAsync(long userKey, DateTime now, string modelCode, string scopeSignature, DateOnly asOf, CancellationToken ct);
}

public sealed class DapperForecastVersionStore(IDbConnectionFactory db) : IForecastVersionStore
{
    private const string Columns = """
        v.PublicId AS VersionId, v.ModelCode, v.SubjectCode, v.VersionNumber, v.StatusCode, v.AsOfDate, v.HorizonMonths, v.NoteText, v.ResultJson,
        v.CreatedAtUtc, v.ReviewedAtUtc, v.PublishedAtUtc, v.SupersededAtUtc, v.AuthorUserKey AS AuthorKey
        """;

    /// <summary>Every covered property is allowed for the reader, and a discarded version is visible to its author only.</summary>
    private const string Visible = """
        NOT EXISTS (SELECT 1 FROM app.ForecastVersionProperty vp WHERE vp.ForecastVersionKey = v.ForecastVersionKey
                    AND NOT EXISTS (SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) a WHERE a.PropertyKey = vp.PropertyKey))
        AND (v.StatusCode <> N'DISCARDED' OR v.AuthorUserKey = @userKey)
        """;

    public async Task<IReadOnlyList<ForecastVersionRow>> ListAsync(long userKey, DateTime now, string? modelCode, string? statusCode, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ForecastVersionRow>(new CommandDefinition($"""
            SELECT TOP (@take) {Columns}
            FROM app.ForecastVersion v
            WHERE {Visible} AND (@modelCode IS NULL OR v.ModelCode = @modelCode) AND (@statusCode IS NULL OR v.StatusCode = @statusCode)
            ORDER BY v.CreatedAtUtc DESC, v.ForecastVersionKey DESC
            """, new { userKey, now, modelCode, statusCode, take }, cancellationToken: ct))).ToList();
    }

    public async Task<ForecastVersionRow?> GetAsync(long userKey, DateTime now, Guid versionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ForecastVersionRow>(new CommandDefinition($"""
            SELECT {Columns} FROM app.ForecastVersion v WHERE v.PublicId = @versionId AND {Visible}
            """, new { userKey, now, versionId }, cancellationToken: ct));
    }

    public async Task<ForecastVersionRow?> LatestPublishedAsync(long userKey, DateTime now, string modelCode, string scopeSignature, DateOnly asOf, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<ForecastVersionRow>(new CommandDefinition($"""
            SELECT TOP (1) {Columns} FROM app.ForecastVersion v
            WHERE {Visible} AND v.ModelCode = @modelCode AND v.ScopeSignature = @scopeSignature AND v.StatusCode = N'PUBLISHED' AND v.AsOfDate <= @asOf
            ORDER BY v.PublishedAtUtc DESC, v.ForecastVersionKey DESC
            """, new { userKey, now, modelCode, scopeSignature, asOf }, cancellationToken: ct));
    }

    public async Task<ForecastVersionRow?> CreateAsync(long userKey, DateTime now, NewForecastVersion n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var propertyKeys = (await c.QueryAsync<long>(new CommandDefinition("""
            SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
            WHERE p.PublicId IN @ids
            """, new { userKey, now, ids = n.PropertyIds.ToArray() }, tx, cancellationToken: ct))).ToList();
        if (propertyKeys.Count == 0) return null;
        var key = await c.ExecuteScalarAsync<long>(new CommandDefinition("""
            INSERT INTO app.ForecastVersion(ModelCode, SubjectCode, VersionNumber, StatusCode, ScopeSignature, AsOfDate, HorizonMonths, ResultJson, NoteText, AuthorUserKey)
            OUTPUT INSERTED.ForecastVersionKey
            SELECT @ModelCode, @SubjectCode, ISNULL(MAX(x.VersionNumber), 0) + 1, N'DRAFT', @ScopeSignature, @AsOfDate, @HorizonMonths, @ResultJson, @NoteText, @userKey
            FROM (SELECT 1 AS One) o LEFT JOIN app.ForecastVersion x WITH (UPDLOCK, HOLDLOCK)
              ON x.ModelCode = @ModelCode AND x.SubjectCode = @SubjectCode AND x.ScopeSignature = @ScopeSignature
            """, new { userKey, n.ModelCode, n.SubjectCode, n.ScopeSignature, n.AsOfDate, n.HorizonMonths, n.ResultJson, n.NoteText }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ForecastVersionProperty(ForecastVersionKey, PropertyKey) SELECT @key, k FROM (SELECT DISTINCT CAST(value AS BIGINT) AS k FROM STRING_SPLIT(@keys, ',')) s
            """, new { key, keys = string.Join(',', propertyKeys) }, tx, cancellationToken: ct));
        var row = await c.QuerySingleAsync<ForecastVersionRow>(new CommandDefinition($"SELECT {Columns} FROM app.ForecastVersion v WHERE v.ForecastVersionKey = @key", new { key }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return row;
    }

    public async Task<bool> TransitionAsync(long userKey, DateTime now, Guid versionId, string from, string to, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var moved = await c.ExecuteAsync(new CommandDefinition($"""
            UPDATE v SET StatusCode = @to,
                   ReviewedByUserKey = CASE WHEN @to = N'REVIEWED' THEN @userKey ELSE v.ReviewedByUserKey END,
                   ReviewedAtUtc = CASE WHEN @to = N'REVIEWED' THEN @now ELSE v.ReviewedAtUtc END,
                   PublishedByUserKey = CASE WHEN @to = N'PUBLISHED' THEN @userKey ELSE v.PublishedByUserKey END,
                   PublishedAtUtc = CASE WHEN @to = N'PUBLISHED' THEN @now ELSE v.PublishedAtUtc END
            FROM app.ForecastVersion v WHERE v.PublicId = @versionId AND v.StatusCode = @from AND {Visible}
            """, new { userKey, now, versionId, from, to }, tx, cancellationToken: ct));
        if (moved == 1 && to == ForecastLifecycle.Published)
            await c.ExecuteAsync(new CommandDefinition("""
                UPDATE old SET StatusCode = N'SUPERSEDED', SupersededAtUtc = @now
                FROM app.ForecastVersion old JOIN app.ForecastVersion cur ON cur.PublicId = @versionId
                WHERE old.StatusCode = N'PUBLISHED' AND old.ForecastVersionKey <> cur.ForecastVersionKey
                  AND old.ModelCode = cur.ModelCode AND old.SubjectCode = cur.SubjectCode AND old.ScopeSignature = cur.ScopeSignature
                """, new { now, versionId }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return moved == 1;
    }

    public async Task<IReadOnlyList<ForecastVersionRow>> PublishedAsync(long userKey, DateTime now, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ForecastVersionRow>(new CommandDefinition($"""
            SELECT TOP (@take) {Columns} FROM app.ForecastVersion v
            WHERE v.StatusCode IN (N'PUBLISHED', N'SUPERSEDED') AND {Visible}
            ORDER BY v.PublishedAtUtc DESC, v.ForecastVersionKey DESC
            """, new { userKey, now, take }, cancellationToken: ct))).ToList();
    }
}
