using System.Text.RegularExpressions;
using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Mycroft.Capture;

/// <summary>
/// Real SQL Server change data capture, through the documented functions (<c>sys.fn_cdc_get_min_lsn</c>, <c>get_max_lsn</c>, <c>map_lsn_to_time</c>,
/// <c>cdc.fn_cdc_get_all_changes_&lt;instance&gt;</c>). Row mapping and update-mask decoding are shared with the simulation and unit tested against recorded rows. **This class has not been run
/// against a live CDC instance**: the demonstration host cannot enable CDC, so its first real test is the production-path phase (M15). Every screen that reports it says so
/// (<see cref="CaptureProviders.CdcUnverified"/>). Selected with <c>Mycroft:Capture:Provider</c> = <c>Cdc</c>.
/// </summary>
public sealed partial class SqlServerCdcProvider(IDbConnectionFactory db) : IChangeCaptureProvider
{
    public string ProviderCode => CaptureProviders.SqlCdc;

    [GeneratedRegex("^[A-Za-z0-9_]{1,100}$")]
    private static partial Regex InstancePattern();

    // sys.fn_cdc_map_lsn_to_time answers in the server's local time; this turns it into UTC.
    private const string ToUtc = "DATEADD(MINUTE, DATEDIFF(MINUTE, GETDATE(), GETUTCDATE()), {0})";

    private sealed class InstanceRow { public string Instance { get; set; } = ""; public string SourceSchema { get; set; } = ""; public string SourceTable { get; set; } = ""; public string ColumnName { get; set; } = ""; }
    private sealed class WindowRow { public byte[]? MinLsn { get; set; } public byte[]? MaxLsn { get; set; } public DateTime? MaxTime { get; set; } }

    public async Task<IReadOnlyList<CaptureInstanceInfo>> ListInstancesAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.QueryAsync<InstanceRow>(new CommandDefinition("""
            SELECT ct.capture_instance AS Instance, OBJECT_SCHEMA_NAME(ct.source_object_id) AS SourceSchema, OBJECT_NAME(ct.source_object_id) AS SourceTable, cc.column_name AS ColumnName
            FROM cdc.change_tables ct JOIN cdc.captured_columns cc ON cc.object_id = ct.object_id
            ORDER BY ct.capture_instance, cc.column_ordinal
            """, cancellationToken: ct));
        return rows.GroupBy(r => r.Instance).Select(g => new CaptureInstanceInfo(g.Key, g.First().SourceSchema, g.First().SourceTable, g.Select(x => x.ColumnName).ToList())).ToList();
    }

    public async Task<CaptureWindow?> GetWindowAsync(string instance, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var w = await c.QuerySingleOrDefaultAsync<WindowRow>(new CommandDefinition(
            "SELECT sys.fn_cdc_get_min_lsn(@instance) AS MinLsn, sys.fn_cdc_get_max_lsn() AS MaxLsn, " + string.Format(ToUtc, "sys.fn_cdc_map_lsn_to_time(sys.fn_cdc_get_max_lsn())") + " AS MaxTime",
            new { instance }, cancellationToken: ct));
        if (w?.MinLsn is null || w.MaxLsn is null) return null;
        return new CaptureWindow(Lsn.FromBytes(w.MinLsn), Lsn.FromBytes(w.MaxLsn), w.MaxTime is { } t ? DateTime.SpecifyKind(t, DateTimeKind.Utc) : null);
    }

    public async Task<Lsn?> NextAsync(Lsn after, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var next = await c.ExecuteScalarAsync<byte[]?>(new CommandDefinition("SELECT sys.fn_cdc_increment_lsn(@lsn)", new { lsn = after.ToBytes() }, cancellationToken: ct));
        return next is null ? null : Lsn.FromBytes(next);
    }

    public async Task<IReadOnlyList<RawChange>> ReadAsync(string instance, Lsn fromLsn, Lsn toLsn, int max, CancellationToken ct)
    {
        var known = (await ListInstancesAsync(ct)).FirstOrDefault(i => i.Instance == instance);
        if (known is null || !InstancePattern().IsMatch(instance)) throw new InvalidOperationException("Unknown capture instance.");
        await using var c = await db.OpenAsync(ct);
        var sql = $"SELECT TOP (@max) c.*, {string.Format(ToUtc, "sys.fn_cdc_map_lsn_to_time(c.[__$start_lsn])")} AS [__$captured_utc] FROM cdc.[fn_cdc_get_all_changes_{instance}](@fromLsn, @toLsn, N'all update old') c ORDER BY c.[__$start_lsn], c.[__$seqval]";
        var rows = await c.QueryAsync(new CommandDefinition(sql, new { max, fromLsn = fromLsn.ToBytes(), toLsn = toLsn.ToBytes() }, cancellationToken: ct));
        return rows.Select(r => ChangeRows.Map(instance, known.Columns, (IDictionary<string, object?>)r)).ToList();
    }

    public async Task<DateTime?> LsnToUtcAsync(Lsn lsn, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var t = await c.ExecuteScalarAsync<DateTime?>(new CommandDefinition("SELECT " + string.Format(ToUtc, "sys.fn_cdc_map_lsn_to_time(@lsn)"), new { lsn = lsn.ToBytes() }, cancellationToken: ct));
        return t is { } v ? DateTime.SpecifyKind(v, DateTimeKind.Utc) : null;
    }

    /// <summary>The capture and cleanup job state lives in msdb and needs rights the API login should not have, so the agent state and the lag are reported as unknown rather than guessed.</summary>
    public async Task<CaptureHealth> HealthAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM cdc.change_tables", cancellationToken: ct));
        return new CaptureHealth(ProviderCode, "UNKNOWN", null, 0, null, false);
    }
}
