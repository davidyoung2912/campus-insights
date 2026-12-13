using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>One column's filter: a pick-list of shown values (text), a from/to number (numeric) or a from/to date. Only the fields that suit the column's kind are read.</summary>
public sealed record ColumnFilterSpec(IReadOnlyList<string>? Values, double? Min, double? Max, string? From, string? To);

/// <summary>
/// "Export this view": what a person has done to a table on screen, as an allow-listed request. Columns are keys of the table (order and visibility), sorts are at most three, filters are per column,
/// rows is 10 or 25. The server applies it to the table the dashboard built, so an export never holds a row the dashboard would not show; nothing here reaches data the person cannot already see.
/// </summary>
public sealed record TableViewSpec(IReadOnlyList<string>? Columns, IReadOnlyList<(string Key, bool Descending)> Sorts, IReadOnlyDictionary<string, ColumnFilterSpec> Filters, int? Rows);

/// <summary>Reads and applies a table view. Pure: the same rules as the client's <c>tableFilters.ts</c> and <c>tableLayout.ts</c> for filters and sorts (missing values never pass a filter and sort last).</summary>
public static partial class TableViewRules
{
    public const int MaxJsonLength = 4000, MaxSorts = 3, MaxValues = 30, MaxColumns = 40, MaxValueLength = 200;
    public static readonly IReadOnlyList<int> RowChoices = [10, 25];

    private static readonly HashSet<string> NumericTypes = new(["NUMBER", "COUNT", "BEDS", "DAYS", "HOURS", "SCORE", "CURRENCY", "PERCENT", "RATIO"], StringComparer.Ordinal);

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9_.-]{0,59}$")] private static partial Regex KeyPattern();
    [GeneratedRegex("^\\d{4}-\\d{2}-\\d{2}$")] private static partial Regex DatePattern();

    /// <summary>The view from the query's JSON text, or the first problem. Null or empty text is no view.</summary>
    public static (TableViewSpec? Spec, string? Problem) Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return (null, null);
        if (json.Length > MaxJsonLength) return (null, "The view is too long.");
        JsonElement root;
        try { root = JsonDocument.Parse(json).RootElement; } catch (JsonException) { return (null, "The view is not valid JSON."); }
        if (root.ValueKind != JsonValueKind.Object) return (null, "The view must be an object.");

        List<string>? columns = null;
        var sorts = new List<(string, bool)>();
        var filters = new Dictionary<string, ColumnFilterSpec>(StringComparer.Ordinal);
        int? rows = null;
        foreach (var p in root.EnumerateObject())
        {
            switch (p.Name)
            {
                case "columns":
                    if (p.Value.ValueKind != JsonValueKind.Array || p.Value.GetArrayLength() is 0 or > MaxColumns) return (null, "columns must be a short list of column keys.");
                    columns = [];
                    foreach (var c in p.Value.EnumerateArray())
                    {
                        if (c.ValueKind != JsonValueKind.String || !KeyPattern().IsMatch(c.GetString()!)) return (null, "A column key is not valid.");
                        if (!columns.Contains(c.GetString()!)) columns.Add(c.GetString()!);
                    }
                    break;
                case "sorts":
                    if (p.Value.ValueKind != JsonValueKind.Array || p.Value.GetArrayLength() > MaxSorts) return (null, $"sorts must be a list of at most {MaxSorts}.");
                    foreach (var s in p.Value.EnumerateArray())
                    {
                        if (s.ValueKind != JsonValueKind.Object || !s.TryGetProperty("key", out var k) || k.ValueKind != JsonValueKind.String || !KeyPattern().IsMatch(k.GetString()!)) return (null, "A sort needs a column key.");
                        var dir = s.TryGetProperty("dir", out var d) && d.ValueKind == JsonValueKind.String ? d.GetString() : null;
                        if (dir is not ("asc" or "desc")) return (null, "A sort direction must be asc or desc.");
                        if (sorts.Any(x => x.Item1 == k.GetString())) return (null, "A column can be sorted once.");
                        sorts.Add((k.GetString()!, dir == "desc"));
                    }
                    break;
                case "filters":
                    if (p.Value.ValueKind != JsonValueKind.Object) return (null, "filters must be an object.");
                    foreach (var f in p.Value.EnumerateObject())
                    {
                        if (!KeyPattern().IsMatch(f.Name) || f.Value.ValueKind != JsonValueKind.Object) return (null, "A filter is not valid.");
                        var (spec, problem) = ParseFilter(f.Value);
                        if (problem is not null) return (null, problem);
                        filters[f.Name] = spec!;
                    }
                    if (filters.Count > MaxColumns) return (null, "Too many filters.");
                    break;
                case "rows":
                    if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetInt32(out var n) || !RowChoices.Contains(n)) return (null, "rows must be " + string.Join(" or ", RowChoices) + ".");
                    rows = n;
                    break;
                default:
                    return (null, $"Unknown view field '{p.Name}'.");
            }
        }
        return (new TableViewSpec(columns, sorts, filters, rows), null);
    }

    private static (ColumnFilterSpec? Spec, string? Problem) ParseFilter(JsonElement f)
    {
        List<string>? values = null;
        double? min = null, max = null;
        string? from = null, to = null;
        foreach (var p in f.EnumerateObject())
        {
            switch (p.Name)
            {
                case "values":
                    if (p.Value.ValueKind != JsonValueKind.Array || p.Value.GetArrayLength() > MaxValues) return (null, "A pick-list filter holds a short list of values.");
                    values = [];
                    foreach (var v in p.Value.EnumerateArray())
                    {
                        if (v.ValueKind != JsonValueKind.String || v.GetString()!.Length > MaxValueLength) return (null, "A filter value is not valid.");
                        values.Add(v.GetString()!);
                    }
                    break;
                case "min" or "max":
                    if (p.Value.ValueKind != JsonValueKind.Number || !p.Value.TryGetDouble(out var d) || !double.IsFinite(d)) return (null, "A range limit must be a number.");
                    if (p.Name == "min") min = d; else max = d;
                    break;
                case "from" or "to":
                    if (p.Value.ValueKind != JsonValueKind.String || !DatePattern().IsMatch(p.Value.GetString()!)) return (null, "A date limit must be yyyy-mm-dd.");
                    if (p.Name == "from") from = p.Value.GetString(); else to = p.Value.GetString();
                    break;
                default:
                    return (null, $"Unknown filter field '{p.Name}'.");
            }
        }
        return (new ColumnFilterSpec(values, min, max, from, to), null);
    }

    private static string Kind(TableColumn c) => c.DataType == "LINK" ? "none" : c.DataType == "DATE" ? "dates" : NumericTypes.Contains(c.DataType) ? "range" : "values";

    /// <summary>The first problem when the view names a column the table lacks or a filter that does not suit the column, else null.</summary>
    public static string? Validate(TableViewSpec view, IReadOnlyList<TableColumn> columns)
    {
        var byKey = columns.ToDictionary(c => c.Key, StringComparer.Ordinal);
        if (view.Columns is not null && view.Columns.Any(k => !byKey.ContainsKey(k))) return "The view names a column this table does not have.";
        if (view.Sorts.Any(s => !byKey.ContainsKey(s.Key))) return "The view sorts on a column this table does not have.";
        foreach (var (key, f) in view.Filters)
        {
            if (!byKey.TryGetValue(key, out var c)) return "The view filters a column this table does not have.";
            var kind = Kind(c);
            var ok = kind switch
            {
                "values" => f.Values is not null && f.Min is null && f.Max is null && f.From is null && f.To is null,
                "range" => f.Values is null && f.From is null && f.To is null,
                "dates" => f.Values is null && f.Min is null && f.Max is null,
                _ => false,
            };
            if (!ok) return $"The filter on {c.Label} does not suit that column.";
        }
        return null;
    }

    /// <summary>The table as the view leaves it: filtered, sorted, cut to the rows shown, and narrowed to the chosen columns in the chosen order. <c>Notes</c> say what was done, for the file's comment lines.</summary>
    public static (IReadOnlyList<TableColumn> Columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows, IReadOnlyList<string> Notes) Apply(TableViewSpec view, IReadOnlyList<TableColumn> columns,
        IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        var byKey = columns.ToDictionary(c => c.Key, StringComparer.Ordinal);
        var notes = new List<string>();

        IEnumerable<IReadOnlyDictionary<string, object?>> kept = rows;
        foreach (var (key, f) in view.Filters.Where(kv => IsActive(kv.Value)))
        {
            var col = byKey[key];
            kept = kept.Where(r => Passes(col, f, r.GetValueOrDefault(key)));
            notes.Add($"{col.Label} {Describe(f)}");
        }
        var list = kept.ToList();

        for (var i = view.Sorts.Count - 1; i >= 0; i--) list = SortStable(list, byKey[view.Sorts[i].Key], view.Sorts[i].Descending);
        if (view.Sorts.Count > 0) notes.Add("sorted by " + string.Join(", then ", view.Sorts.Select(s => $"{byKey[s.Key].Label} {(s.Descending ? "descending" : "ascending")}")));

        var matching = list.Count;
        if (view.Rows is { } limit && list.Count > limit)
        {
            list = list.Take(limit).ToList();
            notes.Add($"first {limit} of {matching} matching rows");
        }

        var shown = view.Columns is null ? columns : view.Columns.Select(k => byKey[k]).ToList();
        if (view.Columns is not null) notes.Add("columns chosen by the exporter");
        return (shown, list, notes);
    }

    private static bool IsActive(ColumnFilterSpec f) => f.Values is { Count: > 0 } || f.Min is not null || f.Max is not null || !string.IsNullOrEmpty(f.From) || !string.IsNullOrEmpty(f.To);

    private static string Describe(ColumnFilterSpec f) =>
        f.Values is { Count: > 0 } ? "is " + string.Join(" or ", f.Values)
        : f.Min is not null || f.Max is not null ? (f.Min is not null && f.Max is not null ? $"from {Inv(f.Min.Value)} to {Inv(f.Max.Value)}" : f.Min is not null ? $"from {Inv(f.Min.Value)}" : $"up to {Inv(f.Max!.Value)}")
        : f.From is not null && f.To is not null ? $"from {f.From} to {f.To}" : f.From is not null ? $"from {f.From}" : $"up to {f.To}";

    private static string Inv(double d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    private static bool Passes(TableColumn col, ColumnFilterSpec f, object? v)
    {
        if (v is null || v is string { Length: 0 }) return false;
        switch (Kind(col))
        {
            case "values":
                return f.Values is { Count: > 0 } && f.Values.Contains(Convert.ToString(v, CultureInfo.InvariantCulture) ?? "");
            case "range":
                return Num(v) is { } n && (f.Min is null || n >= f.Min) && (f.Max is null || n <= f.Max);
            case "dates":
                return Day(v) is { } d && (string.IsNullOrEmpty(f.From) || string.CompareOrdinal(d, f.From) >= 0) && (string.IsNullOrEmpty(f.To) || string.CompareOrdinal(d, f.To) <= 0);
            default:
                return true;
        }
    }

    internal static double? Num(object? v) => v switch
    {
        null or string or bool => null,
        double d => double.IsFinite(d) ? d : null,
        float f => float.IsFinite(f) ? f : null,
        decimal m => (double)m,
        int or long or short or byte => Convert.ToDouble(v, CultureInfo.InvariantCulture),
        JsonElement { ValueKind: JsonValueKind.Number } je => je.GetDouble(),
        _ => null,
    };

    internal static string? Day(object? v)
    {
        var s = v switch
        {
            DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime t => t.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            string text => text.Length >= 10 ? text[..10] : text,
            JsonElement { ValueKind: JsonValueKind.String } je => je.GetString()?[..Math.Min(10, je.GetString()!.Length)],
            _ => null,
        };
        return s is not null && DatePattern().IsMatch(s) ? s : null;
    }

    private static List<IReadOnlyDictionary<string, object?>> SortStable(List<IReadOnlyDictionary<string, object?>> rows, TableColumn col, bool descending)
    {
        var numeric = NumericTypes.Contains(col.DataType);
        var dated = col.DataType == "DATE";
        IComparable? Key(IReadOnlyDictionary<string, object?> r)
        {
            var v = r.GetValueOrDefault(col.Key);
            if (v is null || v is string { Length: 0 }) return null;
            if (numeric) return Num(v);
            if (dated) return Day(v);
            return (Convert.ToString(v, CultureInfo.InvariantCulture) ?? "").ToLowerInvariant();
        }
        var sign = descending ? -1 : 1;
        return rows.Select((r, i) => (r, i, k: Key(r)))
            .OrderBy(x => x, Comparer<(IReadOnlyDictionary<string, object?> r, int i, IComparable? k)>.Create((a, b) =>
            {
                if (a.k is null || b.k is null) return a.k is null && b.k is null ? a.i.CompareTo(b.i) : a.k is null ? 1 : -1;
                var c = a.k is string sa && b.k is string sb ? string.CompareOrdinal(sa, sb) : a.k.CompareTo(b.k);
                return c != 0 ? c * sign : a.i.CompareTo(b.i);
            }))
            .Select(x => x.r).ToList();
    }
}
