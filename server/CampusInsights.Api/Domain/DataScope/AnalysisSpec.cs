using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>Members to keep, or with <c>Exclude</c> to leave out, by the keys a result returned: public ids, codes or periods.</summary>
public sealed record SpecFilter(string? Dimension, string[]? Values, bool Exclude = false);
public sealed record SpecPeriod(DateOnly? From, DateOnly? To, string? Basis);
public sealed record SpecSort(string? Measure, string? Direction);
/// <summary>Keep the members of the first row field whose figure is at least <c>Min</c> and at most <c>Max</c>; a percentage is a ratio (0.9).</summary>
public sealed record SpecKeep(string? Measure, decimal? Min, decimal? Max);

/// <summary>Analysis spec, version 1: registry codes and member keys only. It holds no data, so it can be kept, shared and replayed.</summary>
public sealed record AnalysisSpec(string? Dataset, string? Method, string[]? Rows, string[]? Columns, string[]? Measures, SpecFilter[]? Filters,
    SpecPeriod? Period, SpecSort? Sort, int? Top, DateOnly? AsOfDate, string? Compare = null, string? Lens = null, SpecKeep[]? Keep = null);

public sealed record ValidKeep(MeasureDef Measure, decimal? Min, decimal? Max)
{
    /// <summary>A figure with no value matches nothing.</summary>
    public bool Matches(decimal? value) => value is { } v && (Min is null || v >= Min) && (Max is null || v <= Max);
}

public sealed record ValidFilter(DimensionDef Dimension, IReadOnlyList<string> Values, IReadOnlyList<Guid> Ids, bool IncludeUnassigned, bool Exclude = false);

/// <summary>A spec resolved against the registry: everything the compiler and the shaper need, and nothing the client typed except member keys.</summary>
public sealed record ValidSpec(DatasetDef Dataset, IReadOnlyList<DimensionDef> Rows, IReadOnlyList<DimensionDef> Columns, IReadOnlyList<MeasureDef> Measures,
    IReadOnlyList<ValidFilter> Filters, DateOnly AsOfDate, DateOnly From, DateOnly To, string Basis, MeasureDef SortMeasure, bool SortByMeasure, bool Descending, int? Top,
    string? Compare = null, string? Lens = null, IReadOnlyList<ValidKeep>? Keep = null)
{
    public bool ComparesPeriods => Compare is DataScopeLens.PriorYear or DataScopeLens.PriorPeriod;
    public bool PerBed => Lens is DataScopeLens.PerBed or DataScopeLens.PerOccupiedBed;

    /// <summary>The earlier period a period comparison reads, and how far its dates are moved forward so that its months line up with this period's.</summary>
    public (DateOnly From, DateOnly To, int ShiftMonths, int ShiftDays) Earlier()
    {
        if (Compare == DataScopeLens.PriorYear)
            return (From.AddMonths(-12), Dataset.MonthGrain ? To.AddDays(1).AddMonths(-12).AddDays(-1) : To.AddMonths(-12), 12, 0);
        if (Dataset.MonthGrain)
        {
            var months = (To.Year - From.Year) * 12 + To.Month - From.Month + 1;
            return (From.AddMonths(-months), From.AddDays(-1), months, 0);
        }
        var days = To.DayNumber - From.DayNumber + 1;
        return (From.AddDays(-days), From.AddDays(-1), 0, days);
    }
}

/// <summary>Limits on one request. Starting values, untuned.</summary>
public static class DataScopeLimits
{
    public const int MaxRowDimensions = 3;
    public const int MaxColumnDimensions = 2;
    public const int MaxMeasures = 8;
    public const int MaxRows = 500;
    public const int MaxColumns = 24;
    public const int MaxFilterValues = 200;
    /// <summary>Across all filters: each value is one SQL parameter, and SQL Server takes at most 2100 in a request.</summary>
    public const int MaxFilterValuesInAll = 1000;
    /// <summary>No date in a spec is earlier. The data starts later; this keeps date arithmetic and SQL dates in range.</summary>
    public static readonly DateOnly EarliestDate = new(2000, 1, 1);
    public const int MaxTop = 100;
    public const int MaxKeeps = 3;
    /// <summary>Records shown behind a figure; the count of them all is said beside them.</summary>
    public const int MaxRecords = 200;
    public const int MaxPeriodDays = 1830;
    public const int DefaultPeriodMonths = 12;
    public const int QueryTimeoutSeconds = 30;
}

public static class SpecValidator
{
    public const string Pivot = "PIVOT";

    /// <summary>Checks a spec against the registry. <paramref name="today"/> is the business date: the as-of date defaults to it and never passes it.</summary>
    public static ValidSpec Validate(AnalysisSpec spec, DateOnly today, Func<string?, DatasetDef?>? find = null)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);
        void Fail(string field, string message) => errors.TryAdd(field, [message]);

        var dataset = (find ?? DataScopeRegistry.Dataset)(spec.Dataset);
        if (dataset is null) throw Invalid(new() { ["dataset"] = ["Unknown dataset."] });
        if (spec.Method is not null && spec.Method != Pivot) Fail("method", "Only PIVOT is available.");

        var rows = Dimensions(dataset, spec.Rows, "rows", DataScopeLimits.MaxRowDimensions, Fail);
        var columns = Dimensions(dataset, spec.Columns, "columns", DataScopeLimits.MaxColumnDimensions, Fail);
        if (rows.Select(d => d.Code).Intersect(columns.Select(d => d.Code)).Any()) Fail("columns", "A field cannot be in both rows and columns.");

        var codes = spec.Measures ?? [];
        var measures = codes.Select(c => dataset.Measure(c ?? "")).Where(m => m is not null).Select(m => m!).ToList();
        if (codes.Length == 0) Fail("measures", "Choose at least one figure.");
        else if (measures.Count != codes.Length) Fail("measures", "Unknown figure.");
        else if (codes.Distinct(StringComparer.Ordinal).Count() != codes.Length) Fail("measures", "A figure is listed twice.");
        else if (codes.Length > DataScopeLimits.MaxMeasures) Fail("measures", $"At most {DataScopeLimits.MaxMeasures} figures.");

        var filters = new List<ValidFilter>();
        foreach (var f in spec.Filters ?? [])
        {
            var dim = dataset.Dimension(f?.Dimension ?? "");
            if (dim is null) { Fail("filters", "Unknown field."); continue; }
            var values = (f!.Values ?? []).Where(v => !string.IsNullOrWhiteSpace(v)).Distinct(StringComparer.Ordinal).ToList();
            if (values.Count == 0 || values.Count > DataScopeLimits.MaxFilterValues) { Fail("filters", $"Give 1 to {DataScopeLimits.MaxFilterValues} values for {dim.Label}."); continue; }
            if (filters.Any(x => x.Dimension.Code == dim.Code)) { Fail("filters", $"{dim.Label} is filtered twice."); continue; }
            var ids = new List<Guid>();
            var unassigned = false;
            if (dim.Kind == DimensionKind.Id)
            {
                foreach (var v in values)
                {
                    if (v == DataScopeRegistry.Unassigned) unassigned = true;
                    else if (Guid.TryParse(v, out var id)) ids.Add(id);
                    else Fail("filters", $"{dim.Label} values must be ids from a result.");
                }
            }
            else if (values.Any(v => v.Length > 60)) Fail("filters", $"{dim.Label} values are too long.");
            filters.Add(new(dim, values, ids, unassigned, f.Exclude));
        }

        if (filters.Sum(f => f.Values.Count) > DataScopeLimits.MaxFilterValuesInAll) Fail("filters", $"At most {DataScopeLimits.MaxFilterValuesInAll} filter values in all.");

        if (spec.AsOfDate < DataScopeLimits.EarliestDate) Fail("asOfDate", "That date is too early.");
        if (spec.Period?.From < DataScopeLimits.EarliestDate || spec.Period?.To < DataScopeLimits.EarliestDate) Fail("period.from", "That date is too early.");
        if (spec.Compare is not null)
        {
            if (!dataset.Compares.Contains(spec.Compare)) Fail("compare", "This dataset has nothing of that kind to compare with.");
            else if (measures.Any(m => !m.Comparable)) Fail("compare", "A figure as it stands today cannot be compared.");
            else if (spec.Compare == DataScopeLens.PriorPeriod && rows.Concat(columns).Concat(filters.Select(f => f.Dimension)).Any(d => d.Kind == DimensionKind.Time))
                Fail("compare", "The period before cannot be broken down or filtered by time. Compare with the year before.");
        }
        if (spec.Lens is not null)
        {
            if (spec.Compare is not null) Fail("lens", "Choose a comparison or a lens, not both.");
            else if (!dataset.Lenses.Contains(spec.Lens)) Fail("lens", "This dataset does not offer that lens.");
            else if (spec.Lens is not (DataScopeLens.Rank or DataScopeLens.Index) && measures.Any(m => !m.AddsUp)) Fail("lens", "That lens needs figures that add up.");
            else if (spec.Lens is DataScopeLens.Running or DataScopeLens.Index && !(rows.Any(d => d.Kind == DimensionKind.Time) || (columns.Count == 1 && columns[0].Kind == DimensionKind.Time)))
                Fail("lens", "Put a time field in rows, or alone in columns, first.");
        }
        if (errors.Count > 0) throw Invalid(errors);
        var asOf = spec.AsOfDate is { } a && a < today ? a : today;
        var basis = spec.Period?.Basis ?? dataset.DefaultBasis;
        if (!dataset.DateColumns.ContainsKey(basis)) Fail("period.basis", "Unknown date to measure the period by.");
        var to = spec.Period?.To is { } t && t < asOf ? t : asOf;
        var from = spec.Period?.From ?? to.AddMonths(-dataset.DefaultMonths).AddDays(1);
        if (dataset.MonthGrain)
        {
            var last = FinanceCalculator.LastCompleteMonth(asOf);
            var toMonth = FinanceCalculator.FirstOfMonth(to);
            if (toMonth > last) toMonth = last;
            to = FinanceCalculator.LastOfMonth(toMonth);
            from = spec.Period?.From is { } start ? FinanceCalculator.FirstOfMonth(start) : toMonth.AddMonths(1 - dataset.DefaultMonths);
        }
        if (from > to) Fail("period.from", "The period starts after it ends.");
        else if (to.DayNumber - from.DayNumber > DataScopeLimits.MaxPeriodDays) Fail("period.from", $"A period is at most {DataScopeLimits.MaxPeriodDays} days.");

        var sort = spec.Sort?.Measure is { } code ? measures.FirstOrDefault(m => m.Code == code) : measures.FirstOrDefault();
        if (spec.Sort?.Measure is not null && sort is null) Fail("sort.measure", "Sort by one of the chosen figures.");
        if (spec.Sort?.Direction is not (null or "ASC" or "DESC")) Fail("sort.direction", "Use ASC or DESC.");
        if (spec.Top is { } top && (top < 1 || top > DataScopeLimits.MaxTop)) Fail("top", $"Top is 1 to {DataScopeLimits.MaxTop}.");

        var keeps = new List<ValidKeep>();
        foreach (var k in spec.Keep ?? [])
        {
            var kept = measures.FirstOrDefault(m => m.Code == k?.Measure);
            if (kept is null) Fail("keep", "Keep rows by one of the chosen figures.");
            else if (k!.Min is null && k.Max is null) Fail("keep", $"Give a lowest or a highest value for {kept.Label}.");
            else if (k.Min > k.Max) Fail("keep", $"The lowest value for {kept.Label} is above the highest.");
            else if (keeps.Any(x => x.Measure.Code == kept.Code)) Fail("keep", $"{kept.Label} is used twice.");
            else keeps.Add(new(kept, k.Min, k.Max));
        }
        if (keeps.Count > 0)
        {
            if (keeps.Count > DataScopeLimits.MaxKeeps) Fail("keep", $"At most {DataScopeLimits.MaxKeeps} figure filters.");
            if (rows.Count == 0) Fail("keep", "Put a field in rows first.");
            if (spec.Lens is not null) Fail("keep", "A figure filter reads the figure itself, so choose it or a lens, not both.");
            // Asking "at least 5?" of a hidden group, again and again, would find its value.
            if (dataset.MinimumGroup is not null) Fail("keep", "Rows cannot be kept by figure where small groups are hidden.");
        }

        if (errors.Count > 0) throw Invalid(errors);
        return new(dataset, rows, columns, measures, filters, asOf, from, to, basis, sort!, spec.Sort?.Measure is not null, spec.Sort?.Direction != "ASC", spec.Top, spec.Compare, spec.Lens, keeps);
    }

    private static List<DimensionDef> Dimensions(DatasetDef dataset, string[]? codes, string field, int max, Action<string, string> fail)
    {
        var list = new List<DimensionDef>();
        foreach (var code in codes ?? [])
        {
            if (dataset.Dimension(code ?? "") is not { } d) fail(field, "Unknown field.");
            else if (list.Contains(d)) fail(field, $"{d.Label} is listed twice.");
            else list.Add(d);
        }
        if (list.Count > max) fail(field, $"At most {max} fields.");
        return list;
    }

    private static ApiException Invalid(Dictionary<string, string[]> errors) => ApiException.Invalid("The analysis is not valid.", errors);
}
