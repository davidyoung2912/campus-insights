namespace CampusInsights.Api.Domain;

/// <summary>What the screen is set to when a question is asked: the context bar's term type and comparison and the trend window. Codes and numbers only (docs/winston-context-plan.md, W1).</summary>
public sealed record WinstonView(string? TermType, string? Comparison, int? TrendMonths);

/// <summary>
/// Checks and words the view context. The values come from fixed lists, so the sentence is product text and never carries anything a person typed. The tools do not take a term or a
/// comparison, so this is told to the model and shown to the person as what the screen is set to, not as a filter on the figures Winston reads.
/// </summary>
public static class WinstonViewRules
{
    public static readonly IReadOnlyList<string> TermTypes = ["FALL", "SPRING", "SUMMER", "WINTER"];
    public static readonly IReadOnlyList<string> Comparisons = ["PRIOR_YEAR", "NONE"];
    public static readonly IReadOnlyList<int> TrendWindows = [12, 24];

    /// <summary>The view, or a plain message for a 422. Nothing sent means no view. An empty view (every field missing) is no view.</summary>
    public static (WinstonView? View, string? Problem) Check(string? termType, string? comparison, int? trendMonths)
    {
        var term = termType?.Trim().ToUpperInvariant();
        var compare = comparison?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(term)) term = null;
        if (string.IsNullOrEmpty(compare)) compare = null;
        if (term is not null && !TermTypes.Contains(term)) return (null, "That term type is not one Winston knows.");
        if (compare is not null && !Comparisons.Contains(compare)) return (null, "That comparison is not one Winston knows.");
        if (trendMonths is { } t && !TrendWindows.Contains(t)) return (null, "That trend window is not one Winston knows.");
        return term is null && compare is null && trendMonths is null ? (null, null) : (new WinstonView(term, compare, trendMonths), null);
    }

    private static string TermWord(string term) => char.ToUpperInvariant(term[0]) + term[1..].ToLowerInvariant();

    /// <summary>One sentence for the person and the model, or null when there is nothing to say.</summary>
    public static string? Describe(WinstonView? view)
    {
        if (view is null) return null;
        var parts = new List<string>();
        if (view.TermType is { } t) parts.Add($"{TermWord(t)} term");
        if (view.Comparison is { } c) parts.Add(c == "NONE" ? "no comparison" : "compared with the same point last year");
        if (view.TrendMonths is { } m) parts.Add($"trend charts show {m} months");
        return parts.Count == 0 ? null : string.Join(", ", parts);
    }
}
