using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>One thing the question was read as, shown so the person can see and correct it.</summary>
public sealed record AskChip(string Kind, string Label);
/// <summary>Another reading of an ambiguous question, ready to run.</summary>
public sealed record AskChoice(string Label, AnalysisSpec Spec);
/// <summary>What a question was understood as. A null spec means nothing could be made of it; <see cref="Message"/> then says what to try.</summary>
public sealed record AskResult(AnalysisSpec? Spec, IReadOnlyList<AskChip> Understood, IReadOnlyList<string> NotUnderstood, IReadOnlyList<AskChoice> Choices, string? Message = null);

/// <summary>A member of a field, by the key a filter takes and the label a person would type.</summary>
public sealed record AskMember(string Dimension, string Key, string Label);

public static class AskChipKinds
{
    public const string Dataset = "DATASET";
    public const string Measure = "MEASURE";
    public const string Rows = "ROWS";
    public const string Columns = "COLUMNS";
    public const string Filter = "FILTER";
    public const string Period = "PERIOD";
    public const string Compare = "COMPARE";
    public const string Lens = "LENS";
    public const string Top = "TOP";
    public const string Kept = "KEPT";
}

/// <summary>Limits on reading a question. Starting values, untuned.</summary>
public static class AskLimits
{
    public const int MaxChoices = 4;
    /// <summary>Datasets whose members are read to recognise names in a question.</summary>
    public const int MemberDatasets = 3;
    public const string Hint = "Name a figure, then 'by' a field, for example 'work orders by vendor since June'.";
}

/// <summary>
/// Reads a question into an analysis spec from the registry's own names and synonyms. No model, no key and no SQL: a word it does not know is listed back, never guessed.
/// A question that names no figure refines the current analysis. Pure, so the demonstration questions are unit tests.
/// </summary>
public static partial class QuestionReader
{
    private enum Target { Measure, Dimension, Member, Lens }
    private sealed record Phrase(string[] Words, Target Kind, string Code, AskMember? Member = null);
    private sealed record Hit(Phrase Phrase, int Tokens, bool Columns);

    private sealed record Reading(DatasetDef Dataset, List<Hit> Hits, List<string> Unknown, int Covered)
    {
        public bool HasMeasure => Hits.Any(h => h.Phrase.Kind == Target.Measure);
    }

    private sealed record Modifiers(DateOnly? From, DateOnly? To, string? PeriodLabel, string? Compare, int? Top, string? Direction, string Rest);

    private static readonly HashSet<string> Stop = new(StringComparer.Ordinal)
    {
        "a", "across", "an", "and", "are", "as", "at", "be", "been", "break", "broken", "by", "can", "did", "do", "doe", "down", "each", "for", "from", "give", "ha", "had", "has", "have", "how",
        "i", "in", "is", "it", "its", "just", "list", "many", "me", "much", "of", "on", "only", "or", "our", "per", "please", "see", "show", "split", "than", "that", "the", "their", "them",
        "there", "thi", "this", "to", "u", "we", "wa", "were", "what", "where", "which", "why", "with",
    };

    private static readonly string[] Months = ["january", "february", "march", "april", "may", "june", "july", "august", "september", "october", "november", "december"];

    /// <summary>The datasets worth reading member names for: the best readings of the words alone, then the one on screen.</summary>
    public static IReadOnlyList<DatasetDef> Candidates(string question, IReadOnlyList<DatasetDef> datasets, string? current)
    {
        var rest = ReadModifiers(question, new DateOnly(2000, 1, 1)).Rest;
        var found = datasets.Select(d => Read(rest, d, [])).Where(r => r.Hits.Count > 0)
            .OrderByDescending(r => Score(r, current)).Select(r => r.Dataset).Take(AskLimits.MemberDatasets - 1).ToList();
        var here = datasets.FirstOrDefault(d => d.Code == current) ?? (found.Count == 0 ? datasets.FirstOrDefault() : null);
        if (here is not null && !found.Contains(here)) found.Add(here);
        return found;
    }

    public static AskResult Parse(string question, IReadOnlyList<DatasetDef> datasets, IReadOnlyDictionary<string, IReadOnlyList<AskMember>> members,
        AnalysisSpec? current, DateOnly today)
    {
        var modifiers = ReadModifiers(question, today);
        var readings = datasets.Select(d => Read(modifiers.Rest, d, members.GetValueOrDefault(d.Code) ?? []))
            .OrderByDescending(r => Score(r, current?.Dataset)).ToList();
        var here = readings.FirstOrDefault(r => r.Dataset.Code == current?.Dataset);
        var best = readings.FirstOrDefault(r => r.Hits.Count > 0);
        var modified = modifiers.From is not null || modifiers.Compare is not null || modifiers.Top is not null;
        // Words that only say when or against what are about the analysis on screen.
        if (best is null && modified) best = here;
        if (best is null) return new(null, [], readings.FirstOrDefault()?.Unknown ?? [], [], AskLimits.Hint);
        if (here is not null && Score(here, current?.Dataset) >= Score(best, current?.Dataset)) best = here;

        var (spec, chips, alternatives) = Build(best, modifiers, current, today);
        var choices = new List<AskChoice>();
        foreach (var (from, to) in alternatives)
            choices.Add(new(to.Label, Fit(spec with { Measures = spec.Measures!.Select(m => m == from.Code ? to.Code : m).Distinct().ToArray(), Sort = null }, today)));
        // Another dataset reads the words just as well: offer it.
        foreach (var other in readings.Where(r => r.Dataset != best.Dataset && r.HasMeasure && r.Covered >= best.Covered))
        {
            var reading = Build(other, modifiers, null, today).Spec;
            var measure = other.Dataset.Measure(reading.Measures![0])!;
            choices.Add(new($"{measure.Label} ({other.Dataset.Label.ToLowerInvariant()})", reading));
        }
        return new(spec, chips, best.Unknown, choices.Take(AskLimits.MaxChoices).ToList());
    }

    /// <summary>
    /// The arguments of the <c>draft_analysis</c> tool as a spec. Registry codes and member labels only; anything unknown makes the whole draft unusable (null), and the
    /// grammar reads the question instead.
    /// </summary>
    public static AskResult? FromDraft(JsonElement args, IReadOnlyList<DatasetDef> datasets, IReadOnlyDictionary<string, IReadOnlyList<AskMember>> members, DateOnly today)
    {
        if (args.ValueKind != JsonValueKind.Object) return null;
        var dataset = datasets.FirstOrDefault(d => d.Code == Text(args, "dataset"));
        if (dataset is null) return null;
        var measures = Strings(args, "measures");
        if (measures.Length == 0 || measures.Any(m => dataset.Measure(m) is null)) return null;

        var filters = new List<SpecFilter>();
        var chips = new List<AskChip> { new(AskChipKinds.Dataset, dataset.Label) };
        chips.AddRange(measures.Select(m => new AskChip(AskChipKinds.Measure, dataset.Measure(m)!.Label)));
        var rows = Strings(args, "rows");
        var columns = Strings(args, "columns");
        if (rows.Concat(columns).Any(c => dataset.Dimension(c) is null)) return null;
        chips.AddRange(rows.Select(c => new AskChip(AskChipKinds.Rows, dataset.Dimension(c)!.Label)));
        chips.AddRange(columns.Select(c => new AskChip(AskChipKinds.Columns, dataset.Dimension(c)!.Label)));

        if (args.TryGetProperty("filters", out var list) && list.ValueKind == JsonValueKind.Array)
        {
            var known = members.Values.SelectMany(m => m).ToList();
            foreach (var f in list.EnumerateArray())
            {
                var dimension = dataset.Dimension(Text(f, "field") ?? "");
                if (dimension is null) return null;
                var keys = new List<string>();
                foreach (var label in Strings(f, "values"))
                {
                    var member = known.FirstOrDefault(m => m.Dimension == dimension.Code && string.Equals(m.Label, label, StringComparison.OrdinalIgnoreCase));
                    if (member is null) return null;
                    keys.Add(member.Key);
                    chips.Add(new(AskChipKinds.Filter, $"{dimension.Label}: {member.Label}"));
                }
                if (keys.Count > 0) filters.Add(new(dimension.Code, [.. keys.Distinct()]));
            }
        }

        DateOnly? Date(string name) => DateOnly.TryParseExact(Text(args, name), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        var (from, to) = (Date("from"), Date("to"));
        if (from is not null || to is not null) chips.Add(new(AskChipKinds.Period, $"{(from is null ? "" : "From " + Day(from.Value))}{(to is null ? "" : " to " + Day(to.Value))}".Trim()));
        var compare = Text(args, "compare");
        var top = args.TryGetProperty("top", out var t) && t.ValueKind == JsonValueKind.Number && t.TryGetInt32(out var n) ? n : (int?)null;
        var direction = Text(args, "direction");
        var spec = new AnalysisSpec(dataset.Code, null, rows, columns, measures, [.. filters], from is null && to is null ? null : new(from, to, null),
            direction is "ASC" or "DESC" ? new(measures[0], direction) : null, top, null, compare);
        try { SpecValidator.Validate(spec, today); }
        catch (ApiException) { return null; }
        if (compare is not null) chips.Add(new(AskChipKinds.Compare, CompareLabel(compare)));
        if (top is not null) chips.Add(new(AskChipKinds.Top, $"Top {top}"));
        return new(spec, chips, [], []);
    }

    private static string? Text(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static string[] Strings(JsonElement e, string name) =>
        e.ValueKind == JsonValueKind.Object && e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Array
            ? v.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x => x.GetString()!).Distinct().ToArray() : [];

    private static double Score(Reading r, string? current) => r.Covered + (r.HasMeasure ? 2 : 0) + (r.Dataset.Code == current ? 0.5 : 0);

    private static string CompareLabel(string code) => code switch
    {
        DataScopeLens.Budget => "Against budget", DataScopeLens.Forecast => "Against forecast", DataScopeLens.PriorYear => "Against the year before", _ => "Against the period before",
    };

    /// <summary>Drops a comparison or lens the analysis cannot carry, so a reading is always one that runs.</summary>
    private static AnalysisSpec Fit(AnalysisSpec spec, DateOnly today)
    {
        foreach (var attempt in new[] { spec, spec with { Lens = null }, spec with { Lens = null, Compare = null } })
        {
            try { SpecValidator.Validate(attempt, today); return attempt; }
            catch (ApiException) { }
        }
        return spec with { Lens = null, Compare = null, Columns = null, Sort = null, Top = null, Period = null };
    }

    private static (AnalysisSpec Spec, List<AskChip> Chips, List<(MeasureDef From, MeasureDef To)> Alternatives) Build(Reading r, Modifiers m, AnalysisSpec? current, DateOnly today)
    {
        var d = r.Dataset;
        var chips = new List<AskChip> { new(AskChipKinds.Dataset, d.Label) };
        var alternatives = new List<(MeasureDef, MeasureDef)>();
        var same = current?.Dataset == d.Code ? current : null;

        var measures = r.Hits.Where(h => h.Phrase.Kind == Target.Measure).Select(h => h.Phrase.Code).Distinct().Take(DataScopeLimits.MaxMeasures).ToList();
        var named = measures.Count > 0;
        // A single word that other figures' names also use is ambiguous: "cost" is total cost or cost per order.
        foreach (var hit in r.Hits.Where(h => h.Phrase.Kind == Target.Measure && h.Tokens == 1))
        {
            var word = hit.Phrase.Words[0];
            foreach (var other in d.Measures.Where(x => x.Code != hit.Phrase.Code && !measures.Contains(x.Code) && x.Synonyms.Append(x.Label).Any(s => Words(s).Contains(word))))
                alternatives.Add((d.Measure(hit.Phrase.Code)!, other));
        }
        // A question that names no figure refines what is on screen.
        var refines = !named && same is not null;
        if (!named) measures = same?.Measures?.ToList() ?? [d.Measures[0].Code];
        chips.AddRange(measures.Select(c => new AskChip(AskChipKinds.Measure, d.Measure(c)?.Label ?? c)));

        var rows = Fields(r, false).Take(DataScopeLimits.MaxRowDimensions).ToList();
        var columns = Fields(r, true).Where(c => !rows.Contains(c)).Take(DataScopeLimits.MaxColumnDimensions).ToList();
        chips.AddRange(rows.Select(c => new AskChip(AskChipKinds.Rows, d.Dimension(c)!.Label)));
        chips.AddRange(columns.Select(c => new AskChip(AskChipKinds.Columns, d.Dimension(c)!.Label)));

        var filters = r.Hits.Where(h => h.Phrase.Member is not null).Select(h => h.Phrase.Member!).Distinct()
            .GroupBy(x => x.Dimension).Select(g => new SpecFilter(g.Key, g.Select(x => x.Key).ToArray())).ToList();
        chips.AddRange(r.Hits.Where(h => h.Phrase.Member is not null).Select(h => h.Phrase.Member!).Distinct()
            .Select(x => new AskChip(AskChipKinds.Filter, $"{d.Dimension(x.Dimension)!.Label}: {x.Label}")));

        SpecPeriod? period = m.From is null && m.To is null ? null : new(m.From, m.To, null);
        if (m.PeriodLabel is not null) chips.Add(new(AskChipKinds.Period, m.PeriodLabel));
        var compare = m.Compare;
        var lens = r.Hits.FirstOrDefault(h => h.Phrase.Kind == Target.Lens)?.Phrase.Code;

        if (refines)
        {
            if (rows.Count == 0) rows = (same!.Rows ?? []).Where(c => !columns.Contains(c)).ToList();
            if (columns.Count == 0) columns = (same!.Columns ?? []).Where(c => !rows.Contains(c)).ToList();
            filters = (same!.Filters ?? []).Where(f => filters.All(x => x.Dimension != f.Dimension)).Concat(filters).ToList();
            period ??= same.Period;
            compare ??= lens is null ? same.Compare : null;
            lens ??= m.Compare is null ? same.Lens : null;
            chips.Add(new(AskChipKinds.Kept, "Everything else as it was"));
        }
        else if (rows.Count == 0 && columns.Count == 0)
        {
            var one = filters.Any(f => f.Dimension == "PROPERTY" && !f.Exclude && f.Values!.Length == 1);
            var field = one ? "MONTH" : "PROPERTY";
            if (d.Dimension(field) is not null) rows = [field];
        }

        var sortMeasure = measures[0];
        var direction = m.Direction switch
        {
            "BEST" => d.Measure(sortMeasure)?.Better == "LOWER" ? "ASC" : "DESC",
            "WORST" => d.Measure(sortMeasure)?.Better == "LOWER" ? "DESC" : "ASC",
            var other => other,
        };
        var sort = direction is null ? (refines ? same!.Sort : null) : new SpecSort(sortMeasure, direction);
        if (m.Top is { } top) chips.Add(new(AskChipKinds.Top, $"{(m.Direction is "ASC" or "WORST" ? "Bottom" : "Top")} {top}"));

        var spec = Fit(new AnalysisSpec(d.Code, null, [.. rows], [.. columns], [.. measures], [.. filters], period, sort, m.Top ?? (refines ? same!.Top : null),
            refines ? same!.AsOfDate : null, compare, lens), today);
        if (spec.Compare is not null) chips.Add(new(AskChipKinds.Compare, CompareLabel(spec.Compare)));
        if (spec.Lens is not null) chips.Add(new(AskChipKinds.Lens, spec.Lens.Replace('_', ' ').ToLowerInvariant()));
        return (spec, chips, alternatives);
    }

    private static IEnumerable<string> Fields(Reading r, bool columns) =>
        r.Hits.Where(h => h.Phrase.Kind == Target.Dimension && h.Columns == columns).Select(h => h.Phrase.Code).Distinct();

    private static string Stem(string w)
    {
        if (w is "campuses" or "statuses") return w[..^2];
        if (w.Length > 4 && w.EndsWith("ies", StringComparison.Ordinal)) return w[..^3] + "y";
        return w.Length > 1 && w.EndsWith('s') && !w.EndsWith("ss", StringComparison.Ordinal) && !w.EndsWith("us", StringComparison.Ordinal) ? w[..^1] : w;
    }

    private static string Flat(string s) => NotWord().Replace(s.ToLowerInvariant(), " ").Trim();

    private static string[] Words(string s) => Flat(s).Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(Stem).ToArray();

    private static List<Phrase> Phrases(DatasetDef d, IReadOnlyList<AskMember> members)
    {
        var list = new List<Phrase>();
        void Add(string text, Target kind, string code, AskMember? member = null)
        {
            var words = Words(text);
            if (words.Length > 0) list.Add(new(words, kind, code, member));
        }
        foreach (var m in d.Measures) foreach (var s in m.Synonyms.Prepend(m.Label)) Add(s, Target.Measure, m.Code);
        foreach (var x in d.Dimensions) foreach (var s in x.Synonyms.Prepend(x.Label)) Add(s, Target.Dimension, x.Code);
        if (d.Dimension("MONTH") is not null) { Add("over time", Target.Dimension, "MONTH"); Add("trend", Target.Dimension, "MONTH"); }
        foreach (var lens in d.Lenses)
        {
            var text = lens switch
            {
                DataScopeLens.PerBed => "per bed", DataScopeLens.PerOccupiedBed => "per occupied bed", DataScopeLens.Share => "share of total",
                DataScopeLens.Rank => "ranked", DataScopeLens.Running => "running total", _ => null,
            };
            if (text is not null) Add(text, Target.Lens, lens);
        }
        foreach (var m in members.Where(m => d.Dimension(m.Dimension) is not null && m.Key != DataScopeRegistry.Unassigned))
            Add(m.Label, Target.Member, m.Dimension, m);
        return list;
    }

    /// <summary>Longest phrase first at each word. A field after "across" or "split by" goes to columns.</summary>
    private static Reading Read(string text, DatasetDef d, IReadOnlyList<AskMember> members)
    {
        var phrases = Phrases(d, members);
        var tokens = text.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var stems = tokens.Select(Stem).ToArray();
        var hits = new List<Hit>();
        var unknown = new List<string>();
        var covered = 0;
        var columns = false;
        for (var i = 0; i < tokens.Length;)
        {
            var found = phrases.Where(p => p.Words.Length <= tokens.Length - i && p.Words.SequenceEqual(stems.Skip(i).Take(p.Words.Length)))
                .OrderByDescending(p => p.Words.Length).ThenBy(p => p.Kind).ToList();
            if (found.Count > 0)
            {
                var first = found[0];
                hits.Add(new(first, first.Words.Length, columns));
                covered += first.Words.Length;
                i += first.Words.Length;
                continue;
            }
            if (tokens[i] == "across" || tokens[i] == "split") columns = true;
            else if (tokens[i] is "by" or "per" && (i == 0 || tokens[i - 1] != "split")) columns = false;
            if (tokens[i] != "|" && !Stop.Contains(stems[i])) unknown.Add(tokens[i]);
            i++;
        }
        return new(d, hits, unknown, covered);
    }

    private static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    private static string MonthName(int m) => CultureInfo.InvariantCulture.DateTimeFormat.GetMonthName(m);

    private static int Month(string word) => Array.FindIndex(Months, m => m == word || (word.Length >= 3 && word.Length <= 4 && m.StartsWith(word, StringComparison.Ordinal))) + 1;

    /// <summary>Takes out the words that say when, against what and how many, leaving a bar where each stood so phrases do not join across it.</summary>
    private static Modifiers ReadModifiers(string question, DateOnly today)
    {
        var rest = " " + Flat(question) + " ";
        DateOnly? from = null, to = null;
        string? label = null, compare = null, direction = null;
        int? top = null;

        Match? Take(Regex pattern)
        {
            var match = pattern.Match(rest);
            if (!match.Success) return null;
            rest = rest[..match.Index] + " | " + rest[(match.Index + match.Length)..];
            return match;
        }

        if (Take(Comparing()) is { } c)
        {
            var what = c.Groups["what"].Value;
            compare = what.StartsWith("budget", StringComparison.Ordinal) ? DataScopeLens.Budget
                : what.StartsWith("forecast", StringComparison.Ordinal) ? DataScopeLens.Forecast
                : what.EndsWith("period", StringComparison.Ordinal) || what.EndsWith("period before", StringComparison.Ordinal) ? DataScopeLens.PriorPeriod : DataScopeLens.PriorYear;
        }
        if (Take(Ranking()) is { } r)
        {
            var word = r.Groups["word"].Value;
            direction = word switch { "top" or "highest" => "DESC", "bottom" or "lowest" => "ASC", "best" => "BEST", _ => "WORST" };
            if (int.TryParse(r.Groups["n"].Value, CultureInfo.InvariantCulture, out var n)) top = Math.Clamp(n, 1, DataScopeLimits.MaxTop);
        }

        var monthStart = new DateOnly(today.Year, today.Month, 1);
        var quarterStart = new DateOnly(today.Year, (today.Month - 1) / 3 * 3 + 1, 1);
        if (Take(LastSome()) is { } l && int.TryParse(l.Groups["n"].Value, CultureInfo.InvariantCulture, out var count) && count is > 0 and <= 60)
        {
            var unit = l.Groups["unit"].Value;
            from = unit switch
            {
                "day" => today.AddDays(1 - count), "week" => today.AddDays(1 - 7 * count), "month" => today.AddMonths(-count).AddDays(1),
                "quarter" => today.AddMonths(-3 * count).AddDays(1), _ => today.AddYears(-Math.Min(count, 5)).AddDays(1),
            };
            label = $"Last {count} {unit}{(count == 1 ? "" : "s")}";
        }
        else if (Take(Relative()) is { } rel)
        {
            var (which, unit) = (rel.Groups["which"].Value, rel.Groups["unit"].Value);
            var start = unit switch { "month" => monthStart, "quarter" => quarterStart, _ => new DateOnly(today.Year, 1, 1) };
            var step = unit switch { "month" => 1, "quarter" => 3, _ => 12 };
            if (which == "this") from = start;
            else (from, to) = (start.AddMonths(-step), start.AddDays(-1));
            label = $"{(which == "this" ? "This" : "Last")} {unit}";
        }
        else if (Take(Dated()) is { } when)
        {
            var since = when.Groups["word"].Value == "since";
            var month = when.Groups["month"].Success ? Month(when.Groups["month"].Value) : 0;
            var year = when.Groups["year"].Success ? int.Parse(when.Groups["year"].Value, CultureInfo.InvariantCulture)
                : month > today.Month ? today.Year - 1 : today.Year;
            from = new DateOnly(year, month == 0 ? 1 : month, 1);
            if (!since) to = month == 0 ? new DateOnly(year, 12, 31) : from.Value.AddMonths(1).AddDays(-1);
            label = $"{(since ? "Since " : "")}{(month == 0 ? "" : MonthName(month) + " ")}{year}";
        }
        return new(from, to, label, compare, top, direction, Spaces().Replace(rest, " ").Trim());
    }

    private const string MonthPattern = "january|february|march|april|may|june|july|august|september|october|november|december|jan|feb|mar|apr|jun|jul|aug|sept|sep|oct|nov|dec";

    [GeneratedRegex(@"[^a-z0-9|]+")]
    private static partial Regex NotWord();
    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
    [GeneratedRegex(@"(?<= )(against|vs|versus|compared with|compared to) (the )?(?<what>budget|forecast|year before|last year|prior year|previous year|period before|previous period|prior period)(?= )")]
    private static partial Regex Comparing();
    [GeneratedRegex(@"(?<= )((?<word>top|bottom|best|worst) (?<n>\d{1,3})|(?<word>highest|lowest|best|worst)( (?<n>\d{1,3}))?)(?= )")]
    private static partial Regex Ranking();
    [GeneratedRegex(@"(?<= )(in the |over the |for the )?(last|past) (?<n>\d{1,3}) (?<unit>day|week|month|quarter|year)s?(?= )")]
    private static partial Regex LastSome();
    [GeneratedRegex(@"(?<= )(?<which>this|last) (?<unit>month|quarter|year)(?= )")]
    private static partial Regex Relative();
    [GeneratedRegex(@"(?<= )(?<word>since|in|during) ((?<month>" + MonthPattern + @")( (?<year>20\d\d))?|(?<year>20\d\d))(?= )")]
    private static partial Regex Dated();
}
