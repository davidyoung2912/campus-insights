using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public interface IChartLoopStore
{
    Task CountAsync(DateOnly day, string eventCode, string reasonCode, CancellationToken ct);
    Task<IReadOnlyList<LoopCount>> CountsAsync(DateOnly since, CancellationToken ct);
    /// <summary>Average days from the baseline to a RECOVERED verdict, for verdicts recorded since the date. Null when there are none.</summary>
    Task<double?> AverageDaysToRecoveryAsync(DateOnly since, CancellationToken ct);
}

/// <summary>Counts for the chart-to-action loop (C7): one row per day, event and reason code. No content, no person, no id.</summary>
public sealed class DapperChartLoopStore(IDbConnectionFactory db) : IChartLoopStore
{
    public async Task CountAsync(DateOnly day, string eventCode, string reasonCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            MERGE ops.ChartLoopCount WITH (HOLDLOCK) AS t
            USING (SELECT @day AS CountDate, @eventCode AS EventCode, @reasonCode AS ReasonCode) AS s
               ON t.CountDate = s.CountDate AND t.EventCode = s.EventCode AND t.ReasonCode = s.ReasonCode
            WHEN MATCHED THEN UPDATE SET Total = t.Total + 1
            WHEN NOT MATCHED THEN INSERT (CountDate, EventCode, ReasonCode, Total) VALUES (s.CountDate, s.EventCode, s.ReasonCode, 1);
            """, new { day = day.ToDateTime(TimeOnly.MinValue), eventCode, reasonCode }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<LoopCount>> CountsAsync(DateOnly since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<LoopCount>(new CommandDefinition("""
            SELECT EventCode, ReasonCode, CAST(SUM(Total) AS INT) AS Total
              FROM ops.ChartLoopCount WHERE CountDate >= @since GROUP BY EventCode, ReasonCode
            """, new { since = since.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct))).ToList();
    }

    public async Task<double?> AverageDaysToRecoveryAsync(DateOnly since, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<double?>(new CommandDefinition("""
            SELECT CAST(AVG(CAST(DATEDIFF(DAY, BaselineDate, VerdictDate) AS FLOAT)) AS FLOAT)
              FROM app.ActionTarget WHERE VerdictCode = N'RECOVERED' AND VerdictDate >= @since
            """, new { since = since.ToDateTime(TimeOnly.MinValue) }, cancellationToken: ct));
    }
}

/// <summary>Counting must never break the request that caused it: a failure is logged and dropped.</summary>
public interface IChartLoopCounter
{
    Task CountAsync(string eventCode, string reasonCode, CancellationToken ct);
}

public sealed class ChartLoopCounter(IChartLoopStore store, IClock clock, ILogger<ChartLoopCounter> log) : IChartLoopCounter
{
    public async Task CountAsync(string eventCode, string reasonCode, CancellationToken ct)
    {
        if (!ChartLoopReportRules.Accepts(eventCode, reasonCode)) return;
        try { await store.CountAsync(DateOnly.FromDateTime(clock.UtcNow), eventCode, reasonCode, ct); }
        catch (Exception e) when (e is not OperationCanceledException) { log.LogWarning(e, "Chart loop count failed"); }
    }
}
