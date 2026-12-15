namespace CampusInsights.Api.Contracts;

/// <summary>
/// One unit in a crew batch. TurnId is the turn board item's public id; the unit is named by its code only, never a resident. State is PENDING, DONE or REWORK. TurnStage is where the property has the
/// turn; Readiness (READY, WAITING or PAST) compares it with the batch's phase. A crew never moves the turn's stage.
/// </summary>
public sealed record CrewBatchUnitData(
    Guid TurnId, string UnitCode, string State, string StateLabel, string? ReasonCode, string? ReasonTitle,
    string TurnStage, string TurnStageLabel, string Readiness, string ReadinessLabel, DateOnly MoveInDate, int FailedInspections, bool CanMark, string? MarkBlock);

/// <summary>
/// A crew batch: one lead, one building floor at one property, one phase, one day. State is COMPLETE, REWORK, LATE, TODAY or PLANNED. ProgressPercent is done units over all units. The property's own
/// view leaves the lead out (no worker is named there). CompanyName is a synthetic name.
/// </summary>
public sealed record CrewBatchData(
    Guid Id, Guid PropertyId, string PropertyName, string CompanyName, string BuildingCode, int FloorNumber, string PhaseCode, string PhaseTitle, DateOnly WorkDate,
    Guid? LeadId, string? LeadGivenName, bool LeadIsYou, int LeadUnitsThatDay, int UnitCount, int DoneCount, int ReworkCount, int ProgressPercent,
    string State, string StateLabel, IReadOnlyList<CrewBatchUnitData> Units);

/// <summary>A turn the company could put in a batch: at a property it is approved for, at a stage its phase can still reach, and in no open batch.</summary>
public sealed record CrewBatchCandidateData(
    Guid TurnId, Guid PropertyId, string PropertyName, string BuildingCode, int FloorNumber, string UnitCode, string TurnStage, string TurnStageLabel, DateOnly MoveInDate);

/// <summary>The signed-in vendor person's batches (a technician sees the ones they lead), with the turns that could be batched when the role plans. Counts are over the batches shown.</summary>
public sealed record CrewBatchesData(
    string RoleCode, string RoleName, DateOnly AsOfDate, int BatchCount, int TodayCount, int ReworkUnitCount, bool CanPlan, string? PlanBlock,
    IReadOnlyList<CrewBatchData> Batches, IReadOnlyList<CrewBatchCandidateData> Candidates, IReadOnlyList<CrewChoiceData> Phases, IReadOnlyList<CrewChoiceData> ReworkReasons,
    IReadOnlyList<CrewAssignableWorkerData> Leads, int MaxUnits, int LeadDayCapacity, int PlanHorizonDays, string Note);

/// <summary>The property team's read of the crew batches at the properties they can see, with units sent back listed first. Nothing here changes a turn.</summary>
public sealed record CrewBatchesPropertyData(DateOnly AsOfDate, int OpenUnits, int ReworkUnits, IReadOnlyList<CrewBatchData> Batches, string Note);

/// <summary>PropertyId, PhaseCode, WorkDate, LeadId and TurnIds are public ids and codes. Every unit must be on the same building floor of the property.</summary>
public sealed record CreateCrewBatchRequest(Guid? PropertyId, string? PhaseCode, DateOnly? WorkDate, Guid? LeadId, IReadOnlyList<Guid>? TurnIds);

/// <summary>Status is PENDING, DONE or REWORK. ReasonCode is one of the fixed reasons and only for REWORK.</summary>
public sealed record SetCrewBatchUnitRequest(string? Status, string? ReasonCode);
