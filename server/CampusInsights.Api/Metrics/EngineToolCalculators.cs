using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/tool-fixtures.md).</summary>
public static class EngineToolParameters
{
    /// <summary>The limits tried, as shares of the watch's own.</summary>
    public static readonly IReadOnlyList<decimal> ThresholdSteps = [0.8m, 0.9m, 1m, 1.1m, 1.2m];

    /// <summary>Examples of what a trigger found.</summary>
    public const int Examples = 5;

    /// <summary>Rows a table lists at most.</summary>
    public const int ListLimit = 20;
}

/// <summary>Arithmetic of the engine page and finding tools, over what the page's own service returned. A figure that cannot be worked out has no value, never 0.</summary>
public static partial class ToolCalculators
{
    private static string Stamp(DateTime at) => Day(DateOnly.FromDateTime(at));

    public static ToolResultData ThresholdFinder(WatchedAutomation? automation, IReadOnlyList<WatchedValue> values, ToolChooserData chooser)
    {
        const string basis = "Each property is checked once for each of the latest whole months, as the dry run does. A hidden or missing figure never counts.";
        if (automation is null)
            return Insight("auto-threshold", NoInputs, [], basis, "No saved watch to try. Start one from DataScope.", choosers: [chooser]);
        var watch = automation.Watch;
        var rows = EngineToolParameters.ThresholdSteps.Select(step =>
        {
            var limit = watch.Threshold * step;
            var hits = values.Where(v => Domain.DataScope.WatchRules.Breached(watch with { Threshold = limit }, v.Value)).ToList();
            var label = Domain.DataScope.WatchRules.Label(watch with { Threshold = limit }) + (step == 1m ? " (as saved)" : "");
            return Row(step.ToString(CultureInfo.InvariantCulture), label, "COUNT", hits.Count, hits.Select(h => h.PropertyKeyText).Distinct().Count());
        }).ToList();
        var asSaved = values.Count(v => Domain.DataScope.WatchRules.Breached(watch, v.Value));
        return Insight("auto-threshold", NoInputs, [Fact("asSaved", "Would have fired as saved", "COUNT", asSaved)], basis,
            $"{automation.Title} would have fired {N0(asSaved)} times in {N0(AutomationRules.DryRunDays)} days.",
            new ToolTableData("At limits around its own", ["Times", "Properties"], rows), choosers: [chooser]);
    }

    public static ToolResultData TriggerCheck(string trigger, IReadOnlyList<TriggerHit> hits, ToolChooserData chooser)
    {
        var rows = hits.GroupBy(h => h.PropertyName, StringComparer.Ordinal).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
            .Take(EngineToolParameters.ListLimit).Select(g => Row(g.Key, g.Key, "COUNT", g.Count())).ToList();
        var examples = hits.OrderByDescending(h => h.AtUtc).Take(EngineToolParameters.Examples).Select(h => $"{h.PropertyName}: {h.SourceText}").ToList();
        return Insight("auto-trigger", NoInputs,
            [Fact("times", "Times found", "COUNT", hits.Count), Fact("properties", "Properties", "COUNT", hits.Select(h => h.PropertyName).Distinct().Count())],
            $"What the trigger found in the last {N0(AutomationRules.DryRunDays)} days at your properties. Nothing is composed, saved or switched on.",
            hits.Count == 0 ? $"{trigger}: nothing found." : $"{trigger}: found {N0(hits.Count)} times.",
            rows.Count == 0 ? null : new ToolTableData("By property", ["Times"], rows), choosers: [chooser],
            draft: examples.Count == 0 ? null : Lines(["Latest found:"], examples));
    }

    public static ToolResultData PredictionRange(PredictionData? prediction, PredictedSubjectData? subject, IReadOnlyList<ToolChooserData> choosers)
    {
        const string basis = "The typical miss on past periods, set each side of the figure. It is not a confidence interval or a promise.";
        if (prediction is null || subject is null)
            return Insight("prediction-range", NoInputs, [], basis,
                prediction?.WithheldReason is { } why ? $"{prediction.Title} is withheld: {why}" : "No prediction to show.", choosers: choosers);
        var value = (decimal)subject.Value;
        // A relative limit means the miss is a share of the figure.
        decimal? miss = prediction.RelativeLimit
            ? prediction.RelativeMiss is { } share ? Math.Abs(value * (decimal)share) : null
            : (decimal?)prediction.TypicalMiss;
        var unit = prediction.Unit;
        return Insight("prediction-range", NoInputs,
            [Fact("value", "Predicted", unit, value), Fact("miss", "Typical miss", unit, miss), Fact("low", "Lower", unit, value - miss), Fact("high", "Higher", unit, value + miss), Fact("tests", "Past periods tried", "COUNT", prediction.Tests)],
            basis, miss is null ? $"{subject.Subject} has no record of past misses, so there is no range." : $"{prediction.Title} for {subject.Subject}, with its typical miss each side.",
            choosers: choosers);
    }

    private static ToolResultData NoSeason(string code, string basis) => Insight(code, NoInputs, [], basis, "No season is being held.");

    public static ToolResultData SeasonGap(SeasonRunData? run)
    {
        const string basis = "The seeded path is what happens with nothing chosen. The difference is the season's own simulation, not evidence about a real choice.";
        if (run is null) return NoSeason("season-gap", basis);
        var rows = run.Properties.Select(p => Row(p.PropertyId.ToString("N"), $"{p.PropertyName}: rent {N1(p.RentPercent)}%, concession {N0(p.Concession)}, follow-up {N0(p.FollowUp)}, extra hours {N0(p.ExtraHours)}",
            "COUNT", p.SeededLeases, p.SimulatedLeases, p.SimulatedLeases - p.SeededLeases)).ToList();
        var seeded = run.Properties.Sum(p => p.SeededLeases);
        var simulated = run.Properties.Sum(p => p.SimulatedLeases);
        return Insight("season-gap", NoInputs,
            [Fact("seeded", "Leases on the seeded path", "COUNT", seeded), Fact("simulated", "Leases in the season", "COUNT", simulated), Fact("gap", "Difference", "COUNT", simulated - seeded),
                Fact("rent", "Annual rent difference", "CURRENCY", run.Properties.Sum(p => p.AnnualRentDifference))],
            basis, $"{N0(simulated)} leases against {N0(seeded)} on the seeded path after {N0(run.WeekNo)} of {N0(run.TotalWeeks)} weeks.",
            new ToolTableData("Leases by property and choices", ["Seeded", "Season", "Difference"], rows), currency: "USD");
    }

    public static ToolResultData SeasonCost(SeasonRunData? run)
    {
        const string basis = "Costs the season has booked in the weeks played. A cost is shown by the property, not tied to one lever.";
        if (run is null) return NoSeason("season-cost", basis);
        var rows = run.Properties.Select(p => Row(p.PropertyId.ToString("N"), p.PropertyName, "CURRENCY", p.ConcessionCost, p.LeasingCost, p.OtherCost, p.ConcessionCost + p.LeasingCost + p.OtherCost)).ToList();
        var total = run.Properties.Sum(p => p.ConcessionCost + p.LeasingCost + p.OtherCost);
        return Insight("season-cost", NoInputs,
            [Fact("total", "Cost so far", "CURRENCY", total), Fact("concession", "Concessions", "CURRENCY", run.Properties.Sum(p => p.ConcessionCost)), Fact("leasing", "Leasing", "CURRENCY", run.Properties.Sum(p => p.LeasingCost))],
            basis, $"{Money(total, "USD")} over {N0(run.WeekNo)} weeks.", new ToolTableData("Cost by property", ["Concession", "Leasing", "Other", "All"], rows), currency: "USD");
    }

    public static ToolResultData ValueQuarterSummary(ValueRecordData record, IReadOnlyDictionary<string, string> choices)
    {
        var (quarter, chooser) = Keyed(record.Quarters, choices, "quarter", "Quarter", q => q.Quarter, q => q.Quarter);
        if (quarter is null) return Insight("value-quarter", NoInputs, [], record.Basis, "Nothing has been found yet.", choosers: [chooser]);
        return Insight("value-quarter", NoInputs,
            [Fact("found", "Findings", "COUNT", quarter.Found), Fact("acted", "Acted on", "COUNT", quarter.Acted), Fact("measured", "Measured", "CURRENCY", quarter.MeasuredAmount),
                Fact("estimated", "Estimated", "CURRENCY", quarter.EstimatedAmount), Fact("unknown", "Not known", "COUNT", quarter.NotKnown)],
            record.Basis, $"{quarter.Quarter}: {N0(quarter.Acted)} of {N0(quarter.Found)} acted on.", currency: "USD", choosers: [chooser],
            draft: Lines([$"Value record, {quarter.Quarter}",
                $"Found {N0(quarter.Found)}, acted on {N0(quarter.Acted)}.",
                $"Measured: {Money(quarter.MeasuredAmount, "USD")} ({N0(quarter.MeasuredCount)} findings).",
                $"Estimated: {Money(quarter.EstimatedAmount, "USD")} ({N0(quarter.EstimatedCount)} findings).",
                $"Not known: {N0(quarter.NotKnown)} findings.",
                "Measured, estimated and not known are not added together."]));
    }

    public static ToolResultData ValueOpen(ValueRecordData record)
    {
        var open = record.Findings.Where(f => f.ActedDate is null && f.ClosedDate is null).OrderByDescending(f => f.FoundAmount).ThenBy(f => f.Subject, StringComparer.Ordinal).ToList();
        var rows = open.Take(EngineToolParameters.ListLimit)
            .Select((f, i) => Row(i.ToString(CultureInfo.InvariantCulture), $"{f.PropertyName}: {f.Title} ({f.Kind}, found {Day(f.FoundDate)})", "CURRENCY", f.FoundAmount)).ToList();
        var more = record.TotalFindings > record.Findings.Count ? $" Only the first {N0(record.Findings.Count)} of {N0(record.TotalFindings)} findings are read." : "";
        return Insight("value-open", NoInputs,
            [Fact("count", "Not acted on", "COUNT", open.Count), Fact("amount", "Amount as found", "CURRENCY", open.Sum(f => f.FoundAmount))],
            "Findings with no action recorded and not yet gone. The amount is as found, not a saving. Raise an action on the finding's review." + more,
            open.Count == 0 ? "Every finding has an action or has gone." : $"{N0(open.Count)} findings have no action.",
            rows.Count == 0 ? null : new ToolTableData("Largest first", ["As found"], rows), currency: "USD");
    }

    private static ToolResultData NoFinding(string code, string basis) => Insight(code, NoInputs, [], basis, "Open a finding first.");

    public static ToolResultData FindingDistance(MycroftFindingDetail? detail)
    {
        const string basis = "The evidence kept with the finding, as of when it was read. A piece with no limit is left out.";
        if (detail is null) return NoFinding("finding-distance", basis);
        var rows = detail.Evidence.Where(e => e.Actual is not null && e.Threshold is not null).OrderBy(e => e.Sequence)
            .Select(e => Row(e.Sequence.ToString(CultureInfo.InvariantCulture), e.Label, e.Unit, e.Actual, e.Threshold, e.Actual - e.Threshold)).ToList();
        return Insight("finding-distance", NoInputs, [Fact("pieces", "Pieces with a limit", "COUNT", rows.Count)], basis,
            rows.Count == 0 ? "This finding's evidence holds no limit to measure from." : $"{detail.Finding.Title}: actual less limit for each piece.",
            rows.Count == 0 ? null : new ToolTableData("Against the limit", ["Actual", "Limit", "Difference"], rows));
    }

    public static ToolResultData FindingDays(MycroftFindingDetail? detail, DateTime nowUtc)
    {
        const string basis = "Days since the finding was opened. Who was sent it is not listed; the people shown are those who wrote on it or were assigned.";
        if (detail is null) return NoFinding("finding-days", basis);
        var f = detail.Finding;
        var days = Math.Max(0, (int)(nowUtc - f.OpenedAtUtc).TotalDays);
        var history = detail.History.OrderBy(h => h.OccurredAtUtc).Select(h => $"{Stamp(h.OccurredAtUtc)}: {Code(h.ToState)}. {h.Reason}");
        var notes = detail.Notes.OrderBy(n => n.CreatedAtUtc)
            .Select(n => $"{Stamp(n.CreatedAtUtc)}: {Code(n.Kind)} by {n.AuthorName}{(n.AssigneeName is { } to ? $" to {to}" : "")}");
        return Insight("finding-days", NoInputs,
            [Fact("days", "Days open", "DAYS", days), Fact("occurrences", "Times seen", "COUNT", f.OccurrenceCount), Fact("notes", "Notes and hand-overs", "COUNT", detail.Notes.Count)],
            basis, $"{f.Title}: open {N0(days)} days, now {Code(f.State)}.",
            draft: Lines([$"{f.Title} ({Code(f.Severity)}, {Code(f.State)}), opened {Stamp(f.OpenedAtUtc)}"], history, notes));
    }
}
