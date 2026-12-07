using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Scenario workbench and forecast accuracy (Phase 13b). A scenario is a hypothetical on the live leasing-pace baseline: <c>FORECAST.MANAGE</c> plus portfolio and leasing read. Saved scenarios keep their
/// inputs only and are the owner's alone; opening one works the figures out again under the owner's current scope. The accuracy report scores the published versions the caller may see.
/// </summary>
public static class ScenarioEndpoints
{
    private const string Tag = "Forecasting";

    public static RouteGroupBuilder MapScenarioEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/forecasts/scenarios/evaluate", async (ScenarioRequest body, HttpContext http, ICurrentUser current, IScenarioService svc, IClock clock, CancellationToken ct) =>
        {
            var stored = Stored(body);
            var result = await Evaluate(stored, current, svc, clock, ct);
            return Respond(http, clock, new ScenarioData(null, null, null, ScenarioMapper.Map(result)), result, stored);
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ForecastManage).WithName("evaluateScenario").WithTags(Tag);

        v1.MapPost("/forecasts/scenarios", async (ScenarioRequest body, HttpContext http, ICurrentUser current, IScenarioService svc, IScenarioStore store, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            if (ScenarioRules.NameProblem(body.Name) is { } nameProblem) throw ApiException.Invalid(nameProblem, new Dictionary<string, string[]> { ["name"] = [nameProblem] });
            var stored = Stored(body);
            var result = await Evaluate(stored, current, svc, clock, ct);
            var user = await current.LoadAsync(ct);
            var row = await store.CreateAsync(user.Id, body.Name!.Trim(), JsonSerializer.Serialize(stored, ForecastEndpoints.Json), ct)
                ?? throw ApiException.Conflict($"You can keep up to {IScenarioStore.MaxPerUser} scenarios. Delete one first.");
            await audit.WriteAsync(user.ExternalSubject, "FORECAST_SCENARIO_SAVED", "FORECAST_SCENARIO", row.ScenarioId, AuditOutcome.Success, null, ct);
            var envelope = Envelope.Of(http, clock, new ScenarioData(row.ScenarioId, row.ScenarioName, row.CreatedAtUtc, ScenarioMapper.Map(result)), DataStatuses.Illustrative);
            return Results.Created($"/api/v1/forecasts/scenarios/{row.ScenarioId}", envelope);
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ForecastManage).WithName("createScenario").WithTags(Tag);

        v1.MapGet("/forecasts/scenarios", async (HttpContext http, ICurrentUser current, IScenarioStore store, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var rows = await store.ListAsync(user.Id, ct);
            return Results.Ok(Envelope.Of(http, clock, new ScenarioListData(rows.Select(r => new ScenarioSummaryData(r.ScenarioId, r.ScenarioName, r.CreatedAtUtc)).ToList()), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.ForecastManage).WithName("listScenarios").WithTags(Tag);

        v1.MapGet("/forecasts/scenarios/{scenarioId:guid}", async (Guid scenarioId, HttpContext http, ICurrentUser current, IScenarioService svc, IScenarioStore store, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var row = await store.GetAsync(user.Id, scenarioId, ct) ?? throw ApiException.NotFound();
            var stored = JsonSerializer.Deserialize<StoredScenario>(row.ParametersJson, ForecastEndpoints.Json) ?? throw ApiException.NotFound();
            var result = await Evaluate(stored, current, svc, clock, ct);
            return Respond(http, clock, new ScenarioData(row.ScenarioId, row.ScenarioName, row.CreatedAtUtc, ScenarioMapper.Map(result)), result, stored);
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.LeasingRead, PermissionCodes.ForecastManage).WithName("getScenario").WithTags(Tag);

        v1.MapDelete("/forecasts/scenarios/{scenarioId:guid}", async (Guid scenarioId, ICurrentUser current, IScenarioStore store, IAuditLog audit, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            if (!await store.DeleteAsync(user.Id, scenarioId, ct)) throw ApiException.NotFound();
            await audit.WriteAsync(user.ExternalSubject, "FORECAST_SCENARIO_DELETED", "FORECAST_SCENARIO", scenarioId, AuditOutcome.Success, null, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.ForecastManage).WithName("deleteScenario").WithTags(Tag);

        v1.MapGet("/forecasts/accuracy", async ([AsParameters] AnalyticsQuery q, HttpContext http, ICurrentUser current, IForecastAccuracyService svc, IClock clock, CancellationToken ct) =>
        {
            var (asOf, _, filter) = AnalyticsEndpoints.Common(q, clock);
            var u = await current.LoadAsync(ct);
            var r = await svc.ReportAsync(u.Id, asOf, ct);
            return AnalyticsEndpoints.Respond(http, clock, ScenarioMapper.Map(r), r.Quality, r.Versions.Any(v => v.ComparedPoints > 0), asOf, filter);
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getForecastAccuracy").WithTags(Tag);

        return v1;
    }

    private static StoredScenario Stored(ScenarioRequest b) =>
        new(b.TermType, b.RegionId, b.MarketId, b.CampusId, b.PropertyId, b.AsOfDate, b.PaceShiftPoints ?? 0m, b.RentChangePercent ?? 0m, b.OfflineBeds ?? 0);

    private static async Task<ScenarioResult> Evaluate(StoredScenario s, ICurrentUser current, IScenarioService svc, IClock clock, CancellationToken ct)
    {
        var termType = (s.TermType ?? AnalyticsEndpoints.DefaultTermType).Trim().ToUpperInvariant();
        var asOf = s.AsOfDate ?? DateOnly.FromDateTime(clock.UtcNow);
        var user = await current.LoadAsync(ct);
        return await svc.EvaluateAsync(user.Id, asOf, termType, new OccupancyFilter(s.RegionId, s.MarketId, s.CampusId, s.PropertyId), new ScenarioInput(s.PaceShiftPoints, s.RentChangePercent, s.OfflineBeds), ct);
    }

    private static IResult Respond(HttpContext http, IClock clock, ScenarioData data, ScenarioResult result, StoredScenario s)
    {
        var filter = new OccupancyFilter(s.RegionId, s.MarketId, s.CampusId, s.PropertyId);
        var asOf = s.AsOfDate ?? DateOnly.FromDateTime(clock.UtcNow);
        return AnalyticsEndpoints.Respond(http, clock, data, result.Quality, true, asOf, filter);
    }
}
