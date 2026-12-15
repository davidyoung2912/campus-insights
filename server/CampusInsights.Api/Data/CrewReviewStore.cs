using Dapper;

namespace CampusInsights.Api.Data;

public sealed class CrewReviewRow
{
    public Guid JobId { get; set; }
    public string WorkOrderCode { get; set; } = "";
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string? UnitCode { get; set; }
    public string CategoryCode { get; set; } = "";
    public string Summary { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string? VisitStatusCode { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int ChecklistDone { get; set; }
    public decimal LabourHours { get; set; }
    public int MaterialLines { get; set; }
    public int ReworkRounds { get; set; }
    public string? LastDecision { get; set; }
    public string? LastReasonCode { get; set; }
    public DateTime? LastReviewedAtUtc { get; set; }
}

public sealed record CrewReviewRows(IReadOnlyList<CrewReviewRow> Jobs, IReadOnlyDictionary<Guid, IReadOnlyList<string>> Pictures);

public interface ICrewReviewStore
{
    /// <summary>Jobs of the properties the person may see whose visit is done or that have been reviewed, with their sample picture codes. Scope is applied in SQL.</summary>
    Task<CrewReviewRows> QueueAsync(long userKey, DateTime nowUtc, CancellationToken ct);
    /// <summary>One job in the person's scope, or null.</summary>
    Task<CrewReviewRow?> OneAsync(long userKey, DateTime nowUtc, Guid jobId, CancellationToken ct);
    /// <summary>
    /// Records a decision on a job in the person's scope whose visit is done and has no decision since it was handed over, in one transaction. A rework also puts the visit back on site. False when that is
    /// not so any more (or a rework would pass the limit). The work order fact is never changed.
    /// </summary>
    Task<bool> DecideAsync(long userKey, DateTime nowUtc, Guid jobId, string decision, string? reasonCode, int maxReworkRounds, CancellationToken ct);
}

public sealed class DapperCrewReviewStore(IDbConnectionFactory db) : ICrewReviewStore
{
    private const string Select = """
        SELECT j.PublicId AS JobId, w.WorkOrderCode, p.PublicId AS PropertyId, p.PropertyName, u.UnitCode, w.CategoryCode, w.Summary, o.OrganizationName AS CompanyName,
               v.StatusCode AS VisitStatusCode, v.CompletedAtUtc,
               (SELECT COUNT(*) FROM app.CrewJobCheck k WHERE k.CrewJobKey = j.CrewJobKey) AS ChecklistDone,
               ISNULL((SELECT SUM(l.Quantity) FROM app.CrewJobLine l WHERE l.CrewJobKey = j.CrewJobKey AND l.KindCode = N'LABOUR'), 0) AS LabourHours,
               (SELECT COUNT(*) FROM app.CrewJobLine l WHERE l.CrewJobKey = j.CrewJobKey AND l.KindCode = N'MATERIAL') AS MaterialLines,
               (SELECT COUNT(*) FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey AND r.DecisionCode = N'REWORK') AS ReworkRounds,
               lr.DecisionCode AS LastDecision, lr.ReasonCode AS LastReasonCode, lr.ReviewedAtUtc AS LastReviewedAtUtc
        FROM app.CrewJob j
        JOIN app.CrewJobVisit v ON v.CrewJobKey = j.CrewJobKey
        JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
        JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = w.PropertyKey
        JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
        JOIN app.Organization o ON o.OrganizationKey = j.OrganizationKey
        LEFT JOIN dw.DimUnit u ON u.UnitKey = w.UnitKey
        OUTER APPLY (SELECT TOP (1) r.DecisionCode, r.ReasonCode, r.ReviewedAtUtc FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey ORDER BY r.ReviewedAtUtc DESC, r.CrewJobReviewKey DESC) lr
        """;

    public async Task<CrewReviewRows> QueueAsync(long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var jobs = (await c.QueryAsync<CrewReviewRow>(new CommandDefinition(
            "SELECT TOP (300) * FROM (" + Select + " WHERE v.StatusCode = N'COMPLETED' OR lr.DecisionCode IS NOT NULL) x ORDER BY x.CompletedAtUtc, x.WorkOrderCode",
            new { userKey, nowUtc }, cancellationToken: ct))).ToList();
        var ids = jobs.Select(j => j.JobId).ToArray();
        var pictures = new Dictionary<Guid, IReadOnlyList<string>>();
        if (ids.Length > 0)
        {
            var rows = await c.QueryAsync<(Guid JobId, string SampleCode)>(new CommandDefinition(
                "SELECT j.PublicId AS JobId, e.SampleCode FROM app.CrewJobEvidence e JOIN app.CrewJob j ON j.CrewJobKey = e.CrewJobKey WHERE j.PublicId IN @ids ORDER BY e.CrewJobEvidenceKey",
                new { ids }, cancellationToken: ct));
            foreach (var g in rows.GroupBy(r => r.JobId)) pictures[g.Key] = g.Select(r => r.SampleCode).ToList();
        }
        return new CrewReviewRows(jobs, pictures);
    }

    public async Task<CrewReviewRow?> OneAsync(long userKey, DateTime nowUtc, Guid jobId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<CrewReviewRow>(new CommandDefinition(Select + " WHERE j.PublicId = @jobId", new { userKey, nowUtc, jobId }, cancellationToken: ct));
    }

    public async Task<bool> DecideAsync(long userKey, DateTime nowUtc, Guid jobId, string decision, string? reasonCode, int maxReworkRounds, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var n = await c.QuerySingleAsync<int>(new CommandDefinition("""
            DECLARE @job BIGINT = (SELECT j.CrewJobKey FROM app.CrewJob j JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
                                   JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = w.PropertyKey WHERE j.PublicId = @jobId);
            DECLARE @done DATETIME2(3) = (SELECT v.CompletedAtUtc FROM app.CrewJobVisit v WITH (UPDLOCK, HOLDLOCK) WHERE v.CrewJobKey = @job AND v.StatusCode = N'COMPLETED');
            DECLARE @n INT = 0;
            IF @job IS NOT NULL AND @done IS NOT NULL
               AND NOT EXISTS(SELECT 1 FROM app.CrewJobReview r WHERE r.CrewJobKey = @job AND r.ReviewedAtUtc >= @done)
               AND (@decision <> N'REWORK' OR (SELECT COUNT(*) FROM app.CrewJobReview r WHERE r.CrewJobKey = @job AND r.DecisionCode = N'REWORK') < @maxRework)
            BEGIN
              DECLARE @at DATETIME2(3) = CASE WHEN @nowUtc > @done THEN @nowUtc ELSE DATEADD(MILLISECOND, 1, @done) END;
              INSERT INTO app.CrewJobReview (CrewJobKey, DecisionCode, ReasonCode, ReviewedByUserKey, ReviewedAtUtc) VALUES (@job, @decision, @reasonCode, @userKey, @at);
              SET @n = 1;
              IF @decision = N'REWORK'
                UPDATE app.CrewJobVisit SET StatusCode = N'ARRIVED', CompletedAtUtc = NULL, UpdatedAtUtc = @at WHERE CrewJobKey = @job;
            END
            SELECT @n;
            """, new { userKey, nowUtc, jobId, decision, reasonCode, maxRework = maxReworkRounds }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return n > 0;
    }
}
