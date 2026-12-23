using System.Text.RegularExpressions;

namespace CampusInsights.Api.Domain;

/// <summary>Pure rules for annotations (ENT-009, REP-006) and cross-domain search (ENT-008). Limits are starting values.</summary>
public static partial class AnnotationRules
{
    public const int MaxBodyLength = 1000;
    public const int MinSearchLength = 2;
    public const int MaxSearchLength = 80;
    public const int SearchPerKind = 8;

    [GeneratedRegex(@"^[A-Z]{2,4}-\d{3}$")]
    private static partial Regex MetricPattern();

    public static bool IsMetricCode(string? code) => code is not null && MetricPattern().IsMatch(code);

    /// <summary>The first day of the month a date falls in.</summary>
    public static DateOnly MonthStart(DateOnly d) => new(d.Year, d.Month, 1);

    /// <summary>
    /// Why an annotation cannot be written, by field, or an empty map. A note anchors to a property, a metric, a month or a report: at least one is needed, and a report note stands alone
    /// (it is seen by the report's own readers, not by property or portfolio readers).
    /// </summary>
    public static IReadOnlyDictionary<string, string> Problems(string? body, bool hasProperty, string? metricCode, DateOnly? month, bool hasReport, Func<string, bool> metricKnown)
    {
        var e = new Dictionary<string, string>();
        var b = body?.Trim() ?? "";
        if (b.Length == 0) e["body"] = "Write the note.";
        else if (b.Length > MaxBodyLength) e["body"] = $"Keep the note to {MaxBodyLength} characters.";
        var hasMetric = !string.IsNullOrWhiteSpace(metricCode);
        if (hasMetric && (!IsMetricCode(metricCode!.Trim().ToUpperInvariant()) || !metricKnown(metricCode.Trim().ToUpperInvariant()))) e["metricCode"] = "That is not a known metric code.";
        if (!hasProperty && !hasMetric && month is null && !hasReport) e["anchor"] = "Attach the note to a property, a metric, a month or a report.";
        if (hasReport && (hasProperty || hasMetric || month is not null)) e["anchor"] = "A report note cannot also be attached to a property, metric or month.";
        return e;
    }

    /// <summary>A search text made safe for a LIKE pattern with ESCAPE '\', or null when it is too short or too long. Wildcard characters in the text are escaped so they match themselves.</summary>
    public static string? SearchPattern(string? text)
    {
        var t = text is null ? "" : string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        if (t.Length < MinSearchLength || t.Length > MaxSearchLength) return null;
        return "%" + t.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_").Replace("[", "\\[") + "%";
    }

    /// <summary>The app route a search result opens. The id is a public id, never an internal key.</summary>
    public static string RouteFor(string kind, Guid id) => kind switch
    {
        "PROPERTY" => $"/performance/properties/{id}",
        "ACTION" => $"/work/actions/{id}",
        "PROJECT" => RecordKinds.Route(RecordKinds.Project, id),
        "BUILDING" or "UNIT" or "LEASE" or "VENDOR" or "EQUIPMENT" or "CAMPUS" or "DEAL" => RecordKinds.Route(kind.ToLowerInvariant(), id),
        "REPORT" => "/me/reports",
        "METRIC" => "/me/glossary",
        _ => "/",
    };
}
