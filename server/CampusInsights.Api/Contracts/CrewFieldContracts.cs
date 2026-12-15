namespace CampusInsights.Api.Contracts;

/// <summary>One checklist item and whether it is done.</summary>
public sealed record CrewFieldCheckData(string Code, string Title, bool Done);

/// <summary>One material or labour line. Id is the line's public id. Quantity is a count for materials and hours for labour.</summary>
public sealed record CrewFieldLineData(Guid Id, string Kind, string? ItemCode, string Title, decimal Quantity, string QuantityLabel);

/// <summary>One sample picture slot. Evidence is a sample code in this demonstration, never a file.</summary>
public sealed record CrewFieldEvidenceData(string Code, string Title, bool Added);

/// <summary>
/// The work on site for one accepted job. State is NOT_STARTED, ARRIVED, BLOCKED or COMPLETED. Every can-flag is decided by the server and, when false, says why in the matching block text.
/// CompleteMissing lists, in plain words, what must still be done before the job can be handed to the property for review. ReviewState is the property's side (AWAITING, WITH_VENDOR, CLOSED or NOT_READY) and
/// ReviewNote says in plain words where the job stands with the property (CRW4).
/// </summary>
public sealed record CrewFieldData(
    Guid JobId, string WorkOrderCode, string PropertyName, string? UnitCode, string CategoryTitle, string Summary,
    string State, string StateLabel, string? ExceptionCode, string? ExceptionTitle, DateTime? ArrivedAtUtc, DateTime? CompletedAtUtc,
    IReadOnlyList<CrewFieldCheckData> Checklist, IReadOnlyList<CrewFieldLineData> Lines, IReadOnlyList<CrewFieldEvidenceData> Evidence,
    bool CanArrive, string? ArriveBlock, bool CanEdit, string? EditBlock, bool CanComplete, string? CompleteBlock, IReadOnlyList<string> CompleteMissing,
    IReadOnlyList<CrewChoiceData> ExceptionReasons, IReadOnlyList<CrewChoiceData> Materials, int MaxLines, decimal MaxLabourHours, int MaxMaterialQuantity, string Note,
    string ReviewState, string? ReviewNote);

/// <summary>Done is true to tick the item and false to clear it.</summary>
public sealed record SetCrewCheckRequest(bool? Done);

/// <summary>Kind is MATERIAL or LABOUR. ItemCode is a fixed material (none for labour). Quantity is a whole count for materials and quarter hours for labour.</summary>
public sealed record AddCrewLineRequest(string? Kind, string? ItemCode, decimal? Quantity);

/// <summary>SampleCode is one of the fixed sample pictures.</summary>
public sealed record AddCrewEvidenceRequest(string? SampleCode);

/// <summary>ReasonCode is one of the fixed exception reasons.</summary>
public sealed record CrewExceptionRequest(string? ReasonCode);
