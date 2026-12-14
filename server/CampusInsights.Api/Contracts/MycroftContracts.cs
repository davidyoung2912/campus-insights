namespace CampusInsights.Api.Contracts;

// Mycroft administration (M2). Public ids and fixed codes only: the capture position is shown as an LSN in hex (it orders; it is not a key), the property as its business code.
// A source's table is named by schema and table, never by a row key.

public sealed record MycroftWorkerState(string WorkerCode, string StageCode, DateTime LastTickAtUtc, int AgeSeconds, long TickCount, string StateCode, DateTime? LastErrorAtUtc, string? LastErrorText);

/// <summary>The capture provider and its agent. <c>Verified</c> is false for the real CDC provider until it has run against a live instance; <c>CanPause</c> is true only for the simulation.</summary>
public sealed record MycroftCaptureState(string ProviderCode, string ProviderLabel, bool Verified, string AgentState, DateTime? AgentLastTickUtc, long PendingChanges, double? LagSeconds, bool CanPause);

public sealed record MycroftOverview(bool Enabled, MycroftCaptureState Capture, int SourcesTotal, int SourcesActive, int SourcesNeedingAttention, long EventsTotal, int EventsLastHour,
    int EventsAwaiting, int Quarantined, int Gaps, IReadOnlyList<MycroftWorkerState> Workers);

public sealed record MycroftColumn(string ColumnName, string SensitivityCode, string PurposeText, string? DependentRules);

public sealed record MycroftCheckpoint(string Lsn, DateTime? LsnTimeUtc, long EventsCaptured, string StatusCode, DateTime CommittedAtUtc, DateTime? GapDetectedAtUtc);

public sealed record MycroftSource(string SourceCode, string TableName, string CaptureInstance, string EntityType, string StateCode, string Purpose, long EventCount, DateTime? LastEventAtUtc,
    MycroftCheckpoint? Checkpoint, IReadOnlyList<MycroftColumn> Columns);

public sealed record MycroftSourceList(IReadOnlyList<MycroftSource> Items);

public sealed record MycroftEvent(Guid Id, string CategoryCode, string TypeCode, string? SourceCode, string? OperationCode, IReadOnlyList<string> ChangedColumns, string? EntityType, string? EntityCode,
    Guid? EntityId, string? PropertyCode, DateTime OccurredAtUtc, DateTime IngestedAtUtc, string ProcessingStatus);

public sealed record MycroftEventList(IReadOnlyList<MycroftEvent> Items, int Limit);

public sealed record MycroftQuarantineItem(Guid Id, string? SourceCode, string? CaptureInstance, string? Lsn, string ReasonCode, string ReasonText, DateTime QuarantinedAtUtc, string? DispositionCode);

public sealed record MycroftQuarantineList(IReadOnlyList<MycroftQuarantineItem> Items);

public sealed record MycroftCaptureControlResult(string AgentState);
