using System.Data.Common;
using System.Text.RegularExpressions;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>
/// Reads the simulated change tables in <c>cdcsim</c> (db/mycroft-capture-sim.sql): the demonstration's stand-in for SQL Server CDC. Only the instance names the simulation itself lists are
/// ever put into SQL text, after a pattern check. It is registered only when <c>Mycroft:Capture:Provider</c> is <c>Simulated</c>.
/// </summary>
public sealed partial class SimulatedCaptureProvider(IDbConnectionFactory db, IClock clock) : IChangeCaptureProvider, ISimulatedCaptureControl
{
    public string ProviderCode => CaptureProviders.Simulated;

    /// <summary>The agent is called stalled when it has not ticked for this long.</summary>
    public static readonly TimeSpan StallAfter = TimeSpan.FromSeconds(15);

    [GeneratedRegex("^[A-Za-z0-9_]{1,100}$")]
    private static partial Regex InstancePattern();

    private sealed class InstanceRow { public string Instance { get; set; } = ""; public string SourceSchema { get; set; } = ""; public string SourceTable { get; set; } = ""; public string ColumnName { get; set; } = ""; }
    private sealed class WindowRow { public byte[]? MinLsn { get; set; } public byte[]? MaxLsn { get; set; } public DateTime? MaxTime { get; set; } }
    private sealed class HealthRow { public bool IsPaused { get; set; } public DateTime AgentLastTickUtc { get; set; } public long PendingChanges { get; set; } public double? LagSeconds { get; set; } }

    public async Task<IReadOnlyList<CaptureInstanceInfo>> ListInstancesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<InstanceRow>(new CommandDefinition("""
            SELECT i.InstanceName AS Instance, i.SourceSchema, i.SourceName AS SourceTable, cc.ColumnName
            FROM cdcsim.CaptureInstance i JOIN cdcsim.CaptureColumn cc ON cc.CaptureInstanceId = i.CaptureInstanceId
            ORDER BY i.InstanceName, cc.OrdinalPosition
            """, cancellationToken: ct));
        return rows.GroupBy(r => r.Instance).Select(g => new CaptureInstanceInfo(g.Key, g.First().SourceSchema, g.First().SourceTable, g.Select(x => x.ColumnName).ToList())).ToList();
    }

    public async Task<CaptureWindow?> GetWindowAsync(string instance, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var w = await c.QuerySingleOrDefaultAsync<WindowRow>(new CommandDefinition(
            "SELECT cdcsim.fn_get_min_lsn(@instance) AS MinLsn, cdcsim.fn_get_max_lsn() AS MaxLsn, cdcsim.fn_map_lsn_to_time(cdcsim.fn_get_max_lsn()) AS MaxTime",
            new { instance }, cancellationToken: ct));
        if (w?.MinLsn is null || w.MaxLsn is null) return null;
        return new CaptureWindow(Lsn.FromBytes(w.MinLsn), Lsn.FromBytes(w.MaxLsn), w.MaxTime is { } t ? DateTime.SpecifyKind(t, DateTimeKind.Utc) : null);
    }

    public Task<Lsn?> NextAsync(Lsn after, CancellationToken ct) => Task.FromResult<Lsn?>(after.Next());

    public async Task<IReadOnlyList<RawChange>> ReadAsync(string instance, Lsn fromLsn, Lsn toLsn, int max, CancellationToken ct)
    {
        var known = (await ListInstancesAsync(ct)).FirstOrDefault(i => i.Instance == instance);
        if (known is null || !InstancePattern().IsMatch(instance)) throw new InvalidOperationException("Unknown capture instance.");
        await using var c = await db.OpenAsync(ct);
        var sql = $"SELECT TOP (@max) * FROM cdcsim.[fn_cdc_get_all_changes_{instance}](@fromLsn, @toLsn, N'all update old') ORDER BY [__$start_lsn], [__$operation]";
        var rows = await c.QueryAsync(new CommandDefinition(sql, new { max, fromLsn = fromLsn.ToBytes(), toLsn = toLsn.ToBytes() }, cancellationToken: ct));
        return rows.Select(r => ChangeRows.Map(instance, known.Columns, (IDictionary<string, object?>)r)).ToList();
    }

    public async Task<DateTime?> LsnToUtcAsync(Lsn lsn, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var t = await c.ExecuteScalarAsync<DateTime?>(new CommandDefinition("SELECT cdcsim.fn_map_lsn_to_time(@lsn)", new { lsn = lsn.ToBytes() }, cancellationToken: ct));
        return t is { } v ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : null;
    }

    public async Task<CaptureHealth> HealthAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var h = await c.QuerySingleOrDefaultAsync<HealthRow>(new CommandDefinition("""
            SELECT IsPaused, AgentLastTickUtc, PendingChanges, DATEDIFF_BIG(MILLISECOND, OldestPendingUtc, SYSUTCDATETIME()) / 1000.0 AS LagSeconds FROM cdcsim.fn_health()
            """, cancellationToken: ct));
        if (h is null) return new CaptureHealth(ProviderCode, "UNKNOWN", null, 0, null, true);
        var tick = DateTime.SpecifyKind(h.AgentLastTickUtc, DateTimeKind.Utc);
        var state = h.IsPaused ? "PAUSED" : clock.UtcNow - tick > StallAfter ? "STALLED" : "RUNNING";
        return new CaptureHealth(ProviderCode, state, tick, h.PendingChanges, h.LagSeconds, true);
    }

    public async Task SetAgentPausedAsync(bool paused, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("EXEC cdcsim.usp_SetAgentPaused @paused", new { paused }, cancellationToken: ct));
    }

    public async Task AdvanceAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("EXEC cdcsim.usp_AdvanceCapture", cancellationToken: ct));
    }
}
