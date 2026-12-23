using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using System.Text.Json;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>A scenario's inputs as saved: the question, never the answer. The figures are worked out again, under the person's current scope, whenever it is opened.</summary>
public sealed record StoredScenario(string? TermType, Guid? RegionId, Guid? MarketId, Guid? CampusId, Guid? PropertyId, DateOnly? AsOfDate, decimal PaceShiftPoints, decimal RentChangePercent, int OfflineBeds);

public sealed record ScenarioResult(ScenarioInput Input, string? AcademicYearCode, DateOnly? TermStart, string? CurrencyCode, IReadOnlyList<ScenarioLine> Lines, int PropertiesInScope, MetricStatus Status,
    DataFreshness Freshness, IReadOnlyList<string> Warnings)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IScenarioService
{
    Task<ScenarioResult> EvaluateAsync(long userKey, DateOnly asOf, string termType, OccupancyFilter filter, ScenarioInput input, CancellationToken ct);
}

/// <summary>Works a what-if out from the live leasing-pace baseline and the scope's average contractual rent (LEA-016). Both are the existing governed services, so the scope is theirs.</summary>
public sealed class ScenarioService(IForecastService forecasts, IRenewalService renewals) : IScenarioService
{
    public async Task<ScenarioResult> EvaluateAsync(long userKey, DateOnly asOf, string termType, OccupancyFilter filter, ScenarioInput input, CancellationToken ct)
    {
        var pace = await forecasts.PaceAsync(userKey, asOf, termType, filter, ct);
        if (pace.Forecast?.ForecastNet is not { } beds) throw ApiException.Conflict("There is no leasing-pace baseline for this scope and date, so there is nothing to build a scenario on.");
        var target = pace.Forecast.Target;
        if (ScenarioCalculator.Problem(input, target) is { } problem) throw ApiException.Invalid(problem);
        var (from, to) = renewals.ResolvePeriod(asOf, null, null);
        var rent = await renewals.RentAsync(userKey, asOf, from, to, filter, ct);
        var monthlyRent = rent.Metrics.AverageRent.Value;
        var warnings = new List<string>(pace.Warnings) { BaselineParameters.Hypothetical };
        if (monthlyRent is null) warnings.Add("No average contractual rent exists for this scope, so there is no revenue line.");
        var lines = ScenarioCalculator.Run(new ScenarioBase(beds, target, monthlyRent), input);
        return new ScenarioResult(input, pace.Forecast.YearCode, pace.Forecast.TermStart, monthlyRent is null ? null : rent.CurrencyCode, lines, pace.Properties.Count, pace.Status, pace.Freshness, warnings);
    }
}

public sealed record ScenarioRow(Guid ScenarioId, string ScenarioName, string ParametersJson, DateTime CreatedAtUtc);

/// <summary>Reading a person's saved scenarios, for callers that must not be able to change them.</summary>
public interface IScenarioReader
{
    Task<IReadOnlyList<ScenarioRow>> ListAsync(long userKey, CancellationToken ct);
}

/// <summary>Saved scenarios, private to their owner. At most <see cref="MaxPerUser"/> each.</summary>
public interface IScenarioStore : IScenarioReader
{
    public const int MaxPerUser = 50;

    Task<ScenarioRow?> GetAsync(long userKey, Guid scenarioId, CancellationToken ct);

    /// <summary>Null when the person already holds the maximum.</summary>
    Task<ScenarioRow?> CreateAsync(long userKey, string name, string parametersJson, CancellationToken ct);

    Task<bool> DeleteAsync(long userKey, Guid scenarioId, CancellationToken ct);
}

public sealed class DapperScenarioStore(IDbConnectionFactory db) : IScenarioStore
{
    private const string Columns = "s.PublicId AS ScenarioId, s.ScenarioName, s.ParametersJson, s.CreatedAtUtc";

    public async Task<IReadOnlyList<ScenarioRow>> ListAsync(long userKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ScenarioRow>(new CommandDefinition($"SELECT {Columns} FROM app.ForecastScenario s WHERE s.AppUserKey = @userKey ORDER BY s.CreatedAtUtc DESC, s.ForecastScenarioKey DESC", new { userKey }, cancellationToken: ct))).ToList();
    }

    public async Task<ScenarioRow?> GetAsync(long userKey, Guid scenarioId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ScenarioRow>(new CommandDefinition($"SELECT {Columns} FROM app.ForecastScenario s WHERE s.AppUserKey = @userKey AND s.PublicId = @scenarioId", new { userKey, scenarioId }, cancellationToken: ct));
    }

    public async Task<ScenarioRow?> CreateAsync(long userKey, string name, string parametersJson, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ScenarioRow>(new CommandDefinition($"""
            INSERT INTO app.ForecastScenario(AppUserKey, ScenarioName, ParametersJson)
            OUTPUT INSERTED.PublicId AS ScenarioId, INSERTED.ScenarioName, INSERTED.ParametersJson, INSERTED.CreatedAtUtc
            SELECT @userKey, @name, @parametersJson WHERE (SELECT COUNT(*) FROM app.ForecastScenario WHERE AppUserKey = @userKey) < @max
            """, new { userKey, name, parametersJson, max = IScenarioStore.MaxPerUser }, cancellationToken: ct));
    }

    public async Task<bool> DeleteAsync(long userKey, Guid scenarioId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.ForecastScenario WHERE AppUserKey = @userKey AND PublicId = @scenarioId", new { userKey, scenarioId }, cancellationToken: ct)) == 1;
    }
}
