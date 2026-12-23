using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Contracts;

public sealed record DataScopeDimensionData(string Code, string Label, string Group, string Kind, string? Parent, IReadOnlyList<string> Synonyms);
public sealed record DataScopeMeasureData(string Code, string Label, string Unit, string Better, bool AddsUp, string? MetricCode, string Formula, bool Comparable);
public sealed record DataScopeDatasetData(string Code, string Label, string Description, string DefaultBasis, IReadOnlyList<string> Bases,
    IReadOnlyList<DataScopeDimensionData> Dimensions, IReadOnlyList<DataScopeMeasureData> Measures, bool MonthGrain, IReadOnlyList<string> Compares, IReadOnlyList<string> Lenses);
public sealed record DataScopeLimitsData(int MaxRowDimensions, int MaxColumnDimensions, int MaxMeasures, int MaxRows, int MaxColumns);
public sealed record DataScopeCatalogData(string RegistryVersion, IReadOnlyList<DataScopeDatasetData> Datasets, DataScopeLimitsData Limits);

/// <summary>Rows are a tree in display order; <c>cells[column][measure]</c>. <c>PropertiesInScope</c> is how many properties the caller's access covers.</summary>
public sealed record DataScopeResultData(string Dataset, string RegistryVersion, DateOnly AsOfDate, DateOnly FromDate, DateOnly ToDate, string Basis,
    IReadOnlyList<string> RowFields, IReadOnlyList<string> ColumnFields, IReadOnlyList<DataScopeMeasureData> Measures, string? CurrencyCode, int PropertiesInScope,
    IReadOnlyList<ResultColumn> Columns, IReadOnlyList<ResultRow> Rows, IReadOnlyList<IReadOnlyList<Cell>> ColumnTotals, IReadOnlyList<Cell> GrandTotal,
    bool RowsTruncated, bool ColumnsTruncated, string? Compare, DateOnly? CompareFromDate, DateOnly? CompareToDate, string? CompareNote, string? Lens);

public sealed record DataScopeExplainData(string Dataset, string RegistryVersion, DateOnly AsOfDate, DateOnly FromDate, DateOnly ToDate, string Compare,
    DateOnly? CompareFromDate, DateOnly? CompareToDate, string? CompareNote, DataScopeMeasureData Measure, string? CurrencyCode, Cell Total, IReadOnlyList<ExplainCut> Cuts, int CutsTried);
public sealed record DataScopeTieData(string Status, string? Source, string? Reason, IReadOnlyList<TieItem> Items, string? CurrencyCode);

public static class DataScopeMapper
{
    public static DataScopeMeasureData Map(MeasureDef m) => new(m.Code, m.Label, m.Unit, m.Better, m.AddsUp, m.MetricCode, m.Formula, m.Comparable);

    public static DataScopeDatasetData Map(DatasetDef d) => new(d.Code, d.Label, d.Description, d.DefaultBasis, d.DateColumns.Keys.ToList(),
        d.Dimensions.Select(x => new DataScopeDimensionData(x.Code, x.Label, x.Group, x.Kind.ToString().ToUpperInvariant(), x.Parent, x.Synonyms)).ToList(),
        d.Measures.Select(Map).ToList(), d.MonthGrain, d.Compares, d.Lenses);
}
