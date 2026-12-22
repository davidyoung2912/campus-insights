namespace CampusInsights.Api.Domain;

public sealed class AssignmentFact
{
    public string SeverityCode { get; set; } = "";
    public DateTime AssignedAtUtc { get; set; }
    public DateTime? AcknowledgedAtUtc { get; set; }
}

public sealed class CommMeasureFacts
{
    public int OpenExceptions { get; set; }
    public int OwnedExceptions { get; set; }
    public int NoticesSent { get; set; }
    public int ActionNoticesSent { get; set; }
    public int PeopleTold { get; set; }
    public int QuestionsAsked { get; set; }
    public int QuestionsAnswered { get; set; }
}

/// <summary>A process measure. A null value is unavailable, never zero. Unit is RATIO, HOURS or COUNT.</summary>
public sealed record CommMeasure(string Code, string Label, string Definition, string Unit, decimal? Value, decimal Numerator, decimal Denominator);

/// <summary>Measures of how work moves (plan 8.4), each a ratio of sums. They describe the process and never rank people. Fixtures: docs/kpi-fixtures.md section 75.</summary>
public static class CommMeasures
{
    public const int DefaultDays = 30;
    public const int MaxDays = 90;

    public static IReadOnlyList<CommMeasure> Calculate(CommMeasureFacts f, IReadOnlyCollection<AssignmentFact> assignments, int days, DateTime nowUtc)
    {
        // Only assignments whose outcome is known count against the target: acknowledged, or past it.
        var judged = assignments.Select(a => (Due: ResponseTargets.DueAt(a.SeverityCode, a.AssignedAtUtc), a.AcknowledgedAtUtc))
            .Where(a => a.Due is not null && (a.AcknowledgedAtUtc is not null || a.Due < nowUtc)).ToList();
        var acknowledged = assignments.Where(a => a.AcknowledgedAtUtc is not null).ToList();
        var hours = acknowledged.Sum(a => (decimal)(a.AcknowledgedAtUtc!.Value - a.AssignedAtUtc).TotalHours);
        return
        [
            Of("OWNED_EXCEPTION_SHARE", "Open exceptions with an owner", "Open exceptions with a current owner divided by all open exceptions, now.", "RATIO", f.OwnedExceptions, f.OpenExceptions),
            Of("ACK_WITHIN_TARGET_SHARE", "Acknowledged within target", "Assignments acknowledged by their response time divided by those acknowledged or past it.", "RATIO",
                judged.Count(a => a.AcknowledgedAtUtc is { } at && at <= a.Due), judged.Count),
            Of("HOURS_TO_ACKNOWLEDGE", "Hours to acknowledge", "Clock hours from assignment to acknowledgement, summed, divided by acknowledged assignments.", "HOURS", hours, acknowledged.Count),
            Of("NOTICES_PER_PERSON_DAY", "Notices per person per day", "Notices in the app divided by people told times days in the period.", "COUNT", f.NoticesSent, (decimal)f.PeopleTold * days),
            Of("ACTION_NOTICE_SHARE", "Notices needing action", "Notices that ask for action divided by all notices in the app.", "RATIO", f.ActionNoticesSent, f.NoticesSent),
            Of("QUESTIONS_ANSWERED_SHARE", "Questions answered", "Questions asked in the period that have an answer divided by questions asked.", "RATIO", f.QuestionsAnswered, f.QuestionsAsked),
        ];
    }

    private static CommMeasure Of(string code, string label, string definition, string unit, decimal numerator, decimal denominator) =>
        new(code, label, definition, unit, denominator == 0 ? null : Math.Round(numerator / denominator, 4), Math.Round(numerator, 4), denominator);
}
