using Dapper;

namespace CampusInsights.Api.Data;

public sealed class CrewFieldJobRow
{
    public Guid PublicId { get; set; }
    public string WorkOrderCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string? UnitCode { get; set; }
    public string CategoryCode { get; set; } = "";
    public string Summary { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime OfferedUntil { get; set; }
    public Guid? AssignedWorkerId { get; set; }
    public string? VisitStatusCode { get; set; }
    public string? ExceptionCode { get; set; }
    public DateTime? ArrivedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? LastDecision { get; set; }
    public string? LastReasonCode { get; set; }
    public DateTime? LastReviewedAtUtc { get; set; }
}

public sealed class CrewFieldLineRow
{
    public Guid PublicId { get; set; }
    public string KindCode { get; set; } = "";
    public string? ItemCode { get; set; }
    public decimal Quantity { get; set; }
}

public sealed record CrewFieldRows(Guid? OwnWorkerId, CrewFieldJobRow Job, IReadOnlyList<string> Checks, IReadOnlyList<CrewFieldLineRow> Lines, IReadOnlyList<string> Samples);

public interface ICrewFieldStore
{
    /// <summary>One job of the person's own company (the crew relationship in force) with its visit, checklist, lines and evidence. Null when there is no such relationship or the job is not the company's.</summary>
    Task<CrewFieldRows?> LoadAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records arrival (or resumes a blocked visit) on an accepted job assigned to the person. False when that is not so any more.</summary>
    Task<bool> ArriveAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, CancellationToken ct);
    Task<bool> SetCheckAsync(long userKey, Guid? relationshipId, Guid jobId, string itemCode, bool done, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddLineAsync(long userKey, Guid? relationshipId, Guid jobId, string kind, string? itemCode, decimal quantity, int maxLines, DateTime nowUtc, CancellationToken ct);
    Task<bool> RemoveLineAsync(long userKey, Guid? relationshipId, Guid jobId, Guid lineId, DateTime nowUtc, CancellationToken ct);
    Task<bool> AddEvidenceAsync(long userKey, Guid? relationshipId, Guid jobId, string sampleCode, DateTime nowUtc, CancellationToken ct);
    Task<bool> BlockAsync(long userKey, Guid? relationshipId, Guid jobId, string reasonCode, DateTime nowUtc, CancellationToken ct);
    /// <summary>Hands the job over for review. The checklist, labour and before and after evidence are checked again here.</summary>
    Task<bool> CompleteAsync(long userKey, Guid? relationshipId, Guid jobId, int checklistCount, DateTime nowUtc, CancellationToken ct);
    /// <summary>The condition checks recorded on this job by the caller's company.</summary>
    Task<FieldCheckRows> ConditionChecksAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, CancellationToken ct);
    /// <summary>False when the job is no longer the person's to work, they are not on site, or its work order names no unit.</summary>
    Task<bool> AddConditionCheckAsync(long userKey, Guid? relationshipId, Guid jobId, string kind, IReadOnlyList<(string Item, string Condition)> answers, DateOnly asOf, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperCrewFieldStore(IDbConnectionFactory db) : ICrewFieldStore
{
    private const string Resolve = """
        SELECT TOP (1) r.RelationshipKey AS RelKey, r.OrganizationKey AS OrgKey
        FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey = r.OrganizationKey AND o.OrganizationTypeCode = N'VENDOR'
        WHERE r.AppUserKey = @userKey AND r.ProductCode = N'crew' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
          AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
        ORDER BY r.StartUtc, r.RelationshipKey
        """;

    /// <summary>The job of the company that is accepted and assigned to the person's own worker row, and nothing else.</summary>
    private const string OwnJob = """
        DECLARE @job BIGINT = (SELECT j.CrewJobKey FROM app.CrewJob j JOIN app.VendorWorker w ON w.VendorWorkerKey = j.AssignedWorkerKey
                               WHERE j.PublicId = @jobId AND j.OrganizationKey = @org AND j.StatusCode = N'ACCEPTED' AND w.RelationshipKey = @rel);
        DECLARE @n INT = 0;
        """;

    private const string OnSite = "@job IS NOT NULL AND EXISTS(SELECT 1 FROM app.CrewJobVisit WHERE CrewJobKey = @job AND StatusCode = N'ARRIVED')";

    private static Task<(long RelKey, long OrgKey)?> ResolveAsync(System.Data.Common.DbConnection c, long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) =>
        c.QuerySingleOrDefaultAsync<(long RelKey, long OrgKey)?>(new CommandDefinition(Resolve, new { userKey, relationshipId, nowUtc }, cancellationToken: ct));

    private async Task<bool> RunAsync(long userKey, Guid? relationshipId, DateTime nowUtc, string body, object args, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return false;
        var p = new DynamicParameters(args);
        p.Add("rel", x.RelKey);
        p.Add("org", x.OrgKey);
        p.Add("nowUtc", nowUtc);
        return await c.QuerySingleAsync<int>(new CommandDefinition(OwnJob + body + "\nSELECT @n;", p, cancellationToken: ct)) > 0;
    }

    public async Task<CrewFieldRows?> LoadAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return null;
        var own = await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT TOP (1) PublicId FROM app.VendorWorker WHERE RelationshipKey = @rel AND OrganizationKey = @org", new { rel = x.RelKey, org = x.OrgKey }, cancellationToken: ct));
        var job = await c.QuerySingleOrDefaultAsync<CrewFieldJobRow>(new CommandDefinition("""
            SELECT j.PublicId, w.WorkOrderCode, p.PropertyName, u.UnitCode, w.CategoryCode, w.Summary, j.StatusCode, j.OfferedUntil, a.PublicId AS AssignedWorkerId,
                   v.StatusCode AS VisitStatusCode, v.ExceptionCode, v.ArrivedAtUtc, v.CompletedAtUtc,
                   lr.DecisionCode AS LastDecision, lr.ReasonCode AS LastReasonCode, lr.ReviewedAtUtc AS LastReviewedAtUtc
            FROM app.CrewJob j
            JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
            JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
            LEFT JOIN dw.DimUnit u ON u.UnitKey = w.UnitKey
            LEFT JOIN app.VendorWorker a ON a.VendorWorkerKey = j.AssignedWorkerKey
            LEFT JOIN app.CrewJobVisit v ON v.CrewJobKey = j.CrewJobKey
            OUTER APPLY (SELECT TOP (1) r.DecisionCode, r.ReasonCode, r.ReviewedAtUtc FROM app.CrewJobReview r WHERE r.CrewJobKey = j.CrewJobKey ORDER BY r.ReviewedAtUtc DESC, r.CrewJobReviewKey DESC) lr
            WHERE j.PublicId = @jobId AND j.OrganizationKey = @org
            """, new { jobId, org = x.OrgKey }, cancellationToken: ct));
        if (job is null) return null;
        var checks = (await c.QueryAsync<string>(new CommandDefinition(
            "SELECT k.ItemCode FROM app.CrewJobCheck k JOIN app.CrewJob j ON j.CrewJobKey = k.CrewJobKey WHERE j.PublicId = @jobId AND j.OrganizationKey = @org ORDER BY k.CrewJobCheckKey",
            new { jobId, org = x.OrgKey }, cancellationToken: ct))).ToList();
        var lines = (await c.QueryAsync<CrewFieldLineRow>(new CommandDefinition(
            "SELECT l.PublicId, l.KindCode, l.ItemCode, l.Quantity FROM app.CrewJobLine l JOIN app.CrewJob j ON j.CrewJobKey = l.CrewJobKey WHERE j.PublicId = @jobId AND j.OrganizationKey = @org ORDER BY l.CrewJobLineKey",
            new { jobId, org = x.OrgKey }, cancellationToken: ct))).ToList();
        var samples = (await c.QueryAsync<string>(new CommandDefinition(
            "SELECT e.SampleCode FROM app.CrewJobEvidence e JOIN app.CrewJob j ON j.CrewJobKey = e.CrewJobKey WHERE j.PublicId = @jobId AND j.OrganizationKey = @org ORDER BY e.CrewJobEvidenceKey",
            new { jobId, org = x.OrgKey }, cancellationToken: ct))).ToList();
        return new CrewFieldRows(own, job, checks, lines, samples);
    }

    public Task<bool> ArriveAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, CancellationToken ct) => RunAsync(userKey, relationshipId, nowUtc, """
        IF @job IS NOT NULL
        BEGIN
          IF NOT EXISTS(SELECT 1 FROM app.CrewJobVisit WHERE CrewJobKey = @job)
          BEGIN
            INSERT INTO app.CrewJobVisit (CrewJobKey, StatusCode, ArrivedAtUtc, ArrivedByWorkerKey, UpdatedAtUtc)
            SELECT @job, N'ARRIVED', @nowUtc, w.VendorWorkerKey, @nowUtc FROM app.VendorWorker w WHERE w.RelationshipKey = @rel AND w.OrganizationKey = @org;
            SET @n = @@ROWCOUNT;
          END
          ELSE
          BEGIN
            UPDATE app.CrewJobVisit SET StatusCode = N'ARRIVED', ExceptionCode = NULL, ExceptionAtUtc = NULL, UpdatedAtUtc = @nowUtc WHERE CrewJobKey = @job AND StatusCode = N'BLOCKED';
            SET @n = @@ROWCOUNT;
          END
        END
        """, new { jobId }, ct);

    public Task<bool> SetCheckAsync(long userKey, Guid? relationshipId, Guid jobId, string itemCode, bool done, DateTime nowUtc, CancellationToken ct) => RunAsync(userKey, relationshipId, nowUtc, $$"""
        IF {{OnSite}}
        BEGIN
          IF @done = 1 AND NOT EXISTS(SELECT 1 FROM app.CrewJobCheck WHERE CrewJobKey = @job AND ItemCode = @itemCode)
            INSERT INTO app.CrewJobCheck (CrewJobKey, ItemCode, DoneAtUtc) VALUES (@job, @itemCode, @nowUtc);
          IF @done = 0 DELETE FROM app.CrewJobCheck WHERE CrewJobKey = @job AND ItemCode = @itemCode;
          UPDATE app.CrewJobVisit SET UpdatedAtUtc = @nowUtc WHERE CrewJobKey = @job;
          SET @n = @@ROWCOUNT;
        END
        """, new { jobId, itemCode, done }, ct);

    public Task<bool> AddLineAsync(long userKey, Guid? relationshipId, Guid jobId, string kind, string? itemCode, decimal quantity, int maxLines, DateTime nowUtc, CancellationToken ct) => RunAsync(userKey, relationshipId, nowUtc, $$"""
        IF {{OnSite}} AND (SELECT COUNT(*) FROM app.CrewJobLine WHERE CrewJobKey = @job) < @maxLines
        BEGIN
          INSERT INTO app.CrewJobLine (CrewJobKey, KindCode, ItemCode, Quantity, AddedAtUtc) VALUES (@job, @kind, @itemCode, @quantity, @nowUtc);
          SET @n = @@ROWCOUNT;
        END
        """, new { jobId, kind, itemCode, quantity, maxLines }, ct);

    public Task<bool> RemoveLineAsync(long userKey, Guid? relationshipId, Guid jobId, Guid lineId, DateTime nowUtc, CancellationToken ct) => RunAsync(userKey, relationshipId, nowUtc, $$"""
        IF {{OnSite}}
        BEGIN
          DELETE FROM app.CrewJobLine WHERE CrewJobKey = @job AND PublicId = @lineId;
          SET @n = @@ROWCOUNT;
        END
        """, new { jobId, lineId }, ct);

    public Task<bool> AddEvidenceAsync(long userKey, Guid? relationshipId, Guid jobId, string sampleCode, DateTime nowUtc, CancellationToken ct) => RunAsync(userKey, relationshipId, nowUtc, $$"""
        IF {{OnSite}}
        BEGIN
          IF NOT EXISTS(SELECT 1 FROM app.CrewJobEvidence WHERE CrewJobKey = @job AND SampleCode = @sampleCode)
            INSERT INTO app.CrewJobEvidence (CrewJobKey, SampleCode, AddedAtUtc) VALUES (@job, @sampleCode, @nowUtc);
          SET @n = 1;
        END
        """, new { jobId, sampleCode }, ct);

    public Task<bool> BlockAsync(long userKey, Guid? relationshipId, Guid jobId, string reasonCode, DateTime nowUtc, CancellationToken ct) => RunAsync(userKey, relationshipId, nowUtc, """
        IF @job IS NOT NULL
        BEGIN
          UPDATE app.CrewJobVisit SET StatusCode = N'BLOCKED', ExceptionCode = @reasonCode, ExceptionAtUtc = @nowUtc, UpdatedAtUtc = @nowUtc WHERE CrewJobKey = @job AND StatusCode = N'ARRIVED';
          SET @n = @@ROWCOUNT;
        END
        """, new { jobId, reasonCode }, ct);

    public Task<bool> CompleteAsync(long userKey, Guid? relationshipId, Guid jobId, int checklistCount, DateTime nowUtc, CancellationToken ct) => RunAsync(userKey, relationshipId, nowUtc, """
        IF @job IS NOT NULL
           AND (SELECT COUNT(*) FROM app.CrewJobCheck WHERE CrewJobKey = @job) = @checklistCount
           AND EXISTS(SELECT 1 FROM app.CrewJobLine WHERE CrewJobKey = @job AND KindCode = N'LABOUR')
           AND EXISTS(SELECT 1 FROM app.CrewJobEvidence WHERE CrewJobKey = @job AND SampleCode IN (N'BEFORE_WIDE', N'BEFORE_CLOSE'))
           AND EXISTS(SELECT 1 FROM app.CrewJobEvidence WHERE CrewJobKey = @job AND SampleCode IN (N'AFTER_WIDE', N'AFTER_CLOSE'))
        BEGIN
          UPDATE app.CrewJobVisit SET StatusCode = N'COMPLETED', CompletedAtUtc = @nowUtc, UpdatedAtUtc = @nowUtc WHERE CrewJobKey = @job AND StatusCode = N'ARRIVED';
          SET @n = @@ROWCOUNT;
        END
        """, new { jobId, checklistCount }, ct);

    public async Task<FieldCheckRows> ConditionChecksAsync(long userKey, Guid? relationshipId, Guid jobId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await ResolveAsync(c, userKey, relationshipId, nowUtc, ct) is not { } x) return new FieldCheckRows([], []);
        var checks = (await c.QueryAsync<FieldCheckRow>(new CommandDefinition($"""
            SELECT f.PublicId, p.PublicId AS PropertyId, p.PropertyName, u.UnitCode, f.KindCode, f.BusinessDate, a.DisplayName AS ByName
            FROM app.FieldCheck f JOIN app.CrewJob j ON j.CrewJobKey = f.CrewJobKey
            JOIN dw.DimProperty p ON p.PropertyKey = f.PropertyKey JOIN dw.DimUnit u ON u.UnitKey = f.UnitKey JOIN app.AppUser a ON a.AppUserKey = f.ByUserKey
            WHERE j.PublicId = @jobId AND j.OrganizationKey = @org
            ORDER BY f.FieldCheckKey DESC
            """, new { jobId, org = x.OrgKey }, cancellationToken: ct))).ToList();
        var items = (await c.QueryAsync<FieldCheckItemRow>(new CommandDefinition(
            "SELECT f.PublicId AS CheckId, i.ItemCode, i.ConditionCode FROM app.FieldCheckItem i JOIN app.FieldCheck f ON f.FieldCheckKey = i.FieldCheckKey JOIN app.CrewJob j ON j.CrewJobKey = f.CrewJobKey WHERE j.PublicId = @jobId AND j.OrganizationKey = @org",
            new { jobId, org = x.OrgKey }, cancellationToken: ct))).ToList();
        return new FieldCheckRows(checks, items);
    }

    public Task<bool> AddConditionCheckAsync(long userKey, Guid? relationshipId, Guid jobId, string kind, IReadOnlyList<(string Item, string Condition)> answers, DateOnly asOf, DateTime nowUtc, CancellationToken ct)
    {
        var values = new DynamicParameters(new { jobId, kind, userKey, asOf });
        var rows = new List<string>();
        for (var i = 0; i < answers.Count; i++)
        {
            rows.Add($"(@item{i}, @condition{i})");
            values.Add($"item{i}", answers[i].Item);
            values.Add($"condition{i}", answers[i].Condition);
        }
        // Only the parameter names are built here; every value is sent as a parameter.
        return RunAsync(userKey, relationshipId, nowUtc, $"""
            IF {OnSite}
            BEGIN
              SET XACT_ABORT ON;
              BEGIN TRANSACTION;
              INSERT INTO app.FieldCheck(PropertyKey, UnitKey, KindCode, CrewJobKey, ByUserKey, BusinessDate, CreatedAtUtc)
              SELECT w.PropertyKey, w.UnitKey, @kind, j.CrewJobKey, @userKey, @asOf, @nowUtc
              FROM app.CrewJob j JOIN dw.FactWorkOrder w ON w.WorkOrderKey = j.WorkOrderKey
              WHERE j.CrewJobKey = @job AND w.UnitKey IS NOT NULL;
              SET @n = @@ROWCOUNT;
              DECLARE @check BIGINT = SCOPE_IDENTITY();
              IF @n > 0 INSERT INTO app.FieldCheckItem(FieldCheckKey, ItemCode, ConditionCode) SELECT @check, v.ItemCode, v.ConditionCode FROM (VALUES {string.Join(", ", rows)}) v(ItemCode, ConditionCode);
              COMMIT;
            END
            """, values, ct);
    }
}
