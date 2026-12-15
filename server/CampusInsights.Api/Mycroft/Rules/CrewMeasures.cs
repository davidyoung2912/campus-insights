using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>One property's part of one Campus Crew measure: a numerator over a denominator (hours over accepted jobs for CRW-001). Counts and hours only: no company, worker or job is carried. The key never leaves the server.</summary>
public sealed record CrewMeasureSourceRow(Guid PropertyPublicId, string PropertyCode, string PropertyName, long PropertyKey, string MeasureCode, decimal Numerator, int Denominator);

/// <summary>One Campus Crew measure a monitor watches: which rule, which way is worse, the unit of the gap and the starting values. <b>All starting values are untuned</b> (docs/kpi-fixtures.md section 54h).</summary>
public sealed record CrewMeasureSpec(string MeasureCode, string RuleCode, string Title, bool HigherIsWorse, bool Hours, double[] Ladder, int Minimum, string Noun, string Basis);

public static class CrewMeasureSpecs
{
    private static readonly double[] Points = [15, 25, 40];
    public static readonly IReadOnlyList<CrewMeasureSpec> All =
    [
        new("CRW-001", "OPS-007", "Slower Campus Crew acceptance than its peers", true, true, [6, 12, 24], 8, "hours to accept a crew job offer",
            "Average hours from the offer to the company accepting it, over accepted jobs in the last 90 days."),
        new("CRW-002", "OPS-008", "More Campus Crew offers declined than its peers", true, false, Points, 10, "of answered crew offers declined",
            "Declined offers over offers the company answered, in the last 90 days."),
        new("CRW-003", "OPS-009", "Fewer Campus Crew jobs fixed first time than its peers", false, false, Points, 8, "of closed crew jobs accepted without rework",
            "Jobs accepted without being sent back, over jobs the property has closed, in the last 90 days."),
        new("CRW-005", "OPS-010", "More Campus Crew visits finished late than its peers", true, false, Points, 8, "of handed-over crew visits finished after the booked day",
            "Visits finished after the day they were booked for, over visits handed over, in the last 90 days. The booked day is the window, not a contract term."),
        new("CRW-006", "OPS-011", "Less complete Campus Crew evidence than its peers", false, false, Points, 8, "of handed-over crew visits with complete evidence",
            "Visits with every checklist item ticked and a before and an after sample picture, over visits handed over, in the last 90 days."),
        new("CRW-007", "OPS-012", "More expiring Campus Crew company documents than its peers", true, false, Points, 6, "of crew company documents ended or ending soon",
            "Documents that have ended or end within 30 days, over documents of the companies approved for the property."),
    ];

    public static CrewMeasureSpec? ForRule(string ruleCode) => All.FirstOrDefault(s => s.RuleCode == ruleCode);
}

/// <summary>The parameters of the six Campus Crew measure monitors. The measure comes from the rule code; the ladder, floor and recovery come from the rule's parameters, with the untuned defaults when absent.</summary>
public sealed record CrewMeasureParameters(CrewMeasureSpec Spec, IReadOnlyList<(string Severity, double Gap)> Ladder, int Minimum, int RecoveryObservations)
{
    public const string EntityType = "CrewMeasure";
    public const string MetricCode = "CREW_MEASURE_GAP";

    public static CrewMeasureParameters? Parse(string ruleCode, string json)
    {
        if (CrewMeasureSpecs.ForRule(ruleCode) is not { } spec) return null;
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("gap", out var g) ? g : default;
        var fallback = new[] { SeverityLadder.Moderate, SeverityLadder.High, SeverityLadder.Critical }.Zip(spec.Ladder, (s, v) => (s, v)).ToList();
        return new(spec, ParameterJson.Ladder(ladder, fallback).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "minimum", spec.Minimum)), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", 2)));
    }
}

/// <summary>
/// OPS-007 to OPS-012: a property whose Campus Crew measure is well on the worse side of the scope's own. Each is a ratio of sums over the properties with enough records (hours over accepted jobs for
/// CRW-001), so it asks "does this property do worse than its peers", not "is it outside an approved range" (none is configured). A property under the floor is not read (never a zero), one counted
/// property alone has no peers, and one finding is kept per property and measure. Evidence is counts and hours; it names no company or worker and says nothing about whose work or why. Pure.
/// </summary>
public static class CrewMeasureRule
{
    public static IReadOnlyList<Observation> Observe(IReadOnlyList<CrewMeasureSourceRow> rows, CrewMeasureParameters p)
    {
        var spec = p.Spec;
        var counted = rows.Where(r => r.MeasureCode == spec.MeasureCode && r.Denominator >= p.Minimum).ToList();
        if (counted.Count < 2) return [];
        var den = counted.Sum(r => (long)r.Denominator);
        if (den <= 0) return [];
        var scope = counted.Sum(r => r.Numerator) / den;
        var scale = spec.Hours ? 1m : 100m;
        var unit = spec.Hours ? "HOURS" : "POINTS";
        string Show(decimal v) => spec.Hours ? v.ToString("0.0", CultureInfo.InvariantCulture) + " hours" : (Math.Round(v * 1000m) / 10m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
        var gapWord = spec.Hours ? "hours" : "points";
        var found = new List<Observation>();
        foreach (var c in counted)
        {
            var value = c.Numerator / c.Denominator;
            var gap = (double)((spec.HigherIsWorse ? value - scope : scope - value) * scale);
            if (ParameterJson.SeverityFor(p.Ladder.Select(x => (x.Severity, x.Gap)).ToList(), gap) is not { } severity) continue;
            var threshold = p.Ladder.Where(x => x.Severity == severity).Select(x => x.Gap).First();
            var side = spec.HigherIsWorse ? "above" : "below";
            var evidence = new List<EvidenceItem>
            {
                new(CrewMeasureParameters.MetricCode, 1, $"{spec.MeasureCode} at the property, {gapWord} {side} the scope's", (decimal)gap, (decimal)threshold, scope, c.Numerator, c.Denominator, unit,
                    null, spec.Basis + " Compared with the other properties in the scope, not with an approved range."),
                new(CrewMeasureParameters.MetricCode, 1, "Scope value over the same records", scope, null, null, counted.Sum(r => r.Numerator), den, spec.Hours ? "HOURS" : "RATIO", null, null),
            };
            found.Add(new Observation(RuleSignature.Of(spec.RuleCode, CrewMeasureParameters.EntityType, c.PropertyCode, spec.MeasureCode), CrewMeasureParameters.EntityType, c.PropertyCode, c.PropertyCode,
                c.PropertyPublicId, c.PropertyKey, severity, $"{spec.Title} at {c.PropertyName}",
                $"{c.PropertyName} is at {Show(value)} ({spec.Noun}) against {Show(scope)} across {counted.Count.ToString(CultureInfo.InvariantCulture)} properties, {gap.ToString("0.0", CultureInfo.InvariantCulture)} {gapWord} {side}; {SeverityLadder.Label(severity).ToLowerInvariant()} starts at {threshold.ToString("0", CultureInfo.InvariantCulture)}. This says where it is worse, not whose work or why.",
                evidence));
        }
        return found;
    }

    /// <summary>The six measures per property from each property's offered jobs (with the company's documents counted for the properties it is approved for). Pure; counts and hours only.</summary>
    public static IReadOnlyList<CrewMeasureSourceRow> Build(IEnumerable<(Guid PublicId, string Code, string Name, long Key, IReadOnlyList<CrewJobFact> Jobs, IReadOnlyList<CrewDocumentFact> Docs)> properties, DateOnly today, int checklistTotal)
    {
        var rows = new List<CrewMeasureSourceRow>();
        foreach (var (id, code, name, key, jobs, docs) in properties)
        {
            void Add(string measure, decimal n, int d) { if (d > 0) rows.Add(new(id, code, name, key, measure, n, d)); }
            var accepted = jobs.Where(j => j.StatusCode == "ACCEPTED" && j.DecidedAtUtc is not null).ToList();
            Add("CRW-001", accepted.Sum(j => (decimal)(j.DecidedAtUtc!.Value - j.OfferedAtUtc).TotalHours), accepted.Count);
            var m2 = CrewPerformance.DeclineRate(jobs); Add("CRW-002", m2.Numerator, m2.Denominator);
            var m3 = CrewPerformance.FirstTimeFix(jobs); Add("CRW-003", m3.Numerator, m3.Denominator);
            var m5 = CrewPerformance.LateFinish(jobs); Add("CRW-005", m5.Numerator, m5.Denominator);
            var m6 = CrewPerformance.EvidenceCompleteness(jobs, checklistTotal); Add("CRW-006", m6.Numerator, m6.Denominator);
            var m7 = CrewPerformance.ComplianceExpiry(docs, today); Add("CRW-007", m7.Numerator, m7.Denominator);
        }
        return rows;
    }
}
