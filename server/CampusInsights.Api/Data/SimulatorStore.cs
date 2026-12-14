using System.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Simulator;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Data;

public sealed record SimulatorPropertyRow(string PropertyCode, string PropertyName, int Available);

public sealed class SimulatorRunRow
{
    public Guid Id { get; set; }
    public string ScenarioCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public string? ParametersJson { get; set; }
    public string? EffectText { get; set; }
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public int Remaining { get; set; }
}

/// <summary>
/// The Simulator's data access (M4). The only writes to demonstration facts go through the eight <c>mycroft.usp_Sim_*</c> procedures (and, for the two scenarios that change no fact table, through the data operations and capture controls the administrator already has) (db/mycroft-simulator.sql), which run as their owner; this class writes
/// only the run record in <c>mycroft.SimRun</c>. Codes, public ids, counts and times only: no internal key leaves it.
/// </summary>
public interface ISimulatorStore
{
    Task<IReadOnlyList<SimulatorPropertyRow>> PropertiesAsync(string scenarioCode, DateTime nowUtc, DateOnly today, CancellationToken ct);
    Task<string?> AudiencePolicyAsync(string ruleCode, CancellationToken ct);
    Task<IReadOnlyList<SimulatorRunRow>> RunsAsync(int limit, CancellationToken ct);
    Task<SimulatorRunRow?> FindRunAsync(Guid runId, CancellationToken ct);
    Task<Guid> BeginAsync(string scenarioCode, Guid actorPublicId, string parametersJson, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<string>> ApplyAsync(Guid runId, string scenarioCode, string propertyCode, int count, DateTime nowUtc, DateOnly today, CancellationToken ct);
    Task<IReadOnlyList<string>> RecoverAsync(Guid runId, string scenarioCode, DateTime nowUtc, DateOnly today, CancellationToken ct);
    Task FinishAsync(Guid runId, string statusCode, string? effectText, DateTime nowUtc, CancellationToken ct);
    /// <summary>Records what a scenario that changes no fact table did (a dataset marked stale, the capture agent paused), so Recover has something to undo. Codes only.</summary>
    Task AddItemAsync(Guid runId, string entityType, string entityCode, CancellationToken ct);
    /// <summary>Marks every unrecovered item of the run as recovered.</summary>
    Task MarkRecoveredAsync(Guid runId, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperSimulatorStore(IDbConnectionFactory db) : ISimulatorStore
{
    /// <summary>The procedures raise 51001 to 51006 with a sentence meant for the person running the scenario; anything else is a real failure.</summary>
    private static bool IsRefusal(SqlException e) => e.Number is >= 51001 and <= 51006;

    public async Task<IReadOnlyList<SimulatorPropertyRow>> PropertiesAsync(string scenarioCode, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        if (scenarioCode == SimulatorCatalog.SlipPace)
        {
            // The same eligibility as mycroft.usp_Sim_SlipPace: exactly the three newest snapshots, each with last year's snapshot at the same point, a target of at least 20 beds, room to fall
            // by the gap and not already changed by a run that is not recovered.
            return (await c.QueryAsync<SimulatorPropertyRow>(new CommandDefinition("""
                SELECT p.PropertyCode, p.PropertyName,
                       CASE WHEN (SELECT COUNT(*) FROM sem.fnPaceRecent(@asOf) r CROSS APPLY(SELECT CAST(ROUND(r.PriorNetLeasedBeds * 1.0 * r.TargetBeds / NULLIF(r.PriorTargetBeds, 0), 0) AS INT) AS Expected) x
                                  WHERE r.PropertyKey = p.PropertyKey AND r.SnapshotRank <= 3 AND r.PriorTargetBeds > 0 AND r.TargetBeds >= 20
                                    AND x.Expected - @gap >= 0 AND x.Expected - @gap < r.NetLeasedBeds
                                    AND NOT EXISTS(SELECT 1 FROM mycroft.SimRunItem i WHERE i.EntityType = N'PACE_SNAPSHOT' AND i.EntityKey = r.LeasingPaceSnapshotKey AND i.RecoveredAtUtc IS NULL)) = 3 THEN 1 ELSE 0 END AS Available
                FROM dw.DimProperty p WHERE p.IsActive = 1 ORDER BY p.PropertyCode
                """, new { asOf = today.ToDateTime(TimeOnly.MinValue), gap = SimulatorCatalog.PaceGapBeds }, cancellationToken: ct))).ToList();
        }
        if (scenarioCode == SimulatorCatalog.ExpenseOverrun)
        {
            // The same eligibility as mycroft.usp_Sim_ExpenseOverrun: a budget for the month, room to reach the overrun with a positive line, a budget big enough for the change to be material and no earlier run left unrecovered.
            return (await c.QueryAsync<SimulatorPropertyRow>(new CommandDefinition("""
                SELECT p.PropertyCode, p.PropertyName,
                       CASE WHEN x.BudgetAmount IS NOT NULL AND ROUND(x.BudgetAmount * (1 + @over / 100.0) - x.ActualToDate, 0) > 0 AND x.BudgetAmount * @over / 100.0 >= @materiality
                             AND NOT EXISTS(SELECT 1 FROM mycroft.SimRunItem i JOIN dw.FactFinancialTransaction t ON t.FinancialTransactionKey = i.EntityKey
                                            WHERE i.EntityType = N'LEDGER_LINE' AND i.RecoveredAtUtc IS NULL AND t.PropertyKey = p.PropertyKey) THEN 1 ELSE 0 END AS Available
                FROM dw.DimProperty p LEFT JOIN sem.fnExpenseMonthToDate(@monthStart, @asOf) x ON x.PropertyKey = p.PropertyKey
                WHERE p.IsActive = 1 ORDER BY p.PropertyCode
                """, new { monthStart = new DateTime(today.Year, today.Month, 1), asOf = today.ToDateTime(TimeOnly.MinValue), over = SimulatorCatalog.ExpenseOverPercent, materiality = SimulatorCatalog.ExpenseMateriality },
                cancellationToken: ct))).ToList();
        }
        if (scenarioCode is SimulatorCatalog.StaleFeed or SimulatorCatalog.CaptureStall) return [];
        if (scenarioCode == SimulatorCatalog.StallApplications)
        {
            // The same eligibility as mycroft.usp_Sim_StallApplications (db/mycroft-simulator.sql); src/gates/simulator.test.ts keeps the stage and status lists in step.
            return (await c.QueryAsync<SimulatorPropertyRow>(new CommandDefinition("""
                SELECT p.PropertyCode, p.PropertyName,
                       (SELECT COUNT(*) FROM dw.FactApplication a
                        WHERE a.PropertyKey = p.PropertyKey
                          AND a.ApplicationStatusCode NOT IN (N'WITHDRAWN', N'DECLINED', N'DENIED', N'CANCELLED', N'EXECUTED')
                          AND a.CurrentStageCode IN (N'APPLICATION_STARTED', N'APPLICATION_SUBMITTED', N'APPROVED', N'LEASE_OFFERED')
                          AND NOT EXISTS(SELECT 1 FROM mycroft.SimRunItem i WHERE i.EntityType = N'APPLICATION' AND i.EntityKey = a.ApplicationKey AND i.RecoveredAtUtc IS NULL)
                          AND NOT EXISTS(SELECT 1 FROM dw.FactApplicationStageEvent e JOIN dw.DimLeaseStage st ON st.LeaseStageKey = e.LeaseStageKey
                                         WHERE e.ApplicationKey = a.ApplicationKey AND st.StageCode = @stage AND e.EventAtUtc > DATEADD(HOUR, -@age, @nowUtc))) AS Available
                FROM dw.DimProperty p WHERE p.IsActive = 1 ORDER BY p.PropertyCode
                """, new { stage = SimulatorCatalog.StalledStage, age = SimulatorCatalog.StallAgeHours, nowUtc }, cancellationToken: ct))).ToList();
        }
        return (await c.QueryAsync<SimulatorPropertyRow>(new CommandDefinition(
            "SELECT PropertyCode, PropertyName, 1 AS Available FROM dw.DimProperty WHERE IsActive = 1 ORDER BY PropertyCode", cancellationToken: ct))).ToList();
    }

    public async Task<string?> AudiencePolicyAsync(string ruleCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<string>(new CommandDefinition("""
            SELECT TOP (1) v.AudiencePolicyJson
            FROM mycroft.MonitorRule r JOIN mycroft.MonitorRuleVersion v ON v.MonitorRuleKey = r.MonitorRuleKey
            WHERE r.RuleCode = @ruleCode ORDER BY CASE WHEN v.StateCode = N'ACTIVE' THEN 0 ELSE 1 END, v.VersionNumber DESC
            """, new { ruleCode }, cancellationToken: ct));
    }

    private const string RunSelect = """
        SELECT r.PublicId AS Id, r.ScenarioCode, r.StatusCode, r.ParametersJson, r.EffectText, r.StartedAtUtc, r.CompletedAtUtc,
               (SELECT COUNT(*) FROM mycroft.SimRunItem i WHERE i.SimRunKey = r.SimRunKey AND i.RecoveredAtUtc IS NULL) AS Remaining
        FROM mycroft.SimRun r
        """;

    public async Task<IReadOnlyList<SimulatorRunRow>> RunsAsync(int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SimulatorRunRow>(new CommandDefinition($"SELECT TOP (@limit) * FROM ({RunSelect}) x ORDER BY x.StartedAtUtc DESC", new { limit }, cancellationToken: ct))).ToList();
    }

    public async Task<SimulatorRunRow?> FindRunAsync(Guid runId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SimulatorRunRow>(new CommandDefinition(RunSelect + " WHERE r.PublicId = @runId", new { runId }, cancellationToken: ct));
    }

    public async Task<Guid> BeginAsync(string scenarioCode, Guid actorPublicId, string parametersJson, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @id UNIQUEIDENTIFIER = NEWID();
            INSERT mycroft.SimRun(PublicId, ScenarioCode, StatusCode, StartedByUserKey, StartedAtUtc, ParametersJson)
            VALUES(@id, @scenarioCode, N'RUNNING', (SELECT AppUserKey FROM app.AppUser WHERE PublicId = @actorPublicId), @nowUtc, @parametersJson);
            SELECT @id;
            """, new { scenarioCode, actorPublicId, parametersJson, nowUtc }, cancellationToken: ct));
    }

    private static async Task<long> RunKeyAsync(IDbConnection c, Guid runId, CancellationToken ct) =>
        await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT SimRunKey FROM mycroft.SimRun WHERE PublicId = @runId", new { runId }, cancellationToken: ct))
        ?? throw ApiException.NotFound("That simulator run was not found.");

    public async Task<IReadOnlyList<string>> ApplyAsync(Guid runId, string scenarioCode, string propertyCode, int count, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var key = await RunKeyAsync(c, runId, ct);
        try
        {
            if (scenarioCode == SimulatorCatalog.StallApplications)
                return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_StallApplications",
                    new { SimRunKey = key, PropertyCode = propertyCode, Count = count, NowUtc = nowUtc, AgeHours = SimulatorCatalog.StallAgeHours }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
            if (scenarioCode == SimulatorCatalog.SlipPace)
                return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_SlipPace",
                    new { SimRunKey = key, PropertyCode = propertyCode, AsOfDate = today.ToDateTime(TimeOnly.MinValue), GapBeds = SimulatorCatalog.PaceGapBeds }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
            if (scenarioCode == SimulatorCatalog.ExpenseOverrun)
                return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_ExpenseOverrun",
                    new { SimRunKey = key, PropertyCode = propertyCode, MonthStart = new DateTime(today.Year, today.Month, 1), AsOfDate = today.ToDateTime(TimeOnly.MinValue), OverPercent = SimulatorCatalog.ExpenseOverPercent,
                        MinVariance = SimulatorCatalog.ExpenseMateriality }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
            return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_CriticalWorkOrder",
                new { SimRunKey = key, PropertyCode = propertyCode, OpenedDate = today.AddDays(-SimulatorCatalog.WorkOrderAgeDays).ToDateTime(TimeOnly.MinValue), NowUtc = nowUtc }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
        }
        catch (SqlException e) when (IsRefusal(e)) { throw ApiException.Conflict(e.Message); }
    }

    public async Task<IReadOnlyList<string>> RecoverAsync(Guid runId, string scenarioCode, DateTime nowUtc, DateOnly today, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var key = await RunKeyAsync(c, runId, ct);
        try
        {
            if (scenarioCode == SimulatorCatalog.StallApplications)
                return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_RecoverApplications", new { SimRunKey = key, NowUtc = nowUtc }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
            if (scenarioCode == SimulatorCatalog.SlipPace)
                return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_RecoverPace", new { SimRunKey = key }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
            if (scenarioCode == SimulatorCatalog.ExpenseOverrun)
                return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_RecoverExpense", new { SimRunKey = key, AsOfDate = today.ToDateTime(TimeOnly.MinValue) }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
            return (await c.QueryAsync<string>(new CommandDefinition("mycroft.usp_Sim_RecoverWorkOrder",
                new { SimRunKey = key, CompletedDate = today.ToDateTime(TimeOnly.MinValue), NowUtc = nowUtc }, commandType: CommandType.StoredProcedure, cancellationToken: ct))).ToList();
        }
        catch (SqlException e) when (IsRefusal(e)) { throw ApiException.Conflict(e.Message); }
    }

    public async Task FinishAsync(Guid runId, string statusCode, string? effectText, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE mycroft.SimRun SET StatusCode = @statusCode, EffectText = @effectText, CompletedAtUtc = @nowUtc WHERE PublicId = @runId",
            new { runId, statusCode, effectText, nowUtc }, cancellationToken: ct));
    }

    public async Task AddItemAsync(Guid runId, string entityType, string entityCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var key = await RunKeyAsync(c, runId, ct);
        await c.ExecuteAsync(new CommandDefinition("INSERT mycroft.SimRunItem(SimRunKey, EntityType, EntityKey, EntityCode) VALUES(@key, @entityType, 0, LEFT(@entityCode, 80))", new { key, entityType, entityCode }, cancellationToken: ct));
    }

    public async Task MarkRecoveredAsync(Guid runId, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition(
            "UPDATE i SET RecoveredAtUtc = @nowUtc FROM mycroft.SimRunItem i JOIN mycroft.SimRun r ON r.SimRunKey = i.SimRunKey WHERE r.PublicId = @runId AND i.RecoveredAtUtc IS NULL", new { runId, nowUtc }, cancellationToken: ct));
    }
}
