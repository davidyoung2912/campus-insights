using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The read half, for the tool drawer.</summary>
public interface ITurnReader
{
    Task<TurnBoardData> BoardAsync(UserRecord user, Guid propertyId, CancellationToken ct);
    /// <param name="repairMonths">The window of equipment repairs summed: 12, 24 (the default) or 36 months. Anything else is a 400.</param>
    Task<MaintenanceData> MaintenanceAsync(UserRecord user, Guid propertyId, CancellationToken ct, int repairMonths = TurnParameters.RepairMonths);
}

public interface ITurnService : ITurnReader
{
    Task<TurnBoardData> AdvanceAsync(UserRecord user, Guid turnId, CancellationToken ct);
    Task<TurnBoardData> FailInspectionAsync(UserRecord user, Guid turnId, CancellationToken ct);
    Task<TurnBoardData> SetVendorAsync(UserRecord user, Guid turnId, TurnVendorRequest request, CancellationToken ct);
    Task<TurnBoardData> DamageChargeAsync(UserRecord user, Guid turnId, DamageChargeRequest request, CancellationToken ct);
    Task<MaintenanceData> TriageAsync(UserRecord user, Guid workOrderId, TriageRequest request, CancellationToken ct, int repairMonths = TurnParameters.RepairMonths);
    Task<MaintenanceData> CompletePreventiveAsync(UserRecord user, Guid taskId, CancellationToken ct, int repairMonths = TurnParameters.RepairMonths);
}

public sealed class TurnService(ITurnStore store, IAccessService access, IAuditLog audit, IClock clock) : ITurnService
{
    public const string TurnBasis = "A turn is at risk when its remaining stages, at two days each, need more days than are left before move-in. The dashboards' turn measures read a separate history.";
    public static string MaintenanceBasis(int repairMonths) => $"Triage is recorded alongside the work order and shown here; dashboard counts still read the source record. Repairs are the last {repairMonths} months.";
    public const int QueueSize = 100;

    private DateTime Now => clock.UtcNow;
    private DateOnly Today => clock.Today;
    private async Task<bool> CanWork(CancellationToken ct) => (await access.PermissionsAsync(ct)).Contains(PermissionCodes.TurnsWork);

    public async Task<TurnBoardData> BoardAsync(UserRecord user, Guid propertyId, CancellationToken ct)
    {
        var s = await store.BoardAsync(user.Id, Now, propertyId, ct) ?? throw ApiException.NotFound();
        var today = Today;
        var items = s.Items.Select(i => new TurnItemData(i.TurnId, i.UnitCode, i.BuildingCode, i.StageCode, Math.Max(today.DayNumber - i.StageEnteredDate.DayNumber, 0), i.MoveInDate,
            i.MoveInDate.DayNumber - today.DayNumber, TurnRisk.Risk(i.StageCode, i.MoveInDate, today), i.VendorCode, i.VendorName, i.FailedInspections, i.FloorNumber)).ToList();
        var curve = TurnRisk.Curve(s.Items.Select(i => (i.MoveInDate, i.StageCode == TurnRisk.Ready ? i.StageEnteredDate : (DateOnly?)null)).ToList(), today);
        return new TurnBoardData(propertyId, s.PropertyName, today, s.Items.FirstOrDefault()?.SeasonCode, items.Count, items.Count(i => i.RiskCode == TurnRisk.Ready), items.Count(i => i.RiskCode == TurnRisk.AtRisk),
            items.Count(i => i.RiskCode == TurnRisk.Late), items, curve, s.Vendors.Select(v => new VendorOption(v.VendorCode, v.VendorName)).ToList(), await CanWork(ct), TurnBasis,
            WorklistCharts.Turns(s.Items.Zip(items, (row, item) => new TurnShape(row.UnitCode, row.BuildingCode, row.FloorNumber, row.StageCode, item.RiskCode, row.MoveOutDate, row.MoveInDate, item.DaysInStage)).ToList(), today));
    }

    public async Task<TurnBoardData> AdvanceAsync(UserRecord user, Guid turnId, CancellationToken ct)
        => await Turned(user, turnId, await store.AdvanceAsync(user.Id, Now, Today, turnId, TurnRisk.Next, ct), "TURN_ADVANCED", ct);

    public async Task<TurnBoardData> FailInspectionAsync(UserRecord user, Guid turnId, CancellationToken ct)
        => await Turned(user, turnId, await store.FailInspectionAsync(user.Id, Now, Today, turnId, ct), "TURN_INSPECTION_FAILED", ct);

    public async Task<TurnBoardData> SetVendorAsync(UserRecord user, Guid turnId, TurnVendorRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.VendorCode)) throw Field("vendorCode", "Choose a vendor.");
        return await Turned(user, turnId, await store.SetVendorAsync(user.Id, Now, turnId, request.VendorCode.Trim(), ct), "TURN_VENDOR_SET", ct);
    }

    public async Task<TurnBoardData> DamageChargeAsync(UserRecord user, Guid turnId, DamageChargeRequest request, CancellationToken ct)
    {
        if (request.Amount is not (> 0 and <= 5000)) throw Field("amount", "Enter an amount from 1 to 5000.");
        return await Turned(user, turnId, await store.DamageChargeAsync(user.Id, Now, Today, turnId, request.Amount.Value, ct), "TURN_DAMAGE_CHARGED", ct);
    }

    public async Task<MaintenanceData> MaintenanceAsync(UserRecord user, Guid propertyId, CancellationToken ct, int repairMonths = TurnParameters.RepairMonths)
    {
        if (!TurnParameters.RepairMonthChoices.Contains(repairMonths)) throw ApiException.Invalid("repairMonths must be " + string.Join(", ", TurnParameters.RepairMonthChoices) + ".");
        var today = Today;
        var s = await store.MaintenanceAsync(user.Id, Now, today.AddDays(TurnParameters.PreventiveHorizonDays), today.AddMonths(-repairMonths), propertyId, ct) ?? throw ApiException.NotFound();
        var queue = s.Queue.Take(QueueSize).Select(w => new TriageItemData(w.WorkOrderId, w.WorkOrderCode, w.UnitCode, w.CategoryCode, w.PriorityCode, w.StatusCode, w.OpenedDate,
            Math.Max(today.DayNumber - w.OpenedDate.DayNumber, 0), w.VendorCode, w.Triaged)).ToList();
        var equipment = s.Equipment.Select(e => new EquipmentData(e.EquipmentId, e.EquipmentCode, e.BuildingCode, e.SystemCode, e.InstallYear, today.Year - e.InstallYear, e.ConditionScore, e.Repairs, e.RepairCost,
            e.ReplacementCost, e.WarrantyEndDate is { } w && w >= today, TurnRisk.ReplacementYear(e.InstallYear, e.ExpectedLifeYears, today.Year),
            TurnRisk.Watch(e.ConditionScore, e.InstallYear, e.ExpectedLifeYears, today.Year))).ToList();
        var preventive = s.Preventive.Select(t => new PreventiveData(t.TaskId, t.EquipmentCode, t.SystemCode, t.DueDate, Math.Max(today.DayNumber - t.DueDate.DayNumber, 0))).ToList();
        var plan = Enumerable.Range(today.Year, TurnParameters.PlanYears).Select(y => new ReplacementYearData(y, equipment.Count(e => e.ReplacementYear == y),
            equipment.Where(e => e.ReplacementYear == y).Sum(e => e.ReplacementCost))).ToList();
        return new MaintenanceData(propertyId, s.PropertyName, s.CurrencyCode, today, queue, s.Queue.Count, equipment, preventive, preventive.Count(p => p.OverdueDays > 0), plan,
            s.Vendors.Select(v => new VendorOption(v.VendorCode, v.VendorName)).ToList(), await CanWork(ct), MaintenanceBasis(repairMonths),
            WorklistCharts.Maintenance(equipment, s.Recent ?? [], s.Visits ?? [], today), repairMonths);
    }

    public async Task<MaintenanceData> TriageAsync(UserRecord user, Guid workOrderId, TriageRequest request, CancellationToken ct, int repairMonths = TurnParameters.RepairMonths)
    {
        if (!TurnParameters.RepairMonthChoices.Contains(repairMonths)) throw ApiException.Invalid("repairMonths must be " + string.Join(", ", TurnParameters.RepairMonthChoices) + ".");
        var priority = request.PriorityCode?.Trim().ToUpperInvariant();
        var status = request.StatusCode?.Trim().ToUpperInvariant();
        if (priority is null || !Lifecycle.Levels.Contains(priority)) throw Field("priorityCode", "Choose a priority.");
        if (status is not ("OPEN" or "IN_PROGRESS" or "ON_HOLD" or "COMPLETED" or "CANCELLED")) throw Field("statusCode", "Choose a status.");
        var vendor = string.IsNullOrWhiteSpace(request.VendorCode) ? null : request.VendorCode.Trim();
        var (result, propertyId) = await store.TriageAsync(user.Id, Now, workOrderId, priority, status, vendor, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "WORK_ORDER_TRIAGED", "WORK_ORDER", workOrderId, AuditOutcome.Success, new { priority, status }, ct);
        return await MaintenanceAsync(user, propertyId!.Value, ct, repairMonths);
    }

    public async Task<MaintenanceData> CompletePreventiveAsync(UserRecord user, Guid taskId, CancellationToken ct, int repairMonths = TurnParameters.RepairMonths)
    {
        if (!TurnParameters.RepairMonthChoices.Contains(repairMonths)) throw ApiException.Invalid("repairMonths must be " + string.Join(", ", TurnParameters.RepairMonthChoices) + ".");
        var (result, propertyId) = await store.CompletePreventiveAsync(user.Id, Now, Today, taskId, ct);
        Check(result);
        await audit.WriteAsync(user.ExternalSubject, "PREVENTIVE_COMPLETED", "PREVENTIVE_TASK", taskId, AuditOutcome.Success, null, ct);
        return await MaintenanceAsync(user, propertyId!.Value, ct, repairMonths);
    }

    private async Task<TurnBoardData> Turned(UserRecord user, Guid turnId, (TurnResult Result, Guid? PropertyId) outcome, string eventType, CancellationToken ct)
    {
        Check(outcome.Result);
        await audit.WriteAsync(user.ExternalSubject, eventType, "UNIT_TURN", turnId, AuditOutcome.Success, null, ct);
        return await BoardAsync(user, outcome.PropertyId!.Value, ct);
    }

    private static void Check(TurnResult result)
    {
        if (result == TurnResult.NotFound) throw ApiException.NotFound();
        if (result == TurnResult.Conflict) throw ApiException.Conflict("That has already changed. Reload and try again.");
        if (result == TurnResult.NoAccount) throw ApiException.Conflict("That unit has no resident account to charge.");
        if (result == TurnResult.BadVendor) throw Field("vendorCode", "Choose a vendor from the list.");
    }

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
}
