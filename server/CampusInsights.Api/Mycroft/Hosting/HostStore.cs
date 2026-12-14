using CampusInsights.Api.Data;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Mycroft.Hosting;

public sealed record HeartbeatRow(string WorkerCode, string StageCode, string HostCode, string? BuildCode, DateTime StartedAtUtc, DateTime LastTickAtUtc, long TickCount, DateTime? LastErrorAtUtc, string? LastErrorText);

/// <summary>Leases and heartbeats (plan 5.1): the durable record that a worker is alive and which instance holds which piece of work.</summary>
public interface IMycroftHostStore
{
    /// <summary>Takes or renews a lease. True when this holder has it after the call. A lease whose time has passed can be taken by anyone.</summary>
    Task<bool> TryLeaseAsync(string leaseCode, string holderCode, TimeSpan ttl, DateTime nowUtc, CancellationToken ct);
    Task HeartbeatAsync(string workerCode, string stageCode, string hostCode, string? buildCode, DateTime startedAtUtc, DateTime nowUtc, bool succeeded, string? errorText, CancellationToken ct);
    Task<IReadOnlyList<HeartbeatRow>> HeartbeatsAsync(CancellationToken ct);
}

public sealed class DapperMycroftHostStore(IDbConnectionFactory db) : IMycroftHostStore
{
    public async Task<bool> TryLeaseAsync(string leaseCode, string holderCode, TimeSpan ttl, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { leaseCode, holderCode, now = nowUtc, expires = nowUtc.Add(ttl) };
        try
        {
            var rows = await c.ExecuteAsync(new CommandDefinition("""
                UPDATE mycroft.WorkerLease SET HolderCode = @holderCode, AcquiredAtUtc = CASE WHEN HolderCode = @holderCode THEN AcquiredAtUtc ELSE @now END, ExpiresAtUtc = @expires
                WHERE LeaseCode = @leaseCode AND (HolderCode = @holderCode OR ExpiresAtUtc < @now)
                """, args, cancellationToken: ct));
            if (rows == 0)
                await c.ExecuteAsync(new CommandDefinition("""
                    INSERT mycroft.WorkerLease(LeaseCode, HolderCode, AcquiredAtUtc, ExpiresAtUtc)
                    SELECT @leaseCode, @holderCode, @now, @expires WHERE NOT EXISTS(SELECT 1 FROM mycroft.WorkerLease WHERE LeaseCode = @leaseCode)
                    """, args, cancellationToken: ct));
        }
        catch (SqlException e) when (e.Number is 2601 or 2627) { return false; } // another instance created it first
        return await c.ExecuteScalarAsync<int>(new CommandDefinition(
            "SELECT CASE WHEN EXISTS(SELECT 1 FROM mycroft.WorkerLease WHERE LeaseCode = @leaseCode AND HolderCode = @holderCode AND ExpiresAtUtc > @now) THEN 1 ELSE 0 END", args, cancellationToken: ct)) == 1;
    }

    public async Task HeartbeatAsync(string workerCode, string stageCode, string hostCode, string? buildCode, DateTime startedAtUtc, DateTime nowUtc, bool succeeded, string? errorText, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var text = errorText is { Length: > 300 } ? errorText[..300] : errorText;
        var args = new { workerCode, stageCode, hostCode, buildCode, startedAtUtc, now = nowUtc, ok = succeeded, text };
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE mycroft.WorkerHeartbeat SET StageCode = @stageCode, HostCode = @hostCode, BuildCode = @buildCode, StartedAtUtc = @startedAtUtc, LastTickAtUtc = @now, TickCount = TickCount + 1,
                LastErrorAtUtc = CASE WHEN @ok = 1 THEN LastErrorAtUtc ELSE @now END, LastErrorText = CASE WHEN @ok = 1 THEN LastErrorText ELSE @text END
            WHERE WorkerCode = @workerCode
            """, args, cancellationToken: ct));
        if (rows == 0)
            await c.ExecuteAsync(new CommandDefinition("""
                INSERT mycroft.WorkerHeartbeat(WorkerCode, StageCode, HostCode, BuildCode, StartedAtUtc, LastTickAtUtc, TickCount, LastErrorAtUtc, LastErrorText)
                VALUES(@workerCode, @stageCode, @hostCode, @buildCode, @startedAtUtc, @now, 1, CASE WHEN @ok = 1 THEN NULL ELSE @now END, CASE WHEN @ok = 1 THEN NULL ELSE @text END)
                """, args, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<HeartbeatRow>> HeartbeatsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<HeartbeatRow>(new CommandDefinition(
            "SELECT WorkerCode, StageCode, HostCode, BuildCode, StartedAtUtc, LastTickAtUtc, TickCount, LastErrorAtUtc, LastErrorText FROM mycroft.WorkerHeartbeat ORDER BY StageCode, WorkerCode", cancellationToken: ct))).ToList();
    }
}
