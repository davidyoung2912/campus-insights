using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Contracts;

public sealed record DataScopeDimensionData(string Code, string Label, string Group, string Kind, string? Parent, IReadOnlyList<string> Synonyms);
public sealed record DataScopeMeasureData(string Code, string Label, string Unit, string Better, bool AddsUp, string? MetricCode, string Formula, bool Comparable, bool HasSpread = false, FigureGovernance? Governance = null);
public sealed record DataScopeDatasetData(string Code, string Label, string Description, string DefaultBasis, IReadOnlyList<string> Bases,
    IReadOnlyList<DataScopeDimensionData> Dimensions, IReadOnlyList<DataScopeMeasureData> Measures, bool MonthGrain, IReadOnlyList<string> Compares, IReadOnlyList<string> Lenses, bool Snapshot, int? MinimumGroup = null);
public sealed record DataScopeLimitsData(int MaxRowDimensions, int MaxColumnDimensions, int MaxMeasures, int MaxRows, int MaxColumns);
public sealed record DataScopeCatalogData(string RegistryVersion, IReadOnlyList<DataScopeDatasetData> Datasets, DataScopeLimitsData Limits);

/// <summary>Rows are a tree in display order; <c>cells[column][measure]</c>. <c>PropertiesInScope</c> is how many properties the caller's access covers.</summary>
public sealed record DataScopeResultData(string Dataset, string RegistryVersion, DateOnly AsOfDate, DateOnly FromDate, DateOnly ToDate, string Basis,
    IReadOnlyList<string> RowFields, IReadOnlyList<string> ColumnFields, IReadOnlyList<DataScopeMeasureData> Measures, string? CurrencyCode, int PropertiesInScope,
    IReadOnlyList<ResultColumn> Columns, IReadOnlyList<ResultRow> Rows, IReadOnlyList<IReadOnlyList<Cell>> ColumnTotals, IReadOnlyList<Cell> GrandTotal,
    bool RowsTruncated, bool ColumnsTruncated, string? Compare, DateOnly? CompareFromDate, DateOnly? CompareToDate, string? CompareNote, string? Lens, DataScopeFreshness Freshness, int RowsLeftOut = 0);

public sealed record DataScopeExplainData(string Dataset, string RegistryVersion, DateOnly AsOfDate, DateOnly FromDate, DateOnly ToDate, string Compare,
    DateOnly? CompareFromDate, DateOnly? CompareToDate, string? CompareNote, DataScopeMeasureData Measure, string? CurrencyCode, Cell Total, IReadOnlyList<ExplainCut> Cuts, int CutsTried);
/// <summary>A question read into a spec, which the screen then runs like any other. <c>Mode</c> says whether a model or the grammar read it.</summary>
public sealed record DataScopeDraftData(AnalysisSpec? Spec, IReadOnlyList<AskChip> Understood, IReadOnlyList<string> NotUnderstood, IReadOnlyList<AskChoice> Choices,
    string Mode, string? Message, string? Notice);
public sealed record DataScopeLookData(IReadOnlyList<LookCard> Cards);
/// <summary>A pivot said in words. <c>Mode</c> is RULES for the fixed sentences or MODEL for Winston's checked wording.</summary>
public sealed record DataScopeSummaryData(IReadOnlyList<string> Sentences, IReadOnlyList<string> Filters, string Freshness, DateOnly FromDate, DateOnly ToDate, DateOnly AsOfDate, string Mode, string? Notice);
public sealed record DataScopeTieData(string Status, string? Source, string? Reason, IReadOnlyList<TieItem> Items, string? CurrencyCode);

/// <summary>One method's answer: headline figures, charts, a table and notes.</summary>
public sealed record DataScopeMethodData(string Dataset, string Method, DateOnly AsOfDate, DateOnly FromDate, DateOnly ToDate, string? CurrencyCode, string? CompareNote,
    string Title, IReadOnlyList<MethodFigure> Figures, IReadOnlyList<ChartWidget> Charts, string RowHeading, IReadOnlyList<MethodColumn> Columns, IReadOnlyList<MethodRow> Rows,
    IReadOnlyList<string> Notes);

/// <summary>The rows behind one figure: the first <c>Rows.Count</c> of <c>Total</c>.</summary>
public sealed record DataScopeRecordsData(string Dataset, string Measure, DateOnly AsOfDate, DateOnly FromDate, DateOnly ToDate,
    IReadOnlyList<RecordColumn> Columns, IReadOnlyList<RecordRow> Rows, int Total);

public sealed record DataScopeSetMember(Guid PropertyId, string Name);
public sealed record DataScopeSetData(Guid SetId, string Name, IReadOnlyList<DataScopeSetMember> Properties);
public sealed record DataScopeSetsData(IReadOnlyList<DataScopeSetData> Sets);

/// <summary>One step of a story: an analysis's address and what to say about it.</summary>
public sealed record DataScopeStoryStep(string Address, string Caption);
public sealed record DataScopeSaveRequest(string? Name, string? Kind, string? Visibility, string? Address, DataScopeStoryStep[]? Steps,
    string? Description = null, string? IntendedUse = null, string? Notes = null, string? TeamRoleCode = null);
/// <summary>A saved analysis (its address) or story (its steps). Never a figure.</summary>
public sealed record DataScopeSaved(Guid AnalysisId, string Name, string Kind, string Visibility, string? Address, IReadOnlyList<DataScopeStoryStep> Steps, string OwnerName, bool Mine, DateTime UpdatedAtUtc,
    string? Description = null, string? IntendedUse = null, string? Notes = null, string? TeamRoleCode = null);
/// <summary>An arrangement that a change replaced.</summary>
public sealed record DataScopeVersion(int VersionNumber, string? Address, IReadOnlyList<DataScopeStoryStep> Steps, DateTime ReplacedAtUtc);
public sealed record DataScopeVersionListData(IReadOnlyList<DataScopeVersion> Versions);
public sealed record DataScopeSavedListData(IReadOnlyList<DataScopeSaved> Analyses, bool CanPublish);
public sealed record DataScopeExportRequest(Domain.DataScope.AnalysisSpec? Spec, string? Format);

public static class DataScopeMapper
{
    public static DataScopeSetsData Map(IReadOnlyList<AnalysisSetRow> rows) => new(rows.GroupBy(r => r.SetId)
        .Select(g => new DataScopeSetData(g.Key, g.First().Name, g.Select(r => new DataScopeSetMember(r.PropertyId, r.PropertyName)).ToList())).ToList());

    public static RecordRow Map(DrillRun run, SourceRow row) => new(row.Cells.Select((v, i) => Value(run.Columns[i].Format, v)).ToList(),
        run.LinkKind is { } kind && row.LinkId is { } id ? RecordKinds.Route(kind, id) : null);

    private static RecordValue Value(string format, object? v) => v switch
    {
        null => new(null, null, null),
        DateTime d when format == "DATE" => new(null, null, DateOnly.FromDateTime(d)),
        DateOnly d when format == "DATE" => new(null, null, d),
        _ when format is "NUMBER" or "MONEY" => new(null, Convert.ToDecimal(v, System.Globalization.CultureInfo.InvariantCulture), null),
        _ => new(Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture), null, null),
    };

    public static DataScopeMeasureData Map(MeasureDef m, bool hasSpread = false) => new(m.Code, m.Label, m.Unit, m.Better, m.AddsUp, m.MetricCode, m.Formula, m.Comparable, hasSpread);

    public static DataScopeDatasetData Map(DatasetDef d, IReadOnlyDictionary<string, MetricDefinition>? definitions = null) => new(d.Code, d.Label, d.Description, d.DefaultBasis, d.DateColumns.Keys.ToList(),
        d.Dimensions.Select(x => new DataScopeDimensionData(x.Code, x.Label, x.Group, x.Kind.ToString().ToUpperInvariant(), x.Parent, x.Synonyms)).ToList(),
        d.Measures.Select(m => Map(m, d.Spreads.ContainsKey(m.Code)) with { Governance = FigureRules.Describe(d, m, m.MetricCode is { } code ? definitions?.GetValueOrDefault(code) : null) }).ToList(), d.MonthGrain, d.Compares, d.Lenses, d.Snapshot, d.MinimumGroup);
}
