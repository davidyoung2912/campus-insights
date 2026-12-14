using System.Data.Common;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class TurnBoardRow
{
    public Guid TurnId { get; set; }
    public string UnitCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public string SeasonCode { get; set; } = "";
    public string StageCode { get; set; } = "";
    public DateOnly StageEnteredDate { get; set; }
    public DateOnly MoveInDate { get; set; }
    public string? VendorCode { get; set; }
    public string? VendorName { get; set; }
    public int FailedInspections { get; set; }
    public int FloorNumber { get; set; }
    public DateOnly MoveOutDate { get; set; }
}

public sealed class VendorRow
{
    public string VendorCode { get; set; } = "";
    public string VendorName { get; set; } = "";
}

/// <summary>One turn for the readiness read: the property by public id and code, never a key, and no unit or person.</summary>
public sealed class TurnCaseRow
{
    public Guid PropertyId { get; set; }
    public string PropertyCode { get; set; } = "";
    public string PropertyName { get; set; } = "";
    public string StageCode { get; set; } = "";
    public DateOnly MoveInDate { get; set; }
    public int FailedInspections { get; set; }
    public bool HasVendor { get; set; }
}

public sealed record TurnSheet(string PropertyName, IReadOnlyList<TurnBoardRow> Items, IReadOnlyList<VendorRow> Vendors);

public sealed class TriageRow
{
    public Guid WorkOrderId { get; set; }
    public string WorkOrderCode { get; set; } = "";
    public string? UnitCode { get; set; }
    public string CategoryCode { get; set; } = "";
    public string PriorityCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateOnly OpenedDate { get; set; }
    public string? VendorCode { get; set; }
    public bool Triaged { get; set; }
}

public sealed class EquipmentRow
{
    public Guid EquipmentId { get; set; }
    public string EquipmentCode { get; set; } = "";
    public string BuildingCode { get; set; } = "";
    public string SystemCode { get; set; } = "";
    public int InstallYear { get; set; }
    public int ExpectedLifeYears { get; set; }
    public DateOnly? WarrantyEndDate { get; set; }
    public int ConditionScore { get; set; }
    public decimal ReplacementCost { get; set; }
    public int Repairs { get; set; }
    public decimal RepairCost { get; set; }
}

public sealed class PreventiveRow
{
    public Guid TaskId { get; set; }
    public string EquipmentCode { get; set; } = "";
    public string SystemCode { get; set; } = "";
    public DateOnly DueDate { get; set; }
}

public sealed record MaintenanceSheet(string PropertyName, string? CurrencyCode, IReadOnlyList<TriageRow> Queue, IReadOnlyList<EquipmentRow> Equipment, IReadOnlyList<PreventiveRow> Preventive,
    IReadOnlyList<VendorRow> Vendors, IReadOnlyList<CampusInsights.Api.Metrics.RecentWork>? Recent = null, IReadOnlyList<CampusInsights.Api.Metrics.PreventiveDay>? Visits = null);

public enum TurnResult { Ok, NotFound, Conflict, NoAccount, BadVendor }

public interface ITurnStore
{
    Task<TurnSheet?> BoardAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    /// <summary>Every turn on the boards of the active properties the person may see (Phase 27 C8b), for the readiness comparison across properties.</summary>
    Task<IReadOnlyList<TurnCaseRow>> TurnCasesAsync(long userKey, DateTime now, CancellationToken ct);
    /// <summary>Moves the turn from the stage the caller saw. <paramref name="next"/> gives the stage that follows, or null when there is none.</summary>
    Task<(TurnResult Result, Guid? PropertyId)> AdvanceAsync(long userKey, DateTime now, DateOnly today, Guid turnId, Func<string, string?> next, CancellationToken ct);
    Task<(TurnResult Result, Guid? PropertyId)> FailInspectionAsync(long userKey, DateTime now, DateOnly today, Guid turnId, CancellationToken ct);
    Task<(TurnResult Result, Guid? PropertyId)> SetVendorAsync(long userKey, DateTime now, Guid turnId, string vendorCode, CancellationToken ct);
    /// <summary>Raises a damage charge on the unit's resident account, due in 14 days.</summary>
    Task<(TurnResult Result, Guid? PropertyId)> DamageChargeAsync(long userKey, DateTime now, DateOnly today, Guid turnId, decimal amount, CancellationToken ct);

    Task<MaintenanceSheet?> MaintenanceAsync(long userKey, DateTime now, DateOnly horizon, DateOnly repairsFrom, Guid propertyId, CancellationToken ct);
    Task<(TurnResult Result, Guid? PropertyId)> TriageAsync(long userKey, DateTime now, Guid workOrderId, string priority, string status, string? vendorCode, CancellationToken ct);
    Task<(TurnResult Result, Guid? PropertyId)> CompletePreventiveAsync(long userKey, DateTime now, DateOnly today, Guid taskId, CancellationToken ct);
}

public sealed class DapperTurnStore(IDbConnectionFactory db) : ITurnStore
{
    private sealed class RecentRow
    {
        public string BuildingCode { get; set; } = "";
        public string UnitCode { get; set; } = "";
        public string CategoryCode { get; set; } = "";
        public int Orders { get; set; }
    }

    private sealed class VisitRow
    {
        public DateOnly DueDate { get; set; }
        public int Due { get; set; }
        public int Missed { get; set; }
    }

    private sealed class TurnRef
    {
        public long TurnBoardItemKey { get; set; }
        public long UnitKey { get; set; }
        public long PropertyKey { get; set; }
        public Guid PropertyId { get; set; }
        public string StageCode { get; set; } = "";
    }

    private static Task<TurnRef?> FindAsync(DbConnection c, DbTransaction tx, long userKey, DateTime now, Guid turnId, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<TurnRef?>(new CommandDefinition("""
            SELECT i.TurnBoardItemKey, i.UnitKey, i.PropertyKey, p.PublicId AS PropertyId, i.StageCode FROM app.TurnBoardItem i
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = i.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = i.PropertyKey
            WHERE i.PublicId = @turnId
            """, new { userKey, now, turnId }, tx, cancellationToken: ct));

    private static Task EventAsync(DbConnection c, DbTransaction tx, long itemKey, string stage, string code, DateOnly today, long userKey, CancellationToken ct)
        => c.ExecuteAsync(new CommandDefinition("INSERT INTO app.TurnStageEvent(TurnBoardItemKey, StageCode, EventCode, EventDate, AppUserKey) VALUES(@itemKey, @stage, @code, @today, @userKey)",
            new { itemKey, stage, code, today, userKey }, tx, cancellationToken: ct));

    private static async Task<List<VendorRow>> VendorsAsync(DbConnection c, CancellationToken ct)
        => (await c.QueryAsync<VendorRow>(new CommandDefinition("SELECT VendorCode, VendorName FROM dw.DimVendor ORDER BY VendorName", cancellationToken: ct))).ToList();

    public async Task<TurnSheet?> BoardAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = await VisibleProperty.FindAsync(c, null, userKey, now, propertyId, ct);
        if (p is null) return null;
        var items = (await c.QueryAsync<TurnBoardRow>(new CommandDefinition("""
            SELECT i.PublicId AS TurnId, u.UnitCode, b.BuildingCode, i.SeasonCode, i.StageCode, i.StageEnteredDate, i.MoveInDate, v.VendorCode, v.VendorName, i.FailedInspections, CAST(u.FloorNumber AS INT) AS FloorNumber, i.MoveOutDate
            FROM app.TurnBoardItem i JOIN dw.DimUnit u ON u.UnitKey = i.UnitKey JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
            LEFT JOIN dw.DimVendor v ON v.VendorKey = i.VendorKey
            WHERE i.PropertyKey = @propertyKey ORDER BY i.MoveInDate, u.UnitCode
            """, new { propertyKey = p.PropertyKey }, cancellationToken: ct))).ToList();
        return new TurnSheet(p.PropertyName, items, await VendorsAsync(c, ct));
    }

    public async Task<IReadOnlyList<TurnCaseRow>> TurnCasesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<TurnCaseRow>(new CommandDefinition("""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, i.StageCode, i.MoveInDate, i.FailedInspections, CAST(CASE WHEN i.VendorKey IS NULL THEN 0 ELSE 1 END AS BIT) AS HasVendor
            FROM app.TurnBoardItem i JOIN dw.DimProperty p ON p.PropertyKey = i.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = i.PropertyKey
            WHERE p.IsActive = 1 ORDER BY p.PropertyCode
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<(TurnResult Result, Guid? PropertyId)> AdvanceAsync(long userKey, DateTime now, DateOnly today, Guid turnId, Func<string, string?> next, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var t = await FindAsync(c, tx, userKey, now, turnId, ct);
        if (t is null) return (TurnResult.NotFound, null);
        var to = next(t.StageCode);
        if (to is null) return (TurnResult.Conflict, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.TurnBoardItem SET StageCode = @to, StageEnteredDate = @today, VendorKey = NULL WHERE TurnBoardItemKey = @key AND StageCode = @from
            """, new { to, today, key = t.TurnBoardItemKey, from = t.StageCode }, tx, cancellationToken: ct));
        if (rows != 1) return (TurnResult.Conflict, null);
        await EventAsync(c, tx, t.TurnBoardItemKey, to, "ENTERED", today, userKey, ct);
        await tx.CommitAsync(ct);
        return (TurnResult.Ok, t.PropertyId);
    }

    public async Task<(TurnResult Result, Guid? PropertyId)> FailInspectionAsync(long userKey, DateTime now, DateOnly today, Guid turnId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var t = await FindAsync(c, tx, userKey, now, turnId, ct);
        if (t is null) return (TurnResult.NotFound, null);
        if (t.StageCode is not ("INSPECT" or "SIGN_OFF")) return (TurnResult.Conflict, null);
        // A failed inspection sends the unit back to repair.
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.TurnBoardItem SET StageCode = N'REPAIR', StageEnteredDate = @today, VendorKey = NULL, FailedInspections = FailedInspections + 1 WHERE TurnBoardItemKey = @key
            """, new { today, key = t.TurnBoardItemKey }, tx, cancellationToken: ct));
        await EventAsync(c, tx, t.TurnBoardItemKey, t.StageCode, "FAILED_INSPECTION", today, userKey, ct);
        await tx.CommitAsync(ct);
        return (TurnResult.Ok, t.PropertyId);
    }

    public async Task<(TurnResult Result, Guid? PropertyId)> SetVendorAsync(long userKey, DateTime now, Guid turnId, string vendorCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var t = await FindAsync(c, tx, userKey, now, turnId, ct);
        if (t is null) return (TurnResult.NotFound, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE i SET VendorKey = v.VendorKey FROM app.TurnBoardItem i JOIN dw.DimVendor v ON v.VendorCode = @vendorCode WHERE i.TurnBoardItemKey = @key
            """, new { vendorCode, key = t.TurnBoardItemKey }, tx, cancellationToken: ct));
        if (rows != 1) return (TurnResult.BadVendor, null);
        await tx.CommitAsync(ct);
        return (TurnResult.Ok, t.PropertyId);
    }

    public async Task<(TurnResult Result, Guid? PropertyId)> DamageChargeAsync(long userKey, DateTime now, DateOnly today, Guid turnId, decimal amount, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var t = await FindAsync(c, tx, userKey, now, turnId, ct);
        if (t is null) return (TurnResult.NotFound, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.ResidentCharge(ResidentAccountKey, PropertyKey, ChargeTypeCode, DueDate, Amount)
            SELECT TOP (1) a.ResidentAccountKey, a.PropertyKey, N'DAMAGE', DATEADD(DAY, 14, @today), @amount
            FROM dw.DimResidentAccount a WHERE a.UnitKey = @unitKey ORDER BY a.ResidentAccountKey
            """, new { today, amount, unitKey = t.UnitKey }, tx, cancellationToken: ct));
        if (rows != 1) return (TurnResult.NoAccount, null);
        await EventAsync(c, tx, t.TurnBoardItemKey, t.StageCode, "DAMAGE_CHARGE", today, userKey, ct);
        await tx.CommitAsync(ct);
        return (TurnResult.Ok, t.PropertyId);
    }

    public async Task<MaintenanceSheet?> MaintenanceAsync(long userKey, DateTime now, DateOnly horizon, DateOnly repairsFrom, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var p = await VisibleProperty.FindAsync(c, null, userKey, now, propertyId, ct);
        if (p is null) return null;
        var args = new { propertyKey = p.PropertyKey, horizon, repairsFrom };
        // Triage is an overlay: its values win over the work order's own, which the API never changes.
        var queue = (await c.QueryAsync<TriageRow>(new CommandDefinition("""
            SELECT w.PublicId AS WorkOrderId, w.WorkOrderCode, u.UnitCode, w.CategoryCode, COALESCE(t.PriorityCode, w.PriorityCode) AS PriorityCode,
                   COALESCE(t.StatusCode, w.StatusCode) AS StatusCode, d.DateValue AS OpenedDate, v.VendorCode, CAST(CASE WHEN t.WorkOrderKey IS NULL THEN 0 ELSE 1 END AS BIT) AS Triaged
            FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey
            LEFT JOIN dw.DimUnit u ON u.UnitKey = w.UnitKey
            LEFT JOIN app.WorkOrderTriage t ON t.WorkOrderKey = w.WorkOrderKey
            LEFT JOIN dw.DimVendor v ON v.VendorKey = CASE WHEN t.WorkOrderKey IS NULL THEN w.VendorKey ELSE t.VendorKey END
            WHERE w.PropertyKey = @propertyKey AND COALESCE(t.StatusCode, w.StatusCode) IN (N'OPEN', N'IN_PROGRESS', N'ON_HOLD')
            ORDER BY CASE COALESCE(t.PriorityCode, w.PriorityCode) WHEN N'CRITICAL' THEN 0 WHEN N'HIGH' THEN 1 WHEN N'MEDIUM' THEN 2 ELSE 3 END, d.DateValue, w.WorkOrderKey
            """, args, cancellationToken: ct))).ToList();
        var equipment = (await c.QueryAsync<EquipmentRow>(new CommandDefinition("""
            SELECT e.PublicId AS EquipmentId, e.EquipmentCode, b.BuildingCode, e.SystemCode, CAST(e.InstallYear AS INT) AS InstallYear, CAST(e.ExpectedLifeYears AS INT) AS ExpectedLifeYears,
                   e.WarrantyEndDate, CAST(e.ConditionScore AS INT) AS ConditionScore, e.ReplacementCost, COALESCE(r.Repairs, 0) AS Repairs, COALESCE(r.RepairCost, 0) AS RepairCost
            FROM dw.DimEquipment e JOIN dw.DimBuilding b ON b.BuildingKey = e.BuildingKey
            OUTER APPLY (SELECT COUNT(*) AS Repairs, SUM(x.Cost) AS RepairCost FROM dw.FactEquipmentRepair x WHERE x.EquipmentKey = e.EquipmentKey AND x.RepairDate >= @repairsFrom) r
            WHERE e.PropertyKey = @propertyKey ORDER BY e.EquipmentCode
            """, args, cancellationToken: ct))).ToList();
        var preventive = (await c.QueryAsync<PreventiveRow>(new CommandDefinition("""
            SELECT t.PublicId AS TaskId, e.EquipmentCode, e.SystemCode, t.DueDate
            FROM app.PreventiveTask t JOIN dw.DimEquipment e ON e.EquipmentKey = t.EquipmentKey
            WHERE e.PropertyKey = @propertyKey AND t.CompletedDate IS NULL AND t.DueDate <= @horizon ORDER BY t.DueDate, e.EquipmentCode
            """, args, cancellationToken: ct))).ToList();
        var asOf = horizon.AddDays(-CampusInsights.Api.Metrics.TurnParameters.PreventiveHorizonDays);
        var recent = (await c.QueryAsync<RecentRow>(new CommandDefinition("""
            SELECT b.BuildingCode, u.UnitCode, w.CategoryCode, COUNT(*) AS Orders
            FROM dw.FactWorkOrder w JOIN dw.DimDate d ON d.DateKey = w.OpenedDateKey JOIN dw.DimUnit u ON u.UnitKey = w.UnitKey JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
            WHERE w.PropertyKey = @propertyKey AND w.StatusCode <> N'CANCELLED' AND d.DateValue > DATEADD(DAY, -90, @asOf) AND d.DateValue <= @asOf
            GROUP BY b.BuildingCode, u.UnitCode, w.CategoryCode
            """, new { propertyKey = p.PropertyKey, asOf }, cancellationToken: ct))).ToList();
        var visits = (await c.QueryAsync<VisitRow>(new CommandDefinition("""
            SELECT t.DueDate, COUNT(*) AS Due, SUM(CASE WHEN t.CompletedDate IS NULL OR t.CompletedDate > t.DueDate THEN 1 ELSE 0 END) AS Missed
            FROM app.PreventiveTask t JOIN dw.DimEquipment e ON e.EquipmentKey = t.EquipmentKey
            WHERE e.PropertyKey = @propertyKey AND t.DueDate > DATEADD(DAY, -182, @asOf) AND t.DueDate < @asOf GROUP BY t.DueDate
            """, new { propertyKey = p.PropertyKey, asOf }, cancellationToken: ct))).ToList();
        return new MaintenanceSheet(p.PropertyName, p.CurrencyCode, queue, equipment, preventive, await VendorsAsync(c, ct),
            recent.Select(r => new CampusInsights.Api.Metrics.RecentWork(r.BuildingCode, r.UnitCode, r.CategoryCode, r.Orders)).ToList(),
            visits.Select(v => new CampusInsights.Api.Metrics.PreventiveDay(v.DueDate, v.Due, v.Missed)).ToList());
    }

    private sealed class WorkOrderRef
    {
        public long WorkOrderKey { get; set; }
        public Guid PropertyId { get; set; }
    }

    public async Task<(TurnResult Result, Guid? PropertyId)> TriageAsync(long userKey, DateTime now, Guid workOrderId, string priority, string status, string? vendorCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var w = await c.QuerySingleOrDefaultAsync<WorkOrderRef?>(new CommandDefinition("""
            SELECT w.WorkOrderKey, p.PublicId AS PropertyId FROM dw.FactWorkOrder w
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = w.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = w.PropertyKey
            WHERE w.PublicId = @workOrderId
            """, new { userKey, now, workOrderId }, tx, cancellationToken: ct));
        if (w is null) return (TurnResult.NotFound, null);
        long? vendorKey = null;
        if (vendorCode is not null)
        {
            vendorKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT VendorKey FROM dw.DimVendor WHERE VendorCode = @vendorCode", new { vendorCode }, tx, cancellationToken: ct));
            if (vendorKey is null) return (TurnResult.BadVendor, null);
        }
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.WorkOrderTriage SET PriorityCode = @priority, StatusCode = @status, VendorKey = @vendorKey, UpdatedByUserKey = @userKey, UpdatedAtUtc = @now WHERE WorkOrderKey = @key;
            IF @@ROWCOUNT = 0 INSERT INTO app.WorkOrderTriage(WorkOrderKey, PriorityCode, StatusCode, VendorKey, UpdatedByUserKey, UpdatedAtUtc) VALUES(@key, @priority, @status, @vendorKey, @userKey, @now);
            """, new { key = w.WorkOrderKey, priority, status, vendorKey, userKey, now }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return (TurnResult.Ok, w.PropertyId);
    }

    public async Task<(TurnResult Result, Guid? PropertyId)> CompletePreventiveAsync(long userKey, DateTime now, DateOnly today, Guid taskId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var propertyId = await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            SELECT p.PublicId FROM app.PreventiveTask t JOIN dw.DimEquipment e ON e.EquipmentKey = t.EquipmentKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = e.PropertyKey JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey
            WHERE t.PublicId = @taskId
            """, new { userKey, now, taskId }, cancellationToken: ct));
        if (propertyId is null) return (TurnResult.NotFound, null);
        var rows = await c.ExecuteAsync(new CommandDefinition("UPDATE app.PreventiveTask SET CompletedDate = @today, CompletedByUserKey = @userKey WHERE PublicId = @taskId AND CompletedDate IS NULL",
            new { today, userKey, taskId }, cancellationToken: ct));
        return rows == 1 ? (TurnResult.Ok, propertyId) : (TurnResult.Conflict, null);
    }
}
