namespace CampusInsights.Api.Contracts;

public sealed record FieldCodeData(string Code, string Label, bool Flagged);
public sealed record FieldKindData(string Code, string Label, IReadOnlyList<FieldCodeData> Items, IReadOnlyList<FieldCodeData> Conditions);

/// <summary><c>Findings</c> are the items that need attention, in words.</summary>
public sealed record FieldCheckData(Guid CheckId, string PropertyName, string UnitCode, string KindCode, string KindLabel, DateOnly CheckedOn, string ByName, IReadOnlyList<string> Findings, Guid? PropertyId = null);

/// <summary><c>Units</c> is empty until a property is chosen.</summary>
public sealed record FieldChecksData(IReadOnlyList<FieldKindData> Kinds, IReadOnlyList<string> Units, IReadOnlyList<FieldCheckData> Recent, bool CanRecord);

public sealed record FieldAnswer(string? ItemCode, string? ConditionCode);
public sealed record FieldCheckRequest(Guid? PropertyId, string? UnitCode, string? Kind, IReadOnlyList<FieldAnswer>? Items);

/// <summary>A job's condition checks. <c>Block</c> says why none can be recorded now.</summary>
public sealed record CrewConditionData(string? UnitCode, IReadOnlyList<FieldKindData> Kinds, IReadOnlyList<FieldCheckData> Checks, bool CanRecord, string? Block);

/// <summary>A technician's check on a job: the property and unit are the job's.</summary>
public sealed record CrewConditionCheckRequest(string? Kind, IReadOnlyList<FieldAnswer>? Items);
