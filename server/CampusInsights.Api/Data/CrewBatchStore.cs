using Dapper;

namespace CampusInsights.Api.Data;

public sealed class CrewBatchRow
{
    public Guid Id { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string CompanyName { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public int FloorNumber { get; set; }
    public string PhaseCode { get; set; } = "";
    public DateOnly WorkDate { get; set; }
    public Guid LeadId { get; set; }
    public string LeadGivenName { get; set; } = "";
}

public sealed class CrewBatchUnitRow
{
    public Guid BatchId { get; set; }
    public Guid TurnId { get; set; }
    public string UnitCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string? ReasonCode { get; set; }
    public string TurnStage { get; set; } = "";
    public DateOnly MoveInDate { get; set; }
    public int FailedInspections { get; set; }
}

public sealed class CrewBatchCandidateRow
{
    public Guid TurnId { get; set; }
    public Guid PropertyId { get; set; }
    public string PropertyName { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public int FloorNumber { get; set; }
    public string UnitCode { get; set; } = "";
    public string TurnStage { get; set; } = "";
    public DateOnly MoveInDate { get; set; }
}

public sealed record CrewBatchRows(Guid? OwnWorkerId, IReadOnlyList<CrewBatchRow> Batches, IReadOnlyList<CrewBatchUnitRow> Units, IReadOnlyList<CrewBatchCandidateRow> Candidates);
public sealed record CrewBatchPropertyRows(IReadOnlyList<CrewBatchRow> Batches, IReadOnlyList<CrewBatchUnitRow> Units);

public interface ICrewBatchStore
{
    /// <summary>The batches of the company of the person's own crew relationship in force (recent or with open units), their units and the turns that could be batched. None when there is no such relationship. Who sees which batch is the service's rule.</summary>
    Task<CrewBatchRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateOnly today, int recentDays, CancellationToken ct);
    /// <summary>
    /// Plans a batch in one transaction and returns its public id, or null when anything no longer holds: the lead is of the company, the property is approved for it today, every turn is at that property,
    /// at a stage the phase can reach, in no open batch and on one building floor, and the lead's day stays within capacity. The turn board is never changed.
    /// </summary>
    Task<Guid?> CreateAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateOnly today, Guid propertyId, string phaseCode, DateOnly workDate, Guid leadId,
        IReadOnlyList<Guid> turnIds, IReadOnlyList<string> joinableStages, int leadDayCapacity, CancellationToken ct);
    /// <summary>Sets one unit of a batch of the person's own company. False when it is not so any more (no change, a done mark before the batch's day, or not found).</summary>
    Task<bool> SetUnitAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateOnly today, Guid batchId, Guid turnId, string status, string? reasonCode, CancellationToken ct);
    /// <summary>The batches at the properties the person may see (scope applied in SQL), recent or with open units, with their units.</summary>
    Task<CrewBatchPropertyRows> PropertyAsync(long userKey, DateTime nowUtc, DateOnly today, int recentDays, CancellationToken ct);
}

public sealed class DapperCrewBatchStore(IDbConnectionFactory db) : ICrewBatchStore
{
    private const string Resolve = """
        SELECT TOP (1) r.RelationshipKey, r.OrganizationKey
        FROM app.Relationship r JOIN app.Organization o ON o.OrganizationKey = r.OrganizationKey AND o.OrganizationTypeCode = N'VENDOR'
        WHERE r.AppUserKey = @userKey AND r.ProductCode = N'crew' AND r.StatusCode = N'ACTIVE' AND r.StartUtc <= @nowUtc AND (r.EndUtc IS NULL OR r.EndUtc > @nowUtc)
          AND (@relationshipId IS NULL OR r.PublicId = @relationshipId)
        ORDER BY r.StartUtc, r.RelationshipKey
        """;

    private const string BatchSelect = """
        SELECT b.PublicId AS Id, p.PublicId AS PropertyId, p.PropertyName, o.OrganizationName AS CompanyName, bl.BuildingCode, b.FloorNumber, b.PhaseCode, b.WorkDate, l.PublicId AS LeadId, l.GivenName AS LeadGivenName
        FROM app.CrewBatch b
        JOIN dw.DimProperty p ON p.PropertyKey = b.PropertyKey
        JOIN dw.DimBuilding bl ON bl.BuildingKey = b.BuildingKey
        JOIN app.Organization o ON o.OrganizationKey = b.OrganizationKey
        JOIN app.VendorWorker l ON l.VendorWorkerKey = b.LeadWorkerKey
        """;

    private const string Recent = """
        (b.WorkDate >= DATEADD(DAY, -@recentDays, @today) OR EXISTS (SELECT 1 FROM app.CrewBatchUnit x WHERE x.CrewBatchKey = b.CrewBatchKey AND x.StatusCode <> N'DONE'))
        """;

    private static async Task<List<CrewBatchUnitRow>> UnitsAsync(System.Data.Common.DbConnection c, Guid[] ids, CancellationToken ct)
    {
        if (ids.Length == 0) return [];
        return (await c.QueryAsync<CrewBatchUnitRow>(new CommandDefinition("""
            SELECT b.PublicId AS BatchId, t.PublicId AS TurnId, un.UnitCode, u.StatusCode, u.ReasonCode, t.StageCode AS TurnStage, t.MoveInDate, t.FailedInspections
            FROM app.CrewBatchUnit u
            JOIN app.CrewBatch b ON b.CrewBatchKey = u.CrewBatchKey
            JOIN app.TurnBoardItem t ON t.TurnBoardItemKey = u.TurnBoardItemKey
            JOIN dw.DimUnit un ON un.UnitKey = t.UnitKey
            WHERE b.PublicId IN @ids ORDER BY b.WorkDate, un.UnitCode
            """, new { ids }, cancellationToken: ct))).ToList();
    }

    public async Task<CrewBatchRows?> LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateOnly today, int recentDays, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await c.QuerySingleOrDefaultAsync<(long RelKey, long OrgKey)?>(new CommandDefinition(Resolve, new { userKey, relationshipId, nowUtc }, cancellationToken: ct)) is not { } x) return null;
        var own = await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition(
            "SELECT TOP (1) PublicId FROM app.VendorWorker WHERE RelationshipKey = @rel AND OrganizationKey = @org", new { rel = x.RelKey, org = x.OrgKey }, cancellationToken: ct));
        var batches = (await c.QueryAsync<CrewBatchRow>(new CommandDefinition(
            BatchSelect + " WHERE b.OrganizationKey = @org AND " + Recent + " ORDER BY b.WorkDate, bl.BuildingCode, b.FloorNumber, b.CrewBatchKey",
            new { org = x.OrgKey, today, recentDays }, cancellationToken: ct))).ToList();
        var units = await UnitsAsync(c, batches.Select(b => b.Id).ToArray(), ct);
        var candidates = (await c.QueryAsync<CrewBatchCandidateRow>(new CommandDefinition("""
            SELECT TOP (500) t.PublicId AS TurnId, p.PublicId AS PropertyId, p.PropertyName, bl.BuildingCode, CAST(un.FloorNumber AS INT) AS FloorNumber, un.UnitCode, t.StageCode AS TurnStage, t.MoveInDate
            FROM app.TurnBoardItem t
            JOIN dw.DimUnit un ON un.UnitKey = t.UnitKey
            JOIN dw.DimBuilding bl ON bl.BuildingKey = un.BuildingKey
            JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey
            JOIN app.VendorCoverage vc ON vc.OrganizationKey = @org AND vc.PropertyKey = t.PropertyKey AND (vc.ApprovedUntil IS NULL OR vc.ApprovedUntil >= @today)
            WHERE t.StageCode IN (N'INSPECT', N'REPAIR', N'PAINT', N'CLEAN', N'FURNISH')
              AND NOT EXISTS (SELECT 1 FROM app.CrewBatchUnit o WHERE o.TurnBoardItemKey = t.TurnBoardItemKey AND o.StatusCode <> N'DONE')
            ORDER BY p.PropertyName, bl.BuildingCode, un.FloorNumber, un.UnitCode
            """, new { org = x.OrgKey, today }, cancellationToken: ct))).ToList();
        return new CrewBatchRows(own, batches, units, candidates);
    }

    public async Task<Guid?> CreateAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateOnly today, Guid propertyId, string phaseCode, DateOnly workDate, Guid leadId,
        IReadOnlyList<Guid> turnIds, IReadOnlyList<string> joinableStages, int leadDayCapacity, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await c.QuerySingleOrDefaultAsync<(long RelKey, long OrgKey)?>(new CommandDefinition(Resolve, new { userKey, relationshipId, nowUtc }, cancellationToken: ct)) is not { } x) return null;
        await using var tx = await c.BeginTransactionAsync(ct);
        var id = await c.QuerySingleAsync<Guid?>(new CommandDefinition("""
            DECLARE @prop BIGINT = (SELECT p.PropertyKey FROM dw.DimProperty p
                                    JOIN app.VendorCoverage vc ON vc.PropertyKey = p.PropertyKey AND vc.OrganizationKey = @org AND (vc.ApprovedUntil IS NULL OR vc.ApprovedUntil >= @today)
                                    WHERE p.PublicId = @propertyId);
            DECLARE @lead BIGINT = (SELECT VendorWorkerKey FROM app.VendorWorker WHERE PublicId = @leadId AND OrganizationKey = @org);
            DECLARE @planner BIGINT = (SELECT TOP (1) VendorWorkerKey FROM app.VendorWorker WHERE RelationshipKey = @rel AND OrganizationKey = @org);
            DECLARE @units TABLE (TurnKey BIGINT PRIMARY KEY, BuildingKey BIGINT NOT NULL, FloorNumber INT NOT NULL);
            INSERT INTO @units (TurnKey, BuildingKey, FloorNumber)
            SELECT t.TurnBoardItemKey, un.BuildingKey, CAST(un.FloorNumber AS INT)
            FROM app.TurnBoardItem t WITH (UPDLOCK) JOIN dw.DimUnit un ON un.UnitKey = t.UnitKey
            WHERE t.PublicId IN @turnIds AND t.PropertyKey = @prop AND t.StageCode IN @stages
              AND NOT EXISTS (SELECT 1 FROM app.CrewBatchUnit o WHERE o.TurnBoardItemKey = t.TurnBoardItemKey AND o.StatusCode <> N'DONE');
            DECLARE @out UNIQUEIDENTIFIER = NULL;
            IF @prop IS NOT NULL AND @lead IS NOT NULL
               AND (SELECT COUNT(*) FROM @units) = @count
               AND (SELECT COUNT(DISTINCT BuildingKey) FROM @units) = 1 AND (SELECT COUNT(DISTINCT FloorNumber) FROM @units) = 1
               AND (SELECT COUNT(*) FROM app.CrewBatchUnit u JOIN app.CrewBatch b ON b.CrewBatchKey = u.CrewBatchKey WHERE b.LeadWorkerKey = @lead AND b.WorkDate = @workDate) + @count <= @leadCap
            BEGIN
              DECLARE @new UNIQUEIDENTIFIER = NEWID();
              INSERT INTO app.CrewBatch (PublicId, OrganizationKey, PropertyKey, BuildingKey, FloorNumber, PhaseCode, WorkDate, LeadWorkerKey, PlannedByWorkerKey, PlannedAtUtc)
              SELECT TOP (1) @new, @org, @prop, BuildingKey, FloorNumber, @phase, @workDate, @lead, @planner, @nowUtc FROM @units;
              INSERT INTO app.CrewBatchUnit (CrewBatchKey, TurnBoardItemKey, StatusCode, UpdatedAtUtc, UpdatedByWorkerKey)
              SELECT (SELECT CrewBatchKey FROM app.CrewBatch WHERE PublicId = @new), TurnKey, N'PENDING', @nowUtc, @planner FROM @units;
              SET @out = @new;
            END
            SELECT @out;
            """, new
        {
            org = x.OrgKey, rel = x.RelKey, today, propertyId, leadId, turnIds = turnIds.ToArray(), stages = joinableStages.ToArray(), count = turnIds.Count,
            phase = phaseCode, workDate, nowUtc, leadCap = leadDayCapacity,
        }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return id;
    }

    public async Task<bool> SetUnitAsync(long userKey, Guid? relationshipId, DateTime nowUtc, DateOnly today, Guid batchId, Guid turnId, string status, string? reasonCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (await c.QuerySingleOrDefaultAsync<(long RelKey, long OrgKey)?>(new CommandDefinition(Resolve, new { userKey, relationshipId, nowUtc }, cancellationToken: ct)) is not { } x) return false;
        return await c.ExecuteAsync(new CommandDefinition("""
            UPDATE u SET StatusCode = @status, ReasonCode = @reasonCode, UpdatedAtUtc = @nowUtc,
                   UpdatedByWorkerKey = (SELECT TOP (1) VendorWorkerKey FROM app.VendorWorker WHERE RelationshipKey = @rel AND OrganizationKey = @org)
            FROM app.CrewBatchUnit u
            JOIN app.CrewBatch b ON b.CrewBatchKey = u.CrewBatchKey
            JOIN app.TurnBoardItem t ON t.TurnBoardItemKey = u.TurnBoardItemKey
            WHERE b.PublicId = @batchId AND b.OrganizationKey = @org AND t.PublicId = @turnId
              AND (u.StatusCode <> @status OR ISNULL(u.ReasonCode, N'') <> ISNULL(@reasonCode, N''))
              AND (@status <> N'DONE' OR b.WorkDate <= @today)
            """, new { batchId, turnId, status, reasonCode, nowUtc, today, rel = x.RelKey, org = x.OrgKey }, cancellationToken: ct)) > 0;
    }

    public async Task<CrewBatchPropertyRows> PropertyAsync(long userKey, DateTime nowUtc, DateOnly today, int recentDays, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var batches = (await c.QueryAsync<CrewBatchRow>(new CommandDefinition(
            BatchSelect + " JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = b.PropertyKey WHERE " + Recent + " ORDER BY b.WorkDate, p.PropertyName, bl.BuildingCode, b.FloorNumber, b.CrewBatchKey",
            new { userKey, nowUtc, today, recentDays }, cancellationToken: ct))).ToList();
        return new CrewBatchPropertyRows(batches, await UnitsAsync(c, batches.Select(b => b.Id).ToArray(), ct));
    }
}
