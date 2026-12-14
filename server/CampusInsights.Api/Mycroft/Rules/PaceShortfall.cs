using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>
/// One weekly pace snapshot of a property's current term, newest first (<see cref="Rank"/> 1), with the previous year's snapshot at the same days before term start (null when there is none). The property
/// key is internal; the property is addressed by its public id and code.
/// </summary>
public sealed record PaceSnapshotRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, string TermCode, DateOnly SnapshotDate, int DaysBeforeTermStart, int TargetBeds,
    int NetLeasedBeds, int? PriorNetLeasedBeds, int? PriorTargetBeds, int Rank);

/// <summary>
/// The LEAS-004 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 50): the gap, in beds, that makes each severity; the smallest target worth watching; how many of the newest weekly
/// snapshots must all show the gap (persistence, so one bad reading is not a finding); and how many clear readings recover it.
/// </summary>
public sealed record PaceShortfallParameters(IReadOnlyList<(string Severity, double Beds)> GapBeds, int MinimumTargetBeds, int Persistence, int RecoveryObservations)
{
    public const string EntityType = "LeasingPace";
    public const string MetricCode = "LEASING_PACE_GAP_BEDS";

    public static readonly IReadOnlyList<(string, double)> DefaultGapBeds = [(SeverityLadder.Moderate, 10), (SeverityLadder.High, 25), (SeverityLadder.Critical, 50)];
    public const int DefaultMinimumTargetBeds = 20;
    public const int DefaultPersistence = 3;
    public const int DefaultRecoveryObservations = 2;

    public static PaceShortfallParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("gapBeds", out var g) ? g : default;
        return new(ParameterJson.Ladder(ladder, DefaultGapBeds).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "minimumTargetBeds", DefaultMinimumTargetBeds)),
            Math.Clamp(ParameterJson.Int(root, "persistence", DefaultPersistence), 1, 8), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", DefaultRecoveryObservations)));
    }
}

/// <summary>
/// LEAS-004, leasing pace shortfall (plan Appendix A). The expectation is last year's pace: net leased beds the property had at the same days before the previous term started, scaled by this year's
/// target over last year's. The gap is that expectation less net leased beds now. It is a finding only when the newest <see cref="PaceShortfallParameters.Persistence"/> weekly snapshots <i>all</i>
/// show a gap that reaches a rung, and its severity is the rung the <i>smallest</i> of those gaps reaches, so a single dip never raises one and a closing gap lowers it. Ratio of sums, never an average
/// of ratios; no previous-year snapshot means no expectation and no finding (never a zero). One finding per property and term. Pure.
/// </summary>
public static class PaceShortfall
{
    public const string RuleCode = "LEAS-004";

    /// <summary>Last year's net leased beds scaled to this year's target, to a whole bed (halves away from zero, as SQL ROUND does). Null when there is nothing to scale.</summary>
    public static int? ExpectedBeds(int? priorNet, int? priorTarget, int target)
    {
        if (priorNet is not { } n || priorTarget is not { } t || t <= 0) return null;
        return (int)Math.Round((decimal)n * target / t, 0, MidpointRounding.AwayFromZero);
    }

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<PaceSnapshotRow> rows, PaceShortfallParameters p)
    {
        var found = new List<Observation>();
        foreach (var property in rows.GroupBy(r => r.PropertyCode, StringComparer.Ordinal))
        {
            var recent = property.Where(r => r.Rank >= 1 && r.Rank <= p.Persistence).OrderBy(r => r.Rank).ToList();
            if (recent.Count < p.Persistence || recent.Select(r => r.Rank).Distinct().Count() != p.Persistence) continue;
            if (recent.Any(r => r.TargetBeds < p.MinimumTargetBeds)) continue;
            var gaps = new List<int>();
            var complete = true;
            foreach (var r in recent)
            {
                if (ExpectedBeds(r.PriorNetLeasedBeds, r.PriorTargetBeds, r.TargetBeds) is not { } expected) { complete = false; break; }
                gaps.Add(expected - r.NetLeasedBeds);
            }
            if (!complete) continue;

            var smallest = gaps.Min();
            var severity = ParameterJson.SeverityFor(p.GapBeds, smallest);
            if (severity is null) continue;
            var latest = recent[0];
            var expectedNow = ExpectedBeds(latest.PriorNetLeasedBeds, latest.PriorTargetBeds, latest.TargetBeds)!.Value;
            var threshold = p.GapBeds.Where(r => r.Severity == severity).Select(r => r.Beds).First();
            var n = p.Persistence.ToString(CultureInfo.InvariantCulture);
            var evidence = new List<EvidenceItem>
            {
                new(PaceShortfallParameters.MetricCode, 1, $"Smallest gap to last year's pace over the last {n} weekly readings", smallest, (decimal)threshold, null, latest.NetLeasedBeds, expectedNow, "BEDS",
                    latest.TermCode, "Compared with the same point before last year's term, scaled to this year's target; it assumes last year's pace was the right pace."),
                new(PaceShortfallParameters.MetricCode, 1, "Net leased beds now and the beds last year's pace expects", latest.NetLeasedBeds, expectedNow, null, latest.NetLeasedBeds, expectedNow, "BEDS", latest.TermCode, null),
            };
            found.Add(new Observation(RuleSignature.Of(RuleCode, PaceShortfallParameters.EntityType, latest.PropertyCode, latest.TermCode), PaceShortfallParameters.EntityType, latest.PropertyCode, latest.PropertyCode,
                latest.PropertyPublicId, latest.PropertyKey, severity,
                $"Leasing pace at {latest.PropertyName} is {smallest.ToString(CultureInfo.InvariantCulture)} beds behind last year's",
                $"For the last {n} weekly readings of {latest.TermCode} the property has been at least {smallest.ToString(CultureInfo.InvariantCulture)} beds short of last year's pace: {latest.NetLeasedBeds.ToString(CultureInfo.InvariantCulture)} net leased against {expectedNow.ToString(CultureInfo.InvariantCulture)} expected; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {threshold.ToString("0", CultureInfo.InvariantCulture)}.",
                evidence));
        }
        return found;
    }
}
