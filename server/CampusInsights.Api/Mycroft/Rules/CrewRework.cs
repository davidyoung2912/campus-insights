using System.Globalization;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>One property's Campus Crew jobs the property has reviewed in the window, and how many of them were sent back at least once. Counts only: no company, worker or job is carried. The key never leaves the server.</summary>
public sealed record CrewReworkSourceRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, int Reviewed, int Reworked);

/// <summary>
/// The OPS-006 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 54g): the points of rework share above the scope's own that make each severity, the fewest reviewed jobs
/// worth a share, and how many clear readings recover a finding.
/// </summary>
public sealed record CrewReworkParameters(IReadOnlyList<(string Severity, double Points)> PointsAbove, int MinimumReviewed, int RecoveryObservations)
{
    public const string EntityType = "CrewRework";
    public const string MetricCode = "CREW_REWORK_SHARE";
    public const int DefaultMinimumReviewed = 8;
    public static readonly IReadOnlyList<(string, double)> DefaultPointsAbove = [(SeverityLadder.Moderate, 15), (SeverityLadder.High, 25), (SeverityLadder.Critical, 40)];

    public static CrewReworkParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("pointsAbove", out var g) ? g : default;
        return new(ParameterJson.Ladder(ladder, DefaultPointsAbove).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "minimumReviewed", DefaultMinimumReviewed)),
            Math.Max(1, ParameterJson.Int(root, "recoveryObservations", 2)));
    }
}

/// <summary>
/// OPS-006: a property whose share of reviewed Campus Crew jobs sent back for rework is well above the share of the scope it sits in. The comparison is the scope's own ratio of sums over the
/// properties that have enough reviewed jobs, so it asks "does this property send work back more often than its peers", not "is it above an approved range" (none is configured). A property
/// with fewer than the minimum reviewed jobs is not read (never a zero), one counted property alone has no peers, and one finding is kept per property. The evidence is counts; it never names
/// a company or a worker and says nothing about whose work was at fault. Pure.
/// </summary>
public static class CrewReworkRule
{
    public const string RuleCode = "OPS-006";
    public const string Basis = "Share of reviewed Campus Crew jobs the property sent back for rework at least once, over reviewed jobs, in the last 90 days.";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<CrewReworkSourceRow> rows, CrewReworkParameters p)
    {
        var counted = rows.Where(r => r.Reviewed >= p.MinimumReviewed).ToList();
        if (counted.Count < 2) return []; // one property has no peers to be above
        var reviewed = counted.Sum(r => r.Reviewed);
        var reworked = counted.Sum(r => r.Reworked);
        if (reviewed == 0) return [];
        var scope = (decimal)reworked / reviewed;
        var pct = (decimal v) => (Math.Round(v * 1000m) / 10m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        var found = new List<Observation>();
        foreach (var c in counted)
        {
            var share = (decimal)c.Reworked / c.Reviewed;
            var points = (double)((share - scope) * 100m);
            if (ParameterJson.SeverityFor(p.PointsAbove, points) is not { } severity) continue;
            var threshold = p.PointsAbove.Where(x => x.Severity == severity).Select(x => x.Points).First();
            var evidence = new List<EvidenceItem>
            {
                new(CrewReworkParameters.MetricCode, 1, "Share of the property's reviewed crew jobs sent back for rework, points above the scope's", (decimal)points, (decimal)threshold, scope, c.Reworked, c.Reviewed, "POINTS",
                    null, Basis + " Compared with the other properties in the scope, not with an approved range."),
                new(CrewReworkParameters.MetricCode, 1, "Scope share over the same reviewed jobs", scope, null, null, reworked, reviewed, "RATIO", null, null),
            };
            found.Add(new Observation(RuleSignature.Of(RuleCode, CrewReworkParameters.EntityType, c.PropertyCode, "CREW_REWORK"), CrewReworkParameters.EntityType, c.PropertyCode, c.PropertyCode,
                c.PropertyPublicId, c.PropertyKey, severity, $"More Campus Crew rework than its peers at {c.PropertyName}",
                $"{c.PropertyName} sent {c.Reworked.ToString(CultureInfo.InvariantCulture)} of {c.Reviewed.ToString(CultureInfo.InvariantCulture)} reviewed crew jobs back for rework ({pct(share)}) against {pct(scope)} across {counted.Count.ToString(CultureInfo.InvariantCulture)} properties, {points.ToString("0.0", CultureInfo.InvariantCulture)} points above; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {threshold.ToString("0", CultureInfo.InvariantCulture)}. This says where work is sent back more often, not whose work or why.",
                evidence));
        }
        return found;
    }
}
