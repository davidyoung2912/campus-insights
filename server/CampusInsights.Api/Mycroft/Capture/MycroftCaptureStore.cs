using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Mycroft.Capture;

public sealed record CheckpointState(Lsn Last, string StatusCode, DateTime? LastLsnTimeUtc, long EventsCaptured, DateTime CommittedAtUtc, DateTime? GapDetectedAtUtc);

/// <summary>Everything one read produced, committed in one transaction with the checkpoint (BP 4.4): the checkpoint never moves past events that are not durable.</summary>
public sealed record CaptureCommit(long SourceKey, Lsn NewCheckpoint, DateTime? NewCheckpointTimeUtc, IReadOnlyList<NormalizedEvent> Events, IReadOnlyList<QuarantineItem> Quarantine, DateTime NowUtc);

/// <summary>The inbox and the checkpoints. Inserts are idempotent: an event already in the inbox (same hash) is not added twice.</summary>
public interface IMycroftCaptureStore
{
    Task<IReadOnlyList<SourceDefinition>> ListSourcesAsync(string providerCode, CancellationToken ct);
    Task<CheckpointState?> GetCheckpointAsync(long sourceKey, CancellationToken ct);
    /// <summary>Stores the events (each with a PENDING processing row), the quarantined rows and the new checkpoint. Returns how many events were new.</summary>
    Task<int> CommitAsync(CaptureCommit commit, CancellationToken ct);
    /// <summary>Records a gap: the checkpoint is put just below the lowest LSN still held, marked GAP, the source HISTORY_INCOMPLETE, and one operational event is added.</summary>
    Task MarkGapAsync(SourceDefinition source, Lsn resumeAt, string reason, DateTime nowUtc, CancellationToken ct);
    Task SetSourceStateAsync(long sourceKey, string stateCode, CancellationToken ct);
    Task QuarantineAsync(QuarantineItem item, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperMycroftCaptureStore(IDbConnectionFactory db) : IMycroftCaptureStore
{
    private sealed class SourceRow { public long SourceKey { get; set; } public string SourceCode { get; set; } = ""; public string CaptureInstance { get; set; } = ""; public string EntityType { get; set; } = "";
        public string? EntityCodeColumn { get; set; } public string? PropertyColumn { get; set; } public string StateCode { get; set; } = ""; }
    private sealed class ColumnRow { public long SourceKey { get; set; } public string ColumnName { get; set; } = ""; }
    private sealed class CheckpointRow { public byte[] LastLsn { get; set; } = []; public string StatusCode { get; set; } = ""; public DateTime? LastLsnTimeUtc { get; set; } public long EventsCaptured { get; set; }
        public DateTime CommittedAtUtc { get; set; } public DateTime? GapDetectedAtUtc { get; set; } }

    public async Task<IReadOnlyList<SourceDefinition>> ListSourcesAsync(string providerCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var sources = (await c.QueryAsync<SourceRow>(new CommandDefinition("""
            SELECT SourceKey, SourceCode, CaptureInstance, EntityType, EntityCodeColumn, PropertyColumn, StateCode FROM mycroft.Source WHERE ProviderCode = @p ORDER BY SourceKey
            """, new { p = providerCode }, cancellationToken: ct))).ToList();
        var columns = (await c.QueryAsync<ColumnRow>(new CommandDefinition("SELECT SourceKey, ColumnName FROM mycroft.SourceColumn ORDER BY SourceKey, OrdinalPosition", cancellationToken: ct))).ToLookup(x => x.SourceKey, x => x.ColumnName);
        return sources.Select(s => new SourceDefinition(s.SourceKey, s.SourceCode, s.CaptureInstance, s.EntityType, s.EntityCodeColumn, s.PropertyColumn, s.StateCode, columns[s.SourceKey].ToList())).ToList();
    }

    public async Task<CheckpointState?> GetCheckpointAsync(long sourceKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var r = await c.QuerySingleOrDefaultAsync<CheckpointRow>(new CommandDefinition(
            "SELECT LastLsn, StatusCode, LastLsnTimeUtc, EventsCaptured, CommittedAtUtc, GapDetectedAtUtc FROM mycroft.CaptureCheckpoint WHERE SourceKey = @sourceKey", new { sourceKey }, cancellationToken: ct));
        return r is null ? null : new CheckpointState(Lsn.FromBytes(r.LastLsn), r.StatusCode, r.LastLsnTimeUtc, r.EventsCaptured, r.CommittedAtUtc, r.GapDetectedAtUtc);
    }

    private const string InsertEvent = """
        INSERT mycroft.EventInbox(IdempotencyHash, EventCategoryCode, EventTypeCode, SourceKey, StartLsn, SequenceValue, OperationCode, ChangedColumns, EntityType, EntityCode, EntityPublicId,
            PropertyKey, SourceRowKey, OccurredAtUtc, CapturedAtUtc, IngestedAtUtc)
        SELECT @Hash, @Category, @Type, @SourceKey, @Start, @Seq, @Op, @Changed, @EntityType, @EntityCode, @EntityPublicId, @PropertyKey, @RowKey, @Occurred, @Captured, @Now
        WHERE NOT EXISTS(SELECT 1 FROM mycroft.EventInbox WHERE IdempotencyHash = @Hash);
        """;
    private const string InsertProcessing = """
        INSERT mycroft.EventProcessing(EventInboxKey)
        SELECT e.EventInboxKey FROM mycroft.EventInbox e WHERE e.IdempotencyHash = @Hash AND NOT EXISTS(SELECT 1 FROM mycroft.EventProcessing p WHERE p.EventInboxKey = e.EventInboxKey);
        """;
    private const string InsertQuarantine = """
        INSERT mycroft.EventQuarantine(SourceKey, CaptureInstance, StartLsn, ReasonCode, ReasonText, QuarantinedAtUtc) VALUES(@SourceKey, @Instance, @Lsn, @Reason, @Text, @Now)
        """;

    private static object EventArgs(NormalizedEvent e, DateTime now) => new
    {
        Hash = e.IdempotencyHash, Category = e.CategoryCode, Type = e.TypeCode, e.SourceKey, Start = e.StartLsn.ToBytes(), Seq = e.SequenceValue.ToBytes(), Op = e.OperationCode, Changed = e.ChangedColumns,
        e.EntityType, e.EntityCode, e.EntityPublicId, e.PropertyKey, RowKey = e.SourceRowKey, Occurred = e.OccurredAtUtc, Captured = e.CapturedAtUtc, Now = now,
    };

    public async Task<int> CommitAsync(CaptureCommit commit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var added = 0;
        foreach (var e in commit.Events)
        {
            var n = await c.ExecuteAsync(new CommandDefinition(InsertEvent, EventArgs(e, commit.NowUtc), tx, cancellationToken: ct));
            if (n > 0) added++;
            await c.ExecuteAsync(new CommandDefinition(InsertProcessing, new { Hash = e.IdempotencyHash }, tx, cancellationToken: ct));
        }
        foreach (var q in commit.Quarantine)
            await c.ExecuteAsync(new CommandDefinition(InsertQuarantine, new { q.SourceKey, Instance = q.CaptureInstance, Lsn = q.StartLsn?.ToBytes(), Reason = q.ReasonCode, Text = q.ReasonText, Now = commit.NowUtc }, tx, cancellationToken: ct));
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE mycroft.CaptureCheckpoint SET LastLsn = @Lsn, LastLsnTimeUtc = COALESCE(@LsnTime, LastLsnTimeUtc), EventsCaptured = EventsCaptured + @Added, CommittedAtUtc = @Now WHERE SourceKey = @SourceKey
            """, new { Lsn = commit.NewCheckpoint.ToBytes(), LsnTime = commit.NewCheckpointTimeUtc, Added = added, Now = commit.NowUtc, commit.SourceKey }, tx, cancellationToken: ct));
        if (rows == 0)
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT mycroft.CaptureCheckpoint(SourceKey, LastLsn, LastLsnTimeUtc, EventsCaptured, CommittedAtUtc) VALUES(@SourceKey, @Lsn, @LsnTime, @Added, @Now)
                """, new { Lsn = commit.NewCheckpoint.ToBytes(), LsnTime = commit.NewCheckpointTimeUtc, Added = added, Now = commit.NowUtc, commit.SourceKey }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return added;
    }

    public async Task MarkGapAsync(SourceDefinition source, Lsn resumeAt, string reason, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var below = resumeAt.Previous().ToBytes();
        var rows = await c.ExecuteAsync(new CommandDefinition(
            "UPDATE mycroft.CaptureCheckpoint SET LastLsn = @below, StatusCode = N'GAP', GapDetectedAtUtc = @now, CommittedAtUtc = @now WHERE SourceKey = @key",
            new { below, now = nowUtc, key = source.SourceKey }, tx, cancellationToken: ct));
        if (rows == 0)
            await c.ExecuteAsync(new CommandDefinition("INSERT mycroft.CaptureCheckpoint(SourceKey, LastLsn, StatusCode, GapDetectedAtUtc, CommittedAtUtc) VALUES(@key, @below, N'GAP', @now, @now)",
                new { below, now = nowUtc, key = source.SourceKey }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.Source SET StateCode = N'HISTORY_INCOMPLETE' WHERE SourceKey = @key", new { key = source.SourceKey }, tx, cancellationToken: ct));
        var hash = EventNormalizer.Idempotency(source.CaptureInstance, resumeAt, resumeAt, "GAP", 0);
        var gap = new NormalizedEvent(hash, "MycroftOperationalStateChanged", "Capture.GapDetected", source.SourceKey, resumeAt, resumeAt, "", reason, source.EntityType, null, null, null, 0, nowUtc, nowUtc);
        await c.ExecuteAsync(new CommandDefinition(InsertEvent.Replace("@Op,", "NULL,"), EventArgs(gap, nowUtc), tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition(InsertProcessing, new { Hash = hash }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
    }

    public async Task SetSourceStateAsync(long sourceKey, string stateCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.Source SET StateCode = @stateCode WHERE SourceKey = @sourceKey", new { stateCode, sourceKey }, cancellationToken: ct));
    }

    public async Task QuarantineAsync(QuarantineItem item, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(InsertQuarantine, new { item.SourceKey, Instance = item.CaptureInstance, Lsn = item.StartLsn?.ToBytes(), Reason = item.ReasonCode, Text = item.ReasonText, Now = nowUtc }, cancellationToken: ct));
    }
}
