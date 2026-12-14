namespace CampusInsights.Api.Domain;

/// <summary>
/// Phase 27 C6. <b>All values are untuned starting values</b> (docs/kpi-fixtures.md section 28e). The gap is in percentage points (this year's pace less last year's at the same days before term start);
/// a negative gap is behind. A gap within <see cref="RecoveredWithinPoints"/> of zero or ahead is recovered; a move of at least <see cref="MovedByPoints"/> either way is improving or worse; anything
/// smaller is no change. <see cref="WindowDays"/> is used only when no playbook gives its own review days; <see cref="GraceDays"/> is how long a due check waits for a measurable value.
/// </summary>
public static class OutcomeParameters
{
    public const decimal RecoveredWithinPoints = 0.5m;
    public const decimal MovedByPoints = 1.0m;
    public const int WindowDays = 14;
    public const int GraceDays = 14;
    public const int DueBatch = 50;
}

public static class OutcomeVerdicts
{
    public const string Recovered = "RECOVERED", Improving = "IMPROVING", NoChange = "NO_CHANGE", Worse = "WORSE", Unknown = "UNKNOWN";
}

public static class OutcomeFeedback
{
    /// <summary>Reason codes for "was this useful". Codes only, so no free text is stored and nothing can name a person.</summary>
    public static readonly IReadOnlyList<string> Reasons = ["HELPFUL", "ALREADY_KNEW", "NOT_RELEVANT", "WRONG_STEP", "TOO_VAGUE", "OTHER"];
    public static bool IsReason(string? code) => code is not null && Reasons.Contains(code);
}

/// <summary>What a watch needs and what it says, as pure rules. The verdict is about the measure, never about the action: completing an action does not recover anything, and a recovery does not close an action.</summary>
public static class OutcomeRules
{
    public static bool IsRecovered(decimal gapPoints) => gapPoints >= -OutcomeParameters.RecoveredWithinPoints;

    /// <summary>A watch is worth starting only while there is a gap to close.</summary>
    public static bool NeedsWatch(decimal baselineGapPoints) => !IsRecovered(baselineGapPoints);

    /// <summary>The verdict for a gap now against the gap at the baseline. A higher gap (less behind, or further ahead) is better.</summary>
    public static string Verdict(decimal baselineGapPoints, decimal nowGapPoints)
    {
        if (IsRecovered(nowGapPoints)) return OutcomeVerdicts.Recovered;
        var moved = nowGapPoints - baselineGapPoints;
        if (moved >= OutcomeParameters.MovedByPoints) return OutcomeVerdicts.Improving;
        if (moved <= -OutcomeParameters.MovedByPoints) return OutcomeVerdicts.Worse;
        return OutcomeVerdicts.NoChange;
    }

    public static DateOnly ObserveOn(DateOnly baselineDate, int windowDays) => baselineDate.AddDays(Math.Clamp(windowDays, 1, 90));

    /// <summary>A due check with no measurable value waits, then records UNKNOWN (never a guess) once the grace has passed.</summary>
    public static bool GraceOver(DateOnly observeOn, DateOnly today) => today > observeOn.AddDays(OutcomeParameters.GraceDays);

    public static string Describe(string verdict, decimal baseline, decimal now) => verdict switch
    {
        OutcomeVerdicts.Recovered => $"Leasing pace is back within {OutcomeParameters.RecoveredWithinPoints:0.0} points of last year's ({Points(now)}; it was {Points(baseline)} when the action was drafted).",
        OutcomeVerdicts.Improving => $"The gap narrowed from {Points(baseline)} to {Points(now)}.",
        OutcomeVerdicts.Worse => $"The gap widened from {Points(baseline)} to {Points(now)}.",
        OutcomeVerdicts.NoChange => $"The gap is about where it was: {Points(baseline)} then, {Points(now)} now.",
        _ => "The measure could not be read at the end of the window, so there is no verdict. That is unknown, not unchanged.",
    };

    private static string Points(decimal v) => (v >= 0 ? "+" : "-") + Math.Abs(v).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " points";
}
