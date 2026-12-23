using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Simulator;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Services;

public interface ISimulatorReader
{
    Task<SimulatorOverview> OverviewAsync(CancellationToken ct);
}

public interface ISimulatorService : ISimulatorReader
{
    Task<SimulatorRunData> RunAsync(UserRecord user, SimulatorRunRequest request, Guid correlationId, CancellationToken ct);
    Task<SimulatorRunData> RecoverAsync(UserRecord user, Guid runId, Guid correlationId, CancellationToken ct);
}

/// <summary>
/// The Simulator (M4, docs/mycroft-plan.md section 9): the administrator picks a scenario and a property from lists, a stored procedure changes demonstration facts in one transaction, and Mycroft's capture
/// sees the change as it would any other. Every run and recovery is audited. Switched off by <c>Mycroft:Simulator:Enabled</c>; the permission is <c>MYCROFT.SIMULATE</c> (the endpoint checks it).
/// </summary>
public sealed class SimulatorService(ISimulatorStore store, IMycroftAdminStore adminStore, IOptions<MycroftOptions> options, IClock clock, IAuditLog audit, IDataOpsService dataOps, IMycroftAdminService capture) : ISimulatorService
{
    public const int RunListLimit = 15;
    public const string Notice = "These scenarios change demonstration data only: four through eight fixed procedures, two through the data operations and capture controls the administrator already has. A change made here is seen exactly as one typed into SQL Server Management Studio would be.";

    private bool Enabled => options.Value.Simulator.Enabled;

    public async Task<SimulatorOverview> OverviewAsync(CancellationToken ct)
    {
        if (!Enabled) return new SimulatorOverview(false, [], [], "The Simulator is switched off on this server (Mycroft:Simulator:Enabled).");
        var now = clock.UtcNow;
        var scenarios = new List<SimulatorScenarioData>();
        foreach (var s in SimulatorCatalog.All)
        {
            var policy = AudienceRules.Parse(await store.AudiencePolicyAsync(s.RuleCode, ct) ?? "{}");
            var who = SimulatorCatalog.WhoHears(policy, s.ExpectedSeverity).Select(w => new SimulatorWho(w.RoleCode, SimulatorCatalog.RoleLabel(w.RoleCode), w.ClassCode)).ToList();
            var properties = (await store.PropertiesAsync(s.Code, now, clock.Today, ct)).Select(p => new SimulatorProperty(p.PropertyCode, p.PropertyName, p.Available)).ToList();
            scenarios.Add(new SimulatorScenarioData(s.Number, s.Code, s.Title, s.RuleCode, s.ExpectedSeverity, s.Counts, s.WhatChanges, who, s.WhatToWatch, s.RecoverText, s.WatchRoute, s.WatchLabel, properties, s.TakesProperty));
        }
        var runs = (await store.RunsAsync(RunListLimit, ct)).Select(ToData).ToList();
        return new SimulatorOverview(true, scenarios, runs, Notice);
    }

    public async Task<SimulatorRunData> RunAsync(UserRecord user, SimulatorRunRequest request, Guid correlationId, CancellationToken ct)
    {
        if (!Enabled) throw ApiException.Conflict("The Simulator is switched off on this server.");
        var (scenario, propertyCode, count, problem) = SimulatorRules.Check(request.ScenarioCode, request.PropertyCode, request.Count);
        if (problem is not null || scenario is null || (scenario.TakesProperty && propertyCode is null))
            throw ApiException.Invalid("The scenario request is not valid.", new Dictionary<string, string[]> { ["request"] = [problem ?? "The request is not valid."] });

        var now = clock.UtcNow;
        var runId = await store.BeginAsync(scenario.Code, user.PublicId, JsonSerializer.Serialize(new { propertyCode, count }), now, ct);
        IReadOnlyList<string> codes;
        try { codes = await ApplyScenarioAsync(user, runId, scenario, propertyCode, count, now, correlationId, ct); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            await store.FinishAsync(runId, SimRunStatus.Failed, e is ApiException ? e.Message : "The change could not be made.", clock.UtcNow, CancellationToken.None);
            throw;
        }
        var effect = SimulatorRules.EffectText(scenario, propertyCode ?? "", codes, recovered: false);
        await store.FinishAsync(runId, SimRunStatus.Applied, effect, clock.UtcNow, ct);
        await AuditAsync(user, "SIMULATOR_RUN", scenario.Code, propertyCode, correlationId, ct);
        return ToData((await store.FindRunAsync(runId, ct))!);
    }

    public async Task<SimulatorRunData> RecoverAsync(UserRecord user, Guid runId, Guid correlationId, CancellationToken ct)
    {
        if (!Enabled) throw ApiException.Conflict("The Simulator is switched off on this server.");
        var run = await store.FindRunAsync(runId, ct) ?? throw ApiException.NotFound("That simulator run was not found.");
        var scenario = SimulatorCatalog.Find(run.ScenarioCode) ?? throw ApiException.Conflict("That scenario is no longer in the catalogue.");
        if (run.StatusCode != SimRunStatus.Applied || run.Remaining == 0) throw ApiException.Conflict("There is nothing left to recover for that run.");
        var propertyCode = ParametersOf(run).PropertyCode ?? (scenario.TakesProperty ? "the property" : "");
        var codes = await RecoverScenarioAsync(user, runId, scenario, correlationId, ct);
        await store.FinishAsync(runId, SimRunStatus.Reverted, SimulatorRules.EffectText(scenario, propertyCode, codes, recovered: true), clock.UtcNow, ct);
        await AuditAsync(user, "SIMULATOR_RECOVER", scenario.Code, propertyCode, correlationId, ct);
        return ToData((await store.FindRunAsync(runId, ct))!);
    }

    /// <summary>Scenarios 1 to 4 change facts through their procedures. Scenario 5 goes through the data operations the Data health page uses, scenario 6 through the capture pause, so audit, pipeline run and quality rows stay consistent; each records an item so Recover has something to undo.</summary>
    private async Task<IReadOnlyList<string>> ApplyScenarioAsync(UserRecord user, Guid runId, SimulatorScenario scenario, string? propertyCode, int count, DateTime now, Guid correlationId, CancellationToken ct)
    {
        switch (scenario.Code)
        {
            case SimulatorCatalog.StaleFeed:
                await dataOps.ChangeAsync(user, SimulatorCatalog.FeedDataset, DataOpsAction.Stale, ct);
                await store.AddItemAsync(runId, "DATASET", SimulatorCatalog.FeedDataset, ct);
                return [SimulatorCatalog.FeedDataset];
            case SimulatorCatalog.CaptureStall:
                await capture.SetCapturePausedAsync(user, true, correlationId, ct);
                await store.AddItemAsync(runId, "CAPTURE", "AGENT", ct);
                return ["AGENT"];
            default:
                return await store.ApplyAsync(runId, scenario.Code, propertyCode!, count, now, clock.Today, ct);
        }
    }

    private async Task<IReadOnlyList<string>> RecoverScenarioAsync(UserRecord user, Guid runId, SimulatorScenario scenario, Guid correlationId, CancellationToken ct)
    {
        switch (scenario.Code)
        {
            case SimulatorCatalog.StaleFeed:
                // Someone may have reloaded the dataset from the Data health page already: that is the recovery this run wanted, not an error.
                try { await dataOps.ChangeAsync(user, SimulatorCatalog.FeedDataset, DataOpsAction.Recover, ct); }
                catch (ApiException e) when (e.Status == StatusCodes.Status409Conflict) { }
                await store.MarkRecoveredAsync(runId, clock.UtcNow, ct);
                return [SimulatorCatalog.FeedDataset];
            case SimulatorCatalog.CaptureStall:
                await capture.SetCapturePausedAsync(user, false, correlationId, ct);
                await store.MarkRecoveredAsync(runId, clock.UtcNow, ct);
                return ["AGENT"];
            default:
                return await store.RecoverAsync(runId, scenario.Code, clock.UtcNow, clock.Today, ct);
        }
    }

    private async Task AuditAsync(UserRecord user, string action, string scenarioCode, string? propertyCode, Guid correlationId, CancellationToken ct)
    {
        await adminStore.AuditAsync(user.PublicId, action, "SIMULATOR_SCENARIO", scenarioCode, propertyCode, clock.UtcNow, correlationId, ct);
        await audit.WriteAsync(user.ExternalSubject, action, "MYCROFT_SIMULATOR", null, AuditOutcome.Success, new { scenario = scenarioCode, property = propertyCode }, ct);
    }

    private static (string? PropertyCode, int? Count) ParametersOf(SimulatorRunRow run)
    {
        if (string.IsNullOrWhiteSpace(run.ParametersJson)) return (null, null);
        try
        {
            using var doc = JsonDocument.Parse(run.ParametersJson);
            var root = doc.RootElement;
            string? code = root.TryGetProperty("propertyCode", out var p) && p.ValueKind == JsonValueKind.String ? p.GetString() : null;
            int? count = root.TryGetProperty("count", out var n) && n.ValueKind == JsonValueKind.Number && n.TryGetInt32(out var i) ? i : null;
            return (code, count);
        }
        catch (JsonException) { return (null, null); }
    }

    private static SimulatorRunData ToData(SimulatorRunRow r)
    {
        var (property, count) = ParametersOf(r);
        var title = SimulatorCatalog.Find(r.ScenarioCode)?.Title ?? r.ScenarioCode;
        return new SimulatorRunData(r.Id, r.ScenarioCode, title, r.StatusCode, property, count, r.EffectText, DateTime.SpecifyKind(r.StartedAtUtc, DateTimeKind.Utc),
            r.CompletedAtUtc is { } c ? DateTime.SpecifyKind(c, DateTimeKind.Utc) : null, r.StatusCode == SimRunStatus.Applied && r.Remaining > 0);
    }
}
