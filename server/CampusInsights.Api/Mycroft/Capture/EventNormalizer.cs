using System.Security.Cryptography;
using System.Text;

namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>A registered source as the normaliser needs it (a row of <c>mycroft.Source</c> with its registered columns).</summary>
public sealed record SourceDefinition(long SourceKey, string SourceCode, string CaptureInstance, string EntityType, string? EntityCodeColumn, string? PropertyColumn,
    string StateCode, IReadOnlyList<string> Columns);

/// <summary>An accepted event (BP 7.2) in the form the inbox stores. <see cref="PropertyKey"/> and <see cref="SourceRowKey"/> are internal and never leave the server.</summary>
public sealed record NormalizedEvent(byte[] IdempotencyHash, string CategoryCode, string TypeCode, long SourceKey, Lsn StartLsn, Lsn SequenceValue, string OperationCode,
    string? ChangedColumns, string EntityType, string? EntityCode, Guid? EntityPublicId, long? PropertyKey, long SourceRowKey, DateTime OccurredAtUtc, DateTime CapturedAtUtc);

/// <summary>A change that could not be turned into an event, kept for a person to look at instead of being dropped (BP 4.7).</summary>
public sealed record QuarantineItem(long SourceKey, string CaptureInstance, Lsn? StartLsn, string ReasonCode, string ReasonText);

public sealed record NormalizeResult(NormalizedEvent? Event, QuarantineItem? Quarantine);

/// <summary>
/// Registry-driven normalisation (M2). The source row says which column is the business code or public id and which is the property; nothing else is read from the row,
/// and a row whose shape is not the registered one is quarantined, never guessed at. Pure.
/// </summary>
public static class EventNormalizer
{
    public const string Category = "SourceRowChanged";
    public const string ReasonSchemaDrift = "SCHEMA_DRIFT";
    public const string ReasonMissingEntity = "MISSING_ENTITY_CODE";
    public const string ReasonMissingScope = "MISSING_SCOPE";
    public const string ReasonOrphan = "ORPHAN_UPDATE_ROW";
    public const string ReasonMalformed = "MALFORMED_ROW";
    public const string ReasonGap = "CHECKPOINT_GAP";
    public const int MaxCodeLength = 80;

    /// <summary>The column names a capture instance reports against the registered ones: empty when they agree (order does not matter), otherwise a sentence saying how they differ.</summary>
    public static string? Drift(SourceDefinition source, IReadOnlyList<string> instanceColumns)
    {
        var registered = new HashSet<string>(source.Columns, StringComparer.Ordinal);
        var actual = new HashSet<string>(instanceColumns, StringComparer.Ordinal);
        var added = actual.Except(registered).OrderBy(x => x, StringComparer.Ordinal).ToList();
        var removed = registered.Except(actual).OrderBy(x => x, StringComparer.Ordinal).ToList();
        if (added.Count == 0 && removed.Count == 0) return null;
        var parts = new List<string>();
        if (added.Count > 0) parts.Add("not registered: " + string.Join(", ", added));
        if (removed.Count > 0) parts.Add("no longer captured: " + string.Join(", ", removed));
        return "The capture instance differs from the registry (" + string.Join("; ", parts) + ").";
    }

    public static byte[] Idempotency(string instance, Lsn start, Lsn seq, string operationCode, long sourceRowKey) =>
        SHA256.HashData(Encoding.UTF8.GetBytes($"{instance}|{start}|{seq}|{operationCode}|{sourceRowKey}"));

    public static NormalizeResult Normalize(SourceDefinition source, PairedChange change)
    {
        var row = change.Row;
        QuarantineItem Q(string reason, string text) => new(source.SourceKey, source.CaptureInstance, row.StartLsn, reason, text.Length <= 300 ? text : text[..300]);

        var expected = new HashSet<string>(source.Columns, StringComparer.Ordinal);
        if (!expected.SetEquals(row.Values.Keys)) return new(null, Q(ReasonSchemaDrift, "The row's columns are not the registered ones."));

        string? code = null; Guid? publicId = null;
        if (source.EntityCodeColumn is { } ec)
        {
            var v = row.Values[ec];
            if (ec == "PublicId")
            {
                if (v is Guid g) publicId = g;
                else if (v is string gs && Guid.TryParse(gs, out var g2)) publicId = g2;
                else return new(null, Q(ReasonMissingEntity, $"Column {ec} holds no public id."));
            }
            else
            {
                code = v?.ToString()?.Trim();
                if (string.IsNullOrEmpty(code) || code.Length > MaxCodeLength) return new(null, Q(ReasonMissingEntity, $"Column {ec} holds no usable business code."));
            }
        }

        long? property = null;
        if (source.PropertyColumn is { } pc)
        {
            var v = row.Values[pc];
            if (v is null) return new(null, Q(ReasonMissingScope, $"Column {pc} is empty, so the property is unknown."));
            try { property = Convert.ToInt64(v); } catch (Exception e) when (e is FormatException or InvalidCastException or OverflowException) { return new(null, Q(ReasonMalformed, $"Column {pc} is not a key.")); }
        }

        var op = change.OperationCode;
        var verb = op switch { "INSERT" => "Inserted", "DELETE" => "Deleted", _ => "Updated" };
        var changed = op == "UPDATE" && row.ChangedColumns.Count > 0 ? string.Join(",", row.ChangedColumns) : null;
        var ev = new NormalizedEvent(Idempotency(source.CaptureInstance, row.StartLsn, row.SequenceValue, op, row.SourceRowKey), Category, $"{source.SourceCode}.{verb}", source.SourceKey,
            row.StartLsn, row.SequenceValue, op, changed, source.EntityType, code, publicId, property, row.SourceRowKey, row.CapturedAtUtc, row.CapturedAtUtc);
        return new(ev, null);
    }

    public static QuarantineItem FromOrphan(SourceDefinition source, OrphanRow orphan) =>
        new(source.SourceKey, source.CaptureInstance, orphan.Row.StartLsn, ReasonOrphan, orphan.Reason == ChangePairing.OrphanAfter
            ? "An update's after row arrived without its before row."
            : "An update's before row arrived without its after row.");
}

/// <summary>What to do for one source on one cycle, from its checkpoint and the provider's window (BP 4.4, 4.5).</summary>
public enum CaptureAction { Idle, Read, Gap }

public sealed record CapturePlan(CaptureAction Action, Lsn From, Lsn To, string? Reason);

public static class CaptureRules
{
    /// <summary>
    /// Nothing new: idle. A checkpoint whose next LSN is below what the provider still holds means changes were cleaned up before they were read: a gap (never silent). A checkpoint
    /// above the provider's highest LSN means the capture was rebuilt (a restore or reset): also a gap, and reading resumes from the lowest LSN held.
    /// </summary>
    public static CapturePlan Plan(Lsn lastConsumed, CaptureWindow window)
    {
        if (lastConsumed > window.MaxLsn) return new(CaptureAction.Gap, window.MinLsn, window.MaxLsn, "The checkpoint is ahead of the capture: the capture was rebuilt.");
        var next = lastConsumed.Next();
        if (next < window.MinLsn) return new(CaptureAction.Gap, window.MinLsn, window.MaxLsn, "Changes were removed by the cleanup job before they were read.");
        if (next > window.MaxLsn) return new(CaptureAction.Idle, next, window.MaxLsn, null);
        return new(CaptureAction.Read, next, window.MaxLsn, null);
    }
}
