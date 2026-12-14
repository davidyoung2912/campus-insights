using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>A dataset's recorded state (<c>ops.DatasetRefresh</c>): the status the pipeline wrote, when it last refreshed and when the next refresh is due.</summary>
public sealed record DatasetFreshnessRow(string DatasetCode, string StatusCode, DateTime LastRefreshAtUtc, DateTime? NextExpectedAtUtc);

/// <summary>
/// The DATA-001 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 50): how many hours past the next expected refresh make each severity. The lowest rung is zero, so any dataset that is not
/// current is at least that severity.
/// </summary>
public sealed record DatasetFreshnessParameters(IReadOnlyList<(string Severity, double Hours)> HoursPastExpected, int RecoveryObservations)
{
    public const string EntityType = "Dataset";
    public const string MetricCode = "DATASET_FRESHNESS_AGE";

    public static readonly IReadOnlyList<(string, double)> DefaultHoursPastExpected = [(SeverityLadder.Low, 0), (SeverityLadder.Moderate, 6), (SeverityLadder.High, 24), (SeverityLadder.Critical, 72)];
    public const int DefaultRecoveryObservations = 1;

    public static DatasetFreshnessParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("hoursPastExpected", out var g) ? g : default;
        return new(ParameterJson.Ladder(ladder, DefaultHoursPastExpected).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", DefaultRecoveryObservations)));
    }
}

/// <summary>
/// DATA-001, dataset freshness (plan Appendix A). A dataset whose recorded status is not CURRENT is a finding, and its severity is the highest rung of hours past the next expected refresh (a dataset with no
/// expected time counts as zero hours, so it is at least the lowest rung). The recorded status is the source of truth: a dataset marked CURRENT is never raised for being overdue, because a pipeline that
/// has not reported is not the same as one that has said it failed (overdue detection comes with real pipelines). This finding belongs to the platform, not a property. Pure.
/// </summary>
public static class DatasetFreshness
{
    public const string RuleCode = "DATA-001";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<DatasetFreshnessRow> rows, DatasetFreshnessParameters p, DateTime nowUtc)
    {
        var found = new List<Observation>();
        foreach (var row in rows)
        {
            if (row.StatusCode == "CURRENT") continue;
            var hours = row.NextExpectedAtUtc is { } next ? Math.Max(0, (nowUtc - next).TotalHours) : 0;
            var severity = ParameterJson.SeverityFor(p.HoursPastExpected, hours) ?? SeverityLadder.Low;
            var threshold = p.HoursPastExpected.Where(r => r.Severity == severity).Select(r => r.Hours).DefaultIfEmpty(0).First();
            var name = row.DatasetCode.Replace('_', ' ').ToLowerInvariant();
            var word = StatusWord(row.StatusCode);
            var evidence = new List<EvidenceItem>
            {
                new(DatasetFreshnessParameters.MetricCode, 1, "Hours past the next expected refresh", Math.Round((decimal)hours, 1), (decimal)threshold, null, null, null, "HOURS", row.DatasetCode,
                    "The status is the one the pipeline recorded; a dataset marked current is not raised for being overdue."),
            };
            found.Add(new Observation(RuleSignature.Of(RuleCode, DatasetFreshnessParameters.EntityType, row.DatasetCode, "STATUS"), DatasetFreshnessParameters.EntityType, row.DatasetCode, row.DatasetCode, null, null, severity,
                $"The {name} dataset is {word}",
                $"The {name} dataset is recorded as {row.StatusCode.ToLowerInvariant()}; it last refreshed {row.LastRefreshAtUtc.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture)} UTC and is {Math.Round(hours, 1).ToString("0.#", CultureInfo.InvariantCulture)} hours past its next expected refresh. Figures that depend on it are shown as qualified until it recovers.",
                evidence));
        }
        return found;
    }

    private static string StatusWord(string status) => status switch
    {
        "STALE" => "late", "PARTIAL" => "incomplete", "UNCERTIFIED" => "not certified", "UNAVAILABLE" => "unavailable", _ => status.ToLowerInvariant(),
    };
}
