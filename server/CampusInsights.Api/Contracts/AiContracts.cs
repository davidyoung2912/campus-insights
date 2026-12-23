using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services.Ai;

namespace CampusInsights.Api.Contracts;

/// <summary>The chart a question was asked from. Display text and a registry metric code only; it is validated, never used as a query.</summary>
public sealed record AiChartContextRequest(string? WidgetKey = null, string? MetricCode = null, string? PeriodFrom = null, string? PeriodTo = null, IReadOnlyList<string>? Labels = null, string? Source = null,
    string? Selected = null, string? Comparison = null, string? Subject = null, string? Comparator = null);

/// <summary>The page the question was asked from: a key from the Winston page catalogue, validated (422 when unknown or not permitted), never used as a query.</summary>
public sealed record AiPageContextRequest(string? PageCode = null, string? SectionId = null, Guid? FindingId = null);

/// <summary>The question before this one and the property it was about, for a follow-up. The question is the person's own text under the same rules as a new one.</summary>
public sealed record AiPreviousContextRequest(string? Question = null, Guid? PropertyId = null);

/// <summary>What the screen is set to: term type (FALL, SPRING, SUMMER, WINTER), comparison (PRIOR_YEAR, NONE) and trend window (12 or 24 months). Validated against fixed lists (422 otherwise); told to the model and shown to the person, never used as a query.</summary>
public sealed record AiViewContextRequest(string? TermType = null, string? Comparison = null, int? TrendMonths = null);

/// <summary>A page the person visited just before this question, and the section last in view there. Codes only; unknown ones are dropped by the server.</summary>
public sealed record AiTrailEntryRequest(string? PageCode = null, string? SectionId = null);

/// <summary>One sort on the table in view: column key, shown label, direction (asc or desc).</summary>
public sealed record AiTableSortRequest(string? Key = null, string? Label = null, string? Dir = null);

/// <summary>One filter on the table in view. Kind is VALUES (Values), RANGE (Min, Max) or DATES (From, To; yyyy-MM-dd).</summary>
public sealed record AiTableFilterRequest(string? Key = null, string? Label = null, string? Kind = null, IReadOnlyList<string>? Values = null, decimal? Min = null, decimal? Max = null, string? From = null, string? To = null);

/// <summary>How the table in view is arranged: its widget key, sorts, filters and how many rows pass them. Display state; no row data. A table the server does not know is ignored.</summary>
public sealed record AiTableContextRequest(string? WidgetKey = null, IReadOnlyList<AiTableSortRequest>? Sorts = null, IReadOnlyList<AiTableFilterRequest>? Filters = null, int? Shown = null, int? Of = null);

public sealed record AiAskContextRequest(Guid? PropertyId = null, Guid? RegionId = null, AiChartContextRequest? Chart = null, AiPageContextRequest? Page = null, AiPreviousContextRequest? Previous = null, AiViewContextRequest? View = null, IReadOnlyList<AiTrailEntryRequest>? Trail = null, AiTableContextRequest? Table = null);

public sealed record WinstonPageData(string Key, string Title, string Route, string? SnapshotPage, IReadOnlyList<string> Starters, IReadOnlyList<string> Proposals, IReadOnlyList<string> Guide);

/// <summary>A place Winston can send this person: a page or a section of one, with the in-app route built by the server (permission-checked; only fixed routes are listed).</summary>
public sealed record WinstonDestinationData(string Code, string Page, string? SectionId, string Title, string Label, string Route, IReadOnlyList<string> Keywords);

public sealed record WinstonPagesData(int Version, bool Enabled, bool CanAsk, IReadOnlyList<string> Jobs, IReadOnlyList<WinstonPageData> Pages, IReadOnlyList<WinstonDestinationData> Destinations);

public sealed record AiAskRequest(string? Question, Guid? ConversationId = null, AiAskContextRequest? Context = null);

public sealed record AiSegmentData(string Kind, string Text);

public sealed record AiNextStepData(string Kind, string Title, string Reason, string? Route);

public sealed record AiSourceData(string SourceType, string Label, string? MetricCode, Guid? ResourceId, string Route, string PeriodLabel);

/// <summary>The answer with its grounding: scope, as-of date, status, the labelled statements and the views that support them. No question text is stored; the answer is not kept.</summary>
public sealed record AiAnswerData(Guid AnswerId, Guid ConversationId, string AnswerText, string AnswerClassification, IReadOnlyList<AiSegmentData> Segments, IReadOnlyList<AiSourceData> Sources,
    IReadOnlyList<string> SuggestedQuestions, IReadOnlyList<string> ToolsUsed, int InputTokens, int OutputTokens, double EstimatedCost, bool RequiresHumanReview, string DataStatus,
    string Mode, DateOnly? AsOfDate, string ScopeLabel, string? Notice = null, IReadOnlyList<AiNextStepData>? NextSteps = null,
    Guid? PropertyId = null, bool IsFollowUp = false, IReadOnlyList<AiLinkData>? Links = null, IReadOnlyList<AiEvidenceTableData>? Evidence = null);

/// <summary>One row of evidence under an answer. Label is KNOWN or INDICATED, set by code. Route is an in-app route built from a public id, or null.</summary>
public sealed record AiEvidenceRowData(string Label, string Item, string Value, string? Against, string? Note, string? Route, decimal? Number = null);

/// <summary>A table of evidence rows a tool built from its own numbers.</summary>
public sealed record AiEvidenceTableData(string Title, string? Basis, IReadOnlyList<AiEvidenceRowData> Rows);

/// <summary>A link beside an answer, built by the server from the destination registry: label, in-app route (a page, or a section by its anchor) and kind (SECTION, PAGE or KPI).</summary>
public sealed record AiLinkData(string Label, string Route, string Kind);

public sealed record AiUseCaseData(string Code, string Title, string Risk, string Requirements, IReadOnlyList<string> Tools, string Control);

public sealed record AiLimitsData(int MaxQuestionChars, int MaxToolCalls, int UserTokensPerDay, int UserRequestsPerHour);

public sealed record AiCatalogueData(IReadOnlyList<AiUseCaseData> UseCases, IReadOnlyList<string> Prohibitions, AiLimitsData Limits, IReadOnlyList<string> Tools, string Mode, IReadOnlyList<string> ExampleQuestions);

public sealed record AiUsageData(DateTime SinceUtc, int Requests, int InputTokens, int OutputTokens, int Refused, int Fallbacks, int DistinctUsers, int SystemTokensLimitPerDay);

public static class AiMapper
{
    public static AiAnswerData Map(AiAnswerResult r) => new(r.AnswerId, r.ConversationId, r.AnswerText, r.Classification, r.Segments.Select(s => new AiSegmentData(s.Kind, s.Text)).ToList(),
        r.Sources.Select(s => new AiSourceData(s.SourceType, s.Label, s.MetricCode, s.ResourceId, s.Route, s.PeriodLabel)).ToList(), r.SuggestedQuestions, r.ToolsUsed, r.InputTokens, r.OutputTokens,
        (double)r.EstimatedCost, r.RequiresHumanReview, r.DataStatus, r.Mode, r.AsOf, r.ScopeLabel, r.Notice, (r.NextSteps ?? []).Select(n => new AiNextStepData(n.Kind, n.Title, n.Reason, n.Route)).ToList(), r.PropertyId, r.IsFollowUp,
        (r.Links ?? []).Select(l => new AiLinkData(l.Label, l.Route, l.Kind)).ToList(),
        (r.Evidence ?? []).Select(t => new AiEvidenceTableData(t.Title, t.Basis, t.Rows.Select(w => new AiEvidenceRowData(w.Label, w.Item, w.Value, w.Against, w.Note, w.Route, w.Number)).ToList())).ToList());

    public static AiCatalogueData Catalogue(string mode) => new(
        AiUseCases.All.Select(u => new AiUseCaseData(u.Code, u.Title, u.Risk.ToString().ToUpperInvariant(), u.Requirements, u.Tools, u.Control)).ToList(), AiUseCases.Prohibitions,
        new AiLimitsData(AiLimits.MaxQuestionChars, AiLimits.MaxToolCalls, AiLimits.UserTokensPerDay, AiLimits.UserRequestsPerHour), AiToolNames.Approved, mode, AiExamples.Questions);
}

public sealed record BriefingItemData(string Code, string Severity, string Text, string Rule, string? Route, string? Proposal, Guid? ExceptionId, Guid? PropertyId, string? Subject);

public sealed record WinstonStarterData(string Text, Guid? PropertyId, string Rule);
public sealed record WinstonStartersData(string PageCode, IReadOnlyList<WinstonStarterData> Starters);
public sealed record WinstonBriefingData(DateOnly AsOf, IReadOnlyList<BriefingItemData> Items);

/// <summary>A proposal to check: a kind from the catalogue and the fixed parameters it may carry. Nothing here is a query, a route outside the app or an internal key.</summary>
public sealed record WinstonProposalRequest(string? Kind, ProposalParams? Params);

public sealed record ProposalPreviewData(string Kind, string Title, int Tier, string Effect, IReadOnlyList<string> Lines, IReadOnlyList<string> Editable, string WillNot, string? Route);

/// <summary>An outcome to count: which kind, what happened to it, and the page it was offered on. No content and no person.</summary>
public sealed record ProposalOutcomeRequest(string? Kind, string? Outcome, string? PageCode);

public sealed record WinstonUseKindData(string Kind, string Title, int Tier, int Offered, int Confirmed, int Dismissed, double? AcceptanceRate);

public sealed record WinstonUseData(int Days, DateOnly Since, IReadOnlyList<WinstonUseKindData> Kinds, int EstimatedMinutesSaved, int MinutesPerConfirmedStep, bool Enabled, IReadOnlyList<string> DisabledKinds, string Notice);

public static class WinstonMapper
{
    public static WinstonPagesData Pages(IReadOnlySet<string> permissions, WinstonOptions options, string? roleCode = null)
    {
        var disabled = options.DisabledSet();
        var pack = WinstonPersonaPacks.For(roleCode);
        var canAsk = options.Enabled && permissions.Contains(PermissionCodes.AiUse) && permissions.Contains(PermissionCodes.PortfolioRead);
        return new(WinstonPageCatalogue.Version, options.Enabled, canAsk, options.Enabled ? pack?.Jobs ?? [] : [],
            options.Enabled
                ? WinstonPageCatalogue.For(permissions).Select(p => new WinstonPageData(p.Key, p.Title, p.Route, p.Snapshot,
                    p.Key == "home" && pack is not null ? pack.HomeStarters : p.Starters, WinstonProposalCatalogue.Offered(p.Key, permissions, disabled), p.Guide)).ToList()
                : [],
            options.Enabled ? WinstonDestinations.Openable(permissions).Select(x => new WinstonDestinationData(x.Destination.Code, x.Destination.PageKey, x.Destination.SectionId, x.Destination.Title, WinstonDestinations.LabelOf(x.Destination), x.Route, x.Destination.Keywords)).ToList() : []);
    }
}

public static class AiExamples
{
    public static readonly IReadOnlyList<string> Questions =
    [
        "What is leased occupancy overall?",
        "Which properties have the lowest leased occupancy?",
        "Why did leased occupancy change in the last 30 days?",
        "Summarise my open exceptions",
    ];
}
