using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>One sort the person has set on a table: the column's key and shown label, and the direction ("asc" or "desc").</summary>
public sealed record WinstonTableSort(string Key, string Label, string Dir);

/// <summary>One filter that is on: a pick-list (VALUES), a number range (RANGE) or a date range (DATES). Display words and numbers only.</summary>
public sealed record WinstonTableFilter(string Key, string Label, string Kind, IReadOnlyList<string> Values, decimal? Min, decimal? Max, string? From, string? To);

/// <summary>The table the person is looking at and how it is arranged: which rows are shown, never the rows themselves.</summary>
public sealed record WinstonTableState(string WidgetKey, IReadOnlyList<WinstonTableSort> Sorts, IReadOnlyList<WinstonTableFilter> Filters, int? Shown, int? Of);

/// <summary>
/// Table state (docs/winston-context-plan.md, W3): the widget key, sort and filters of the table in view, sent with a question so Winston can say which rows the person is looking at
/// ("your view of Receivables aging, sorted by balance, showing 4 of 12 rows"). Display state only: it carries no figure and no id, is never used as a query, and the tools still read
/// the whole table. A table the server does not know is ignored; a request that is malformed or far too large is refused (422).
/// </summary>
public static class WinstonTableRules
{
    /// <summary>Starting values, untuned: they match the client's limits (MAX_SORTS, VALUES_MAX, NAME_MAX).</summary>
    public const int MaxSorts = 3;
    public const int MaxFilters = 8;
    public const int MaxValues = 30;
    public const int MaxTextChars = 80;
    public const int MaxLabelChars = 60;

    private static bool KeyOk(string? k) => k is { Length: > 0 and <= 40 } && char.IsAsciiLetter(k[0]) && k.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.' or '-');

    private static string Clean(string? s, int max)
    {
        var t = s is null ? "" : new string(s.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return t.Length > max ? t[..max] : t;
    }

    private static bool DateOk(string? d) => d is null || DateOnly.TryParseExact(d, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _);

    /// <summary>
    /// The state the server will use, or a plain message for a 422. Nothing sent, or a table the widget library does not offer, is no state. A sort or filter that names no usable column key
    /// is dropped; more than the starting limits is refused.
    /// </summary>
    public static (WinstonTableState? State, string? Problem) Check(string? widgetKey, IReadOnlyList<(string? Key, string? Label, string? Dir)>? sorts,
        IReadOnlyList<(string? Key, string? Label, string? Kind, IReadOnlyList<string>? Values, decimal? Min, decimal? Max, string? From, string? To)>? filters, int? shown, int? of)
    {
        var key = widgetKey?.Trim();
        if (string.IsNullOrEmpty(key)) return (null, null);
        if (key.Length > AiChartRules.MaxKeyChars || !key.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')) return (null, "The table reference is not valid.");
        if ((sorts?.Count ?? 0) > MaxSorts) return (null, "Too many table sorts.");
        if ((filters?.Count ?? 0) > MaxFilters) return (null, "Too many table filters.");
        if (shown is < 0 || of is < 0 || (shown is { } s && of is { } o && s > o)) return (null, "The table row counts are not valid.");
        if (!AiTableWidgets.IsKnown(key)) return (null, null);

        List<WinstonTableSort> keptSorts = [];
        foreach (var (k, label, dir) in sorts ?? [])
        {
            var d = dir?.Trim().ToLowerInvariant();
            if (!KeyOk(k) || d is not ("asc" or "desc")) continue;
            keptSorts.Add(new WinstonTableSort(k!, Clean(label, MaxLabelChars) is { Length: > 0 } l ? l : k!, d));
        }

        List<WinstonTableFilter> keptFilters = [];
        foreach (var (k, label, kind, values, min, max, from, to) in filters ?? [])
        {
            var kd = kind?.Trim().ToUpperInvariant();
            if (!KeyOk(k) || kd is not ("VALUES" or "RANGE" or "DATES")) continue;
            if ((values?.Count ?? 0) > MaxValues) return (null, "Too many values in a table filter.");
            if (!DateOk(from) || !DateOk(to)) return (null, "A table filter date is not valid.");
            var vs = kd == "VALUES" ? (values ?? []).Select(v => Clean(v, MaxTextChars)).Where(v => v.Length > 0).ToList() : [];
            var f = new WinstonTableFilter(k!, Clean(label, MaxLabelChars) is { Length: > 0 } l ? l : k!, kd, vs, kd == "RANGE" ? min : null, kd == "RANGE" ? max : null, kd == "DATES" ? from : null, kd == "DATES" ? to : null);
            if (kd == "VALUES" ? vs.Count > 0 : kd == "RANGE" ? min is not null || max is not null : from is not null || to is not null) keptFilters.Add(f);
        }
        return (new WinstonTableState(key, keptSorts, keptFilters, shown, of), null);
    }

    /// <summary>The table's own title when Winston knows it by page, else its key: product text, never from the request.</summary>
    private static string Name(string key) => key.Replace('-', ' ');

    /// <summary>One sentence for the person and the model, or null when the table is at its defaults (nothing sorted or filtered and every row shown).</summary>
    public static string? Describe(WinstonTableState? t)
    {
        if (t is null) return null;
        List<string> parts = [];
        if (t.Sorts.Count > 0) parts.Add("sorted by " + string.Join(", then ", t.Sorts.Select(s => $"{s.Label} {(s.Dir == "asc" ? "ascending" : "descending")}")));
        foreach (var f in t.Filters)
            parts.Add(f.Kind switch
            {
                "VALUES" => $"{f.Label} is {string.Join(" or ", f.Values.Select(v => $"\"{v}\""))}",
                "RANGE" => $"{f.Label} {(f.Min is { } a && f.Max is { } b ? $"from {a.ToString("0.##", CultureInfo.InvariantCulture)} to {b.ToString("0.##", CultureInfo.InvariantCulture)}" : f.Min is { } lo ? $"at least {lo.ToString("0.##", CultureInfo.InvariantCulture)}" : $"at most {f.Max!.Value.ToString("0.##", CultureInfo.InvariantCulture)}")}",
                _ => $"{f.Label} {(f.From is not null && f.To is not null ? $"from {f.From} to {f.To}" : f.From is not null ? $"from {f.From}" : $"to {f.To}")}",
            });
        if (t.Shown is { } n && t.Of is { } m && n < m) parts.Add($"showing {n} of {m} rows");
        return parts.Count == 0 ? null : $"{Name(t.WidgetKey)} table: {string.Join("; ", parts)}";
    }
}
