using Dapper;

namespace CampusInsights.Api.Data;

public sealed class CrewJobRow
{
    public Guid PublicId { get; set; }
    public string WorkOrderCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string? UnitCode { get; set; }
    public string CategoryCode { get; set; } = "";
    public string PriorityCode { get; set; } = "";
    public string Summary { get; set; } = "";
    public DateTime WindowDate { get; set; }
    public string WindowCode { get; set; } = "";
    public DateTime OfferedUntil { get; set; }
    public string StatusCode { get; set; } = "";
    public string? DeclineReasonCode { get; set; }
    public Guid? AssignedWorkerId { get; set; }
    public string? AssignedGivenName { get; set; }
    public string? VisitStatusCode { get; set; }
    public string? VisitExceptionCode { get; set; }
}

public sealed class CrewMessageRow
{
    public Guid JobId { get; set; }
    public string SideCode { get; set; } = "";
    public string SenderGivenName { get; set; } = "";
    public string QuestionCode { get; set; } = "";
    public string? Note { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed record CrewJobRows(string RelationshipRoleCode, Guid? OwnWorkerId, IReadOnlyList<CrewJobRow> Jobs, IReadOnlyList<CrewMessageRow> Messages);

public interface ICrewJobStore
{
    /// <summary>Every job offered to the company of the person's own crew relationship in force (the one named, or the oldest), with its messages. None when there is no such relationship. Who may see which job is the service's rule.</summary>
    Task<CrewJobRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Accepts an offered job of the person's own company whose last day is not before today. False when it is not open any more.</summary>
    Task<bool> AcceptAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, DateOnly today, CancellationToken ct);
    Task<bool> DeclineAsync(long userKey, Guid? relationshipId, Guid jobId, string reasonCode, DateTime nowUtc, DateOnly today, CancellationToken ct);
    /// <summary>Assigns an open job to a worker of the same company. False when the job is not open or the worker is not of the company.</summary>
    Task<bool> AssignAsync(long userKey, Guid? relationshipId, Guid jobId, Guid workerId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Adds a vendor-side question to an open job of the person's own company. False when the job is not open.</summary>
    Task<bool> AskAsync(long userKey, Guid? relationshipId, Guid jobId, string senderGivenName, string topic, string? note, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperCrewJobStore(IDbConnectionFactory db) : ICrewJobStore
{
    private const string Resolve = """
        SELECT TOP (1) r.RelationshipKey, r.OrganizationKey, r.RelationshipCode
        FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey = r.OrganizationKey AND o.OrganizationTypeCode = N'VENDOR'
        WHERE r.AppUserKey = @userKey AND r.ProductCode = N'crew' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
          AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
        ORDER BY r.StartUtc, r.RelationshipKey
        """;

    private static Task<(long RelKey, long OrgKey, string Role)?> ResolveAsync(System.Data.Common.DbConnection c, long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<(long RelKey, long OrgKey, string Role)?>(new CommandDefinition(Resolve, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));

    public async Task<CrewJobRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return null;
        var own = await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT TOP (1) PublicId FROM app.VendorWorker WHERE RelationshipKey = @rel AND OrganizationKey = @org", new { rel = x.RelKey, org = x.OrgKey }, cancellationToken: ct));
        var jobs = (await c.QueryAsync<CrewJobRow>(new CommandDefinition("""
            SELECT j.PublicId, w.WorkOrderCode, p.PropertyName, u.UnitCode, w.CategoryCode, w.PriorityCode, w.Summary, j.WindowDate, j.WindowCode, j.OfferedUntil, j.StatusCode, j.DeclineReasonCode,
                   a.PublicId AS AssignedWorkerId, a.GivenName AS AssignedGivenName, v.StatusCode AS VisitStatusCode, v.ExceptionCode AS VisitExceptionCode
            FROM app.CrewJob j
            JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
            JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
            LEFT JOIN dw.DimUnit u ON u.UnitKey = w.UnitKey
            LEFT JOIN app.VendorWorker a ON a.VendorWorkerKey = j.AssignedWorkerKey
            LEFT JOIN app.CrewJobVisit v ON v.CrewJobKey = j.CrewJobKey
            WHERE j.OrganizationKey = @org
            ORDER BY j.WindowDate, j.CrewJobKey
            """, new { org = x.OrgKey }, cancellationToken: ct))).ToList();
        var messages = (await c.QueryAsync<CrewMessageRow>(new CommandDefinition("""
            SELECT j.PublicId AS JobId, m.SideCode, m.SenderGivenName, m.QuestionCode, m.Note, m.CreatedAtUtc
            FROM app.CrewJobMessage m JOIN app.CrewJob j ON j.CrewJobKey = m.CrewJobKey
            WHERE j.OrganizationKey = @org
            UNION ALL
            SELECT j.PublicId, N'PROPERTY', N'Property team', N'UPDATE',
              CASE WHEN x.WithdrawnAtUtc IS NOT NULL THEN N'(withdrawn)' WHEN x.ReplyByDate IS NULL THEN x.BodyText ELSE CONCAT(x.BodyText, N' Please reply by ', FORMAT(x.ReplyByDate, N'd MMM', N'en-GB'), N'.') END,
              x.PublishedAtUtc
            FROM app.Publication x JOIN app.CrewJob j ON j.CrewJobKey = x.CrewJobKey WHERE j.OrganizationKey = @org
            ORDER BY CreatedAtUtc
            """, new { org = x.OrgKey }, cancellationToken: ct))).ToList();
        return new CrewJobRows(x.Role, own, jobs, messages);
    }

    public async Task<bool> AcceptAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return false;
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CrewJob SET StatusCode = N'ACCEPTED', DeclineReasonCode = NULL, DecidedAtUtc = @nowUtc,
                   DecidedByWorkerKey = (SELECT TOP (1) VendorWorkerKey FROM app.VendorWorker WHERE RelationshipKey = @rel AND OrganizationKey = @org)
            WHERE PublicId = @jobId AND OrganizationKey = @org AND StatusCode = N'OFFERED' AND OfferedUntil >= @today
            """, new { jobId, rel = x.RelKey, org = x.OrgKey, nowUtc, today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> DeclineAsync(long userKey, Guid? relationshipId, Guid jobId, string reasonCode, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return false;
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CrewJob SET StatusCode = N'DECLINED', DeclineReasonCode = @reasonCode, DecidedAtUtc = @nowUtc,
                   DecidedByWorkerKey = (SELECT TOP (1) VendorWorkerKey FROM app.VendorWorker WHERE RelationshipKey = @rel AND OrganizationKey = @org)
            WHERE PublicId = @jobId AND OrganizationKey = @org AND StatusCode = N'OFFERED' AND OfferedUntil >= @today
            """, new { jobId, reasonCode, rel = x.RelKey, org = x.OrgKey, nowUtc, today = today.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> AssignAsync(long userKey, Guid? relationshipId, Guid jobId, Guid workerId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return false;
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.CrewJob SET AssignedWorkerKey = (SELECT VendorWorkerKey FROM app.VendorWorker WHERE PublicId = @workerId AND OrganizationKey = @org)
            WHERE PublicId = @jobId AND OrganizationKey = @org AND StatusCode IN (N'OFFERED', N'ACCEPTED')
              AND EXISTS (SELECT 1 FROM app.VendorWorker WHERE PublicId = @workerId AND OrganizationKey = @org)
              AND NOT EXISTS (SELECT 1 FROM app.CrewJobVisit v WHERE v.CrewJobKey = app.CrewJob.CrewJobKey)
            """, new { jobId, workerId, org = x.OrgKey }, cancellationToken: ct)) > 0;
    }

    public async Task<bool> AskAsync(long userKey, Guid? relationshipId, Guid jobId, string senderGivenName, string topic, string? note, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return false;
        return await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.CrewJobMessage (CrewJobKey, SideCode, SenderGivenName, QuestionCode, Note, CreatedAtUtc)
            SELECT j.CrewJobKey, N'VENDOR', @senderGivenName, @topic, @note, @nowUtc
            FROM app.CrewJob j WHERE j.PublicId = @jobId AND j.OrganizationKey = @org AND j.StatusCode IN (N'OFFERED', N'ACCEPTED')
            """, new { jobId, senderGivenName, topic, note, nowUtc, org = x.OrgKey }, cancellationToken: ct)) > 0;
    }
}