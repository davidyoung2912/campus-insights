using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public sealed record DataScopeRun(ValidSpec Spec, ShapedResult Result, int PropertiesInScope);

/// <summary>"Explain this number": one figure and one comparison, over the filters and period of a spec. Its rows, columns and lens are not read.</summary>
public sealed record ExplainRequest(AnalysisSpec? Spec, string? Measure);
public sealed record ExplainRun(ValidSpec Spec, Cell Total, string? CurrencyCode, IReadOnlyList<ExplainCut> Cuts, int CutsTried);

/// <summary>The records behind one figure: the analysis, the figure and the members of the cell it sits in (one value per field; none for the total).</summary>
public sealed record DrillRequest(AnalysisSpec? Spec, string? Measure, SpecFilter[]? Cell);
public sealed record DrillRun(ValidSpec Spec, IReadOnlyList<RecordColumnDef> Columns, IReadOnlyList<SourceRow> Rows, int Total, string? LinkKind);

public static class TieStatuses
{
    public const string Match = "MATCH";
    public const string Different = "DIFFERENT";
    public const string NotComparable = "NOT_COMPARABLE";
}

public sealed record TieItem(string Measure, string Label, string Unit, decimal? Here, decimal? There, bool Matches);
public sealed record TieRun(string Status, string? Source, string? Reason, IReadOnlyList<TieItem> Items, string? CurrencyCode);

public interface IDataScopeService
{
    /// <summary>The datasets the caller's permissions allow, each with only the figures they may see.</summary>
    Task<IReadOnlyList<DatasetDef>> DatasetsAsync(CancellationToken ct);
    Task<DataScopeRun> QueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
    /// <summary>Ranks the cuts of the data by how concentrated a change in one figure is.</summary>
    Task<ExplainRun> ExplainAsync(UserRecord user, ExplainRequest request, CancellationToken ct);
    /// <summary>The rows behind one figure, with the record page each opens where the caller may open it.</summary>
    Task<DrillRun> DrillAsync(UserRecord user, DrillRequest request, CancellationToken ct);
    /// <summary>Works the same totals out the way the figure's own page does and says whether they agree.</summary>
    Task<TieRun> TieOutAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
}

public sealed class DataScopeService(IDataScopeStore store, IFinanceStore finance, ILeasingStore leasing, IFacilitiesStore facilities,
    IAccessService access, IAuditLog audit, IClock clock) : IDataScopeService
{
    public async Task<IReadOnlyList<DatasetDef>> DatasetsAsync(CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        return DataScopeRegistry.Datasets.Where(d => have.Contains(d.Permission))
            .Select(d => d with { Measures = d.Measures.Where(m => Allowed(m, have)).ToList() }).ToList();
    }

    private static bool Allowed(MeasureDef m, IReadOnlySet<string> have) => m.Permission is null || have.Contains(m.Permission);

    /// <summary>Every request is checked against the registry and then the caller's permissions before anything is read.</summary>
    private async Task<ValidSpec> CheckAsync(AnalysisSpec spec, CancellationToken ct)
    {
        var valid = SpecValidator.Validate(spec, clock.Today);
        var have = await access.PermissionsAsync(ct);
        if (!have.Contains(valid.Dataset.Permission) || !valid.Measures.All(m => Allowed(m, have))) throw ApiException.Forbidden();
        return valid;
    }

    private async Task<ShapedResult> RunAsync(UserRecord user, ValidSpec valid, CancellationToken ct)
    {
        var groups = await store.QueryAsync(QueryCompiler.Compile(valid), user.Id, clock.UtcNow, ct);
        if (valid.ComparesPeriods)
            groups = ResultShaper.Merge(groups, await store.QueryAsync(QueryCompiler.CompileEarlier(valid), user.Id, clock.UtcNow, ct));
        var shaped = ResultShaper.Shape(valid, groups);
        if (!valid.PerBed) return Lenses.Apply(valid, shaped);

        var query = QueryCompiler.CompileBeds(valid);
        var beds = (await store.QueryAsync(query, user.Id, clock.UtcNow, ct)).ToDictionary(
            g => Lenses.BedKey(query.Keys.Select((d, i) => (d.Code, Key: g.Keys[i] ?? DataScopeRegistry.Unassigned, Rolled: g.Rolled[i]))
                .Where(x => !x.Rolled).Select(x => (x.Code, x.Key))),
            g => new BedSum(g.Parts.GetValueOrDefault("RentableBeds"), g.Parts.GetValueOrDefault("OccupiedBeds"), g.Parts.GetValueOrDefault("Months")),
            StringComparer.Ordinal);
        return Lenses.Apply(valid, shaped, beds);
    }

    public async Task<DataScopeRun> QueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        var valid = await CheckAsync(spec, ct);
        var result = await RunAsync(user, valid, ct);
        var inScope = await store.PropertiesInScopeAsync(user.Id, clock.UtcNow, ct);
        // The spec is kept, never the results.
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_QUERY", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec }, ct);
        return new(valid, result, inScope);
    }

    public async Task<ExplainRun> ExplainAsync(UserRecord user, ExplainRequest request, CancellationToken ct)
    {
        if (request.Spec is not { } spec) throw ApiException.Invalid("Give the analysis to explain.");
        if (spec.Compare is null) throw ApiException.Invalid("Choose what to compare with.");
        var plain = spec with { Method = null, Rows = null, Columns = null, Measures = [request.Measure ?? ""], Sort = null, Top = null, Lens = null };
        var valid = await CheckAsync(plain, ct);
        var measure = valid.Measures[0];
        var total = await RunAsync(user, valid, ct);

        var cuts = new List<ExplainCut?>();
        foreach (var dimension in valid.Dataset.Dimensions)
        {
            // A field already narrowed to one member has nothing to say, and time cannot be matched across "the period before".
            if (valid.Filters.Any(f => f.Dimension.Code == dimension.Code && f.Values.Count == 1)) continue;
            // Positions at different times do not add up to the change either.
            if (dimension.Kind == DimensionKind.Time && (valid.Compare == DataScopeLens.PriorPeriod || valid.Dataset.Snapshot)) continue;
            var cut = SpecValidator.Validate(plain with { Rows = [dimension.Code] }, clock.Today);
            var result = await RunAsync(user, cut, ct);
            cuts.Add(Explainer.Cut(measure, dimension, result.Rows));
        }
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_EXPLAIN", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec = plain }, ct);
        return new(valid, total.GrandTotal[0], total.CurrencyCode, Explainer.Rank(cuts), cuts.Count);
    }

    public async Task<DrillRun> DrillAsync(UserRecord user, DrillRequest request, CancellationToken ct)
    {
        if (request.Spec is not { } spec) throw ApiException.Invalid("Give the analysis the figure is in.");
        var cell = request.Cell ?? [];
        if (cell.Any(c => c?.Dimension is null || c.Values is not { Length: 1 })) throw ApiException.Invalid("Give one value for each field of the figure.");

        // The cell narrows the analysis: its members replace any filter on the same fields.
        var fields = cell.Select(c => c.Dimension).ToHashSet(StringComparer.Ordinal);
        var filters = (spec.Filters ?? []).Where(f => !fields.Contains(f?.Dimension)).Concat(cell).ToArray();
        var plain = spec with { Method = null, Rows = null, Columns = null, Measures = [request.Measure ?? ""], Filters = filters, Sort = null, Top = null, Compare = null, Lens = null };
        var valid = await CheckAsync(plain, ct);

        var have = await access.PermissionsAsync(ct);
        var records = DataScopeRecords.For(valid.Dataset);
        var columns = records.Columns.Where(c => c.Permission is null || have.Contains(c.Permission)).ToList();
        var read = await store.RecordsAsync(QueryCompiler.CompileRecords(valid, records, columns, DataScopeLimits.MaxRecords), user.Id, clock.UtcNow, ct);
        var opens = RecordKinds.Find(records.LinkKind)!.Permissions.All(have.Contains);
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_DRILL", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec = plain }, ct);
        return new(valid, columns, read.Rows, (int)Math.Min(read.Total, int.MaxValue), opens ? records.LinkKind : null);
    }

    private static readonly string[] PlaceFields = ["REGION", "MARKET", "CAMPUS", "PROPERTY"];

    public async Task<TieRun> TieOutAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        var asked = await CheckAsync(spec, ct);
        var code = asked.Dataset.Code;
        static TieRun Not(string reason) => new(TieStatuses.NotComparable, null, reason, [], null);

        if (code != DataScopeRegistry.Work.Code && code != DataScopeRegistry.Results.Code && code != DataScopeRegistry.Funnel.Code)
            return Not("This dataset is not checked against its page yet.");

        // The pages these figures are on filter by one region, market, campus and property, and nothing else.
        if (asked.Filters.Any(f => !PlaceFields.Contains(f.Dimension.Code) || f.Ids.Count != 1 || f.IncludeUnassigned))
            return Not("The other pages filter by one region, market, campus or property only.");
        if (code == DataScopeRegistry.Work.Code && asked.Basis != "COMPLETED")
            return Not("The facilities figures count work by the date it was completed. Measure the period by date completed to compare.");

        string[] tied = code == DataScopeRegistry.Results.Code ? ["EXPENSE", "REVENUE", "NOI", "MARGIN"]
            : code == DataScopeRegistry.Funnel.Code ? ["PROSPECTS"] : ["COMPLETED", "DAYS", "ON_TARGET"];
        var codes = asked.Measures.Select(m => m.Code).Where(c => tied.Contains(c)).ToArray();
        if (codes.Length == 0) return Not("None of the chosen figures is on another page.");

        var valid = SpecValidator.Validate(spec with { Rows = null, Columns = null, Measures = codes, Sort = null, Top = null, Compare = null, Lens = null }, clock.Today);
        var here = await RunAsync(user, valid, ct);
        Guid? Only(string field) => valid.Filters.FirstOrDefault(f => f.Dimension.Code == field)?.Ids[0];
        var filter = new OccupancyFilter(Only("REGION"), Only("MARKET"), Only("CAMPUS"), Only("PROPERTY"));

        string source;
        Dictionary<string, decimal?> there;
        if (code == DataScopeRegistry.Results.Code)
        {
            source = "Finance";
            var facts = await finance.FactsAsync(user.Id, clock.UtcNow, FinanceCalculator.FirstOfMonth(valid.From), FinanceCalculator.FirstOfMonth(valid.To), filter, ct);
            var t = FinanceCalculator.Totals(facts.Actuals);
            if (!t.HasRows) return Not("Finance has no actuals for this scope and period.");
            there = new() { ["EXPENSE"] = t.Expenses, ["REVENUE"] = t.NetRevenue, ["NOI"] = t.Noi, ["MARGIN"] = t.NetRevenue == 0 ? null : t.Noi / t.NetRevenue };
        }
        else if (code == DataScopeRegistry.Funnel.Code)
        {
            source = "Leasing";
            var rows = await leasing.FunnelAsync(user.Id, clock.UtcNow, valid.AsOfDate, valid.From, valid.To, filter, ct);
            there = new() { ["PROSPECTS"] = rows.Sum(r => r.UniqueProspects) };
        }
        else
        {
            source = "Facilities";
            var done = (await facilities.FactsAsync(user.Id, clock.UtcNow, valid.AsOfDate, valid.From, valid.To, filter, ct)).Completions;
            decimal count = done.Sum(x => x.CompletedCount);
            there = new()
            {
                ["COMPLETED"] = count,
                ["DAYS"] = count == 0 ? null : done.Sum(x => x.TotalResolutionDays) / count,
                ["ON_TARGET"] = count == 0 ? null : done.Sum(x => x.OnTimeCount) / count,
            };
        }

        var items = valid.Measures.Select((m, i) =>
        {
            var mine = here.GrandTotal[i].Value;
            var theirs = there[m.Code];
            var same = mine is { } a && theirs is { } b ? Math.Round(a, 4) == Math.Round(b, 4) : mine is null && theirs is null;
            return new TieItem(m.Code, m.Label, m.Unit, mine, theirs, same);
        }).ToList();
        return new(items.All(x => x.Matches) ? TieStatuses.Match : TieStatuses.Different, source, null, items, here.CurrencyCode);
    }
}
