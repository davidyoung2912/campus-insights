using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Ai;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// The governed assistant (Phase 14a). <c>AI.USE</c> plus portfolio read. The model, or the offline assistant when there is no key, can call only the four approved tools, each of
/// which runs the existing scoped services as the signed-in person. There is no SQL path and no tool that changes data. Usage totals are visible to <c>ADMIN.DATA</c>.
/// </summary>
public static class AiEndpoints
{
    private const string Tag = "AI Business Intelligence";

    public static RouteGroupBuilder MapAiEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapPost("/ai/ask", async (AiAskRequest body, HttpContext http, ICurrentUser current, IAiOrchestrator ai, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var c = body.Context?.Chart;
            var (chart, problem) = AiChartRules.Check(c?.WidgetKey, c?.MetricCode, c?.PeriodFrom, c?.PeriodTo, c?.Labels);
            if (problem is not null) throw ApiException.Invalid(problem, new Dictionary<string, string[]> { ["context.chart"] = [problem] });
            var result = await ai.AskAsync(user, new AiAskInput(body.Question, body.ConversationId, body.Context?.PropertyId, body.Context?.RegionId, chart), ct);
            return Results.Ok(Envelope.Of(http, clock, AiMapper.Map(result), result.DataStatus));
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.AiUse).WithName("askBusinessIntelligence").WithTags(Tag);

        v1.MapGet("/ai/catalogue", (HttpContext http, AnthropicAiModel model, IClock clock) =>
            Results.Ok(Envelope.Of(http, clock, AiMapper.Catalogue(model.IsConfigured ? "MODEL" : "OFFLINE"))))
            .RequirePermission(PermissionCodes.AiUse).WithName("getAiCatalogue").WithTags(Tag);

        v1.MapGet("/ops/ai-usage", async (HttpContext http, IAiUsageStore store, IClock clock, CancellationToken ct) =>
        {
            var since = clock.UtcNow.Date;
            var s = await store.SummaryAsync(since, ct);
            return Results.Ok(Envelope.Of(http, clock, new AiUsageData(since, s.Requests, s.InputTokens, s.OutputTokens, s.Refused, s.Fallbacks, s.DistinctUsers, AiLimits.SystemTokensPerDay)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getAiUsage").WithTags("Administration & Data Operations");
        return v1;
    }
}
