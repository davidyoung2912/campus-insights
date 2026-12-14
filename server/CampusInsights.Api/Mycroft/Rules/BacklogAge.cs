using System.Globalization;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>One property and priority's open work orders as the monitor reads them. The key is internal and never leaves the server; no work order or person is carried.</summary>
public sealed record BacklogSourceRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, string PriorityCode, int OpenCount, int Age31Plus, int OnHoldCount);

/// <summary>
/// The OPS-005 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 28i): the points of aged share above the scope's own that make each severity, the fewest open work orders
/// worth a share, and how many clear readings recover a finding.
/// </summary>
public sealed record BacklogAgeParameters(IReadOnlyList<(string Severity, double Points)> PointsAbove, int MinimumOpen, int RecoveryObservations)
{
    public const string EntityType = "BacklogAge";
    public const string MetricCode = "OLD_BACKLOG_SHARE";
    public static readonly IReadOnlyList<(string, double)> DefaultPointsAbove = [(SeverityLadder.Moderate, 10), (SeverityLadder.High, 20), (SeverityLadder.Critical, 30)];

    public static BacklogAgeParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("pointsAbove", out var g) ? g : default;
        return new(ParameterJson.Ladder(ladder, DefaultPointsAbove).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "minimumOpen", BacklogAgeDefaults.MinimumOpen)),
            Math.Max(1, ParameterJson.Int(root, "recoveryObservations", 2)));
    }
}

/// <summary>
/// OPS-005: a property whose share of open work orders aged over 30 days is well above the share of the scope it sits in. The comparison is the scope's own ratio of sums, so it asks "is this
/// property's backlog older than its peers'", not "is it above an approved range" (none is configured). A property with fewer than the minimum open work orders is not read (never a zero), one
/// counted property alone has no peers, and one finding is kept per property. The evidence names the priority holding most of the aged work orders and counts, never a work order. Pure.
/// </summary>
public static class BacklogAgeRule
{
    public const string RuleCode = "OPS-005";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<BacklogSourceRow> rows, BacklogAgeParameters p)
    {
        var keys = rows.GroupBy(r => r.PropertyPublicId).ToDictionary(g => g.Key, g => g.First().PropertyKey);
        var r = BacklogAgeCalculator.Calculate(rows.Select(x => new BacklogCase(x.PropertyPublicId, x.PropertyCode, x.PropertyName, x.PriorityCode, x.OpenCount, x.Age31Plus, x.OnHoldCount)), p.MinimumOpen);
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
                new(BacklogAgeParameters.MetricCode, 1, "Share of the property's open work orders over 30 days old, points above the scope's", (decimal)points, (decimal)threshold, scope, c.Aged, c.Open, "POINTS",
                    null, BacklogAgeDefaults.Basis + " Compared with the other properties in the scope, not with an approved range."),
                new(BacklogAgeParameters.MetricCode, 1, "Scope share over the same open work orders", scope, null, null, r.Aged, r.Open, "RATIO", null, null),
            };
            if (c.WorstPriority is { } priority)
                evidence.Add(new(BacklogAgeParameters.MetricCode, 1, $"Aged work orders at {FacilitiesParameters.Label(priority).ToLowerInvariant()} priority, the most of any priority", c.WorstPriorityCount, null, null, c.WorstPriorityCount, c.Aged, "COUNT", null, null));
            found.Add(new Observation(RuleSignature.Of(RuleCode, BacklogAgeParameters.EntityType, c.PropertyCode, "AGED_BACKLOG"), BacklogAgeParameters.EntityType, c.PropertyCode, c.PropertyCode,
                c.PropertyId, keys.GetValueOrDefault(c.PropertyId), severity, $"Older maintenance backlog than its peers at {c.PropertyName}",
                $"{c.PropertyName} has {c.Aged.ToString(CultureInfo.InvariantCulture)} of {c.Open.ToString(CultureInfo.InvariantCulture)} open work orders over 30 days old ({pct(c.Share)}) against {pct(scope)} across {r.Counted.ToString(CultureInfo.InvariantCulture)} properties, {points.ToString("0.0", CultureInfo.InvariantCulture)} points above; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {threshold.ToString("0", CultureInfo.InvariantCulture)}. This says where the older work sits, not why.",
                evidence));
        }
        return found;
    }
}
