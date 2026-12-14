using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Services;
using CampusInsights.Api.Services.Ai;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The Simulator, the activity timeline and the Winston configuration for the data administrator (M4). Reading is <c>ADMIN.DATA</c>; running or recovering a scenario also needs <c>MYCROFT.SIMULATE</c> and is audited.
/// </summary>
public static class SimulatorEndpoints
{
    private const string Tag = "Mycroft Administration";

    public static RouteGroupBuilder MapSimulatorEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/admin/mycroft/simulator", async (HttpContext http, ISimulatorService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.OverviewAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getMycroftSimulator").WithTags(Tag);

        v1.MapPost("/admin/mycroft/simulator/runs", async (SimulatorRunRequest body, HttpContext http, ICurrentUser current, ISimulatorService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RunAsync(await current.LoadAsync(ct), body, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftSimulate).WithName("runMycroftScenario").WithTags(Tag);

        v1.MapPost("/admin/mycroft/simulator/runs/{runId:guid}/recover", async (Guid runId, HttpContext http, ICurrentUser current, ISimulatorService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.RecoverAsync(await current.LoadAsync(ct), runId, Correlation.Of(http), ct))))
            .RequirePermission(PermissionCodes.AdminData, PermissionCodes.MycroftSimulate).WithName("recoverMycroftScenario").WithTags(Tag);

        v1.MapGet("/admin/mycroft/activity", async (string? kind, int? windowHours, int? limit, HttpContext http, IMycroftActivityService svc, IClock clock, CancellationToken ct) =>
        {
            if (kind is not null && !MycroftActivityRules.Kinds.Contains(kind)) throw ApiException.Invalid("kind is not valid.", new Dictionary<string, string[]> { ["kind"] = ["Use one of the activity kinds."] });
            return Results.Ok(Envelope.Of(http, clock, await svc.ActivityAsync(kind, windowHours, MycroftAdminService.ClampLimit(limit), ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("listMycroftActivity").WithTags(Tag);

        v1.MapGet("/admin/mycroft/activity/summary", async (HttpContext http, IMycroftActivityService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SummaryAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getMycroftActivitySummary").WithTags(Tag);

        v1.MapGet("/admin/winston/overview", async (HttpContext http, IClaudeClientFactory claude, IOptions<AiOptions> ai, IRuntimeSettings live, IClock clock, CancellationToken ct) =>
        {
            var winston = Options.Create(await live.WinstonAsync(ct));
            var source = claude.Source;
            var keyLabel = source switch
            {
                ClaudeKeySource.Override => "The key set for publishing to the test host",
                ClaudeKeySource.Configuration => "User secrets or server configuration",
                ClaudeKeySource.Environment => "The ANTHROPIC_API_KEY environment variable",
                _ => "No key is set",
            };
            var data = new WinstonAdminOverview(claude.IsConfigured ? "MODEL" : "OFFLINE", claude.IsConfigured ? "Winston answers with the language model" : "Winston answers offline, from fixed rules",
                source.ToString().ToUpperInvariant(), keyLabel, ai.Value.Model, winston.Value.Enabled, winston.Value.DisabledKinds, WinstonProposalCatalogue.All.Count(), WinstonPageCatalogue.All.Count(),
                WinstonPersonaPacks.All.Count(), AiToolbox.All.Select(t => new WinstonToolInfo(t.Name, t.Description)).ToList(),
                AiUseCases.All.Select(u => new WinstonUseCaseInfo(u.Code, u.Title, u.Risk.ToString().ToUpperInvariant(), u.Control, u.Tools)).ToList(), AiUseCases.Prohibitions,
                new WinstonLimitsInfo(AiLimits.MaxQuestionChars, AiLimits.MaxToolCalls, AiLimits.MaxOutputTokens, AiLimits.UserTokensPerDay, AiLimits.UserRequestsPerHour, AiLimits.SystemTokensPerDay));
            return Results.Ok(Envelope.Of(http, clock, data));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getWinstonAdminOverview").WithTags("Administration & Data Operations");
        return v1;
    }
}
