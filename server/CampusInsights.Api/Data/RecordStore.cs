using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class RecordOpenRow
{
    public string Kind { get; set; } = "";
    public Guid Id { get; set; }
    public string? ReviewCode { get; set; }
    public string Title { get; set; } = "";
    public string Status { get; set; } = "";
}

public sealed class RecordMomentRow
{
    public DateOnly Date { get; set; }
    public string Text { get; set; } = "";
}

/// <summary>What one record read returned. Rows are alias-to-value maps, shaped by <see cref="RecordQueries"/>.</summary>
public sealed record RecordRead(IReadOnlyDictionary<string, object?> Header, IReadOnlyList<(RecordSectionQuery Query, IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows)> Sections,
    IReadOnlyList<RecordMomentRow> Timeline, IReadOnlyList<RecordOpenRow> Open);

public interface IRecordStore
{
    /// <summary>Null when there is no such record within the person's property scope.</summary>
    Task<RecordRead?> ReadAsync(string kind, Guid id, long userKey, DateTime now, DateOnly today, IReadOnlySet<string> permissions, IReadOnlyList<string> reviewCodes, int timelineRows, CancellationToken ct);
}

public sealed class DapperRecordStore(IDbConnectionFactory db) : IRecordStore
{
    public async Task<RecordRead?> ReadAsync(string kind, Guid id, long userKey, DateTime now, DateOnly today, IReadOnlySet<string> permissions, IReadOnlyList<string> reviewCodes, int timelineRows, CancellationToken ct)
    {
        var query = RecordQueries.All[kind];
        await using var c = await db.OpenAsync(ct);
        var header = await c.QuerySingleOrDefaultAsync(new CommandDefinition(query.Header, new { id, userKey, now }, cancellationToken: ct)) as IDictionary<string, object?>;
        if (header is null) return null;

        var key = (long)header["RecordKey"]!;
        var propertyKey = header["PropertyKey"] as long?;
        var args = new { key, propertyKey, code = header.TryGetValue("Code", out var code) ? code as string : null, userKey, now, today };

        var sections = new List<(RecordSectionQuery, IReadOnlyList<IReadOnlyDictionary<string, object?>>)>();
        foreach (var section in query.Sections.Where(s => s.Permission is null || permissions.Contains(s.Permission)))
        {
            var rows = await c.QueryAsync(new CommandDefinition(section.Sql, args, cancellationToken: ct));
            sections.Add((section, rows.Select(r => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>((IDictionary<string, object?>)r)).ToList()));
        }

        var timeline = query.Timeline is null
            ? []
            : (await c.QueryAsync<RecordMomentRow>(new CommandDefinition($"SELECT TOP (@take) x.Date, x.Text FROM ({query.Timeline}) x ORDER BY x.Date DESC, x.Text",
                new { key, today, take = timelineRows }, cancellationToken: ct))).ToList();

        var open = (await c.QueryAsync<RecordOpenRow>(new CommandDefinition(OpenSql(kind, permissions.Contains(Auth.PermissionCodes.PortfolioRead), reviewCodes.Count > 0), new
        {
            args.key, args.propertyKey, args.code, args.userKey, args.now, reviewCodes,
        }, cancellationToken: ct))).ToList();

        return new RecordRead(new Dictionary<string, object?>(header), sections, timeline, open);
    }

    /// <summary>
    /// Exceptions and actions belong to a property or a project, so only those pages list them. A review record names what it is about by code, so the other pages list the ones
    /// carrying theirs. Only reviews the person may read are included.
    /// </summary>
    private static string OpenSql(string kind, bool portfolio, bool anyReview)
    {
        var parts = new List<string>();
        var owner = kind switch { RecordKinds.Property => "PropertyKey", RecordKinds.Project => "ProjectKey", _ => null };
        if (owner is not null && portfolio)
        {
            parts.Add($"""
                SELECT N'Exception' AS Kind, e.PublicId AS Id, CAST(NULL AS NVARCHAR(40)) AS ReviewCode, e.Title, e.StatusCode AS Status
                FROM app.Exception e WHERE e.{owner} = @key AND e.StatusCode IN (N'OPEN', N'IN_PROGRESS')
                """);
            parts.Add($"""
                SELECT N'Action', a.PublicId, CAST(NULL AS NVARCHAR(40)), a.Title, a.StatusCode
                FROM app.ActionItem a WHERE a.{owner} = @key AND a.StatusCode IN (N'OPEN', N'IN_PROGRESS', N'BLOCKED')
                """);
        }
        if (anyReview)
        {
            var about = owner is not null ? $"r.{owner} = @key" : "r.SubjectCode = @code AND (@propertyKey IS NULL OR r.PropertyKey = @propertyKey)";
            parts.Add($"""
                SELECT N'Review record' AS Kind, r.PublicId AS Id, r.ReviewCode, r.Title, r.StatusCode AS Status
                FROM app.ReviewRecord r JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = r.PropertyKey
                WHERE {about} AND r.ReviewCode IN @reviewCodes AND r.StatusCode IN (N'PENDING', N'REVIEWED', N'OPEN')
                """);
        }
        return parts.Count == 0
            ? "SELECT N'' AS Kind, CAST(NULL AS UNIQUEIDENTIFIER) AS Id, CAST(NULL AS NVARCHAR(40)) AS ReviewCode, N'' AS Title, N'' AS Status WHERE 1 = 0"
            : $"SELECT TOP (25) x.* FROM ({string.Join(" UNION ALL ", parts)}) x ORDER BY x.Kind, x.Title";
    }
}
