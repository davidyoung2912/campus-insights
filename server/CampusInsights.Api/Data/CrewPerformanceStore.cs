using CampusInsights.Api.Metrics;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record CrewPerformanceRows(IReadOnlyList<CrewJobFact> Jobs, IReadOnlyList<CrewDocumentFact> Documents);

public interface ICrewPerformanceStore
{
    /// <summary>Jobs offered since <paramref name="sinceUtc"/> at the properties the person may see (scope applied in SQL), with the documents of the companies that have any. Read-only.</summary>
    Task<CrewPerformanceRows> ScopeAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct);
    /// <summary>The same for the company of the person's own crew relationship in force. None when there is no such relationship.</summary>
    Task<CrewPerformanceRows?> OwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct);
    /// <summary>Reviewed crew jobs and how many were sent back at least once, by property in the person's scope, for decisions in the window (CRW-004 chart and playbooks). Counts only.</summary>
    Task<IReadOnlyList<CrewReworkCase>> ReworkByPropertyAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct);
}

public sealed class DapperCrewPerformanceStore(IDbConnectionFactory db) : ICrewPerformanceStore
{
    private const string Facts = """
        SELECT o.PublicId AS CompanyId, o.OrganizationName AS CompanyName, j.StatusCode, j.OfferedAtUtc, j.DecidedAtUtc, j.WindowDate,
               v.StatusCode AS VisitStatusCode, v.CompletedAtUtc,
               (SELECT COUNT(*) FROM app.CrewJobCheck k WHERE k.CrewJobKey = j.CrewJobKey) AS ChecklistDone,
               (SELECT COUNT(*) FROM app.CrewJobEvidence e WHERE e.CrewJobKey = j.CrewJobKey AND e.SampleCode IN (N'BEFORE_WIDE', N'BEFORE_CLOSE')) AS BeforePictures,
               (SELECT COUNT(*) FROM app.CrewJobEvidence e WHERE e.CrewJobKey = j.CrewJobKey AND e.SampleCode IN (N'AFTER_WIDE', N'AFTER_CLOSE')) AS AfterPictures,
               (SELECT COUNT(*) FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey AND r.DecisionCode = N'REWORK') AS ReworkRounds,
               (SELECT TOP (1) r.DecisionCode FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey ORDER BY r.ReviewedAtUtc DESC, r.CrewJobReviewKey DESC) AS LastDecision
        FROM app.CrewJob j
        JOIN app.Organization o ON o.OrganizationKey = j.OrganizationKey
        JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
        LEFT JOIN app.CrewJobVisit v ON v.CrewJobKey = j.CrewJobKey
        """;

    private const string Docs = """
        SELECT o.PublicId AS CompanyId, d.DocumentCode, d.ExpiryDate
        FROM app.VendorDocument d JOIN app.Organization o ON o.OrganizationKey = d.OrganizationKey
        """;

    public async Task<CrewPerformanceRows> ScopeAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var jobs = (await c.QueryAsync<CrewJobFact>(new CommandDefinition(
            Facts + " JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = w.PropertyKey WHERE j.OfferedAtUtc >= @sinceUtc AND j.OfferedAtUtc <= @nowUtc",
            new { userKey, nowUtc, sinceUtc }, cancellationToken: ct))).ToList();
        var ids = jobs.Select(j => j.CompanyId).Distinct().ToArray();
        var docs = ids.Length == 0 ? [] : (await c.QueryAsync<CrewDocumentFact>(new CommandDefinition(Docs + " WHERE o.PublicId IN @ids", new { ids }, cancellationToken: ct))).ToList();
        return new CrewPerformanceRows(jobs, docs);
    }

    private sealed class ReworkRow { public Guid PropertyId { get; set; } public string PropertyCode { get; set; } = ""; public string PropertyName { get; set; } = ""; public int Reviewed { get; set; } public int Reworked { get; set; } }

    public async Task<IReadOnlyList<CrewReworkCase>> ReworkByPropertyAsync(long userKey, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<ReworkRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, COUNT(*) AS Reviewed, SUM(CASE WHEN x.Reworks > 0 THEN 1 ELSE 0 END) AS Reworked
            FROM (SELECT j.WorkOrderKey, (SELECT COUNT(*) FROM app.CrewJobReview r2 WHERE r2.CrewJobKey = j.CrewJobKey AND r2.DecisionCode = N'REWORK') AS Reworks
                  FROM app.CrewJob j
                  WHERE EXISTS (SELECT 1 FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey AND r.ReviewedAtUtc >= @sinceUtc AND r.ReviewedAtUtc <= @nowUtc)) x
            JOIN dw.FactWorkOrder w ON w.WorkOrderKey = x.WorkOrderKey
            JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey AND p.IsActive = 1
            JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
            GROUP BY p.PublicId, p.PropertyCode, p.PropertyName ORDER BY p.PropertyCode
            """, new { userKey, nowUtc, sinceUtc }, cancellationToken: ct));
        return rows.Select(r => new CrewReworkCase(r.PropertyId, r.PropertyCode, r.PropertyName, r.Reviewed, r.Reworked)).ToList();
    }

    public async Task<CrewPerformanceRows?> OwnAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateTime sinceUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var org = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT TOP (1) r.OrganizationKey
            FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey = r.OrganizationKey AND o.OrganizationTypeCode = N'VENDOR'
            WHERE r.AppUserKey = @userKey AND r.ProductCode = N'crew' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
              AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
            ORDER BY r.StartUtc, r.RelationshipKey
            """, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));
        if (org is null) return null;
        var jobs = (await c.QueryAsync<CrewJobFact>(new CommandDefinition(
            Facts + " WHERE j.OrganizationKey = @org AND j.OfferedAtUtc >= @sinceUtc AND j.OfferedAtUtc <= @nowUtc", new { org, nowUtc, sinceUtc }, cancellationToken: ct))).ToList();
        var docs = (await c.QueryAsync<CrewDocumentFact>(new CommandDefinition(Docs + " WHERE o.OrganizationKey = @org", new { org }, cancellationToken: ct))).ToList();
        return new CrewPerformanceRows(jobs, docs);
    }
}
