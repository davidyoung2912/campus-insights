using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>One column the table offers, as the screen sends it: its key, its label and its type. Used only to check and describe the request; nothing here is data.</summary>
public sealed record TableViewColumn(string? Key, string? Label, string? DataType);

public sealed record TableViewSort(string? Key, string? Dir);

/// <summary>One column filter. <c>Kind</c> is VALUES, RANGE or DATES and must be the kind that suits the column's type.</summary>
public sealed record TableViewFilter(string? Key, string? Kind, IReadOnlyList<string>? Values = null, decimal? Min = null, decimal? Max = null, string? From = null, string? To = null);

/// <summary>
/// How Winston proposes to arrange a table on screen (table experience plan, P8): a sort, filters, rows shown, columns hidden or shown, and optionally a name to keep it under.
/// <c>Rows</c> is 10, 25 or 0 for all rows. Display state only: it names the table's own column keys and carries no figure.
/// </summary>
public sealed record TableViewParams(IReadOnlyList<TableViewColumn>? Columns = null, IReadOnlyList<TableViewSort>? Sorts = null, IReadOnlyList<TableViewFilter>? Filters = null,
    int? Rows = null, IReadOnlyList<string>? Hidden = null, IReadOnlyList<string>? Shown = null, bool? ClearFilters = null, string? Name = null);

/// <summary>
/// The rules for a table-view proposal. Pure: it checks every key against the columns the screen sent, every filter against the kind that column allows, and says in words what applying it
/// would do. The client applies the arrangement itself (it is display state), and reads it back through its own sanitiser, so a stored view can never name a column the table lacks.
/// </summary>
public static class TableViewProposalRules
{
    // Starting values, untuned: they match the client's limits (MAX_SORTS, VALUES_MAX, ROW_CHOICES, NAME_MAX).
    public const int MaxColumns = 60;
    public const int MaxSorts = 3;
    public const int MaxValues = 30;
    public const int MaxValueChars = 80;
    public const int MaxNameChars = 30;
    public const int MaxLabelChars = 60;
    public static readonly IReadOnlySet<int> RowChoices = new HashSet<int> { 0, 10, 25 };

    private static readonly string[] Plain = ["NUMBER", "COUNT", "BEDS", "DAYS", "HOURS", "SCORE", "CURRENCY", "PERCENT", "RATIO"];

    private static bool KeyOk(string? k) => k is { Length: > 0 and <= 40 } && char.IsAsciiLetter(k[0]) && k.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.' or '-');

    private static string Clean(string? s, int max)
    {
        var t = s is null ? "" : new string(s.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return t.Length > max ? t[..max] : t;
    }

    /// <summary>The kind of filter a column allows, or null for none (a link).</summary>
    public static string? FilterKind(string? dataType) => dataType switch
    {
        "LINK" => null,
        "DATE" => "DATES",
        { } t when Plain.Contains(t) => "RANGE",
        _ => "VALUES",
    };

    private static string DirWords(string? dataType, string dir) => dataType switch
    {
        "DATE" => dir == "asc" ? "earliest first" : "latest first",
        { } t when Plain.Contains(t) => dir == "asc" ? "lowest first" : "highest first",
        _ => dir == "asc" ? "A to Z" : "Z to A",
    };

    private static bool Day(string? s, out DateOnly d) { d = default; return s is { Length: 10 } && DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d); }

    private static string Num(decimal d) => d.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>What applying the arrangement would do, in words, or the first problem as a plain message.</summary>
    public static (IReadOnlyList<string> Lines, string? Problem) Describe(TableViewParams? v)
    {
        var none = (IReadOnlyList<string>)[];
        if (v?.Columns is not { Count: > 0 } cols) return (none, "Choose a table.");
        if (cols.Count > MaxColumns) return (none, "That table has too many columns to set up.");
        var byKey = new Dictionary<string, (string Label, string Type)>(StringComparer.Ordinal);
        foreach (var c in cols)
        {
            if (!KeyOk(c.Key) || c.DataType is not { Length: > 0 and <= 20 } type || !type.All(ch => char.IsAsciiLetterUpper(ch) || ch == '_') || byKey.ContainsKey(c.Key!))
                return (none, "That table's columns are not valid.");
            var label = Clean(c.Label, MaxLabelChars);
            byKey[c.Key!] = (label.Length > 0 ? label : c.Key!, type);
        }
        string L(string key) => byKey[key].Label;

        var lines = new List<string>();
        if (v.ClearFilters == true) lines.Add("Clears the filters on this table.");

        if (v.Sorts is { Count: > 0 } sorts)
        {
            if (sorts.Count > MaxSorts) return (none, $"Sort by at most {MaxSorts} columns.");
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var parts = new List<string>();
            foreach (var s in sorts)
            {
                if (s.Key is null || !byKey.ContainsKey(s.Key)) return (none, "Sort by a column the table has.");
                if (s.Dir is not ("asc" or "desc")) return (none, "A sort goes ascending or descending.");
                if (!seen.Add(s.Key)) return (none, "Sort each column once.");
                parts.Add($"{L(s.Key)} ({DirWords(byKey[s.Key].Type, s.Dir)})");
            }
            lines.Add($"Sorts by {string.Join(", then ", parts)}.");
        }

        if (v.Filters is { Count: > 0 } filters)
        {
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var f in filters)
            {
                if (f.Key is null || !byKey.TryGetValue(f.Key, out var col)) return (none, "Filter a column the table has.");
                if (!seen.Add(f.Key)) return (none, "Filter each column once.");
                var kind = FilterKind(col.Type);
                if (kind is null || f.Kind != kind) return (none, $"{col.Label} cannot be filtered that way.");
                switch (kind)
                {
                    case "VALUES":
                        var values = (f.Values ?? []).Select(x => Clean(x, MaxValueChars)).Where(x => x.Length > 0).Distinct(StringComparer.Ordinal).ToList();
                        if (values.Count == 0 || values.Count > MaxValues) return (none, $"Choose 1 to {MaxValues} values for {col.Label}.");
                        lines.Add($"Keeps rows where {col.Label} is {string.Join(" or ", values)}.");
                        break;
                    case "RANGE":
                        if (f.Min is null && f.Max is null) return (none, $"Give {col.Label} a lowest or a highest value.");
                        if (f.Min is { } lo && f.Max is { } hi && lo > hi) return (none, $"The lowest {col.Label} is above the highest.");
                        lines.Add(f.Min is { } a && f.Max is { } b ? $"Keeps rows where {col.Label} is from {Num(a)} to {Num(b)}." : f.Min is { } only ? $"Keeps rows where {col.Label} is at least {Num(only)}." : $"Keeps rows where {col.Label} is at most {Num(f.Max!.Value)}.");
                        break;
                    default:
                        var hasFrom = Day(f.From, out var from);
                        var hasTo = Day(f.To, out var to);
                        if ((f.From is not null && !hasFrom) || (f.To is not null && !hasTo) || (!hasFrom && !hasTo)) return (none, $"Give {col.Label} dates as yyyy-mm-dd.");
                        if (hasFrom && hasTo && from > to) return (none, $"The first {col.Label} date is after the last.");
                        lines.Add(hasFrom && hasTo ? $"Keeps rows where {col.Label} is from {f.From} to {f.To}." : hasFrom ? $"Keeps rows where {col.Label} is on or after {f.From}." : $"Keeps rows where {col.Label} is on or before {f.To}.");
                        break;
                }
            }
        }

        if (v.Rows is { } rows)
        {
            if (!RowChoices.Contains(rows)) return (none, "Show 10 rows, 25 rows or all of them.");
            lines.Add(rows == 0 ? "Shows all rows." : $"Shows the first {rows} rows.");
        }

        var hidden = v.Hidden ?? [];
        var shown = v.Shown ?? [];
        if (hidden.Concat(shown).Any(k => k is null || !byKey.ContainsKey(k))) return (none, "Hide or show columns the table has.");
        if (hidden.Intersect(shown).Any()) return (none, "A column cannot be hidden and shown at once.");
        if (hidden.Count > 0)
        {
            if (hidden.Distinct().Count() >= byKey.Count) return (none, "Leave at least one column showing.");
            lines.Add($"Hides {string.Join(", ", hidden.Distinct().Select(L))}.");
        }
        if (shown.Count > 0) lines.Add($"Shows {string.Join(", ", shown.Distinct().Select(L))}.");

        if (v.Name is not null)
        {
            var name = Clean(v.Name, 1000);
            if (name.Length == 0) return (none, "Give the view a name.");
            if (name.Length > MaxNameChars) return (none, $"Use at most {MaxNameChars} characters for the name.");
            lines.Add($"Keeps the result as your named view “{name}” (for you only).");
        }

        return lines.Count == 0 ? (none, "Say how to arrange the table: a sort, a filter, the rows shown or the columns.") : (lines, null);
    }
}
