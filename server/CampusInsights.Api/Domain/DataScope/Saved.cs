using System.Globalization;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain.DataScope;

public static class SavedKinds
{
    public const string Analysis = "ANALYSIS";
    public const string Story = "STORY";
}

/// <summary>Personal is the owner's alone. Team opens for the holders of one role and is listed for them. Shared opens for anyone with DataScope who has the link. A starter is also listed for everyone.</summary>
public static class SavedVisibility
{
    public const string Personal = "PERSONAL";
    public const string Team = "TEAM";
    public const string Shared = "SHARED";
    public const string Starter = "STARTER";
    public static readonly IReadOnlySet<string> All = new HashSet<string>([Personal, Team, Shared, Starter], StringComparer.Ordinal);
}

/// <summary>Starting values, untuned.</summary>
public static class SavedLimits
{
    public const int MaxSaved = 50;
    public const int MaxSteps = 12;
    public const int MaxName = 120;
    public const int MaxAddress = 2000;
    public const int MaxCaption = 200;
    public const int MaxDescription = 500;
    public const int MaxIntendedUse = 300;
    public const int MaxNotes = 2000;
    /// <summary>Earlier arrangements kept for each saved item; the oldest goes first.</summary>
    public const int MaxVersions = 20;
}

/// <summary>
/// A saved analysis is the screen's address: registry codes and member keys, never a figure (docs/datascope-plan.md 3.6). It is checked here so that nothing but
/// such an address is kept; opening it runs the ordinary queries under the reader's own access.
/// </summary>
public static partial class SavedRules
{
    /// <summary>The keys the screen writes, as <c>writeAnalysis</c> does. The as-of date is not kept: a saved analysis reads the demonstration's current date.</summary>
    private static readonly HashSet<string> Keys = new(["d", "m", "r", "c", "f", "b", "from", "to", "s", "cmp", "lens", "v", "x", "xm", "xf", "xb", "xp", "xa", "ws", "wr", "wo", "k"], StringComparer.Ordinal);

    // A member key is an id, a code or a period. Anything that could be markup or a control character is refused; the value only ever goes back to the screen.
    [GeneratedRegex(@"^[^<>\p{C}]*$")] private static partial Regex Value();

    /// <summary>The dataset and figures an address names, or null where it is not an address of an analysis.</summary>
    public static (DatasetDef Dataset, IReadOnlyList<MeasureDef> Measures)? Read(string? address)
    {
        if (Pairs(address) is not { } pairs) return null;
        var code = pairs.FirstOrDefault(p => p.Key == "d").Value;
        var dataset = DataScopeRegistry.Datasets.FirstOrDefault(d => d.Code == code);
        if (dataset is null) return null;
        var measures = new List<MeasureDef>();
        foreach (var m in (pairs.FirstOrDefault(p => p.Key == "m").Value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            if (dataset.Measure(m) is not { } found) return null;
            measures.Add(found);
        }
        return measures.Count == 0 ? null : (dataset, measures);
    }

    /// <summary>
    /// The pivot an address asks for, read as the screen reads it (`readAnalysis`), for a file made without the screen. Null where the address is not one, or
    /// shows a method, which has no file. The spec is still checked by the validator before anything is read.
    /// </summary>
    public static AnalysisSpec? ToSpec(string? address)
    {
        if (Read(address) is null) return null;
        var pairs = Pairs(address)!;
        if (pairs.Any(p => p.Key == "x")) return null;
        string? One(string key) => pairs.FirstOrDefault(p => p.Key == key).Value;
        string[] List(string key) => (One(key) ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);
        DateOnly? Date(string key) => DateOnly.TryParseExact(One(key), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        decimal? Number(string text) => decimal.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) ? n : null;

        var filters = new List<SpecFilter>();
        foreach (var (_, raw) in pairs.Where(p => p.Key == "f"))
        {
            var parts = raw.Split('~');
            // A leading ! is a filter that leaves its members out.
            var exclude = parts[0].StartsWith('!');
            if (parts.Length > 1) filters.Add(new(exclude ? parts[0][1..] : parts[0], parts[1..], exclude));
        }
        var keep = pairs.Where(p => p.Key == "k").Select(p => p.Value.Split('~'))
            .Select(k => new SpecKeep(k[0], k.Length > 1 ? Number(k[1]) : null, k.Length > 2 ? Number(k[2]) : null)).ToArray();
        var (from, to, basis) = (Date("from"), Date("to"), One("b"));
        var sort = One("s")?.Split(':');
        return new(One("d"), null, List("r"), List("c"), List("m"), [.. filters], from is null && to is null && basis is null ? null : new(from, to, basis),
            sort is { Length: 2 } ? new(sort[0], sort[1]) : null, null, null, One("cmp"), One("lens"), keep);
    }

    private static List<(string Key, string Value)>? Pairs(string? address)
    {
        if (string.IsNullOrEmpty(address) || address.Length > SavedLimits.MaxAddress) return null;
        var pairs = new List<(string Key, string Value)>();
        foreach (var part in address.Split('&'))
        {
            var mark = part.IndexOf('=');
            if (mark <= 0) return null;
            var key = part[..mark];
            // URLSearchParams writes a space as +, and escapes the separators inside a value.
            var value = Uri.UnescapeDataString(part[(mark + 1)..].Replace('+', ' '));
            if (!Keys.Contains(key) || !Value().IsMatch(value)) return null;
            pairs.Add((key, value));
        }
        return pairs;
    }
}
