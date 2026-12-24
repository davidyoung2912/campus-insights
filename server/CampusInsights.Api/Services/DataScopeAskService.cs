using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Services.Ai;

namespace CampusInsights.Api.Services;

/// <summary>A question in words, and the analysis on screen when it was asked.</summary>
public sealed record AskRequest(string? Question, AnalysisSpec? Current);
public sealed record AskRun(AskResult Result, string Mode, string? Notice);

public static class AskModes
{
    public const string Grammar = "GRAMMAR";
    public const string Model = "MODEL";
}

public static class SummaryModes
{
    public const string Rules = "RULES";
    public const string Model = "MODEL";
}

public sealed record SummaryRun(ValidSpec Spec, IReadOnlyList<string> Sentences, IReadOnlyList<string> Filters, string Freshness, string Mode, string? Notice, bool HasData);

public interface IDataScopeAskService
{
    /// <summary>Reads a question into a spec. It runs no analysis; the screen then asks for one as it would for any other.</summary>
    Task<AskRun> DraftAsync(UserRecord user, AskRequest request, CancellationToken ct);
    /// <summary>Up to three things worth a look in an analysis: a peer gap, a change and a run.</summary>
    Task<IReadOnlyList<LookCard>> LookAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
    /// <summary>A pivot said in words, from a result run again for the caller. Nothing the screen holds is taken as a figure.</summary>
    Task<SummaryRun> SummariseAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
}

public sealed class DataScopeAskService(IDataScopeService data, IDataScopeStore store, IAnalysisDrafter drafter, IResultSummariser summariser, IAccessService access, IAiUsageStore usage,
    IRuntimeSettings live, IAuditLog audit, IClock clock, ILogger<DataScopeAskService> log) : IDataScopeAskService
{
    private const string UseCase = "AI-UC-07";
    private const string SummaryUseCase = "AI-UC-08";

    public async Task<AskRun> DraftAsync(UserRecord user, AskRequest request, CancellationToken ct)
    {
        if (AiQuestionRules.Problem(request.Question) is { } bad) throw ApiException.Invalid(bad, new Dictionary<string, string[]> { ["question"] = [bad] });
        var question = request.Question!.Trim();
        var datasets = await data.DatasetsAsync(ct);
        if (datasets.Count == 0) throw ApiException.Forbidden();

        // The current analysis is only read as a starting point, and only if it is one the server would run.
        var current = request.Current;
        if (current is not null)
        {
            try { SpecValidator.Validate(current, clock.Today); }
            catch (ApiException) { current = null; }
            if (current is not null && datasets.All(d => d.Code != current.Dataset)) current = null;
        }

        var members = new Dictionary<string, IReadOnlyList<AskMember>>(StringComparer.Ordinal);
        foreach (var d in QuestionReader.Candidates(question, datasets, current?.Dataset)) members[d.Code] = await MembersAsync(user, d, ct);

        var (result, notice) = await ModelAsync(user, question, datasets, members, ct);
        var mode = result is null ? AskModes.Grammar : AskModes.Model;
        result ??= QuestionReader.Parse(question, datasets, members, current, clock.Today);
        // The reading is kept, never the words typed.
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_DRAFT", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { mode, spec = result.Spec }, ct);
        return new(result, mode, notice);
    }

    /// <summary>The model's reading, or null with a notice where one is due: no key, no permission, switched off, over budget, failed or unusable.</summary>
    private async Task<(AskResult?, string?)> ModelAsync(UserRecord user, string question, IReadOnlyList<DatasetDef> datasets,
        IReadOnlyDictionary<string, IReadOnlyList<AskMember>> members, CancellationToken ct)
    {
        if (!drafter.IsConfigured || !(await access.PermissionsAsync(ct)).Contains(PermissionCodes.AiUse) || !(await live.WinstonAsync(ct)).Enabled) return (null, null);
        if (AiBudget.Problem(await usage.TotalsAsync(user.Id, clock.UtcNow, ct)) is not null)
            return (null, "Winston is at his limit for now, so the words were matched directly.");
        try
        {
            var output = await drafter.DraftAsync(question, datasets, members, clock.Today, ct);
            var result = output.Arguments is { } args ? QuestionReader.FromDraft(args, datasets, members, clock.Today) : null;
            await usage.RecordAsync(new AiUsageEntry(user.Id, UseCase, AskModes.Model, output.InputTokens, output.OutputTokens, output.Arguments is null ? 0 : 1, result is null ? "FALLBACK" : "ANSWERED"), ct);
            return (result, null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogWarning(ex, "Drafting an analysis failed; reading the words directly");
            await usage.RecordAsync(new AiUsageEntry(user.Id, UseCase, AskModes.Model, 0, 0, 0, "FALLBACK"), ct);
            return (null, "Winston’s fuller reading is unavailable, so the words were matched directly.");
        }
    }

    /// <summary>The names a question may use: every member of a dataset's fields that the caller's scope holds. Time is read from the words instead.</summary>
    private async Task<IReadOnlyList<AskMember>> MembersAsync(UserRecord user, DatasetDef dataset, CancellationToken ct)
    {
        var members = new List<AskMember>();
        var from = clock.Today.AddDays(1 - DataScopeLimits.MaxPeriodDays);
        foreach (var field in dataset.Dimensions.Where(d => d.Kind != DimensionKind.Time))
        {
            var spec = new AnalysisSpec(dataset.Code, null, [field.Code], null, [dataset.Measures[0].Code], null, new(from, null, null), null, null, null);
            var valid = SpecValidator.Validate(spec, clock.Today);
            var shaped = ResultShaper.Shape(valid, await store.QueryAsync(QueryCompiler.Compile(valid), user.Id, clock.UtcNow, ct));
            members.AddRange(shaped.Rows.Where(r => !r.IsOther).Select(r => new AskMember(field.Code, r.Path[0].Key, r.Path[0].Label)));
        }
        return members;
    }

    public async Task<IReadOnlyList<LookCard>> LookAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        var plain = spec with
        {
            Method = null, Rows = null, Columns = null, Measures = spec.Measures is { Length: > 0 } m ? [m[0]] : [], Sort = null, Top = null, Compare = null, Lens = null, Keep = null,
        };
        var (valid, _) = await data.ReadAsync(user, plain, ct);
        var dataset = valid.Dataset;
        var measure = valid.Measures[0];
        var cards = new List<LookCard>();
        if (dataset.Dimension("PROPERTY") is null) return cards;
        var byProperty = plain with { Rows = ["PROPERTY"] };

        if (Looks.Gap(measure, (await data.ReadAsync(user, byProperty, ct)).Result.Rows) is { } gap) cards.Add(gap with { Spec = Open(plain, dataset, gap, null) });
        if (measure.Comparable && dataset.Compares.Contains(DataScopeLens.PriorYear))
        {
            var (_, compared) = await data.ReadAsync(user, byProperty with { Compare = DataScopeLens.PriorYear }, ct);
            if (Looks.Change(measure, compared.Rows) is { } change) cards.Add(change with { Spec = Open(plain, dataset, change, DataScopeLens.PriorYear) });
        }
        if (dataset.Dimension("MONTH") is not null)
        {
            var (_, monthly) = await data.ReadAsync(user, plain with { Rows = ["PROPERTY", "MONTH"] }, ct);
            // A month still in progress would look like a fall in any count.
            var unfinished = valid.To.AddDays(1).Day == 1 || dataset.Snapshot ? null : valid.To.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture);
            if (Looks.Run(measure, monthly.Rows, unfinished) is { } run) cards.Add(run with { Spec = Open(plain, dataset, run, null) with { Rows = ["MONTH"] } });
        }
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_LOOK", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec = plain }, ct);
        return cards;
    }

    public async Task<SummaryRun> SummariseAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        if (spec.Method is not null) throw ApiException.Invalid("Only a table of rows and columns can be summarised.");
        var (valid, result) = await data.ReadAsync(user, spec, ct);
        var freshness = (await data.FreshnessAsync(valid, ct)).Note;
        var filters = await DataScopeExportService.FilterNamesAsync(data, user, await access.PermissionsAsync(ct), spec, valid, ct);
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_SUMMARY", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec }, ct);
        if (!result.HasData) return new(valid, ["There is no data for this selection, so there is nothing to summarise."], filters, freshness, SummaryModes.Rules, null, false);

        var (worded, notice) = await WordAsync(user, ResultSummary.Facts(valid, result, filters, freshness), ct);
        return new(valid, worded ?? ResultSummary.Sentences(valid, result), filters, freshness, worded is null ? SummaryModes.Rules : SummaryModes.Model, notice, true);
    }

    /// <summary>Winston's wording, or null with a notice where one is due. Wording that fails the check is never shown.</summary>
    private async Task<(IReadOnlyList<string>?, string?)> WordAsync(UserRecord user, IReadOnlyList<string> facts, CancellationToken ct)
    {
        if (!summariser.IsConfigured || !(await access.PermissionsAsync(ct)).Contains(PermissionCodes.AiUse) || !(await live.WinstonAsync(ct)).Enabled) return (null, null);
        if (AiBudget.Problem(await usage.TotalsAsync(user.Id, clock.UtcNow, ct)) is not null)
            return (null, "Winston is at his limit for now, so this is the fixed summary.");
        try
        {
            var output = await summariser.SummariseAsync(facts, ct);
            var sentences = ResultSummary.Accepts(output.Text, facts);
            await usage.RecordAsync(new AiUsageEntry(user.Id, SummaryUseCase, AskModes.Model, output.InputTokens, output.OutputTokens, 0, sentences is null ? "FALLBACK" : "ANSWERED"), ct);
            return (sentences, sentences is null ? "Winston’s wording did not pass the check against the figures, so this is the fixed summary." : null);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            log.LogWarning(ex, "Summarising a result failed; using the fixed sentences");
            await usage.RecordAsync(new AiUsageEntry(user.Id, SummaryUseCase, AskModes.Model, 0, 0, 0, "FALLBACK"), ct);
            return (null, "Winston is unavailable, so this is the fixed summary.");
        }
    }

    /// <summary>The card's member, broken down by the first thing that is not a place or a time.</summary>
    private static AnalysisSpec Open(AnalysisSpec plain, DatasetDef dataset, LookCard card, string? compare)
    {
        var next = dataset.Dimensions.FirstOrDefault(d => d.Kind != DimensionKind.Time && d.Code is not ("REGION" or "MARKET" or "CAMPUS" or "PROPERTY" or "PROPERTY_TYPE"))?.Code ?? "MONTH";
        var filters = (plain.Filters ?? []).Where(f => f.Dimension != "PROPERTY").Append(new SpecFilter("PROPERTY", [card.Key])).ToArray();
        return plain with { Rows = dataset.Dimension(next) is null ? [] : [next], Filters = filters, Compare = compare };
    }
}
