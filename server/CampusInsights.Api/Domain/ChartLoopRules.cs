namespace CampusInsights.Api.Domain;

/// <summary>Phase 27 C7. The events the chart-to-action loop counts. Codes only: nothing here names a person, an action, a finding or a property.</summary>
public static class ChartLoopEvents
{
    public const string Shown = "RECOMMENDATION_SHOWN", Watched = "WATCH_STARTED", Verdict = "VERDICT", Feedback = "FEEDBACK";
    public static readonly IReadOnlyList<string> All = [Shown, Watched, Verdict, Feedback];
}

public sealed record LoopCount(string EventCode, string ReasonCode, int Total);

public sealed record LoopMeasure(string Code, int Total);

public sealed record LoopGap(string Measure, string Reason);

/// <summary>The loop report as plain numbers. A ratio is a ratio of sums and has no value (never 0) when its denominator is 0.</summary>
public sealed record LoopReport(int Shown, int Watched, double? WatchesPerRecommendation, IReadOnlyList<LoopMeasure> Verdicts, double? RecoveryRate, double? AverageDaysToRecovery,
    IReadOnlyList<LoopMeasure> Feedback, double? UsefulRate, IReadOnlyList<LoopGap> NotMeasured);

public static class ChartLoopReportRules
{
    public const int DefaultDays = 30;

    /// <summary>What section 15 of the design asks for and this build cannot count yet, with the reason, so a blank is never read as zero.</summary>
    public static readonly IReadOnlyList<LoopGap> NotMeasured =
    [
        new("Chart insight engagement", "Opening an observation is not sent to the server."),
        new("Recommendation edited or dismissed", "Only a saved, watched action is counted; an ignored or reworded step leaves no record."),
        new("Time to acknowledge, recurrence, false positives", "These need the finding link, which an action does not have (completing an action never closes a finding)."),
        new("Unsupported-cause rate", "Measured on the fixed evaluation set (docs/ai-evaluation.md), not from live use."),
        new("Data trust incidents", "Not joined to recommendations yet."),
    ];

    public static LoopReport Build(IReadOnlyList<LoopCount> counts, double? averageDaysToRecovery)
    {
        int Sum(string ev) => counts.Where(c => c.EventCode == ev).Sum(c => c.Total);
        var shown = Sum(ChartLoopEvents.Shown);
        var watched = Sum(ChartLoopEvents.Watched);
        var verdicts = Group(counts, ChartLoopEvents.Verdict, [OutcomeVerdicts.Recovered, OutcomeVerdicts.Improving, OutcomeVerdicts.NoChange, OutcomeVerdicts.Worse, OutcomeVerdicts.Unknown]);
        var feedback = Group(counts, ChartLoopEvents.Feedback, OutcomeFeedback.Reasons);
        // Recovery is judged only on verdicts that could be measured: an UNKNOWN verdict is neither a recovery nor a failure.
        var measured = verdicts.Where(v => v.Code != OutcomeVerdicts.Unknown).Sum(v => v.Total);
        var recovered = verdicts.First(v => v.Code == OutcomeVerdicts.Recovered).Total;
        var answered = feedback.Sum(f => f.Total);
        var helpful = feedback.First(f => f.Code == "HELPFUL").Total;
        return new LoopReport(shown, watched, shown == 0 ? null : (double)watched / shown, verdicts, measured == 0 ? null : (double)recovered / measured,
            recovered == 0 ? null : averageDaysToRecovery, feedback, answered == 0 ? null : (double)helpful / answered, NotMeasured);
    }

    private static IReadOnlyList<LoopMeasure> Group(IReadOnlyList<LoopCount> counts, string ev, IReadOnlyList<string> codes) =>
        codes.Select(code => new LoopMeasure(code, counts.Where(c => c.EventCode == ev && c.ReasonCode == code).Sum(c => c.Total))).ToList();

    /// <summary>Reason codes the counter accepts for an event; anything else is not counted.</summary>
    public static bool Accepts(string ev, string reason) => ev switch
    {
        ChartLoopEvents.Shown or ChartLoopEvents.Watched => reason.Length == 0,
        ChartLoopEvents.Verdict => reason is OutcomeVerdicts.Recovered or OutcomeVerdicts.Improving or OutcomeVerdicts.NoChange or OutcomeVerdicts.Worse or OutcomeVerdicts.Unknown,
        ChartLoopEvents.Feedback => OutcomeFeedback.IsReason(reason),
        _ => false,
    };
}
