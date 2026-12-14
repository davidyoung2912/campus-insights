using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>One step as worded: the playbook code it belongs to and the text to show. Titles, owners, due dates, labels and evidence are never part of it.</summary>
public sealed record WordedStep(string PlaybookCode, string StepText);

/// <summary>An order and wording for the steps code already chose. <c>Mode</c> is MODEL when a model proposed it and PLAYBOOK for the playbook's own order and text.</summary>
public sealed record WordingProposal(IReadOnlyList<WordedStep> Steps, string Mode);

/// <summary>
/// What Winston may do to a recommendation's steps (Phase 27 C5 follow-up): reorder them and reword their text, nothing else. Code selects the steps and sets every label; a proposal is checked here,
/// and one that adds, drops or merges a step, adds a figure, claims a cause or promises an outcome is refused whole and the playbook's own order and words are shown. Pure.
/// </summary>
public static partial class RecommendationWording
{
    public const string Playbook = "PLAYBOOK";
    public const string Model = "MODEL";

    /// <summary>A reworded step may be this much longer than the playbook's text, plus <see cref="GrowthSlackChars"/>. UNTUNED.</summary>
    public const decimal MaxGrowth = 1.25m;
    public const int GrowthSlackChars = 20;
    public const int MaxChars = 600;

    /// <summary>The share of a reworded step's longer words (four letters or more) that must already be in the playbook's step or title. A paraphrase keeps most of them; a new idea brings new ones. UNTUNED.</summary>
    public const decimal MinSharedWords = 0.5m;

    /// <summary>Phrases that claim a cause. Refused when the reworded text has one the playbook text did not.</summary>
    public static readonly IReadOnlyList<string> CausePhrases =
    [
        "because", "caused", "causing", "due to", "owing to", "the reason", "root cause", "as a result of", "resulting from", "driven by", "is why", "explains why", "attributable", "the problem is", "responsible for",
    ];

    /// <summary>Phrases that promise an outcome. Refused when new, for the same reason: no supported rule estimates one.</summary>
    public static readonly IReadOnlyList<string> PromisePhrases =
    [
        "will improve", "will increase", "will raise", "will fix", "will recover", "will close the gap", "guarantee", "ensure that", "should fix", "will result in", "will lift",
    ];

    /// <summary>The identity proposal: the playbook's own order and words. What the offline path returns, so both paths give one contract.</summary>
    public static WordingProposal Identity(IReadOnlyList<RecommendedStep> steps) => new(steps.Select(s => new WordedStep(s.PlaybookCode, s.StepText)).ToList(), Playbook);

    /// <summary>What is wrong with a proposal, or an empty list when it may be applied.</summary>
    public static IReadOnlyList<string> Problems(IReadOnlyList<RecommendedStep> original, WordingProposal proposal)
    {
        var found = new List<string>();
        var codes = proposal.Steps.Select(s => s.PlaybookCode).ToList();
        if (codes.Count != codes.Distinct(StringComparer.Ordinal).Count()) found.Add("A step appears twice.");
        foreach (var c in codes.Where(c => original.All(o => o.PlaybookCode != c))) found.Add($"{c} is not one of the chosen steps.");
        foreach (var o in original.Where(o => !codes.Contains(o.PlaybookCode, StringComparer.Ordinal))) found.Add($"{o.PlaybookCode} was dropped.");
        if (found.Count > 0) return found;

        foreach (var w in proposal.Steps)
        {
            var o = original.Single(x => x.PlaybookCode == w.PlaybookCode);
            var text = w.StepText?.Trim() ?? "";
            if (text == o.StepText) continue;
            if (text.Length < RecommendationRules.MinStepChars) found.Add($"{w.PlaybookCode}: shorter than {RecommendationRules.MinStepChars} characters.");
            if (text.Length > MaxChars || text.Length > o.StepText.Length * MaxGrowth + GrowthSlackChars) found.Add($"{w.PlaybookCode}: longer than the playbook step allows.");
            if (text.Any(char.IsControl)) found.Add($"{w.PlaybookCode}: has a control character.");
            var lower = text.ToLowerInvariant();
            var was = (o.StepText + " " + o.Title).ToLowerInvariant();
            foreach (var p in CausePhrases.Concat(PromisePhrases)) if (lower.Contains(p, StringComparison.Ordinal) && !was.Contains(p, StringComparison.Ordinal)) found.Add($"{w.PlaybookCode}: adds \"{p}\".");
            var known = Numbers(was);
            foreach (var n in Numbers(lower)) if (!known.Contains(n)) found.Add($"{w.PlaybookCode}: adds the figure {n}.");
            var words = Words(lower);
            if (words.Count > 0)
            {
                var base_ = Words(was).ToHashSet(StringComparer.Ordinal);
                var share = (decimal)words.Count(base_.Contains) / words.Count;
                if (share < MinSharedWords) found.Add($"{w.PlaybookCode}: too far from the playbook's words to be the same step.");
            }
        }
        return found;
    }

    /// <summary>The recommendation with the proposal's order and words. Call only when <see cref="Problems"/> is empty. Labels, evidence, hypotheses, titles, owners and dates are untouched.</summary>
    public static Recommendation Apply(Recommendation r, WordingProposal proposal)
    {
        var steps = proposal.Steps.Select(w =>
        {
            var o = r.Steps.Single(s => s.PlaybookCode == w.PlaybookCode);
            var text = w.StepText.Trim();
            return text == o.StepText ? o : o with { StepText = text, PlaybookText = o.StepText };
        }).ToList();
        return r with { Steps = steps, Wording = proposal.Mode };
    }

    /// <summary>Reads the model's reply: a JSON object with a steps array of code and text, in the order it ranks them. Anything else is not a proposal.</summary>
    public static WordingProposal? TryParse(string? reply)
    {
        if (string.IsNullOrWhiteSpace(reply)) return null;
        var from = reply.IndexOf('{');
        var to = reply.LastIndexOf('}');
        if (from < 0 || to <= from) return null;
        try
        {
            using var doc = JsonDocument.Parse(reply[from..(to + 1)]);
            if (!doc.RootElement.TryGetProperty("steps", out var arr) || arr.ValueKind != JsonValueKind.Array) return null;
            var steps = new List<WordedStep>();
            foreach (var e in arr.EnumerateArray())
            {
                if (e.ValueKind != JsonValueKind.Object || !e.TryGetProperty("code", out var c) || !e.TryGetProperty("text", out var t) || c.ValueKind != JsonValueKind.String || t.ValueKind != JsonValueKind.String) return null;
                steps.Add(new WordedStep(c.GetString()!, t.GetString()!));
            }
            return steps.Count == 0 ? null : new WordingProposal(steps, Model);
        }
        catch (JsonException) { return null; }
    }

    private static HashSet<string> Numbers(string text) => NumberPattern().Matches(text).Select(m => m.Value.TrimEnd('.', ',')).ToHashSet(StringComparer.Ordinal);

    private static List<string> Words(string text) => WordPattern().Matches(text).Select(m => m.Value).Where(w => w.Length >= 4).ToList();

    [GeneratedRegex(@"\d[\d,.]*")]
    private static partial Regex NumberPattern();

    [GeneratedRegex(@"[a-z]+")]
    private static partial Regex WordPattern();
}
