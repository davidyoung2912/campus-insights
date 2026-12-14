using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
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
        v1.MapPost("/ai/ask", async (AiAskRequest body, HttpContext http, ICurrentUser current, IAiOrchestrator ai, IAccessService access, IWorkspaceService workspace, IRuntimeSettings live, IClock clock, CancellationToken ct) =>
        {
            var winston = Options.Create(await live.WinstonAsync(ct));
            if (!winston.Value.Enabled) throw new ApiException("unavailable", "Winston is switched off.", StatusCodes.Status503ServiceUnavailable);
            var user = await current.LoadAsync(ct);
            var permissions = await access.PermissionsAsync(ct);
            var (page, pageProblem) = WinstonPageRules.Check(body.Context?.Page?.PageCode, permissions);
            if (pageProblem is not null) throw ApiException.Invalid(pageProblem, new Dictionary<string, string[]> { ["context.page.pageCode"] = [pageProblem] });
            var c = body.Context?.Chart;
            var (chart, problem) = AiChartRules.Check(c?.WidgetKey, c?.MetricCode, c?.PeriodFrom, c?.PeriodTo, c?.Labels, c?.Source, c?.Selected, c?.Comparison, c?.Subject, c?.Comparator);
            if (problem is not null) throw ApiException.Invalid(problem, new Dictionary<string, string[]> { ["context.chart"] = [problem] });
            var voice = WinstonPersonaPacks.For((await workspace.UserContextAsync(null, ct)).ActiveRoleCode)?.Voice;
            var v = body.Context?.View;
            var (view, viewProblem) = WinstonViewRules.Check(v?.TermType, v?.Comparison, v?.TrendMonths);
            if (viewProblem is not null) throw ApiException.Invalid(viewProblem, new Dictionary<string, string[]> { ["context.view"] = [viewProblem] });
            var (trail, trailProblem) = WinstonTrailRules.Check(body.Context?.Trail?.Select(t => (t.PageCode, t.SectionId)).ToList(), permissions);
            if (trailProblem is not null) throw ApiException.Invalid(trailProblem, new Dictionary<string, string[]> { ["context.trail"] = [trailProblem] });
            var tb = body.Context?.Table;
            var (table, tableProblem) = WinstonTableRules.Check(tb?.WidgetKey, tb?.Sorts?.Select(s => (s.Key, s.Label, s.Dir)).ToList(),
                tb?.Filters?.Select(f => (f.Key, f.Label, f.Kind, f.Values, f.Min, f.Max, f.From, f.To)).ToList(), tb?.Shown, tb?.Of);
            if (tableProblem is not null) throw ApiException.Invalid(tableProblem, new Dictionary<string, string[]> { ["context.table"] = [tableProblem] });
            var previous = body.Context?.Previous;
            if (previous?.Question is not null && AiQuestionRules.Problem(previous.Question) is { } badPrevious) throw ApiException.Invalid(badPrevious, new Dictionary<string, string[]> { ["context.previous.question"] = [badPrevious] });
            var result = await ai.AskAsync(user, new AiAskInput(body.Question, body.ConversationId, body.Context?.PropertyId, body.Context?.RegionId, chart, page, voice, previous?.Question?.Trim(), previous?.PropertyId,
                permissions, page is not null && WinstonDestinations.HasSection(page.Key, body.Context?.Page?.SectionId) ? body.Context!.Page!.SectionId : null, view, trail, table,
                page?.Key == "finding" ? body.Context?.Page?.FindingId : null), ct);
            return Results.Ok(Envelope.Of(http, clock, AiMapper.Map(result), result.DataStatus));
        }).RequirePermission(PermissionCodes.PortfolioRead, PermissionCodes.AiUse).WithName("askBusinessIntelligence").WithTags(Tag);

        v1.MapGet("/ai/catalogue", (HttpContext http, AnthropicAiModel model, IClock clock) =>
            Results.Ok(Envelope.Of(http, clock, AiMapper.Catalogue(model.IsConfigured ? "MODEL" : "OFFLINE"))))
            .RequirePermission(PermissionCodes.AiUse).WithName("getAiCatalogue").WithTags(Tag);

        // The pages Winston can help on for this person: the catalogue entries whose permissions they all hold. Product text only; nothing here reads data.
        // Any signed-in person: page help and prepared steps need no model, so a role without AI.USE gets them too (canAsk says whether questions are open to them).
        v1.MapGet("/winston/pages", async (string? personaCode, HttpContext http, IAccessService access, IWorkspaceService workspace, IRuntimeSettings live, IClock clock, CancellationToken ct) =>
        {
            var winston = Options.Create(await live.WinstonAsync(ct));
            // The role is one the person actually holds: an unknown code falls back to their default.
            var role = (await workspace.UserContextAsync(personaCode, ct)).ActiveRoleCode;
            return Results.Ok(Envelope.Of(http, clock, WinstonMapper.Pages(await access.PermissionsAsync(ct), winston.Value, role)));
        })
            .RequirePermission().WithName("getWinstonPages").WithTags(Tag);

        // Winston's briefing: rules over what the person may already see. No model, no key, nothing written. Open to any signed-in person: each source inside checks the permission its own screen needs.
        v1.MapGet("/winston/briefing", async (string? personaCode, HttpContext http, ICurrentUser current, IWorkspaceService workspace, IWinstonBriefingService briefing, IRuntimeSettings live, IClock clock, CancellationToken ct) =>
        {
            var winston = Options.Create(await live.WinstonAsync(ct));
            var today = DateOnly.FromDateTime(clock.UtcNow);
            if (!winston.Value.Enabled) return Results.Ok(Envelope.Of(http, clock, new WinstonBriefingData(today, []), DataStatuses.Illustrative));
            // As for page help: a role the person does not hold falls back to their default.
            var role = (await workspace.UserContextAsync(personaCode, ct)).ActiveRoleCode;
            return Results.Ok(Envelope.Of(http, clock, await briefing.BriefAsync(await current.LoadAsync(ct), role, today, ct), DataStatuses.Illustrative));
        })
            .RequirePermission().WithName("getWinstonBriefing").WithTags(Tag);

        // A proposal is checked here and nothing else: it says what confirming would do. The client then calls the existing endpoint with the person's own token, so this route writes nothing.
        // Concrete starters for a page: questions built by rules over the person's own briefing, offered only when the situation is real. Fixed page starters stay when none fires.
        v1.MapGet("/winston/starters", async (string? pageCode, Guid? propertyId, string? personaCode, HttpContext http, ICurrentUser current, IAccessService access, IWorkspaceService workspace, IWinstonStarterService starters, IRuntimeSettings live, IClock clock, CancellationToken ct) =>
        {
            var winston = Options.Create(await live.WinstonAsync(ct));
            var (page, problem) = WinstonPageRules.Check(pageCode, await access.PermissionsAsync(ct));
            if (problem is not null || page is null) throw ApiException.Invalid(problem ?? "Say which page the starters are for.");
            if (!winston.Value.Enabled) return Results.Ok(Envelope.Of(http, clock, new WinstonStartersData(page.Key, []), DataStatuses.Illustrative));
            var role = (await workspace.UserContextAsync(personaCode, ct)).ActiveRoleCode;
            var today = DateOnly.FromDateTime(clock.UtcNow);
            var built = await starters.StartersAsync(await current.LoadAsync(ct), role, page.Key, propertyId, today, ct);
            return Results.Ok(Envelope.Of(http, clock, new WinstonStartersData(page.Key, built.Select(s => new WinstonStarterData(s.Text, s.PropertyId, s.Rule)).ToList()), DataStatuses.Illustrative));
        })
            .RequirePermission().WithName("getWinstonStarters").WithTags(Tag);

        v1.MapPost("/winston/proposals/preview", async (WinstonProposalRequest body, HttpContext http, ICurrentUser current, IAccessService access, IWinstonProposalCheck check, IRuntimeSettings live, IClock clock, CancellationToken ct) =>
        {
            var winston = Options.Create(await live.WinstonAsync(ct));
            var parameters = body.Params ?? new ProposalParams();
            var (preview, problem) = WinstonProposalRules.Preview(body.Kind, parameters, await access.PermissionsAsync(ct), winston.Value.DisabledSet());
            // Only once the fields and the permission pass: can this person reach the record, and is it in the right state.
            if (preview is not null && await check.ProblemAsync(await current.LoadAsync(ct), preview.Kind, parameters, ct) is { } unreachable) (preview, problem) = (null, unreachable);
            if (preview is null) throw ApiException.Invalid(problem!, new Dictionary<string, string[]> { ["kind"] = [problem!] });
            return Results.Ok(Envelope.Of(http, clock, new ProposalPreviewData(preview.Kind, preview.Title, preview.Tier, preview.Effect, preview.Lines, preview.Editable, preview.WillNot, preview.Route), DataStatuses.Illustrative));
        }).RequirePermission().WithName("previewWinstonProposal").WithTags(Tag);

        // Counts only (kind, outcome, page, day) with no person. Separately, a confirmed or dismissed outcome is kept for the signed-in person (kind and day, no content) and read back by the briefing.
        v1.MapPost("/winston/proposals/outcome", async (ProposalOutcomeRequest body, IWinstonProposalStore store, IWinstonOutcomeStore outcomes, ICurrentUser current, IClock clock, CancellationToken ct) =>
        {
            if (!WinstonProposalCatalogue.TryGet(body.Kind, out var kind) || kind is null || body.Outcome is null || !ProposalOutcomes.All.Contains(body.Outcome))
                throw ApiException.Invalid("That outcome is not one Winston counts.", new Dictionary<string, string[]> { ["kind"] = ["Use a known kind and OFFERED, CONFIRMED or DISMISSED."] });
            var page = string.IsNullOrWhiteSpace(body.PageCode) ? "none" : body.PageCode.Trim();
            if (page != "none" && !WinstonPageCatalogue.TryGet(page, out _)) throw ApiException.Invalid("That page is not one Winston knows.");
            var day = DateOnly.FromDateTime(clock.UtcNow);
            await store.CountAsync(day, kind.Code, body.Outcome, page, ct);
            // W5: a confirmed or dismissed step is also remembered for this person (kind and day only), so the briefing stops pressing what was declined or done.
            if (body.Outcome != ProposalOutcomes.Offered) await outcomes.RecordAsync((await current.LoadAsync(ct)).Id, kind.Code, body.Outcome, day, ct);
            return Results.NoContent();
        }).RequirePermission().WithName("countWinstonProposalOutcome").WithTags(Tag);

        v1.MapGet("/ops/winston-use", async (int? days, HttpContext http, IWinstonProposalStore store, IRuntimeSettings live, IClock clock, CancellationToken ct) =>
        {
            var winston = Options.Create(await live.WinstonAsync(ct));
            var span = Math.Clamp(days ?? WinstonUseReport.DefaultDays, 1, 365);
            var since = DateOnly.FromDateTime(clock.UtcNow).AddDays(-span);
            var rows = WinstonUseReport.ByKind(await store.CountsAsync(since, ct));
            var data = new WinstonUseData(span, since, rows.Select(r => new WinstonUseKindData(r.KindCode, r.Title, r.Tier, r.Offered, r.Confirmed, r.Dismissed, r.AcceptanceRate)).ToList(),
                WinstonUseReport.EstimatedMinutesSaved(rows), WinstonUseReport.MinutesPerConfirmedStep, winston.Value.Enabled, winston.Value.DisabledKinds,
                "Counts only: no question, content or person is stored. Minutes saved is an untuned estimate of effort avoided, for administrators; it is not shown to individuals.");
            return Results.Ok(Envelope.Of(http, clock, data, DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getWinstonUse").WithTags("Administration & Data Operations");

        v1.MapGet("/ops/ai-usage", async (HttpContext http, IAiUsageStore store, IClock clock, CancellationToken ct) =>
        {
            var since = clock.UtcNow.Date;
            var s = await store.SummaryAsync(since, ct);
            return Results.Ok(Envelope.Of(http, clock, new AiUsageData(since, s.Requests, s.InputTokens, s.OutputTokens, s.Refused, s.Fallbacks, s.DistinctUsers, AiLimits.SystemTokensPerDay)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getAiUsage").WithTags("Administration & Data Operations");
        return v1;
    }
}
