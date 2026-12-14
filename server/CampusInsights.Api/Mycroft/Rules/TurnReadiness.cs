using System.Globalization;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>One turn on a board, as the monitor reads it. The key is internal and never leaves the server; no unit or person is carried.</summary>
public sealed record TurnSourceRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, string StageCode, DateOnly MoveInDate, int FailedInspections, bool HasVendor);

/// <summary>
/// The OPS-003 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 28h): the points of share above the scope's own that make each severity, the fewest turns worth a share,
/// and how many clear readings recover a finding.
/// </summary>
public sealed record TurnReadinessParameters(IReadOnlyList<(string Severity, double Points)> PointsAbove, int MinimumTurns, int RecoveryObservations)
{
    public const string EntityType = "TurnReadiness";
    public const string MetricCode = "TURN_NOT_ON_TRACK_SHARE";
    public static readonly IReadOnlyList<(string, double)> DefaultPointsAbove = [(SeverityLadder.Moderate, 15), (SeverityLadder.High, 25), (SeverityLadder.Critical, 40)];

    public static TurnReadinessParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("pointsAbove", out var g) ? g : default;
        return new(ParameterJson.Ladder(ladder, DefaultPointsAbove).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "minimumTurns", TurnReadinessDefaults.MinimumTurns)),
            Math.Max(1, ParameterJson.Int(root, "recoveryObservations", 2)));
    }
}

/// <summary>
/// OPS-003: a property whose share of late or at-risk turns is well above the share of the scope it sits in. The comparison is the scope's own ratio of sums, so it asks "is this property
/// behind its peers", not "is it above an approved range" (none is configured). A property with fewer than the minimum turns is not read (never a zero), one property alone has no peers, and
/// one finding is kept per property. The evidence names the stage holding most of the property's late turns and counts, never a unit. Pure.
/// </summary>
public static class TurnReadiness
{
    public const string RuleCode = "OPS-003";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<TurnSourceRow> rows, DateOnly today, TurnReadinessParameters p)
    {
        var keys = rows.GroupBy(r => r.PropertyPublicId).ToDictionary(g => g.Key, g => g.First().PropertyKey);
        var r = TurnReadinessCalculator.Calculate(rows.Select(x => new TurnCase(x.PropertyPublicId, x.PropertyCode, x.PropertyName, x.StageCode, TurnRisk.Risk(x.StageCode, x.MoveInDate, today), x.FailedInspections, x.HasVendor)), p.MinimumTurns);
        if (r.ScopeShare is not { } scope || r.Counted < 2) return []; // one property has no peers to be above
        var pct = (decimal v) => (Math.Round(v * 1000m) / 10m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        var found = new List<Observation>();
        foreach (var c in r.Contributors)
        {
            var points = (double)((c.Share - scope) * 100m);
            if (ParameterJson.SeverityFor(p.PointsAbove, points) is not { } severity) continue;
            var threshold = p.PointsAbove.Where(x => x.Severity == severity).Select(x => x.Points).First();
            var evidence = new List<EvidenceItem>
            {
                new(TurnReadinessParameters.MetricCode, 1, "Share of the property's turns that are late or at risk, points above the scope's", (decimal)points, (decimal)threshold, scope, c.NotOnTrack, c.Turns, "POINTS",
                    null, TurnReadinessDefaults.Basis + " Compared with the other properties in the scope, not with an approved range."),
                new(TurnReadinessParameters.MetricCode, 1, "Scope share over the same turns", scope, null, null, r.NotOnTrack, r.Turns, "RATIO", null, null),
            };
            if (c.WorstStage is { } stage)
                evidence.Add(new(TurnReadinessParameters.MetricCode, 1, $"Late or at-risk turns waiting in the {ReviewCatalog.Words(stage).ToLowerInvariant()} stage, the most of any stage", c.WorstStageCount, null, null, c.WorstStageCount, c.NotOnTrack, "COUNT", null, null));
            found.Add(new Observation(RuleSignature.Of(RuleCode, TurnReadinessParameters.EntityType, c.PropertyCode, "NOT_ON_TRACK"), TurnReadinessParameters.EntityType, c.PropertyCode, c.PropertyCode,
                c.PropertyId, keys.GetValueOrDefault(c.PropertyId), severity, $"More late or at-risk turns than its peers at {c.PropertyName}",
                $"{c.PropertyName} has {c.NotOnTrack.ToString(CultureInfo.InvariantCulture)} of {c.Turns.ToString(CultureInfo.InvariantCulture)} turns late or at risk ({pct(c.Share)}) against {pct(scope)} across {r.Counted.ToString(CultureInfo.InvariantCulture)} properties, {points.ToString("0.0", CultureInfo.InvariantCulture)} points above; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {threshold.ToString("0", CultureInfo.InvariantCulture)}. This says where the units are waiting, not why.",
                evidence));
        }
        return found;
    }
}
