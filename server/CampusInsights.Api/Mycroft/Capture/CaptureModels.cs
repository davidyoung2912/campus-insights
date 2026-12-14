namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>The CDC operation codes: 1 delete, 2 insert, 3 the row before an update, 4 the row after it.</summary>
public enum ChangeOperation { Delete = 1, Insert = 2, UpdateBefore = 3, UpdateAfter = 4 }

/// <summary>
/// One captured change row, as a provider returns it. <see cref="ChangedColumns"/> are names (the provider decodes the mask; callers never see a bitmask) and are filled on
/// update rows only. <see cref="Values"/> holds the captured columns only. <see cref="SourceRowKey"/> is the internal row key: it stays on the server.
/// </summary>
public sealed record RawChange(string Instance, Lsn StartLsn, Lsn SequenceValue, ChangeOperation Operation, IReadOnlyList<string> ChangedColumns,
    IReadOnlyDictionary<string, object?> Values, long SourceRowKey, DateTime CapturedAtUtc);

/// <summary>A capture instance: its source table and its captured columns in ordinal order.</summary>
public sealed record CaptureInstanceInfo(string Instance, string SourceSchema, string SourceTable, IReadOnlyList<string> Columns);

/// <summary>What can be read: the lowest LSN still held, the highest the capture has reached, and when that was captured.</summary>
public sealed record CaptureWindow(Lsn MinLsn, Lsn MaxLsn, DateTime? MaxLsnTimeUtc);

/// <summary>The capture agent and backlog. <see cref="LagSeconds"/> is how long the oldest unread change has waited (null when nothing waits).</summary>
public sealed record CaptureHealth(string ProviderCode, string AgentState, DateTime? AgentLastTickUtc, long PendingChanges, double? LagSeconds, bool Verified);

/// <summary>The common ways an <see cref="IChangeCaptureProvider"/> is named in configuration and on screens.</summary>
public static class CaptureProviders
{
    public const string Simulated = "SIMULATED";
    public const string SqlCdc = "SQL_CDC";
    /// <summary>Wording the Sources screen shows (CLAUDE.md: describe only what is built).</summary>
    public const string SimulatedBadge = "Simulated capture (demonstration environment)";
    public const string CdcUnverified = "SQL Server CDC provider: not yet verified against a live instance";
}

/// <summary>
/// The seam (BP 4.1). One interface, two implementations; the worker, normaliser and everything above never know which is live.
/// </summary>
public interface IChangeCaptureProvider
{
    string ProviderCode { get; }
    Task<IReadOnlyList<CaptureInstanceInfo>> ListInstancesAsync(CancellationToken ct);
    Task<CaptureWindow?> GetWindowAsync(string instance, CancellationToken ct);
    Task<Lsn?> NextAsync(Lsn after, CancellationToken ct);
    /// <summary>Changes in [fromLsn, toLsn], oldest first, at most <paramref name="max"/>, including both rows of an update.</summary>
    Task<IReadOnlyList<RawChange>> ReadAsync(string instance, Lsn fromLsn, Lsn toLsn, int max, CancellationToken ct);
    Task<DateTime?> LsnToUtcAsync(Lsn lsn, CancellationToken ct);
    Task<CaptureHealth> HealthAsync(CancellationToken ct);
}

/// <summary>Only the simulated provider can have its agent stopped, as when the capture job of a real instance is stopped. Anything else says so.</summary>
public interface ISimulatedCaptureControl
{
    Task SetAgentPausedAsync(bool paused, CancellationToken ct);
    /// <summary>One tick of the simulated agent: move the watermark to just below the oldest uncommitted change.</summary>
    Task AdvanceAsync(CancellationToken ct);
}
