using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class AnnotationRow
{
    public Guid AnnotationId { get; set; }
    public string AuthorName { get; set; } = "";
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public string? MetricCode { get; set; }
    public DateTime? PeriodMonthStartDate { get; set; }
    public Guid? ReportId { get; set; }
    public string BodyText { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
    public bool IsMine { get; set; }
}

public sealed class SearchRow
{
    public string Kind { get; set; } = "";
    public Guid? Id { get; set; }
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }
}

public sealed record AnnotationFilter(Guid? PropertyId, string? MetricCode, DateOnly? Month, Guid? ReportId);
public sealed record NewAnnotation(Guid? PropertyId, string? MetricCode, DateOnly? Month, Guid? ReportId, string Body);
public enum AnnotationResult { Ok, NotFound, Forbidden }

/// <summary>Annotations are seen by who can see their anchor: a property in scope, the portfolio for portfolio readers, or a report's owner and approved recipients. Search is scoped the same way, in SQL.</summary>
public interface IAnnotationStore
{
    Task<IReadOnlyList<AnnotationRow>> ListAsync(long userKey, DateTime now, bool canPortfolio, AnnotationFilter filter, int take, CancellationToken ct);
    Task<(AnnotationResult Result, Guid? Id)> CreateAsync(long userKey, DateTime now, bool canPortfolio, NewAnnotation n, CancellationToken ct);
    Task<AnnotationResult> RemoveAsync(long userKey, DateTime now, bool isAdmin, Guid annotationId, CancellationToken ct);
    Task<IReadOnlyList<SearchRow>> SearchAsync(long userKey, DateTime now, string pattern, bool canPortfolio, bool canProjects, bool canReports, int perKind, CancellationToken ct);
}

public sealed class DapperAnnotationStore(IDbConnectionFactory db) : IAnnotationStore
{
    private const string ReportVisible = "(r.AppUserKey = @userKey OR EXISTS(SELECT 1 FROM app.ReportRecipient rr WHERE rr.ReportDefinitionKey = r.ReportDefinitionKey AND rr.RecipientUserKey = @userKey AND rr.StatusCode = N'APPROVED'))";

    public async Task<IReadOnlyList<AnnotationRow>> ListAsync(long userKey, DateTime now, bool canPortfolio, AnnotationFilter f, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<AnnotationRow>(new CommandDefinition($"""
            SELECT TOP (@take) a.PublicId AS AnnotationId, u.DisplayName AS AuthorName, p.PublicId AS PropertyId, p.PropertyName, a.MetricCode, a.PeriodMonthStartDate, r.PublicId AS ReportId,
                   a.BodyText, a.CreatedAtUtc, CAST(CASE WHEN a.AuthorUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsMine
            FROM app.Annotation a
            JOIN app.AppUser u ON u.AppUserKey = a.AuthorUserKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            LEFT JOIN app.ReportDefinition r ON r.ReportDefinitionKey = a.ReportDefinitionKey
            WHERE a.RemovedAtUtc IS NULL
              AND ((a.PropertyKey IS NOT NULL AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(@userKey, @now) al WHERE al.PropertyKey = a.PropertyKey))
                OR (a.PropertyKey IS NULL AND a.ReportDefinitionKey IS NULL AND @canPortfolio = 1)
                OR (a.ReportDefinitionKey IS NOT NULL AND {ReportVisible}))
              AND (@propertyId IS NULL OR p.PublicId = @propertyId)
              AND (@metric IS NULL OR a.MetricCode = @metric)
              AND (@month IS NULL OR a.PeriodMonthStartDate = @month)
              AND (@reportId IS NULL OR r.PublicId = @reportId)
            ORDER BY a.CreatedAtUtc DESC, a.AnnotationKey DESC
            """, new { userKey, now, canPortfolio = canPortfolio ? 1 : 0, take, propertyId = f.PropertyId, metric = f.MetricCode, month = f.Month?.ToDateTime(TimeOnly.MinValue), reportId = f.ReportId }, cancellationToken: ct))).ToList();
        foreach (var r in rows) r.CreatedAtUtc = DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc);
        return rows;
    }

    public async Task<(AnnotationResult Result, Guid? Id)> CreateAsync(long userKey, DateTime now, bool canPortfolio, NewAnnotation n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        long? propertyKey = null, reportKey = null;
        if (n.PropertyId is { } pid)
        {
            propertyKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PublicId = @pid", new { userKey, now, pid }, cancellationToken: ct));
            if (propertyKey is null) return (AnnotationResult.NotFound, null);
        }
        else if (n.ReportId is { } rid)
        {
            reportKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition($"SELECT r.ReportDefinitionKey FROM app.ReportDefinition r WHERE r.PublicId = @rid AND {ReportVisible}", new { userKey, rid }, cancellationToken: ct));
            if (reportKey is null) return (AnnotationResult.NotFound, null);
        }
        else if (!canPortfolio) return (AnnotationResult.Forbidden, null);

        var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.Annotation(AuthorUserKey, PropertyKey, MetricCode, PeriodMonthStartDate, ReportDefinitionKey, BodyText, CreatedAtUtc) OUTPUT inserted.PublicId INTO @out
            VALUES(@userKey, @propertyKey, @metric, @month, @reportKey, @body, @now);
            SELECT PublicId FROM @out;
            """, new { userKey, propertyKey, metric = n.MetricCode, month = n.Month?.ToDateTime(TimeOnly.MinValue), reportKey, body = n.Body, now }, cancellationToken: ct));
        return (AnnotationResult.Ok, id);
    }

    public async Task<AnnotationResult> RemoveAsync(long userKey, DateTime now, bool isAdmin, Guid annotationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // Only the author, or a data administrator, removes a note; anyone else gets "not found", which says nothing about whether it exists.
        var rows = await c.ExecuteAsync(new CommandDefinition("UPDATE app.Annotation SET RemovedAtUtc = @now WHERE PublicId = @annotationId AND RemovedAtUtc IS NULL AND (AuthorUserKey = @userKey OR @isAdmin = 1)",
            new { now, annotationId, userKey, isAdmin = isAdmin ? 1 : 0 }, cancellationToken: ct));
        return rows == 1 ? AnnotationResult.Ok : AnnotationResult.NotFound;
    }

    public async Task<IReadOnlyList<SearchRow>> SearchAsync(long userKey, DateTime now, string pattern, bool canPortfolio, bool canProjects, bool canReports, int perKind, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SearchRow>(new CommandDefinition("""
            SELECT Kind, Id, Title, Subtitle FROM (
              SELECT N'PROPERTY' AS Kind, p.PublicId AS Id, p.PropertyName AS Title, p.PropertyCode + N', ' + r.RegionName AS Subtitle,
                     ROW_NUMBER() OVER (ORDER BY p.PropertyName) AS rn
              FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
              WHERE @canPortfolio = 1 AND (p.PropertyName LIKE @pattern ESCAPE N'\' OR p.PropertyCode LIKE @pattern ESCAPE N'\')
            ) x WHERE rn <= @perKind
            UNION ALL
            SELECT Kind, Id, Title, Subtitle FROM (
              SELECT N'ACTION' AS Kind, a.PublicId AS Id, a.Title AS Title, a.ActionCode + N', ' + p.PropertyName AS Subtitle, ROW_NUMBER() OVER (ORDER BY a.CreatedAtUtc DESC) AS rn
              FROM app.ActionItem a JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
              WHERE @canPortfolio = 1 AND (a.Title LIKE @pattern ESCAPE N'\' OR a.ActionCode LIKE @pattern ESCAPE N'\')
            ) x WHERE rn <= @perKind
            UNION ALL
            SELECT Kind, Id, Title, Subtitle FROM (
              SELECT N'PROJECT' AS Kind, pr.PublicId AS Id, pr.ProjectName AS Title, pr.ProjectCode AS Subtitle, ROW_NUMBER() OVER (ORDER BY pr.ProjectName) AS rn
              FROM dw.DimProject pr JOIN app.fnAllowedProject(@userKey, @now) al ON al.ProjectKey = pr.ProjectKey
              WHERE @canProjects = 1 AND (pr.ProjectName LIKE @pattern ESCAPE N'\' OR pr.ProjectCode LIKE @pattern ESCAPE N'\')
            ) x WHERE rn <= @perKind
            UNION ALL
            SELECT Kind, Id, Title, Subtitle FROM (
              SELECT N'REPORT' AS Kind, r.PublicId AS Id, r.ReportName AS Title, r.ModuleCode AS Subtitle, ROW_NUMBER() OVER (ORDER BY r.CreatedAtUtc DESC) AS rn
              FROM app.ReportDefinition r
              WHERE @canReports = 1 AND r.AppUserKey = @userKey AND (r.ReportName LIKE @pattern ESCAPE N'\' OR r.ReportCode LIKE @pattern ESCAPE N'\')
            ) x WHERE rn <= @perKind
            """, new { userKey, now, pattern, canPortfolio = canPortfolio ? 1 : 0, canProjects = canProjects ? 1 : 0, canReports = canReports ? 1 : 0, perKind }, cancellationToken: ct))).ToList();
    }
}
