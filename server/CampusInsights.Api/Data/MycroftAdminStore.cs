using CampusInsights.Api.Contracts;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record MycroftCounts(int SourcesTotal, int SourcesActive, int SourcesNeedingAttention, long EventsTotal, int EventsLastHour, int EventsAwaiting, int Quarantined, int Gaps);

public sealed class MycroftSourceRow
{
    public long SourceKey { get; set; }
    public string SourceCode { get; set; } = "";
    public string SchemaName { get; set; } = "";
    public string TableName { get; set; } = "";
    public string CaptureInstance { get; set; } = "";
    public string EntityType { get; set; } = "";
    public string StateCode { get; set; } = "";
    public string Purpose { get; set; } = "";
    public long EventCount { get; set; }
    public DateTime? LastEventAtUtc { get; set; }
    public byte[]? LastLsn { get; set; }
    public DateTime? LastLsnTimeUtc { get; set; }
    public long? EventsCaptured { get; set; }
    public string? CheckpointStatus { get; set; }
    public DateTime? CommittedAtUtc { get; set; }
    public DateTime? GapDetectedAtUtc { get; set; }
}

public sealed class MycroftSourceColumnRow
{
    public long SourceKey { get; set; }
    public string ColumnName { get; set; } = "";
    public string SensitivityCode { get; set; } = "";
    public string PurposeText { get; set; } = "";
    public string? DependentRules { get; set; }
}

public sealed class MycroftEventRow
{
    public Guid Id { get; set; }
    public string CategoryCode { get; set; } = "";
    public string TypeCode { get; set; } = "";
    public string? SourceCode { get; set; }
    public string? OperationCode { get; set; }
    public string? ChangedColumns { get; set; }
    public string? EntityType { get; set; }
    public string? EntityCode { get; set; }
    public Guid? EntityId { get; set; }
    public string? PropertyCode { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public DateTime IngestedAtUtc { get; set; }
    public string ProcessingStatus { get; set; } = "PENDING";
}

public sealed class MycroftQuarantineRow
{
    public Guid Id { get; set; }
    public string? SourceCode { get; set; }
    public string? CaptureInstance { get; set; }
    public byte[]? StartLsn { get; set; }
    public string ReasonCode { get; set; } = "";
    public string ReasonText { get; set; } = "";
    public DateTime QuarantinedAtUtc { get; set; }
    public string? DispositionCode { get; set; }
}

/// <summary>Reads for the administrator's Mycroft screens, and the administrator audit. Counts, codes, public ids and times only; no internal key leaves this class.</summary>
public interface IMycroftAdminStore
{
    Task<MycroftCounts> CountsAsync(DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<MycroftSourceRow>> SourcesAsync(CancellationToken ct);
    Task<IReadOnlyList<MycroftSourceColumnRow>> SourceColumnsAsync(CancellationToken ct);
    Task<IReadOnlyList<MycroftEventRow>> EventsAsync(string? sourceCode, string? categoryCode, int limit, CancellationToken ct);
    Task<IReadOnlyList<MycroftQuarantineRow>> QuarantineAsync(int limit, CancellationToken ct);
    Task AuditAsync(Guid actorPublicId, string actionCode, string targetType, string? targetCode, string? detail, DateTime nowUtc, Guid correlationId, CancellationToken ct);
}

public sealed class DapperMycroftAdminStore(IDbConnectionFactory db) : IMycroftAdminStore
{
    public async Task<MycroftCounts> CountsAsync(DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<MycroftCounts>(new CommandDefinition("""
            SELECT (SELECT COUNT(*) FROM mycroft.Source) AS SourcesTotal,
                   (SELECT COUNT(*) FROM mycroft.Source WHERE StateCode = N'ACTIVE') AS SourcesActive,
                   (SELECT COUNT(*) FROM mycroft.Source WHERE StateCode IN (N'HISTORY_INCOMPLETE', N'SCHEMA_DRIFT')) AS SourcesNeedingAttention,
                   (SELECT COUNT_BIG(*) FROM mycroft.EventInbox) AS EventsTotal,
                   (SELECT COUNT(*) FROM mycroft.EventInbox WHERE IngestedAtUtc >= DATEADD(HOUR, -1, @now)) AS EventsLastHour,
                   (SELECT COUNT(*) FROM mycroft.EventProcessing WHERE StatusCode IN (N'PENDING', N'CLAIMED')) AS EventsAwaiting,
                   (SELECT COUNT(*) FROM mycroft.EventQuarantine WHERE DispositionCode IS NULL) AS Quarantined,
                   (SELECT COUNT(*) FROM mycroft.CaptureCheckpoint WHERE StatusCode = N'GAP') AS Gaps
            """, new { now = nowUtc }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<MycroftSourceRow>> SourcesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftSourceRow>(new CommandDefinition("""
            SELECT s.SourceKey, s.SourceCode, s.SchemaName, s.TableName, s.CaptureInstance, s.EntityType, s.StateCode, s.Purpose,
                   (SELECT COUNT_BIG(*) FROM mycroft.EventInbox e WHERE e.SourceKey = s.SourceKey) AS EventCount,
                   (SELECT MAX(e.IngestedAtUtc) FROM mycroft.EventInbox e WHERE e.SourceKey = s.SourceKey) AS LastEventAtUtc,
                   k.LastLsn, k.LastLsnTimeUtc, k.EventsCaptured, k.StatusCode AS CheckpointStatus, k.CommittedAtUtc, k.GapDetectedAtUtc
            FROM mycroft.Source s LEFT JOIN mycroft.CaptureCheckpoint k ON k.SourceKey = s.SourceKey ORDER BY s.SourceKey
            """, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftSourceColumnRow>> SourceColumnsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftSourceColumnRow>(new CommandDefinition(
            "SELECT SourceKey, ColumnName, SensitivityCode, PurposeText, DependentRules FROM mycroft.SourceColumn ORDER BY SourceKey, OrdinalPosition", cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftEventRow>> EventsAsync(string? sourceCode, string? categoryCode, int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftEventRow>(new CommandDefinition("""
            SELECT TOP (@limit) e.PublicId AS Id, e.EventCategoryCode AS CategoryCode, e.EventTypeCode AS TypeCode, s.SourceCode, e.OperationCode, e.ChangedColumns, e.EntityType, e.EntityCode,
                   e.EntityPublicId AS EntityId, p.PropertyCode, e.OccurredAtUtc, e.IngestedAtUtc, COALESCE(ep.StatusCode, N'PENDING') AS ProcessingStatus
            FROM mycroft.EventInbox e
            LEFT JOIN mycroft.Source s ON s.SourceKey = e.SourceKey
            LEFT JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey
            LEFT JOIN mycroft.EventProcessing ep ON ep.EventInboxKey = e.EventInboxKey
            WHERE (@sourceCode IS NULL OR s.SourceCode = @sourceCode) AND (@categoryCode IS NULL OR e.EventCategoryCode = @categoryCode)
            ORDER BY e.EventInboxKey DESC
            """, new { limit, sourceCode, categoryCode }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MycroftQuarantineRow>> QuarantineAsync(int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MycroftQuarantineRow>(new CommandDefinition("""
            SELECT TOP (@limit) q.PublicId AS Id, s.SourceCode, q.CaptureInstance, q.StartLsn, q.ReasonCode, q.ReasonText, q.QuarantinedAtUtc, q.DispositionCode
            FROM mycroft.EventQuarantine q LEFT JOIN mycroft.Source s ON s.SourceKey = q.SourceKey ORDER BY q.EventQuarantineKey DESC
            """, new { limit }, cancellationToken: ct))).ToList();
    }

    public async Task AuditAsync(Guid actorPublicId, string actionCode, string targetType, string? targetCode, string? detail, DateTime nowUtc, Guid correlationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT mycroft.AdminAudit(AppUserKey, ActionCode, TargetType, TargetCode, DetailText, OccurredAtUtc, CorrelationId)
            VALUES((SELECT AppUserKey FROM app.AppUser WHERE PublicId = @actorPublicId), @actionCode, @targetType, @targetCode, @detail, @nowUtc, @correlationId)
            """, new { actorPublicId, actionCode, targetType, targetCode, detail, nowUtc, correlationId }, cancellationToken: ct));
    }
}
