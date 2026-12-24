using System.Globalization;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Endpoints;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public sealed record DataScopeRun(ValidSpec Spec, ShapedResult Result, int PropertiesInScope, DataScopeFreshness Freshness);

/// <summary>"Explain this number": one figure and one comparison, over the filters and period of a spec. Its rows, columns and lens are not read.</summary>
public sealed record ExplainRequest(AnalysisSpec? Spec, string? Measure);
public sealed record ExplainRun(ValidSpec Spec, Cell Total, string? CurrencyCode, IReadOnlyList<ExplainCut> Cuts, int CutsTried);

/// <summary>The records behind one figure: the analysis, the figure and the members of the cell it sits in (one value per field; none for the total).</summary>
public sealed record DrillRequest(AnalysisSpec? Spec, string? Measure, SpecFilter[]? Cell);
public sealed record DrillRun(ValidSpec Spec, IReadOnlyList<RecordColumnDef> Columns, IReadOnlyList<SourceRow> Rows, int Total, string? LinkKind);

public sealed record MethodRun(ValidSpec Spec, string Method, string? CurrencyCode, MethodOutput Output, bool HasData);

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
    /// <summary>How current the feeds behind a checked spec are.</summary>
    Task<DataScopeFreshness> FreshnessAsync(ValidSpec spec, CancellationToken ct);
    /// <summary>The team datasets of one app that the caller's permissions open (DS10).</summary>
    Task<IReadOnlyList<DatasetDef>> TeamDatasetsAsync(IReadOnlyList<TeamDataset> catalogue, CancellationToken ct);
    /// <summary>A query of one app's team datasets; a staff dataset is unknown here. <paramref name="narrow"/> can only restrict the checked spec further.</summary>
    Task<DataScopeRun> TeamQueryAsync(UserRecord user, IReadOnlyList<TeamDataset> catalogue, AnalysisSpec spec, CancellationToken ct, Func<ValidSpec, ValidSpec>? narrow = null);
    /// <summary>A query for another service's own use: checked and suppressed as any other, not audited. The caller records what it did.</summary>
    Task<(ValidSpec Spec, ShapedResult Result)> ReadAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
    /// <summary>As <see cref="ReadAsync"/>, for a scheduled job: the person it reads for is not the caller, so their permissions are given.</summary>
    Task<ShapedResult> ReadAsAsync(UserRecord user, IReadOnlySet<string> permissions, AnalysisSpec spec, CancellationToken ct);
    /// <summary>Ranks the cuts of the data by how concentrated a change in one figure is.</summary>
    Task<ExplainRun> ExplainAsync(UserRecord user, ExplainRequest request, CancellationToken ct);
    /// <summary>The rows behind one figure, with the record page each opens where the caller may open it.</summary>
    Task<DrillRun> DrillAsync(UserRecord user, DrillRequest request, CancellationToken ct);
    /// <summary>Compare, bridge or contribution over the filters and period of a spec.</summary>
    Task<MethodRun> MethodAsync(UserRecord user, MethodRequest request, CancellationToken ct);
    /// <summary>Works the same totals out the way the figure's own page does and says whether they agree.</summary>
    Task<TieRun> TieOutAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
}

public sealed class DataScopeService(IDataScopeStore store, IFinanceStore finance, ILeasingStore leasing, IFacilitiesStore facilities,
    ILeasingService leasingCurves, IScenarioService scenarios, IForecastService forecasts, IForecastVersionStore versions, IReferenceStore reference, IAccessService access, IAuditLog audit, IClock clock) : IDataScopeService
{
    public async Task<IReadOnlyList<DatasetDef>> DatasetsAsync(CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        return DataScopeRegistry.Datasets.Where(d => d.OpenTo(have))
            .Select(d => d with { Measures = d.Measures.Where(m => Allowed(m, have)).ToList() }).ToList();
    }

    private static bool Allowed(MeasureDef m, IReadOnlySet<string> have) => m.Permission is null || have.Contains(m.Permission);

    /// <summary>Every request is checked against the registry and then the caller's permissions before anything is read.</summary>
    private async Task<ValidSpec> CheckAsync(AnalysisSpec spec, CancellationToken ct)
    {
        var valid = SpecValidator.Validate(spec, clock.Today);
        return Permitted(valid, await access.PermissionsAsync(ct));
    }

    private static ValidSpec Permitted(ValidSpec valid, IReadOnlySet<string> have)
    {
        if (!valid.Dataset.OpenTo(have) || !valid.Measures.All(m => Allowed(m, have))) throw ApiException.Forbidden();
        return valid;
    }

    private async Task<ShapedResult> RunAsync(UserRecord user, ValidSpec valid, CancellationToken ct)
    {
        if (valid.Dataset.MinimumGroup is { } minimum)
        {
            // No comparisons or lenses on these, so the size can ride along as one more figure.
            var sized = valid with { Measures = [.. valid.Measures, Suppression.Size(valid.Dataset)] };
            return Suppression.Apply(ResultShaper.Shape(sized, await store.QueryAsync(QueryCompiler.Compile(sized), user.Id, clock.UtcNow, ct)), minimum);
        }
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
        return new(valid, result, inScope, await FreshnessAsync(valid, ct));
    }

    public async Task<DataScopeFreshness> FreshnessAsync(ValidSpec spec, CancellationToken ct)
    {
        var feeds = new List<DataFreshness>();
        foreach (var code in DataScopeFeeds.For(spec)) feeds.Add(await reference.FreshnessAsync(code, ct));
        return DataScopeFeeds.Read(feeds, spec.To);
    }

    public async Task<IReadOnlyList<DatasetDef>> TeamDatasetsAsync(IReadOnlyList<TeamDataset> catalogue, CancellationToken ct) =>
        TeamDatasets.Open(catalogue, await access.PermissionsAsync(ct));

    public async Task<DataScopeRun> TeamQueryAsync(UserRecord user, IReadOnlyList<TeamDataset> catalogue, AnalysisSpec spec, CancellationToken ct, Func<ValidSpec, ValidSpec>? narrow = null)
    {
        var valid = SpecValidator.Validate(spec, clock.Today, code => catalogue.FirstOrDefault(d => d.Def.Code == code)?.Def);
        var have = await access.PermissionsAsync(ct);
        if (!TeamDatasets.Open(catalogue, have).Contains(valid.Dataset)) throw ApiException.Forbidden();
        if (narrow is not null) valid = narrow(valid);
        var result = await RunAsync(user, valid, ct);
        var inScope = await store.PropertiesInScopeAsync(user.Id, clock.UtcNow, ct);
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_TEAM_QUERY", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec }, ct);
        return new(valid, result, inScope, await FreshnessAsync(valid, ct));
    }

    public async Task<(ValidSpec Spec, ShapedResult Result)> ReadAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        var valid = await CheckAsync(spec, ct);
        return (valid, await RunAsync(user, valid, ct));
    }

    public async Task<ShapedResult> ReadAsAsync(UserRecord user, IReadOnlySet<string> permissions, AnalysisSpec spec, CancellationToken ct) =>
        await RunAsync(user, Permitted(SpecValidator.Validate(spec, clock.Today), permissions), ct);

    public async Task<ExplainRun> ExplainAsync(UserRecord user, ExplainRequest request, CancellationToken ct)
    {
        if (request.Spec is not { } spec) throw ApiException.Invalid("Give the analysis to explain.");
        if (spec.Compare is null) throw ApiException.Invalid("Choose what to compare with.");
        var plain = spec with { Method = null, Rows = null, Columns = null, Measures = [request.Measure ?? ""], Sort = null, Top = null, Lens = null, Keep = null };
        var valid = await CheckAsync(plain, ct);
        var measure = valid.Measures[0];
        var total = await RunAsync(user, valid, ct);

        var cuts = new List<ExplainCut?>();
        foreach (var dimension in valid.Dataset.Dimensions)
        {
            // A field already narrowed to one member has nothing to say, and time cannot be matched across "the period before".
            if (valid.Filters.Any(f => f.Dimension.Code == dimension.Code && !f.Exclude && f.Values.Count == 1)) continue;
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
        if (cell.Any(c => c?.Dimension is null || c.Exclude || c.Values is not { Length: 1 })) throw ApiException.Invalid("Give one value for each field of the figure.");

        // The cell narrows the analysis: its members replace any filter on the same fields.
        var fields = cell.Select(c => c.Dimension).ToHashSet(StringComparer.Ordinal);
        var filters = (spec.Filters ?? []).Where(f => !fields.Contains(f?.Dimension)).Concat(cell).ToArray();
        var plain = spec with { Method = null, Rows = null, Columns = null, Measures = [request.Measure ?? ""], Filters = filters, Sort = null, Top = null, Compare = null, Lens = null, Keep = null };
        var valid = await CheckAsync(plain, ct);
        if (valid.Dataset.MinimumGroup is not null) throw ApiException.Invalid("The records behind a figure about residents are not shown.");

        var have = await access.PermissionsAsync(ct);
        var records = DataScopeRecords.For(valid.Dataset);
        var columns = records.Columns.Where(c => c.Permission is null || have.Contains(c.Permission)).ToList();
        var read = await store.RecordsAsync(QueryCompiler.CompileRecords(valid, records, columns, DataScopeLimits.MaxRecords), user.Id, clock.UtcNow, ct);
        var opens = RecordKinds.Find(records.LinkKind)!.Permissions.All(have.Contains);
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_DRILL", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec = plain }, ct);
        return new(valid, columns, read.Rows, (int)Math.Min(read.Total, int.MaxValue), opens ? records.LinkKind : null);
    }

    public async Task<MethodRun> MethodAsync(UserRecord user, MethodRequest request, CancellationToken ct)
    {
        if (request.Spec is not { } spec) throw ApiException.Invalid("Give the analysis to use.");
        var method = request.Method ?? "";
        if (!MethodCodes.All.Contains(method)) throw ApiException.Invalid("Unknown method.");
        var plain = spec with
        {
            Method = null, Rows = null, Columns = null, Measures = [request.Measure ?? ""], Sort = null, Top = null, Lens = null,
            Compare = method == MethodCodes.Bridge ? spec.Compare : null, Keep = null
        };
        var valid = await CheckAsync(plain, ct);
        var measure = valid.Measures[0];
        var dataset = valid.Dataset;
        Task Audit(string? on) => audit.WriteAsync(user.ExternalSubject, "DATASCOPE_METHOD", "DATASCOPE_DATASET", null, AuditOutcome.Success,
            new { spec = plain, method, field = on, request.By, request.Peers, request.Against }, ct);

        if (method == MethodCodes.Pace)
        {
            var pace = await PaceAsync(user, valid, ct);
            await Audit(null);
            return new(valid, method, null, pace, pace.Rows.Count > 0);
        }
        if (method == MethodCodes.WhatIf)
        {
            var (answer, currency) = await WhatIfAsync(user, valid, request, ct);
            await Audit(null);
            return new(valid, method, currency, answer, answer.Rows.Count > 0);
        }
        if (method == MethodCodes.Outlook)
        {
            var outlook = await OutlookAsync(user, valid, ct);
            await Audit(null);
            return new(valid, method, null, outlook, outlook.Rows.Any(r => r.Values[0] is not null));
        }
        if (method == MethodCodes.Trend)
        {
            var period = dataset.Dimension(request.Field ?? "MONTH");
            if (period?.Kind != DimensionKind.Time) throw ApiException.Invalid("A trend runs over a time field.");
            var compared = measure.Comparable && dataset.Compares.Contains(DataScopeLens.PriorYear);
            var run = await RunAsync(user, SpecValidator.Validate(plain with { Rows = [period.Code], Compare = compared ? DataScopeLens.PriorYear : null }, clock.Today), ct);
            await Audit(period.Code);
            return new(valid, method, run.CurrencyCode, DataScopeMethods.Trend(measure, period, run.Rows, compared, dataset.CompareNote), run.HasData);
        }
        if (method == MethodCodes.Funnel)
        {
            if (dataset.Code != DataScopeRegistry.Funnel.Code) throw ApiException.Invalid("The funnel reads the leasing funnel dataset.");
            var by = dataset.Dimension(request.Field ?? "SOURCE");
            if (by is null || by.Kind == DimensionKind.Time) throw ApiException.Invalid("Choose a field that is not time.");
            var staged = SpecValidator.Validate(plain with { Rows = [by.Code] }, clock.Today) with { Measures = DataScopeMethods.FunnelStages, SortMeasure = DataScopeMethods.FunnelStages[^1] };
            var run = await RunAsync(user, staged, ct);
            await Audit(by.Code);
            return new(valid, method, null, DataScopeMethods.Funnel(by, run.Rows, run.GrandTotal), run.HasData);
        }

        if (method == MethodCodes.Cohort)
        {
            if (dataset.Code == DataScopeRegistry.Renewals.Code)
            {
                var all = SpecValidator.Validate(plain with { Rows = ["COHORT"], Measures = dataset.Measures.Select(m => m.Code).ToArray() }, clock.Today);
                var run = await RunAsync(user, all, ct);
                await Audit("COHORT");
                return new(valid, method, null, DataScopeMethods.RenewalCohorts(all.Measures, run.Rows), run.HasData);
            }
            var start = dataset.Dimension(request.Field ?? "MONTH");
            if (start?.Code is not ("MONTH" or "QUARTER")) throw ApiException.Invalid("Cohorts start in a month or a quarter.");
            if (!dataset.Cohorts.TryGetValue(measure.Code, out var stage)) throw ApiException.Invalid("Choose a stage a cohort can be followed to.");
            var days = await store.SpreadAsync(QueryCompiler.CompileSpread(valid, start, stage), user.Id, clock.UtcNow, ct);
            await Audit(start.Code);
            return new(valid, method, null, DataScopeMethods.Cohorts(measure, start, days, valid.AsOfDate), days.Count > 0);
        }
        if (method == MethodCodes.Distribution)
        {
            var group = dataset.Dimension(request.Field ?? "PROPERTY");
            if (group is null || group.Kind == DimensionKind.Time) throw ApiException.Invalid("Choose a field that is not time.");
            if (!dataset.Spreads.TryGetValue(measure.Code, out var spread)) throw ApiException.Invalid("That figure has no spread to show.");
            var values = await store.SpreadAsync(QueryCompiler.CompileSpread(valid, group, spread), user.Id, clock.UtcNow, ct);
            await Audit(group.Code);
            return new(valid, method, null, DataScopeMethods.Distribution(measure, group, values), values.Count > 0);
        }
        if (method == MethodCodes.Relationship)
        {
            var points = dataset.Dimension(request.Field ?? "PROPERTY");
            if (points is null || points.Kind == DimensionKind.Time) throw ApiException.Invalid("Choose a field that is not time.");
            var other = dataset.Measure(request.Against ?? "");
            if (other is null || other.Code == measure.Code) throw ApiException.Invalid("Choose a second figure to set against the first.");
            // Across first: the order the builder reads them in. Both are checked for permission.
            var both = await CheckAsync(plain with { Rows = [points.Code], Measures = [other.Code, measure.Code] }, ct);
            var run = await RunAsync(user, both, ct);
            await Audit(points.Code);
            return new(both, method, run.CurrencyCode, DataScopeMethods.Relationship(other, measure, points, run.Rows), run.HasData);
        }

        var field = dataset.Dimension(request.Field ?? (method != MethodCodes.Compare && dataset.Dimension("CATEGORY") is not null ? "CATEGORY" : "PROPERTY"))
            ?? throw ApiException.Invalid("Unknown field.");
        // Time periods are not peers, and positions at different times do not add up to anything.
        if (field.Kind == DimensionKind.Time && (method != MethodCodes.Contribution || dataset.Snapshot)) throw ApiException.Invalid("Choose a field that is not time.");

        MethodOutput output;
        ShapedResult result;
        if (method == MethodCodes.Compare)
        {
            var byType = request.Peers == MethodCodes.PeersByType;
            if (byType && field.Code != "PROPERTY") throw ApiException.Invalid("Only properties can be compared within their type.");
            result = await RunAsync(user, SpecValidator.Validate(plain with { Rows = byType ? ["PROPERTY_TYPE", field.Code] : [field.Code] }, clock.Today), ct);
            output = DataScopeMethods.Compare(measure, field, result.Rows, byType);
        }
        else if (method == MethodCodes.Bridge)
        {
            if (valid.Compare is null) throw ApiException.Invalid("Choose what the bridge starts from.");
            result = await RunAsync(user, SpecValidator.Validate(plain with { Rows = [field.Code] }, clock.Today), ct);
            var against = valid.Compare switch
            {
                DataScopeLens.Budget => "Budget", DataScopeLens.Forecast => "Forecast", DataScopeLens.PriorYear => "Year before", _ => "Period before",
            };
            output = DataScopeMethods.Bridge(measure, field, result.Rows, result.GrandTotal[0], against);
        }
        else
        {
            if (!measure.AddsUp) throw ApiException.Invalid("A rate is not made up of parts. Choose a count or an amount.");
            var by = request.By is null ? null : dataset.Dimension(request.By) ?? throw ApiException.Invalid("Unknown field.");
            if (by is not null && (by.Code == field.Code || (dataset.Snapshot && by.Kind == DimensionKind.Time))) throw ApiException.Invalid("Choose another field to split by.");
            result = await RunAsync(user, SpecValidator.Validate(plain with { Rows = [field.Code], Columns = by is null ? null : [by.Code] }, clock.Today), ct);
            output = DataScopeMethods.Contribution(measure, field, by, result);
        }
        await Audit(field.Code);
        return new(valid, method, result.CurrencyCode, output, result.HasData);
    }

    /// <summary>The leasing page's own pace curve, for the fall term of the year the as-of date is leasing for.</summary>
    private async Task<MethodOutput> PaceAsync(UserRecord user, ValidSpec valid, CancellationToken ct)
    {
        if (valid.Dataset.Code != DataScopeRegistry.Funnel.Code && valid.Dataset.Code != DataScopeRegistry.Leases.Code)
            throw ApiException.Invalid("Pace reads leasing data.");
        var filter = OnePlace(valid, "Pace");
        const string term = AnalyticsEndpoints.DefaultTermType;
        var year = await leasingCurves.ResolveYearAsync(null, term, valid.AsOfDate, ct) ?? throw ApiException.NotFound();
        var result = await leasingCurves.PaceAsync(user.Id, valid.AsOfDate, year, term, filter, ct);
        return DataScopeMethods.Pace(result.Points, result.Snapshots ?? [], year.AcademicYearCode, term);
    }

    private static readonly string[] PlaceFields = ["REGION", "MARKET", "CAMPUS", "PROPERTY"];

    /// <summary>The forecasting services filter by one region, market, campus or property, and nothing else.</summary>
    private static OccupancyFilter OnePlace(ValidSpec valid, string what)
    {
        if (valid.Filters.Any(f => !PlaceFields.Contains(f.Dimension.Code) || f.Ids.Count != 1 || f.IncludeUnassigned))
            throw ApiException.Invalid($"{what} filters by one region, market, campus or property only. Clear the other filters.");
        Guid? Only(string field) => valid.Filters.FirstOrDefault(f => f.Dimension.Code == field)?.Ids[0];
        return new(Only("REGION"), Only("MARKET"), Only("CAMPUS"), Only("PROPERTY"));
    }

    private async Task<(MethodOutput, string?)> WhatIfAsync(UserRecord user, ValidSpec valid, MethodRequest request, CancellationToken ct)
    {
        if (valid.Dataset.Code != DataScopeRegistry.Funnel.Code && valid.Dataset.Code != DataScopeRegistry.Leases.Code)
            throw ApiException.Invalid("A what-if reads leasing data.");
        // The same permissions as the scenario pages.
        var have = await access.PermissionsAsync(ct);
        if (!have.Contains(PermissionCodes.PortfolioRead) || !have.Contains(PermissionCodes.LeasingRead) || !have.Contains(PermissionCodes.ForecastManage)) throw ApiException.Forbidden();
        var input = new ScenarioInput(request.PaceShiftPoints ?? 0, request.RentChangePercent ?? 0, request.OfflineBeds ?? 0);
        var result = await scenarios.EvaluateAsync(user.Id, valid.AsOfDate, AnalyticsEndpoints.DefaultTermType, OnePlace(valid, "A what-if"), input, ct);
        return (DataScopeMethods.WhatIf(result), result.CurrencyCode);
    }

    private async Task<MethodOutput> OutlookAsync(UserRecord user, ValidSpec valid, CancellationToken ct)
    {
        if (valid.Dataset.Code != DataScopeRegistry.Occupancy.Code) throw ApiException.Invalid("The outlook reads occupancy.");
        var live = await forecasts.OccupancyAsync(user.Id, valid.AsOfDate, BaselineParameters.DefaultHorizonMonths, OnePlace(valid, "The outlook"), ct);
        var scope = ForecastLifecycle.ScopeSignature(live.Properties.Select(p => p.PropertyId));
        var published = await versions.LatestPublishedAsync(user.Id, clock.UtcNow, "OCCUPANCY", scope, valid.AsOfDate, ct);
        if (published is not null && JsonSerializer.Deserialize<OccupancyForecastData>(published.ResultJson, ForecastEndpoints.Json) is { } stored)
            return DataScopeMethods.Outlook(stored, $"PUBLISHED: certified forecast version {published.VersionNumber}, made as of {published.AsOfDate.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}.", []);
        return DataScopeMethods.Outlook(ForecastMapper.Map(live), "BASELINE: worked out now; no published forecast covers exactly these properties.", live.Warnings);
    }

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

        var valid = SpecValidator.Validate(spec with { Rows = null, Columns = null, Measures = codes, Sort = null, Top = null, Compare = null, Lens = null, Keep = null }, clock.Today);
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
