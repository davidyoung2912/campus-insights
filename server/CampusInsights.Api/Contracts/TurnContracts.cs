namespace CampusInsights.Api.Contracts;

public sealed record VendorOption(string VendorCode, string VendorName);

public sealed record TurnItemData(Guid TurnId, string UnitCode, string BuildingCode, string StageCode, int DaysInStage, DateOnly MoveInDate, int DaysToMoveIn, string RiskCode,
    string? VendorCode, string? VendorName, int FailedInspections, int FloorNumber = 1);
public sealed record ReadyCurvePoint(DateOnly Date, int MoveInsDue, int? Ready);
public sealed record TurnBoardData(Guid PropertyId, string PropertyName, DateOnly AsOfDate, string? SeasonCode, int Total, int Ready, int AtRisk, int Late, IReadOnlyList<TurnItemData> Items,
    IReadOnlyList<ReadyCurvePoint> ReadyCurve, IReadOnlyList<VendorOption> Vendors, bool CanWork, string Basis, IReadOnlyList<ChartWidget>? Charts = null);

public sealed record TurnVendorRequest(string? VendorCode);
public sealed record DamageChargeRequest(decimal? Amount);

public sealed record TriageItemData(Guid WorkOrderId, string WorkOrderCode, string? UnitCode, string CategoryCode, string PriorityCode, string StatusCode, DateOnly OpenedDate, int AgeDays, string? VendorCode, bool Triaged);
public sealed record EquipmentData(Guid EquipmentId, string EquipmentCode, string BuildingCode, string SystemCode, int InstallYear, int AgeYears, int ConditionScore, int Repairs, decimal RepairCost,
    decimal ReplacementCost, bool UnderWarranty, int ReplacementYear, bool Watch);
public sealed record PreventiveData(Guid TaskId, string EquipmentCode, string SystemCode, DateOnly DueDate, int OverdueDays);
public sealed record ReplacementYearData(int Year, int Items, decimal Cost);
public sealed record MaintenanceData(Guid PropertyId, string PropertyName, string? CurrencyCode, DateOnly AsOfDate, IReadOnlyList<TriageItemData> Queue, int QueueTotal, IReadOnlyList<EquipmentData> Equipment,
    IReadOnlyList<PreventiveData> Preventive, int PreventiveOverdue, IReadOnlyList<ReplacementYearData> ReplacementPlan, IReadOnlyList<VendorOption> Vendors, bool CanWork, string Basis, IReadOnlyList<ChartWidget>? Charts = null, int RepairMonths = 24);

public sealed record TriageRequest(string? PriorityCode, string? StatusCode, string? VendorCode);
