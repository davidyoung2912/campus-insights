namespace CampusInsights.Api.Domain;

/// <summary>One thing that took time: a label to group by (a kind or a property, never a person) and its length in days or hours.</summary>
public sealed class Span
{
    public string Label { get; set; } = "";
    public decimal Length { get; set; }
}

/// <summary>A count out of a total, for one group.</summary>
public sealed class Tally
{
    public string Label { get; set; } = "";
    public int Met { get; set; }
    public int Total { get; set; }
}

public sealed class SlackTallies
{
    public int Cards { get; set; }
    public int FailedCards { get; set; }
    public int RetriedCards { get; set; }
    public int Presses { get; set; }
    public int ActedPresses { get; set; }
    public int RefusedPresses { get; set; }
    public int LinkedPeople { get; set; }
    public int OptedOut { get; set; }
}

public sealed class HealthFacts
{
    public IReadOnlyList<Span> BlockedDays { get; set; } = [];
    public IReadOnlyList<Tally> QuestionsByDate { get; set; } = [];
    public IReadOnlyList<Span> DecisionDays { get; set; } = [];
    public IReadOnlyList<Tally> CycleSteps { get; set; } = [];
    public IReadOnlyList<Tally> CasesFromWarning { get; set; } = [];
    public IReadOnlyList<Tally> KnockOnsNotRelevant { get; set; } = [];
    public IReadOnlyList<Tally> Announcements { get; set; } = [];
    public IReadOnlyList<Span> IncidentHours { get; set; } = [];
    public IReadOnlyList<Span> ReplyHours { get; set; } = [];
    public IReadOnlyList<Span> PublicationHours { get; set; } = [];
    public SlackTallies Slack { get; set; } = new();
}

public sealed record HealthRow(string Label, decimal? Value, decimal Numerator, decimal Denominator);

/// <summary>A process measure with its groups. A null value is unavailable, never zero. Unit is RATIO, HOURS, DAYS or COUNT.</summary>
public sealed record HealthMeasure(string Code, string Label, string Definition, string Unit, decimal? Value, decimal Numerator, decimal Denominator, IReadOnlyList<HealthRow> Rows);

/// <summary>
/// How work moves across the apps (collaboration C10, plan 8.4). Every value is a ratio of sums or a count, computed once here. The groups are kinds and properties; no measure names or ranks
/// a person. Fixtures: docs/kpi-fixtures.md section 120.
/// </summary>
public static class CollaborationHealth
{
    public static IReadOnlyList<HealthMeasure> Calculate(HealthFacts f) =>
    [
        Mean("DAYS_BLOCKED", "Days blocked", "Days from a blocker being recorded to being cleared, or to now, summed and divided by blockers open or cleared in the period.", "DAYS", f.BlockedDays),
        Share("QUESTIONS_BY_DATE_SHARE", "Figure questions answered by date", "Questions on figures answered on or before their date, divided by those answered or past it.", f.QuestionsByDate),
        Mean("DECISION_AGE_DAYS", "Age of decisions", "Days from a decision being asked to being made, or to now while open, divided by requests in the period.", "DAYS", f.DecisionDays),
        Share("CYCLE_STEPS_ON_TIME_SHARE", "Cycle steps on time", "Cycle steps done on or before their date, divided by steps done or past their date.", f.CycleSteps),
        Share("CASES_FROM_WARNING_SHARE", "Cases started from a warning", "Cases opened from a finding, divided by cases opened from a finding or from a breach (an exception).", f.CasesFromWarning),
        Share("KNOCK_ON_NOT_RELEVANT_SHARE", "Knock-on alerts marked not relevant", "Alerts answered as not relevant, divided by alerts answered.", f.KnockOnsNotRelevant),
        Share("ANNOUNCEMENTS_CONFIRMED_SHARE", "Announcements confirmed", "Confirmations made, divided by confirmations asked for, on announcements in force in the period.", f.Announcements),
        Mean("HOURS_TO_FIRST_REPORT", "Incident time to first report", "Clock hours from an incident being declared to its first situation report, divided by incidents with a report.", "HOURS", f.IncidentHours),
        Mean("OUTSIDE_REPLY_HOURS", "Hours to answer outside", "Clock hours from a vendor's or partner's message to the reply, divided by messages that got one.", "HOURS", f.ReplyHours),
        Mean("OUTSIDE_ACKNOWLEDGE_HOURS", "Hours for outside to acknowledge", "Clock hours from publishing to acknowledgement, divided by publications acknowledged.", "HOURS", f.PublicationHours),
        Ratio("SLACK_FAILED_SHARE", "Slack cards that failed", "Simulated Slack cards failed or unconfirmed, divided by cards made.", "RATIO", f.Slack.FailedCards, f.Slack.Cards),
        Ratio("SLACK_RETRIED_SHARE", "Slack cards retried", "Simulated Slack cards that took more than one attempt, divided by cards made.", "RATIO", f.Slack.RetriedCards, f.Slack.Cards),
        Ratio("SLACK_REFUSED_SHARE", "Slack presses refused", "Button presses that changed nothing because they were not allowed or could not be done, divided by all presses.", "RATIO", f.Slack.RefusedPresses, f.Slack.Presses),
        new("SLACK_ACTED", "Items acted on from Slack", "Button presses that acknowledged or assigned an item, counted.", "COUNT", f.Slack.ActedPresses, f.Slack.ActedPresses, 1, []),
        Ratio("SLACK_OPT_OUT_SHARE", "Linked people with Slack turned off", "Linked people who turned a Slack notice off, divided by linked people, now.", "RATIO", f.Slack.OptedOut, f.Slack.LinkedPeople),
    ];

    private static decimal? Divide(decimal numerator, decimal denominator) => denominator == 0 ? null : Math.Round(numerator / denominator, 4);

    private static HealthMeasure Ratio(string code, string label, string definition, string unit, decimal numerator, decimal denominator, IReadOnlyList<HealthRow>? rows = null) =>
        new(code, label, definition, unit, Divide(numerator, denominator), Math.Round(numerator, 4), denominator, rows ?? []);

    private static HealthMeasure Mean(string code, string label, string definition, string unit, IReadOnlyList<Span> spans) =>
        Ratio(code, label, definition, unit, spans.Sum(s => s.Length), spans.Count,
            spans.GroupBy(s => s.Label).Where(g => g.Key.Length > 0).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new HealthRow(g.Key, Divide(g.Sum(s => s.Length), g.Count()), Math.Round(g.Sum(s => s.Length), 4), g.Count())).ToList());

    private static HealthMeasure Share(string code, string label, string definition, IReadOnlyList<Tally> tallies) =>
        Ratio(code, label, definition, "RATIO", tallies.Sum(t => t.Met), tallies.Sum(t => t.Total),
            tallies.Where(t => t.Label.Length > 0).GroupBy(t => t.Label).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new HealthRow(g.Key, Divide(g.Sum(t => t.Met), g.Sum(t => t.Total)), g.Sum(t => t.Met), g.Sum(t => t.Total))).ToList());
}
