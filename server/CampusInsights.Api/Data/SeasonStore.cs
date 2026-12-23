using CampusInsights.Api.Contracts;
using System.Data;
using System.Text.Json;
using CampusInsights.Api.Metrics;
using Dapper;
using Microsoft.Data.SqlClient;

namespace CampusInsights.Api.Data;

public sealed record SeasonRunRow(long RunKey, string SeasonCode, int RandomSeed, DateOnly StartDate, DateOnly SeasonDate, int WeekNo, int TotalWeeks, decimal ShockPercent,
    string StateCode, string? CheckResult, int? JournalRows, int? ResetMilliseconds);
public sealed record SeasonPropertyRow(long PropertyKey, Guid PropertyId, string PropertyCode, string PropertyName, decimal MonthlyRent);
public sealed record SeasonLeverRow(int WeekNo, long PropertyKey, string PropertyName, string LeverCode, decimal LeverValue, string ByName);
public sealed record SeasonWeekRow(long PropertyKey, int WeekNo, int SeededLeases, int SimulatedLeases, decimal ConcessionCost, decimal LeasingCost,
    int WorkOpened, int WorkDone, int TurnsOpened, int TurnsReady, decimal OtherCost);
public sealed record SeasonDelta(string P, int Leases, int Leads, int Apps, decimal Concession, decimal Leasing, int Seeded, int Simulated,
    int Work, int WorkCapacity, int Turns, int TurnCapacity, decimal Utilities, decimal Insurance, decimal Crew);

public interface ISeasonStore
{
    /// <summary>The run that holds changes, if any, else the latest one reset.</summary>
    Task<SeasonRunRow?> LatestAsync(CancellationToken ct);
    Task<IReadOnlyList<SeasonPeriodData>> PeriodsAsync(CancellationToken ct);
    /// <summary>The season's properties this person may see; all of them when no person is given.</summary>
    Task<IReadOnlyList<SeasonPropertyRow>> PropertiesAsync(long runKey, long? userKey, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<string>> CodesAsync(IReadOnlyList<Guid> propertyIds, long userKey, DateTime nowUtc, CancellationToken ct);
    Task<IReadOnlyList<SeasonLeverRow>> LeversAsync(long runKey, CancellationToken ct);
    Task<IReadOnlyList<SeasonWeekRow>> WeeksAsync(long runKey, CancellationToken ct);
    Task<IReadOnlyDictionary<string, IReadOnlyList<SeededPace>>> SeededPaceAsync(long runKey, CancellationToken ct);
    Task SaveDecisionAsync(long runKey, int weekNo, long propertyKey, string leverCode, decimal value, long userKey, DateTime nowUtc, CancellationToken ct);
    Task StartAsync(string seasonCode, int seed, DateOnly startDate, int weeks, int shockPercent, long userKey, DateTime nowUtc, IReadOnlyList<string> propertyCodes, CancellationToken ct);
    Task AdvanceAsync(long runKey, int weekNo, DateOnly toDate, IReadOnlyList<SeasonDelta> deltas, CancellationToken ct);
    Task EndAsync(long runKey, DateTime nowUtc, CancellationToken ct);
    Task ResetAsync(DateTime nowUtc, CancellationToken ct);
}

/// <summary>The only caller of the season procedures (db/sim-procedures.sql), which are the only writers of facts during a season. src/gates/season.test.ts holds that.</summary>
public sealed class DapperSeasonStore(IDbConnectionFactory db) : ISeasonStore
{
    private static readonly JsonSerializerOptions Camel = new(JsonSerializerDefaults.Web);

    /// <summary>The procedures raise 51101 to 51106 with a sentence meant for the person running the season.</summary>
    private static async Task RunAsync(Func<Task> work)
    {
        try { await work(); }
        catch (SqlException e) when (e.Number is >= 51101 and <= 51106) { throw Domain.ApiException.Conflict(e.Message); }
    }

    public async Task<IReadOnlyList<SeasonPeriodData>> PeriodsAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SeasonPeriodData>(new CommandDefinition("SELECT StartedAtUtc, ResetAtUtc FROM app.SimRun ORDER BY SimRunKey", cancellationToken: ct))).AsList();
    }

    public async Task<SeasonRunRow?> LatestAsync(CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SeasonRunRow>(new CommandDefinition("""
            SELECT TOP(1) SimRunKey AS RunKey, SeasonCode, RandomSeed, StartDate, SeasonDate, WeekNo, TotalWeeks, ShockPercent, StateCode, CheckResult, JournalRows, ResetMilliseconds
            FROM app.SimRun ORDER BY CASE WHEN ActiveSlot = 1 THEN 0 ELSE 1 END, SimRunKey DESC
            """, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<SeasonPropertyRow>> PropertiesAsync(long runKey, long? userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SeasonPropertyRow>(new CommandDefinition("""
            SELECT p.PropertyKey, p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName,
                   CAST(ISNULL((SELECT AVG(r.MonthlyRatePerBed) FROM dw.FactRateCard r WHERE r.PropertyKey = p.PropertyKey), 0) AS DECIMAL(19,4)) AS MonthlyRent
            FROM app.SimRunProperty s JOIN dw.DimProperty p ON p.PropertyKey = s.PropertyKey
            WHERE s.SimRunKey = @runKey AND (@userKey IS NULL OR p.PropertyKey IN(SELECT PropertyKey FROM app.fnAllowedProperty(@userKey, @nowUtc)))
            ORDER BY p.PropertyName
            """, new { runKey, userKey, nowUtc }, cancellationToken: ct))).AsList();
    }

    public async Task<IReadOnlyList<string>> CodesAsync(IReadOnlyList<Guid> propertyIds, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<string>(new CommandDefinition("""
            SELECT p.PropertyCode FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @nowUtc) al ON al.PropertyKey = p.PropertyKey
            WHERE p.PublicId IN @propertyIds AND p.IsActive = 1
            """, new { propertyIds, userKey, nowUtc }, cancellationToken: ct))).AsList();
    }

    public async Task<IReadOnlyList<SeasonLeverRow>> LeversAsync(long runKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SeasonLeverRow>(new CommandDefinition("""
            SELECT d.WeekNo, d.PropertyKey, p.PropertyName, d.LeverCode, d.LeverValue, u.DisplayName AS ByName
            FROM app.SimDecision d JOIN dw.DimProperty p ON p.PropertyKey = d.PropertyKey JOIN app.AppUser u ON u.AppUserKey = d.AppUserKey
            WHERE d.SimRunKey = @runKey ORDER BY d.SimDecisionKey
            """, new { runKey }, cancellationToken: ct))).AsList();
    }

    public async Task<IReadOnlyList<SeasonWeekRow>> WeeksAsync(long runKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SeasonWeekRow>(new CommandDefinition(
            "SELECT PropertyKey, WeekNo, SeededLeases, SimulatedLeases, ConcessionCost, LeasingCost, WorkOpened, WorkDone, TurnsOpened, TurnsReady, OtherCost FROM app.SimWeek WHERE SimRunKey = @runKey ORDER BY WeekNo",
            new { runKey }, cancellationToken: ct))).AsList();
    }

    private sealed record PaceRow(string PropertyCode, DateOnly SnapshotDate, int NetLeased, int Leads, int Applications);

    public async Task<IReadOnlyDictionary<string, IReadOnlyList<SeededPace>>> SeededPaceAsync(long runKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // A changed row's seeded values are in the journal, so the path with no action is read from there.
        var rows = await c.QueryAsync<PaceRow>(new CommandDefinition("""
            SELECT p.PropertyCode, d.DateValue AS SnapshotDate,
                   COALESCE(CAST(JSON_VALUE(j.BeforeJson, '$.NetLeasedBeds') AS INT), s.NetLeasedBeds) AS NetLeased,
                   COALESCE(CAST(JSON_VALUE(j.BeforeJson, '$.LeadCount') AS INT), s.LeadCount) AS Leads,
                   COALESCE(CAST(JSON_VALUE(j.BeforeJson, '$.ApplicationCount') AS INT), s.ApplicationCount) AS Applications
            FROM app.SimRunProperty rp JOIN dw.DimProperty p ON p.PropertyKey = rp.PropertyKey
            JOIN dw.FactLeasingPaceSnapshot s ON s.PropertyKey = p.PropertyKey AND s.AcademicTermKey = app.fnSimTerm(@runKey, p.PropertyKey)
            JOIN dw.DimDate d ON d.DateKey = s.SnapshotDateKey
            LEFT JOIN app.SimChange j ON j.SimRunKey = @runKey AND j.TableName = N'FactLeasingPaceSnapshot' AND j.RowKey = s.LeasingPaceSnapshotKey
            WHERE rp.SimRunKey = @runKey ORDER BY p.PropertyCode, d.DateValue
            """, new { runKey }, cancellationToken: ct));
        return rows.GroupBy(r => r.PropertyCode).ToDictionary(g => g.Key,
            g => (IReadOnlyList<SeededPace>)g.Select(r => new SeededPace(r.SnapshotDate, r.NetLeased, r.Leads, r.Applications)).ToList());
    }

    public async Task SaveDecisionAsync(long runKey, int weekNo, long propertyKey, string leverCode, decimal value, long userKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO app.SimDecision(SimRunKey, WeekNo, PropertyKey, LeverCode, LeverValue, AppUserKey, DecidedAtUtc)
            VALUES(@runKey, @weekNo, @propertyKey, @leverCode, @value, @userKey, @nowUtc)
            """, new { runKey, weekNo, propertyKey, leverCode, value, userKey, nowUtc }, cancellationToken: ct));
    }

    public async Task StartAsync(string seasonCode, int seed, DateOnly startDate, int weeks, int shockPercent, long userKey, DateTime nowUtc, IReadOnlyList<string> propertyCodes, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await RunAsync(() => c.ExecuteAsync(new CommandDefinition("app.usp_SimStartSeason",
            new { SeasonCode = seasonCode, Seed = seed, StartDate = startDate, Weeks = weeks, ShockPercent = (decimal)shockPercent, UserKey = userKey, NowUtc = nowUtc, PropertyCodes = JsonSerializer.Serialize(propertyCodes) },
            commandType: CommandType.StoredProcedure, cancellationToken: ct)));
    }

    public async Task AdvanceAsync(long runKey, int weekNo, DateOnly toDate, IReadOnlyList<SeasonDelta> deltas, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await RunAsync(() => c.ExecuteAsync(new CommandDefinition("app.usp_SimAdvanceWeek",
            new { RunKey = runKey, WeekNo = weekNo, ToDate = toDate, DeltasJson = JsonSerializer.Serialize(deltas, Camel) },
            commandType: CommandType.StoredProcedure, commandTimeout: 120, cancellationToken: ct)));
    }

    public async Task EndAsync(long runKey, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("UPDATE app.SimRun SET StateCode = N'ENDED', EndedAtUtc = @nowUtc WHERE SimRunKey = @runKey AND StateCode = N'RUNNING'",
            new { runKey, nowUtc }, cancellationToken: ct));
    }

    public async Task ResetAsync(DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await RunAsync(() => c.ExecuteAsync(new CommandDefinition("app.usp_SimReset", new { NowUtc = nowUtc }, commandType: CommandType.StoredProcedure, commandTimeout: 300, cancellationToken: ct)));
    }
}
