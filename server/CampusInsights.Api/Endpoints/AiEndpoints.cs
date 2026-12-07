using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;
using CampusInsights.Api.Services.Ai;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The governed assistant (Phase 14a). <c>AI.USE</c> plus portfolio read. The model, or the offline assistant when there is no key, can call only the approved tools, each of
/// which runs the existing scoped services as the signed-in person. There is no SQL path and no tool that changes data. Usage totals are visible to <c>ADMIN.DATA</c>.
/// </summary>
public static class AiEndpoints
{
    private const string Tag = "AI Business Intelligence";

    public static RouteGroupBuilder MapAiEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/ai/ask", async (AiAskRequest body, HttpContext http, ICurrentUser current, IAiOrchestrator ai, IAccessService access, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var (page, pageProblem) = WinstonPageRules.Check(body.Context?.Page?.PageCode, await access.PermissionsAsync(ct));
            if (pageProblem is not null) throw ApiException.Invalid(pageProblem, new Dictionary<string, string[]> { ["context.page.pageCode"] = [pageProblem] });
            var c = body.Context?.Chart;
            var (chart, problem) = AiChartRules.Check(c?.WidgetKey, c?.MetricCode, c?.PeriodFrom, c?.PeriodTo, c?.Labels);
            if (problem is not null) throw ApiException.Invalid(problem, new Dictionary<string, string[]> { ["context.chart"] = [problem] });
            var result = await ai.AskAsync(user, new AiAskInput(body.Question, body.ConversationId, body.Context?.PropertyId, body.Context?.RegionId, chart, page), ct);
            return Results.Ok(Envelope.Of(http, clock, AiMapper.Map(result), result.DataStatus));
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.AiUse).WithName("askBusinessIntelligence").WithTags(Tag);

        v1.MapGet("/ai/catalogue", (HttpContext http, AnthropicAiModel model, IClock clock) =>
            Results.Ok(Envelope.Of(http, clock, AiMapper.Catalogue(model.IsConfigured ? "MODEL" : "OFFLINE"))))
            .RequirePermission(PermissionCodes.AiUse).WithName("getAiCatalogue").WithTags(Tag);

        // The pages Winston can help on for this person: the catalogue entries whose permissions they all hold. Product text only; nothing here reads data.
        v1.MapGet("/winston/pages", async (HttpContext http, IAccessService access, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, WinstonMapper.Pages(await access.PermissionsAsync(ct)))))
            .RequirePermission(PermissionCodes.AiUse).WithName("getWinstonPages").WithTags(Tag);

        // Winston's briefing: rules over the person's own open exceptions and assigned actions. No model, no key, nothing written; it needs the same read the Work screens need.
        v1.MapGet("/winston/briefing", async (HttpContext http, ICurrentUser current, IWinstonBriefingService briefing, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await briefing.BriefAsync(await current.LoadAsync(ct), DateOnly.FromDateTime(clock.UtcNow), ct), DataStatuses.Illustrative)))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("getWinstonBriefing").WithTags(Tag);

        v1.MapGet("/ops/ai-usage", async (HttpContext http, IAiUsageStore store, IClock clock, CancellationToken ct) =>
        {
            var since = clock.UtcNow.Date;
            var s = await store.SummaryAsync(since, ct);
            return Results.Ok(Envelope.Of(http, clock, new AiUsageData(since, s.Requests, s.InputTokens, s.OutputTokens, s.Refused, s.Fallbacks, s.DistinctUsers, AiLimits.SystemTokensPerDay)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getAiUsage").WithTags("Administration & Data Operations");
        return v1;
    }
}
