using System.Text.Json;
using Dapper;

namespace CampusInsights.Api.Data;

public static class AuditOutcome
{
    public const string Success = "SUCCESS";
    public const string Failure = "FAILURE";
    public const string Denied = "DENIED";
}

public interface IAuditLog
{
    /// <summary>
    /// Appends an audit event. <paramref name="metadata"/> is serialized as JSON; callers must not put passwords, tokens, secrets or internal keys in it.
    /// A failure to write never fails the request: it is logged and the request goes on.
    /// </summary>
    Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct);
}

public sealed class DapperAuditLog(IDbConnectionFactory db, IHttpContextAccessor http, ILogger<DapperAuditLog> log) : IAuditLog
{
    public async Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct)
    {
        try
        {
            var correlation = http.HttpContext is { } h ? Correlation.Of(h) : Guid.NewGuid();
            var json = metadata is null ? null : JsonSerializer.Serialize(metadata);
            await using var c = await db.OpenAsync(ct);
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT INTO audit.AuditEvent(ActorSubject, EventTypeCode, ResourceTypeCode, ResourcePublicId, OutcomeCode, CorrelationId, MetadataJson)
                VALUES(@actorSubject, @eventType, @resourceType, @resourcePublicId, @outcome, @correlation, @json)
                """, new { actorSubject, eventType, resourceType, resourcePublicId, outcome, correlation, json }, cancellationToken: ct));
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Audit write failed for {EventType}", eventType);
        }
    }
}
