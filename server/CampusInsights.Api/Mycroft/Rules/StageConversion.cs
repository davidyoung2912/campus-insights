using System.Globalization;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>A property's funnel counts over the cohort period (the same <c>sem.fnLeasingFunnel</c> the dashboards read). The key is internal.</summary>
public sealed record StageFunnelRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, int EligibleProspects, int ProspectsWithApplication, int EligibleApplications,
    int ApplicationsWithLease);

/// <summary>
/// The LEAS-008 and LEAS-009 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 28g): which stage the rule watches, the points below the scope's own rate that make each
/// severity, and the fewest cases past the stage's window worth a rate.
/// </summary>
public sealed record StageConversionParameters(string Stage, IReadOnlyList<(string Severity, double Points)> PointsBehind, int MinimumEligible, int RecoveryObservations)
{
    public const string EntityType = "StageConversion";
    public const string MetricCode = "LEASING_STAGE_CONVERSION";
    public static readonly IReadOnlyList<(string, double)> DefaultPointsBehind = [(SeverityLadder.Moderate, 10), (SeverityLadder.High, 20), (SeverityLadder.Critical, 30)];

    public static StageConversionParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var stage = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("stage", out var s) && s.ValueKind == System.Text.Json.JsonValueKind.String ? s.GetString() : null;
        var ladder = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("pointsBehind", out var g) ? g : default;
        return new(ConversionStages.All.Contains(stage ?? "") ? stage! : ConversionStages.ApplicationToLease, ParameterJson.Ladder(ladder, DefaultPointsBehind).Select(x => (x.Severity, x.Threshold)).ToList(),
            Math.Max(1, ParameterJson.Int(root, "minimumEligible", StageConversionDefaults.MinimumEligible)), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", 2)));
    }
}

/// <summary>
/// LEAS-008 (lead to application) and LEAS-009 (application to lease): a property whose stage conversion is well below the rate of the scope it sits in. The comparison is the scope's own ratio of
/// sums, so it asks "is this property behind its peers", not "is it below an approved range" (none is configured). Cases still inside the stage's window are left out by the funnel function, a
/// property with fewer than the minimum cases is not read (never a zero), and one finding is kept per property and stage. Pure.
/// </summary>
public static class StageConversion
{
    public const string LeadRuleCode = "LEAS-008";
    public const string LeaseRuleCode = "LEAS-009";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<StageFunnelRow> rows, StageConversionParameters p, string ruleCode)
    {
        var lead = p.Stage == ConversionStages.LeadToApplication;
        (int Eligible, int Converted) Of(StageFunnelRow r) => lead ? (r.EligibleProspects, r.ProspectsWithApplication) : (r.EligibleApplications, r.ApplicationsWithLease);
        var counted = rows.Where(r => Of(r).Eligible >= p.MinimumEligible).ToList();
        long eligible = counted.Sum(r => (long)Of(r).Eligible);
        if (counted.Count < 2 || eligible <= 0) return []; // one property has no peers to be behind
        var scope = (decimal)counted.Sum(r => (long)Of(r).Converted) / eligible;
        var words = ConversionStages.Words(p.Stage);
        var found = new List<Observation>();
        foreach (var r in counted)
        {
            var (n, k) = Of(r);
            var rate = (decimal)k / n;
            var points = (double)((scope - rate) * 100m);
            if (ParameterJson.SeverityFor(p.PointsBehind, points) is not { } severity) continue;
            var threshold = p.PointsBehind.Where(x => x.Severity == severity).Select(x => x.Points).First();
            var pct = (decimal v) => (Math.Round(v * 1000m) / 10m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
            var evidence = new List<EvidenceItem>
            {
                new(StageConversionParameters.MetricCode, 1, $"{char.ToUpperInvariant(words[0])}{words[1..]} conversion at the property, points below the scope's", (decimal)points, (decimal)threshold, scope, k, n, "POINTS",
                    null, "Compared with the other properties in the scope, not with an approved range; cases still inside the stage's window are left out."),
                new(StageConversionParameters.MetricCode, 1, "Scope conversion over the same cohort", scope, null, null, counted.Sum(x => (long)Of(x).Converted), eligible, "RATIO", null, null),
            };
            found.Add(new Observation(RuleSignature.Of(ruleCode, StageConversionParameters.EntityType, r.PropertyCode, p.Stage), StageConversionParameters.EntityType, r.PropertyCode, r.PropertyCode,
                r.PropertyPublicId, r.PropertyKey, severity,
                $"{char.ToUpperInvariant(words[0])}{words[1..]} conversion at {r.PropertyName} is behind its peers",
                $"{r.PropertyName} converts {pct(rate)} of {n.ToString(CultureInfo.InvariantCulture)} cases from {words} against {pct(scope)} across {counted.Count.ToString(CultureInfo.InvariantCulture)} properties, {points.ToString("0.0", CultureInfo.InvariantCulture)} points below; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {threshold.ToString("0", CultureInfo.InvariantCulture)}. This says where it is lower, not why.",
                evidence));
        }
        return found;
    }
}
