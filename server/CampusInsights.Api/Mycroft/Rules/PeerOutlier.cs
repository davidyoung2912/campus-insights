using System.Globalization;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>One active property's leased and rentable beds on the date, with its region. The key is internal and never leaves the server; a null bed count is no snapshot (unknown, never zero).</summary>
public sealed record PeerSourceRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, Guid RegionPublicId, string RegionName, int? RentableBeds, int? LeasedBeds);

/// <summary>
/// The OCC-006 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 28m): the points of leased occupancy below the similar properties' that make each severity, and how many
/// clear readings recover a finding. The cohort rule itself (same region and bed-count band, at least two peers) is <see cref="PeerCohortParameters"/>.
/// </summary>
public sealed record PeerOutlierParameters(IReadOnlyList<(string Severity, double Points)> PointsBelow, int RecoveryObservations)
{
    public const string EntityType = "PeerOutlier";
    public const string MetricCode = "PEER_LEASED_GAP_POINTS";
    public static readonly IReadOnlyList<(string, double)> DefaultPointsBelow = [(SeverityLadder.Moderate, 5), (SeverityLadder.High, 10), (SeverityLadder.Critical, 15)];

    public static PeerOutlierParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("pointsBelow", out var g) ? g : default;
        return new(ParameterJson.Ladder(ladder, DefaultPointsBelow).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", 2)));
    }
}

/// <summary>
/// OCC-006 (the peer-outlier monitor type): a property whose leased occupancy is well below that of the other properties in its region and rentable-bed band. The peer rate is leased beds over
/// rentable beds summed across the peers (never an average of rates), from <see cref="PeerCohortRules"/>, the same rule Winston uses for "similar properties". A property with no snapshot, or
/// fewer than the minimum peers with one, is not read (never a zero); one finding is kept per property. The finding says the property is below its peers and nothing about why. Pure.
/// </summary>
public static class PeerOutlierRule
{
    public const string RuleCode = "OCC-006";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<PeerSourceRow> rows, PeerOutlierParameters p)
    {
        var scope = rows.Select(r => new PeerInput(r.PropertyPublicId, r.PropertyCode, r.PropertyName, r.RegionPublicId, r.RegionName, r.RentableBeds, r.LeasedBeds)).ToList();
        var pct = (decimal v) => (Math.Round(v * 1000m) / 10m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        var found = new List<Observation>();
        foreach (var row in rows.OrderBy(r => r.PropertyCode, StringComparer.Ordinal))
        {
            var c = PeerCohortRules.Compare(scope, row.PropertyPublicId);
            if (c.Status != PeerCohortStatus.Ok || c.Gap is not { } gap || c.PeerRate is not { } peerRate || c.Subject is not { } subject || gap >= 0m) continue;
            var points = (double)(-gap * 100m);
            if (ParameterJson.SeverityFor(p.PointsBelow, points) is not { } severity) continue;
            var threshold = p.PointsBelow.Where(x => x.Severity == severity).Select(x => x.Points).First();
            var peerBeds = c.Peers.Sum(x => (long)x.LeasedBeds);
            var peerRentable = c.Peers.Sum(x => (long)x.RentableBeds);
            var evidence = new List<EvidenceItem>
            {
                new(PeerOutlierParameters.MetricCode, 1, "Leased occupancy, points below similar properties", (decimal)points, (decimal)threshold, peerRate, subject.LeasedBeds, subject.RentableBeds, "POINTS",
                    null, "Similar means the same region and rentable-bed band only. It says nothing about why two properties differ."),
                new(PeerOutlierParameters.MetricCode, 1, $"Leased occupancy of the {c.Peers.Count.ToString(CultureInfo.InvariantCulture)} similar properties together", peerRate, null, null, peerBeds, peerRentable, "RATIO", null, null),
            };
            found.Add(new Observation(RuleSignature.Of(RuleCode, PeerOutlierParameters.EntityType, row.PropertyCode, "BEHIND_PEERS"), PeerOutlierParameters.EntityType, row.PropertyCode, row.PropertyCode,
                row.PropertyPublicId, row.PropertyKey, severity, $"Leased occupancy below similar properties at {row.PropertyName}",
                $"{row.PropertyName} is {pct(subject.Rate)} leased against {pct(peerRate)} across {c.Peers.Count.ToString(CultureInfo.InvariantCulture)} similar properties ({c.RegionName}, {c.BandLabel}), {points.ToString("0.0", CultureInfo.InvariantCulture)} points below; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {threshold.ToString("0.#", CultureInfo.InvariantCulture)}. This compares leased occupancy only; it does not say why.",
                evidence));
        }
        return found;
    }
}
