using System.Globalization;
using CampusInsights.Api.Services.Ai;

namespace CampusInsights.Api.Metrics;

/// <summary>One property's share of a change in leased occupancy, in percentage points of the whole scope (0.012 is 1.2 points).</summary>
public sealed record OccupancyContributor(Guid PropertyId, string PropertyCode, string PropertyName, decimal PointChange);

public sealed record OccupancyVariance(decimal FromRate, decimal ToRate, decimal Change, IReadOnlyList<OccupancyContributor> Contributors, decimal Unexplained);

/// <summary>
/// Ranked contributors to the movement in leased occupancy between two dates (AI-007). Pure. The scope rate is leased over rentable, so its change splits exactly:
/// each property contributes (its leased beds / scope rentable now) less (its leased beds / scope rentable then), and the contributions add up to the change.
/// A property with no figure on one date contributes from the other date only. No answer when either date has no scope rate.
/// </summary>
public static class OccupancyVarianceRanker
{
    public static OccupancyVariance? Rank(OccupancyResult from, OccupancyResult to, int limit)
    {
        var f = from.Metrics.LeasedOccupancy;
        var t = to.Metrics.LeasedOccupancy;
        if (f.Value is not { } fromRate || t.Value is not { } toRate || f.Denominator is not { } r0 || t.Denominator is not { } r1 || r0 == 0 || r1 == 0) return null;

        var then = from.Properties.ToDictionary(p => p.PropertyId, p => p.Metrics.LeasedOccupancy.Numerator ?? 0m);
        var now = to.Properties.ToDictionary(p => p.PropertyId, p => p.Metrics.LeasedOccupancy.Numerator ?? 0m);
        var names = to.Properties.Concat(from.Properties).GroupBy(p => p.PropertyId).ToDictionary(g => g.Key, g => g.First());

        var all = names.Keys.Select(id =>
        {
            var n1 = now.GetValueOrDefault(id);
            var n0 = then.GetValueOrDefault(id);
            var p = names[id];
            return new OccupancyContributor(id, p.PropertyCode, p.PropertyName, n1 / r1 - n0 / r0);
        }).ToList();

        var change = toRate - fromRate;
        var ranked = all.OrderByDescending(c => Math.Abs(c.PointChange)).ThenBy(c => c.PropertyCode, StringComparer.Ordinal).Take(limit).ToList();
        return new OccupancyVariance(fromRate, toRate, change, ranked, change - all.Sum(c => c.PointChange));
    }
}

/// <summary>The three kinds of statement an answer may contain (AI-004). Anything the model does not label is treated as INTERPRETATION, the cautious reading.</summary>
public static class AiAnswerKinds
{
    public const string Fact = "FACT_SUMMARY";
    public const string Interpretation = "INTERPRETATION";
    public const string Suggestion = "SUGGESTED_ACTION";
}

public sealed record AiSegment(string Kind, string Text);

/// <summary>The only step kinds Winston can hand back. Each is a button the person confirms; none writes anything by itself.</summary>
public static class AiStepKinds
{
    public const string OpenView = "OPEN_VIEW";
    public const string CreateAction = "CREATE_ACTION";
    public const string OpenException = "OPEN_EXCEPTION";
    public static readonly IReadOnlyList<string> All = [OpenView, CreateAction, OpenException];
}

/// <summary>A suggestion with a fixed kind. <c>Route</c> comes from the tool that ran (public ids only), never from model text; <c>Title</c> is text, capped.</summary>
public sealed record AiNextStep(string Kind, string Title, string Reason, string? Route);

/// <summary>
/// Next steps for an answer, chosen by fixed rules over what the tools actually returned and what the answer labelled as a suggestion (W4). The model supplies no kind and no route,
/// so it cannot point the person anywhere the tools did not. At most <see cref="Max"/> steps, views first, then one drafted action.
/// </summary>
public static class AiNextSteps
{
    public const int Max = 3;
    public const int MaxTitleChars = 200;

    private static bool InApp(string? route) => route is { Length: > 0 } && route[0] == '/' && !route.StartsWith("//", StringComparison.Ordinal) && route.All(c => char.IsAsciiLetterOrDigit(c) || c is '/' or '-' or '_');

    public static IReadOnlyList<AiNextStep> Build(IReadOnlyList<AiSegment> segments, IReadOnlyList<AiSource> sources)
    {
        var steps = new List<AiNextStep>();
        foreach (var s in sources)
        {
            if (steps.Count >= Max - 1) break;
            if (s.SourceType == "EXCEPTION" && s.ResourceId is { } id)
                steps.Add(new AiNextStep(AiStepKinds.OpenException, "Open the top exception", s.Label, $"/work/exceptions/{id}"));
            else if (InApp(s.Route) && !steps.Any(t => t.Route == s.Route))
                steps.Add(new AiNextStep(AiStepKinds.OpenView, $"Open {s.Label}", s.PeriodLabel, s.Route));
        }
        var suggestion = segments.FirstOrDefault(x => x.Kind == AiAnswerKinds.Suggestion);
        if (suggestion is not null && steps.Count < Max)
        {
            var text = new string(suggestion.Text.Where(c => !char.IsControl(c)).ToArray()).Trim();
            if (text.Length > 0) steps.Add(new AiNextStep(AiStepKinds.CreateAction, text.Length > MaxTitleChars ? text[..MaxTitleChars] : text, "A draft for you to review and save. Nothing is created until you save it.", null));
        }
        return steps;
    }
}

public static class AiAnswerParser
{
    private static readonly (string Prefix, string Kind)[] Labels =
    [
        ("FACT:", AiAnswerKinds.Fact),
        ("INTERPRETATION:", AiAnswerKinds.Interpretation),
        ("SUGGESTION:", AiAnswerKinds.Suggestion),
    ];

    /// <summary>One segment per non-empty line. A line starting with a label takes it (any case); a line with none is an INTERPRETATION.</summary>
    public static IReadOnlyList<AiSegment> Parse(string? text)
    {
        var result = new List<AiSegment>();
        foreach (var raw in (text ?? "").Split('\n'))
        {
            var line = raw.Trim().TrimStart('-', '*', ' ');
            if (line.Length == 0) continue;
            var kind = AiAnswerKinds.Interpretation;
            foreach (var (prefix, k) in Labels)
                if (line.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) { kind = k; line = line[prefix.Length..].Trim(); break; }
            if (line.Length > 0) result.Add(new AiSegment(kind, line));
        }
        return result;
    }

    /// <summary>The most cautious kind present: a suggestion outranks an interpretation, which outranks a plain fact summary.</summary>
    public static string Overall(IReadOnlyList<AiSegment> segments) =>
        segments.Any(s => s.Kind == AiAnswerKinds.Suggestion) ? AiAnswerKinds.Suggestion
        : segments.Any(s => s.Kind == AiAnswerKinds.Interpretation) ? AiAnswerKinds.Interpretation
        : AiAnswerKinds.Fact;
}

/// <summary>Number formats used in sentences the server writes itself, fixed so tests and the offline assistant read the same.</summary>
public static class AiFormat
{
    public static string Percent(decimal ratio) => (ratio * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
    public static string Points(decimal ratio) => (ratio * 100m).ToString("+0.0;-0.0;0.0", CultureInfo.InvariantCulture) + " points";
    public static string Count(decimal n) => n.ToString("#,##0", CultureInfo.InvariantCulture);
}
