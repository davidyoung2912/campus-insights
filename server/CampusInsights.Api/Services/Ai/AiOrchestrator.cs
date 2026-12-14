using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services.Ai;

public sealed record AiAskInput(string? Question, Guid? ConversationId, Guid? PropertyId, Guid? RegionId, AiChartContext? Chart = null, WinstonPage? Page = null, string? Voice = null, string? PreviousQuestion = null, Guid? PreviousPropertyId = null, IReadOnlySet<string>? Permissions = null, string? SectionId = null, WinstonView? View = null, IReadOnlyList<WinstonTrailEntry>? Trail = null, WinstonTableState? Table = null, Guid? FindingId = null);

public sealed record AiAnswerResult(Guid AnswerId, Guid ConversationId, string AnswerText, string Classification, IReadOnlyList<AiSegment> Segments, IReadOnlyList<AiSource> Sources,
    IReadOnlyList<string> SuggestedQuestions, IReadOnlyList<string> ToolsUsed, int InputTokens, int OutputTokens, decimal EstimatedCost, bool RequiresHumanReview, string DataStatus,
    string Mode, DateOnly? AsOf, string ScopeLabel, string? Notice, IReadOnlyList<AiNextStep>? NextSteps = null,
    Guid? PropertyId = null, bool IsFollowUp = false, IReadOnlyList<WinstonLink>? Links = null, IReadOnlyList<AiEvidenceTable>? Evidence = null);

public interface IAiOrchestrator
{
    Task<AiAnswerResult> AskAsync(UserRecord user, AiAskInput input, CancellationToken ct);
}

/// <summary>
/// One governed question (AI-001..AI-010). It checks the question and the budgets, lets the model or the offline assistant call the approved tools, labels the answer into
/// facts, interpretation and suggestions, adds scope, as-of date and sources from what the tools actually ran, records usage and audits the request. A model failure or
/// refusal never fails the request: the offline assistant answers from the same tools and the notice says why.
/// </summary>
public sealed class AiOrchestrator(AnthropicAiModel model, OfflineAiModel offline, Func<IAiToolbox> toolboxFactory, IAiUsageStore usage, IAuditLog audit, IClock clock, ILogger<AiOrchestrator> log) : IAiOrchestrator
{
    /// <summary>Estimated list prices per million tokens for the default model, for the cost estimate only. UNTUNED and not billing data.</summary>
    private const decimal InputUsdPerMillion = 2m;
    private const decimal OutputUsdPerMillion = 10m;
    private const string UseCase = "AI-UC-01";

    public async Task<AiAnswerResult> AskAsync(UserRecord user, AiAskInput input, CancellationToken ct)
    {
        if (AiQuestionRules.Problem(input.Question) is { } bad) throw ApiException.Invalid(bad, new Dictionary<string, string[]> { ["question"] = [bad] });
        var question = input.Question!.Trim();

        var totals = await usage.TotalsAsync(user.Id, clock.UtcNow, ct);
        if (AiBudget.Problem(totals) is { } over)
        {
            await usage.RecordAsync(new AiUsageEntry(user.Id, UseCase, "OFFLINE", 0, 0, 0, "OVER_BUDGET"), ct);
            await audit.WriteAsync(user.ExternalSubject, "AI_QUESTION_REFUSED", "AI_ASSISTANT", null, AuditOutcome.Denied, new { reason = "budget" }, ct);
            throw ApiException.RateLimited(over);
        }

        // A follow-up keeps the property it was about, unless the person named another (sent as the previous property).
        var followUp = input.PreviousQuestion is not null && AiFollowUp.IsFollowUp(question);
        var context = new AiContext(followUp ? input.PreviousPropertyId ?? input.PropertyId : input.PropertyId, input.RegionId, input.Chart, input.Page, input.Voice, followUp ? input.PreviousQuestion : null, input.Permissions, input.SectionId, input.View, input.Trail, input.Table, input.FindingId);
        var tools = toolboxFactory();
        string? lead = null;
        var noNext = false;
        if (followUp && AiFollowUp.AsksForNext(question))
        {
            var next = await NextPropertyAsync(tools, context, ct);
            noNext = next is null;
            lead = next is { } n
                ? $"Next by {(n.Measure == "noi_vs_budget" ? "NOI against budget" : "leased occupancy")}, furthest behind first: {n.Name}."
                : "There is no further property in the ranking Winston reads. Name a property to look at it.";
            if (next is { } found) context = context with { PropertyId = found.Id };
        }
        IAiModel chosen = model.IsConfigured ? model : offline;
        string? notice = model.IsConfigured ? null : "Winston is in plain mode, so this answer lists the figures without commentary.";
        var outcome = "ANSWERED";
        AiModelOutput output;
        try
        {
            output = noNext ? new AiModelOutput("", 0, 0) : await chosen.AnswerAsync(question, context, tools, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException && ReferenceEquals(chosen, model))
        {
            // AI-010: the model is unavailable, declined or failed. Say so, and answer from the same tools without it.
            log.LogWarning(ex, "AI model path failed; answering offline");
            outcome = ex is AiModelDeclinedException ? "REFUSED" : "FALLBACK";
            notice = ex is AiModelDeclinedException d ? d.Message + " Showing the figures without commentary." : "Winston’s fuller mode is unavailable right now, so this answer lists the figures without commentary.";
            chosen = offline;
            tools = toolboxFactory();
            output = await offline.AnswerAsync(question, context, tools, ct);
        }

        // Markers the model wrote become links the server built from the registry; any it could not resolve are dropped. A typed "take me to" adds its own, and a cited metric links to its page.
        var perms = input.Permissions ?? new HashSet<string>();
        var (answerText, markerLinks) = WinstonDestinations.Resolve(output.Text, perms, context.PropertyId);
        var links = Links(WinstonTrailRules.Prefer(markerLinks, input.Trail, perms, context.PropertyId), WinstonDestinations.Match(question, perms, context.PropertyId), tools, perms);
        var segments = AiAnswerParser.Parse(answerText);
        if (lead is not null) segments = [new AiSegment(AiAnswerKinds.Fact, lead), .. segments];
        if (segments.Count == 0) segments = [new AiSegment(AiAnswerKinds.Fact, "No answer could be produced for that question from the approved metrics.")];
        var classification = AiAnswerParser.Overall(segments);
        var status = tools.WorstStatus switch
        {
            null or "CURRENT" => DataStatuses.Current,
            "STALE" => DataStatuses.Stale,
            "PARTIAL" => DataStatuses.Partial,
            "FAILED" => DataStatuses.Unavailable,
            _ => DataStatuses.Illustrative,
        };
        var cost = Math.Round((output.InputTokens * InputUsdPerMillion + output.OutputTokens * OutputUsdPerMillion) / 1_000_000m, 4);

        await usage.RecordAsync(new AiUsageEntry(user.Id, UseCase, chosen.Mode, output.InputTokens, output.OutputTokens, tools.ToolsUsed.Count, outcome), ct);
        await audit.WriteAsync(user.ExternalSubject, "AI_QUESTION_ASKED", "AI_ASSISTANT", null, AuditOutcome.Success,
            new { mode = chosen.Mode, tools = tools.ToolsUsed, inputTokens = output.InputTokens, outputTokens = output.OutputTokens, outcome, widgetKey = input.Chart?.WidgetKey, metricCode = input.Chart?.MetricCode, pageCode = input.Page?.Key }, ct);

        var scope = context.PropertyId is not null ? "The property you selected" : input.RegionId is not null ? "The region you selected" : "Everything you can see";
        return new AiAnswerResult(Guid.NewGuid(), input.ConversationId ?? Guid.NewGuid(), string.Join("\n", segments.Select(s => s.Text)), classification, segments, tools.Sources.DistinctBy(s => (s.Label, s.PeriodLabel)).ToList(),
            Suggestions(tools.ToolsUsed, input.Page), tools.ToolsUsed.Distinct().ToList(), output.InputTokens, output.OutputTokens, cost, classification != AiAnswerKinds.Fact, status, chosen.Mode, tools.AsOf, scope, notice, AiNextSteps.Build(segments, tools.Sources), context.PropertyId, followUp, links, tools.Evidence);
    }

    /// <summary>Links beside an answer: places the model named, places a typed request named, then a page for each metric the tools cited and the glossary when a term was looked up. Deduplicated by route, at most <see cref="WinstonDestinations.MaxLinks"/>.</summary>
    private static IReadOnlyList<WinstonLink> Links(IReadOnlyList<WinstonLink> named, IReadOnlyList<WinstonLink> typed, IAiToolbox tools, IReadOnlySet<string> perms)
    {
        List<WinstonLink> all = [.. named, .. typed];
        foreach (var s in tools.Sources.Where(s => s.MetricCode is not null).DistinctBy(s => s.MetricCode))
            if (WinstonDestinations.Route("kpi", null, perms, null, s.MetricCode) is { } r) all.Add(new WinstonLink(s.Label, r, "KPI"));
        if (tools.ToolsUsed.Contains(AiToolNames.GlossaryLookup) && WinstonDestinations.Route("glossary", null, perms) is { } g) all.Add(new WinstonLink("Glossary", g, "PAGE"));
        return all.DistinctBy(l => l.Route).Take(WinstonDestinations.MaxLinks).ToList();
    }

    /// <summary>The property after the current one, furthest behind first (the first when none is current), read through the ordinary comparison tool as the signed-in person. Null at the end of the list.</summary>
    private static async Task<(Guid Id, string Name, string Measure)?> NextPropertyAsync(IAiToolbox tools, AiContext context, CancellationToken ct)
    {
        var measure = AiFollowUp.RankingMeasure(context.PreviousQuestion!, context.Page);
        var ranking = await tools.ExecuteAsync(AiToolNames.PropertyComparison, JsonSerializer.SerializeToElement(new { measure, order = "lowest" }), context with { PropertyId = null }, ct);
        using var json = JsonDocument.Parse(ranking.Json);
        if (!json.RootElement.TryGetProperty("properties", out var rows)) return null;
        var list = rows.EnumerateArray().Select(r => (Id: r.GetProperty("propertyId").GetGuid(), Name: r.GetProperty("propertyName").GetString() ?? "")).ToList();
        var at = context.PropertyId is { } current ? list.FindIndex(p => p.Id == current) : -1;
        return at + 1 < list.Count ? (list[at + 1].Id, list[at + 1].Name, measure) : null;
    }

    /// <summary>Follow-up questions the assistant can answer, picked by which tools ran. Fixed text, so nothing here is invented.</summary>
    private static IReadOnlyList<string> Suggestions(IReadOnlyList<string> used, WinstonPage? page) =>
        page is { Starters.Length: > 0 } ? page.Starters.Take(3).ToList()
        : used.Contains(AiToolNames.MetricLookup) ? ["Which properties have the lowest leased occupancy?", "Why did leased occupancy change in the last 30 days?"]
        : used.Contains(AiToolNames.VarianceContributors) ? ["Which properties have the lowest leased occupancy?", "Summarise my open exceptions"]
        : used.Contains(AiToolNames.PropertyComparison) ? ["What is leased occupancy overall?", "Summarise my open exceptions"]
        : ["What is leased occupancy overall?", "Which properties have the highest leased occupancy?"];
}
