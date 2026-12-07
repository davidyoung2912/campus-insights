using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>Freshness against a class limit (OPS-002). Pure: the age is worked out from the last refresh and the clock handed in.</summary>
public sealed record FreshnessCheck(double AgeHours, int LimitHours, bool IsOverdue, string LimitSource);

/// <summary>When a metric's definition is next due for review (GOV-004).</summary>
public sealed record ReviewState(DateOnly? NextReviewOn, int? DaysUntilDue, string StatusCode);

/// <summary>One effective-dated mapping row as the overlap rule sees it.</summary>
public sealed record MappingSpan(string MappingTypeCode, string SourceCode, string SourceValue, DateOnly Start, DateOnly? End, string ApprovalStatusCode);

/// <summary>A glossary term with its approved synonyms (GOV-005).</summary>
public sealed record GlossaryEntry(string Term, string Definition, string? MetricCode, IReadOnlyList<string> Synonyms);

/// <summary>
/// Pure rules for governance: freshness classes, the certification review calendar, the glossary and synonym search, effective-dated mappings and service notices.
/// Every limit here is a starting value an administrator can change in data; none is a business rule of any real company.
/// </summary>
public static partial class Governance
{
    public const int DueSoonDays = 30;

    public static readonly IReadOnlySet<string> NoticeSeverities = new HashSet<string>(StringComparer.Ordinal) { "INFO", "WARNING", "INCIDENT" };
    public static readonly IReadOnlySet<string> AssumptionStatuses = new HashSet<string>(StringComparer.Ordinal) { "ASSUMED", "VERIFIED", "RETIRED" };
    public static readonly IReadOnlySet<string> MappingTypes = new HashSet<string>(StringComparer.Ordinal) { "PROPERTY", "VENDOR", "CAMPAIGN", "STATUS" };
    public static readonly IReadOnlySet<string> MappingApprovals = new HashSet<string>(StringComparer.Ordinal) { "APPROVED", "PENDING", "RETIRED" };

    /// <summary>A dataset is overdue when its last refresh is older than its limit: the dataset's own critical limit when it has one, otherwise the class limit.</summary>
    public static FreshnessCheck Freshness(DateTime lastRefreshUtc, DateTime nowUtc, int classLimitHours, int? criticalLimitHours)
    {
        var limit = criticalLimitHours ?? classLimitHours;
        var age = Math.Max(0, (nowUtc - lastRefreshUtc).TotalHours);
        return new FreshnessCheck(Math.Round(age, 1), limit, age > limit, criticalLimitHours is null ? "CLASS" : "DATASET");
    }

    /// <summary>NEVER_REVIEWED when there is no review on record, OVERDUE past the due date, DUE_SOON within <see cref="DueSoonDays"/>, otherwise OK.</summary>
    public static ReviewState Review(DateOnly? lastReviewedOn, int cycleDays, DateOnly today)
    {
        if (lastReviewedOn is not { } last) return new ReviewState(null, null, "NEVER_REVIEWED");
        var next = last.AddDays(cycleDays);
        var days = next.DayNumber - today.DayNumber;
        return new ReviewState(next, days, days < 0 ? "OVERDUE" : days <= DueSoonDays ? "DUE_SOON" : "OK");
    }

    /// <summary>Ordering for the calendar: the most urgent first.</summary>
    public static int ReviewRank(string status) => status switch { "OVERDUE" => 0, "NEVER_REVIEWED" => 1, "DUE_SOON" => 2, _ => 3 };

    /// <summary>Terms matching the query in the term, a synonym or the definition. An exact term or synonym ranks first, then a term that starts with it, then the rest. Blank returns all, in term order.</summary>
    public static IReadOnlyList<GlossaryEntry> SearchGlossary(IEnumerable<GlossaryEntry> entries, string? query)
    {
        var q = query?.Trim();
        if (string.IsNullOrEmpty(q)) return entries.OrderBy(e => e.Term, StringComparer.OrdinalIgnoreCase).ToList();
        int Rank(GlossaryEntry e)
        {
            if (e.Term.Equals(q, StringComparison.OrdinalIgnoreCase) || e.Synonyms.Any(s => s.Equals(q, StringComparison.OrdinalIgnoreCase))) return 0;
            if (e.Term.StartsWith(q, StringComparison.OrdinalIgnoreCase) || e.Synonyms.Any(s => s.StartsWith(q, StringComparison.OrdinalIgnoreCase))) return 1;
            if (e.Term.Contains(q, StringComparison.OrdinalIgnoreCase) || e.Synonyms.Any(s => s.Contains(q, StringComparison.OrdinalIgnoreCase))) return 2;
            return e.Definition.Contains(q, StringComparison.OrdinalIgnoreCase) ? 3 : 4;
        }
        return entries.Select(e => (e, r: Rank(e))).Where(x => x.r < 4).OrderBy(x => x.r).ThenBy(x => x.e.Term, StringComparer.OrdinalIgnoreCase).Select(x => x.e).ToList();
    }

    public static IReadOnlyList<string> SplitSynonyms(string? stored) =>
        string.IsNullOrWhiteSpace(stored) ? [] : stored.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>The mapping in effect on a date: an approved row for the type, source and value whose span contains the date. Null when none applies.</summary>
    public static MappingSpan? MappingInEffect(IEnumerable<MappingSpan> rows, string type, string source, string value, DateOnly asOf) =>
        rows.FirstOrDefault(r => r.ApprovalStatusCode == "APPROVED" && r.MappingTypeCode == type && r.SourceCode == source && r.SourceValue == value && r.Start <= asOf && (r.End is null || r.End >= asOf));

    /// <summary>True when two approved spans for the same type, source and value overlap. A pending or retired row never conflicts.</summary>
    public static bool Overlaps(MappingSpan a, MappingSpan b)
    {
        if (a.ApprovalStatusCode != "APPROVED" || b.ApprovalStatusCode != "APPROVED") return false;
        if (a.MappingTypeCode != b.MappingTypeCode || a.SourceCode != b.SourceCode || a.SourceValue != b.SourceValue) return false;
        var aEnd = a.End ?? DateOnly.MaxValue;
        var bEnd = b.End ?? DateOnly.MaxValue;
        return a.Start <= bEnd && b.Start <= aEnd;
    }

    /// <summary>A notice is active from its start until it ends or is resolved.</summary>
    public static bool NoticeActive(DateTime startsAtUtc, DateTime? endsAtUtc, DateTime? resolvedAtUtc, DateTime nowUtc) =>
        resolvedAtUtc is null && startsAtUtc <= nowUtc && (endsAtUtc is null || endsAtUtc > nowUtc);

    /// <summary>A code the API accepts in a path or body: letters, digits, hyphen, underscore.</summary>
    public static bool IsCode(string? text, int max = 60) => !string.IsNullOrEmpty(text) && text.Length <= max && CodePattern().IsMatch(text);

    [GeneratedRegex("^[A-Za-z0-9_.-]+$")]
    private static partial Regex CodePattern();
}

/// <summary>One data quality result reduced to what the scorecard needs.</summary>
public sealed record QualityFact(string Domain, string Source, string StatusCode, DateTime EvaluatedAtUtc, bool IsLatest);

/// <summary>A rolled-up row: the pass rate is passed over results, a ratio of sums, and has no value when there are no results (DAT-009).</summary>
public sealed record ScoreLine(string Key, string Label, int Results, int Passed, int Warned, int Failed, double? PassRatePct);

/// <summary>Pure roll-ups for the data quality scorecard (DAT-009).</summary>
public static class Scorecards
{
    /// <summary>A property's data is "covered" in a domain when its latest record is within this many days of the as-of date. A starting value.</summary>
    public const int CoverageWindowDays = 45;

    public static ScoreLine Line(string key, string label, IReadOnlyCollection<QualityFact> facts)
    {
        var passed = facts.Count(f => f.StatusCode == "PASS");
        var warned = facts.Count(f => f.StatusCode == "WARN");
        var failed = facts.Count(f => f.StatusCode == "FAIL");
        double? rate = facts.Count == 0 ? null : Math.Round(100.0 * passed / facts.Count, 1);
        return new ScoreLine(key, label, facts.Count, passed, warned, failed, rate);
    }

    /// <summary>The latest result of each rule, grouped by the chosen key. Rules on a dataset with no domain or source fall under "UNASSIGNED".</summary>
    public static IReadOnlyList<ScoreLine> ByLatest(IEnumerable<QualityFact> facts, Func<QualityFact, string> key) =>
        facts.Where(f => f.IsLatest).GroupBy(key).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => Line(g.Key, g.Key, g.ToList())).ToList();

    /// <summary>Every result, grouped by the month it was evaluated, newest month first.</summary>
    public static IReadOnlyList<ScoreLine> ByMonth(IEnumerable<QualityFact> facts) =>
        facts.GroupBy(f => f.EvaluatedAtUtc.ToString("yyyy-MM", System.Globalization.CultureInfo.InvariantCulture)).OrderByDescending(g => g.Key, StringComparer.Ordinal).Select(g => Line(g.Key, g.Key, g.ToList())).ToList();

    public static bool Covered(DateOnly? latest, DateOnly asOf) => latest is { } d && asOf.DayNumber - d.DayNumber <= CoverageWindowDays;

    /// <summary>COMPLETE when every domain is covered, MISSING when none is, otherwise PARTIAL.</summary>
    public static string CoverageStatus(int covered, int expected) => covered >= expected ? "COMPLETE" : covered == 0 ? "MISSING" : "PARTIAL";
}
