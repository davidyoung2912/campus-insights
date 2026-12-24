using System.Globalization;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>Limits on a summary of a result. UNTUNED starting values.</summary>
public static class SummaryLimits
{
    /// <summary>Figures the fixed sentences speak about.</summary>
    public const int Measures = 3;
    /// <summary>First-field rows listed as facts.</summary>
    public const int Rows = 15;
    public const int MaxChars = 900;
}

/// <summary>
/// A result said in words (docs/datascope-pivot-gaps-plan.md, P5). The facts are lines of text built from the shaped result; the fixed sentences and any
/// wording from Winston rest on those lines alone. <see cref="Accepts"/> refuses wording with a number the facts do not hold, or that claims a cause or
/// promises an outcome. It cannot tell a right number set beside the wrong name, so the screen says to check the table. Pure.
/// </summary>
public static partial class ResultSummary
{
    private static readonly CultureInfo Us = CultureInfo.GetCultureInfo("en-US");

    public static string Value(decimal? value, string unit, string? currency)
    {
        if (value is not { } v) return "not available";
        return unit switch
        {
            DataScopeRegistry.Percent => (v * 100).ToString("#,##0.0", Us) + "%",
            DataScopeRegistry.Currency => (v < 0 ? "-" : "") + (currency is null or "USD" ? "$" : currency + " ") + Math.Abs(v).ToString("#,##0", Us),
            DataScopeRegistry.Days => v.ToString("#,##0.0", Us) + (Math.Abs(v) == 1 ? " day" : " days"),
            DataScopeRegistry.Hours => v.ToString("#,##0.0", Us) + " hours",
            DataScopeRegistry.Score => v.ToString("#,##0.0", Us),
            _ => v.ToString("#,##0.##", Us),
        };
    }

    private static string Changed(Cell cell, string unit, string? currency)
    {
        if (cell.Change is not { } change) return "";
        var way = change > 0 ? "up" : change < 0 ? "down" : null;
        if (way is null) return ", unchanged";
        var size = unit == DataScopeRegistry.Percent ? (Math.Abs(change) * 100).ToString("#,##0.0", Us) + " points" : Value(Math.Abs(change), unit, currency);
        return $", {way} {size}";
    }

    private static string Against(string? compare) => compare switch
    {
        DataScopeLens.Budget => "budget",
        DataScopeLens.Forecast => "forecast",
        DataScopeLens.PriorYear => "the year before",
        DataScopeLens.PriorPeriod => "the period before",
        _ => "",
    };

    private static string Figure(Cell cell, MeasureDef m, ValidSpec spec, string? currency) =>
        Value(cell.Value, m.Unit, currency) + (spec.Compare is null || cell.Compare is null ? "" : $" against {Value(cell.Compare, m.Unit, currency)} for {Against(spec.Compare)}{Changed(cell, m.Unit, currency)}");

    private static List<ResultRow> Members(ShapedResult result) => result.Rows.Where(r => r.Depth == 1 && !r.IsOther).ToList();

    private static List<MeasureDef> Measured(ValidSpec spec) => spec.Measures.Select(m => Lenses.Describe(spec.Lens, m)).ToList();

    /// <summary>The fixed sentences: each figure overall, the highest and lowest of the first field, and its largest change.</summary>
    public static IReadOnlyList<string> Sentences(ValidSpec spec, ShapedResult result)
    {
        var measures = Measured(spec);
        var sentences = new List<string>();
        for (var i = 0; i < Math.Min(measures.Count, SummaryLimits.Measures); i++)
            sentences.Add($"{measures[i].Label} overall: {Figure(result.GrandTotal[i], measures[i], spec, result.CurrencyCode)}.");

        var first = measures[0];
        var members = Members(result).Where(r => r.Total[0].Value is not null).ToList();
        if (spec.Rows.Count > 0 && members.Count > 1 && spec.Lens != DataScopeLens.Rank)
        {
            var high = members.MaxBy(r => r.Total[0].Value)!;
            var low = members.MinBy(r => r.Total[0].Value)!;
            if (high.Total[0].Value != low.Total[0].Value)
            {
                var shown = result.RowsTruncated ? " of those shown" : "";
                sentences.Add($"By {spec.Rows[0].Label.ToLowerInvariant()}, the highest {first.Label.ToLowerInvariant()}{shown} is {high.Path[0].Label} at {Value(high.Total[0].Value, first.Unit, result.CurrencyCode)} and the lowest is {low.Path[0].Label} at {Value(low.Total[0].Value, first.Unit, result.CurrencyCode)}.");
            }
            var moved = members.Where(r => r.Total[0].Change is not null and not 0).OrderByDescending(r => Math.Abs(r.Total[0].Change!.Value)).FirstOrDefault();
            if (spec.Compare is not null && moved is not null)
                sentences.Add($"The largest difference from {Against(spec.Compare)} is {moved.Path[0].Label}: {Figure(moved.Total[0], first, spec, result.CurrencyCode)}.");
        }
        if (result.RowsLeftOut > 0) sentences.Add($"{result.RowsLeftOut.ToString(Us)} rows left out by a figure filter are counted in the totals.");
        if (result.Rows.Any(r => r.Total.Any(c => c.Reason == Suppression.SmallGroup))) sentences.Add("Some small groups are hidden.");
        return sentences;
    }

    /// <summary>Everything Winston is given: the period, filters, freshness, the totals, the first rows and the fixed sentences.</summary>
    public static IReadOnlyList<string> Facts(ValidSpec spec, ShapedResult result, IReadOnlyList<string> filters, string freshness)
    {
        var measures = Measured(spec);
        var facts = new List<string>
        {
            $"Dataset: {spec.Dataset.Label}.",
            $"Period: {Date(spec.From)} to {Date(spec.To)}, as of {Date(spec.AsOfDate)}.",
            "Filters: " + (filters.Count == 0 ? "none" : string.Join("; ", filters)) + ".",
            "Freshness: " + freshness,
        };
        for (var i = 0; i < measures.Count; i++)
            facts.Add($"Total {measures[i].Label}: {Figure(result.GrandTotal[i], measures[i], spec, result.CurrencyCode)}.");
        if (spec.Rows.Count > 0)
            foreach (var row in Members(result).Take(SummaryLimits.Rows))
                facts.Add($"{spec.Rows[0].Label} {row.Path[0].Label}: " + string.Join("; ", measures.Select((m, i) => $"{m.Label} {Figure(row.Total[i], m, spec, result.CurrencyCode)}")) + ".");
        facts.AddRange(Sentences(spec, result));
        return facts;
    }

    private static string Date(DateOnly date) => date.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);

    [GeneratedRegex(@"\d+(?:,\d{3})*(?:\.\d+)?")]
    private static partial Regex Numbers();

    [GeneratedRegex(@"\b(because|due to|caus\w*|driven by|as a result|thanks to|leads? to|led to|will|should improve|guarantee\w*|AI|language model)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Claims();

    private static IEnumerable<decimal> NumbersIn(string text) => Numbers().Matches(text).Select(m => decimal.Parse(m.Value.Replace(",", ""), CultureInfo.InvariantCulture));

    /// <summary>The wording as sentences to show, or null where it may not be shown.</summary>
    public static IReadOnlyList<string>? Accepts(string? text, IReadOnlyList<string> facts)
    {
        var said = text?.Trim();
        if (string.IsNullOrEmpty(said) || said.Length > SummaryLimits.MaxChars || Claims().IsMatch(said)) return null;
        var held = facts.SelectMany(NumbersIn).ToHashSet();
        if (NumbersIn(said).Any(n => !held.Contains(n))) return null;
        return said.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
