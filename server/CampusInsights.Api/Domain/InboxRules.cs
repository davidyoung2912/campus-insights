namespace CampusInsights.Api.Domain;

public static class InboxLanes
{
    public const string NeedsMe = "NEEDS_ME";
    public const string Waiting = "WAITING";
    public const string ComingUp = "COMING_UP";
    public const string Info = "INFO";
}

/// <summary>Where a live row came from. It decides the lane, the reason and the row actions.</summary>
public static class InboxSources
{
    public const string MyException = "MY_EXCEPTION";
    public const string MyAction = "MY_ACTION";
    public const string HelpingAction = "HELPING_ACTION";
    public const string QuestionForMe = "QUESTION_FOR_ME";
    public const string HandoffForMe = "HANDOFF_FOR_ME";
    public const string ApprovalForMe = "APPROVAL_FOR_ME";
    public const string FindingForMe = "FINDING_FOR_ME";
    public const string AskedQuestion = "ASKED_QUESTION";
    public const string OfferedHandoff = "OFFERED_HANDOFF";
    public const string GivenAction = "GIVEN_ACTION";
    public const string AssignedException = "ASSIGNED_EXCEPTION";
    public const string MyApprovalRequest = "MY_APPROVAL_REQUEST";
    public const string DutyForMe = "DUTY_FOR_ME";
    public const string DutySent = "DUTY_SENT";
    public const string DutyResult = "DUTY_RESULT";
    public const string TeamDuty = "TEAM_DUTY";
    public const string DeskHandoff = "DESK_HANDOFF";
    public const string LeadNext = "LEAD_NEXT";
    public const string TourException = "TOUR_EXCEPTION";
    public const string CaseOffer = "CASE_OFFER";
    /// <summary>A case I lead, or where it is my turn.</summary>
    public const string MyCase = "MY_CASE";
    public const string Blocking = "BLOCKING";
    public const string BlockedOn = "BLOCKED_ON";
    public const string FigureForMe = "FIGURE_FOR_ME";
    public const string AskedFigure = "ASKED_FIGURE";
}

public static class InboxRowActions
{
    public const string Acknowledge = "ACKNOWLEDGE";
    public const string Answer = "ANSWER";
    public const string Approve = "APPROVE";
    public const string Return = "RETURN";
    public const string HandOff = "HAND_OFF";
    public const string Snooze = "SNOOZE";
    public const string Unsnooze = "UNSNOOZE";
    public const string Remind = "REMIND";
    public const string MarkRead = "MARK_READ";
    public const string Open = "OPEN";
    public const string Done = "DONE";
}

/// <summary>A live record that may be a row. <see cref="OtherUserKey"/> (who it waits on) stays inside the server.</summary>
public sealed class InboxSource
{
    public string SourceCode { get; set; } = "";
    /// <summary>ACTION, EXCEPTION, FINDING, NOTE or APPROVAL.</summary>
    public string SubjectType { get; set; } = "";
    public Guid? SubjectId { get; set; }
    /// <summary>The question or hand-off itself, for answering or deciding it; otherwise the subject.</summary>
    public Guid? RowId { get; set; }
    public string Title { get; set; } = "";
    public string? Place { get; set; }
    public string? Severity { get; set; }
    public DateOnly? DueDate { get; set; }
    public DateTime? AssignedAtUtc { get; set; }
    public DateTime SinceUtc { get; set; }
    public bool Acknowledged { get; set; }
    /// <summary>People waiting on the reader for this row.</summary>
    public int WaitingCount { get; set; }
    public string? WithName { get; set; }
    public long? OtherUserKey { get; set; }
    /// <summary>A hand-off's duty code, state and returned reason.</summary>
    public string? DutyCode { get; set; }
    public string? StatusCode { get; set; }
    public string? Note { get; set; }
    public string Route { get; set; } = "";
}

/// <summary>An unread bell row.</summary>
public sealed class InboxNotice
{
    public Guid NotificationId { get; set; }
    public string TypeCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? Route { get; set; }
    public Guid? SubjectId { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}

public sealed record InboxSnooze(string SubjectType, Guid SubjectId, DateTime UntilUtc);

public sealed record InboxRow(
    string Lane, string SourceCode, string SubjectType, Guid? SubjectId, Guid? RowId, string Title, string? Place, string? Severity, DateOnly? DueDate, DateTime? DueAtUtc,
    DateTime SinceUtc, int WaitingCount, string? WithName, string Reason, string Route, IReadOnlyList<string> Actions, IReadOnlyList<Guid> NotificationIds, DateTime? SnoozedUntilUtc);

public sealed record InboxLists(IReadOnlyList<InboxRow> NeedsMe, IReadOnlyList<InboxRow> Waiting, IReadOnlyList<InboxRow> ComingUp, IReadOnlyList<InboxRow> Info, IReadOnlyList<InboxRow> Snoozed);

/// <summary>
/// The inbox (MYW-01, 02, 03): read from the live records, never from messages. Every item lands in exactly one lane. A notice about something already listed is folded into that
/// row, and notices about one thing make one entry (ATT-02). Pure.
/// </summary>
public static class InboxRules
{
    /// <summary>An action of mine due later than this many days is Coming up. Starting value, untuned.</summary>
    public const int ComingUpDays = 7;
    /// <summary>The longest a row may be snoozed. Starting value, untuned.</summary>
    public const int MaxSnoozeDays = 14;

    private static readonly HashSet<string> Asking = new(StringComparer.Ordinal) { "ACTION_MENTION", "NOTE_MENTION", "ACTION_ESCALATED", "HANDOFF_RETURNED" };
    private static readonly string[] Severities = ["LOW", "MEDIUM", "HIGH", "CRITICAL"];

    public static int SeverityRank(string? severity) => severity == "MODERATE" ? 2 : Array.IndexOf(Severities, severity) + 1;

    public static InboxLists Build(IEnumerable<InboxSource> sources, IEnumerable<InboxNotice> notices, IEnumerable<InboxSnooze> snoozes,
        IReadOnlySet<string> remindedToday, bool mayWrite, DateOnly today, DateTime nowUtc)
    {
        var rows = sources.GroupBy(s => (s.SourceCode, s.RowId ?? s.SubjectId, s.Title, s.SinceUtc)).Select(g => Row(g.First(), remindedToday, mayWrite, today, nowUtc)).ToList();
        var bySubject = new Dictionary<Guid, int>();
        // A row the reader must act on takes the notices before a row they are only waiting on.
        foreach (var i in Enumerable.Range(0, rows.Count).OrderBy(i => rows[i].Lane == InboxLanes.Waiting ? 1 : 0))
            if (rows[i].SubjectId is { } id) bySubject.TryAdd(id, i);

        foreach (var group in notices.OrderByDescending(n => n.CreatedAtUtc).GroupBy(n => (Subject: n.SubjectId ?? n.NotificationId, Asks: Asking.Contains(n.TypeCode))))
        {
            var latest = group.First();
            var ids = group.Select(n => n.NotificationId).ToList();
            if (bySubject.TryGetValue(group.Key.Subject, out var at))
            {
                var row = rows[at];
                if (!group.Key.Asks || row.Lane == InboxLanes.Waiting) continue;
                rows[at] = row with
                {
                    Lane = InboxLanes.NeedsMe, Reason = NoticeReason(latest.TypeCode) + ". " + row.Reason, NotificationIds = [.. row.NotificationIds, .. ids],
                };
                continue;
            }
            rows.Add(new InboxRow(group.Key.Asks ? InboxLanes.NeedsMe : InboxLanes.Info, "NOTICE:" + latest.TypeCode, "NOTICE", latest.SubjectId, latest.NotificationId,
                latest.Title, null, null, null, null, latest.CreatedAtUtc, group.Key.Asks ? 1 : 0, null,
                group.Key.Asks ? NoticeReason(latest.TypeCode) : ids.Count > 1 ? $"{ids.Count} updates. {latest.Summary}" : latest.Summary,
                latest.Route ?? "/alerts", [InboxRowActions.MarkRead], ids, null));
        }

        var until = snoozes.Where(s => s.UntilUtc > nowUtc).GroupBy(s => (s.SubjectType, s.SubjectId)).ToDictionary(g => g.Key, g => g.Max(s => s.UntilUtc));
        var snoozed = new List<InboxRow>();
        var live = new List<InboxRow>();
        foreach (var row in rows)
        {
            // A critical item is never hidden, even by an earlier snooze made when it was less severe.
            if (row.SubjectId is { } id && row.Severity != "CRITICAL" && row.Lane != InboxLanes.Waiting && until.TryGetValue((row.SubjectType, id), out var wake))
                snoozed.Add(row with { SnoozedUntilUtc = wake, Actions = [InboxRowActions.Unsnooze] });
            else live.Add(row);
        }

        List<InboxRow> Lane(string lane) => live.Where(r => r.Lane == lane).ToList();
        return new InboxLists(
            Lane(InboxLanes.NeedsMe).OrderBy(Due).ThenByDescending(r => SeverityRank(r.Severity)).ThenByDescending(r => r.WaitingCount).ThenBy(r => r.SinceUtc).ToList(),
            Lane(InboxLanes.Waiting).OrderBy(r => r.SinceUtc).ToList(),
            Lane(InboxLanes.ComingUp).OrderBy(Due).ThenBy(r => r.SinceUtc).ToList(),
            Lane(InboxLanes.Info).OrderByDescending(r => r.SinceUtc).ToList(),
            snoozed.OrderBy(r => r.SnoozedUntilUtc).ToList());
    }

    /// <summary>A response time is a moment; a due date lasts to the end of its day. Nothing due sorts last.</summary>
    private static DateTime Due(InboxRow row) => row.DueAtUtc ?? row.DueDate?.ToDateTime(TimeOnly.MaxValue, DateTimeKind.Utc) ?? DateTime.MaxValue;

    private static InboxRow Row(InboxSource s, IReadOnlySet<string> remindedToday, bool mayWrite, DateOnly today, DateTime nowUtc)
    {
        var dueAt = s.SourceCode == InboxSources.MyException && !s.Acknowledged && s.AssignedAtUtc is { } from && s.Severity is { } severity
            ? ResponseTargets.DueAt(severity, from) : null;
        var lane = s.SourceCode switch
        {
            InboxSources.AskedQuestion or InboxSources.OfferedHandoff or InboxSources.GivenAction or InboxSources.AssignedException or InboxSources.MyApprovalRequest => InboxLanes.Waiting,
            InboxSources.DutySent or InboxSources.BlockedOn or InboxSources.AskedFigure => InboxLanes.Waiting,
            InboxSources.MyCase when s.DueDate is null || s.DueDate > today.AddDays(ComingUpDays) => InboxLanes.ComingUp,
            InboxSources.DutyResult => InboxLanes.Info,
            InboxSources.HelpingAction => InboxLanes.ComingUp,
            InboxSources.MyAction or InboxSources.TeamDuty or InboxSources.LeadNext when s.DueDate > today.AddDays(ComingUpDays) => InboxLanes.ComingUp,
            _ => InboxLanes.NeedsMe,
        };

        var actions = new List<string>();
        var snooze = s.Severity != "CRITICAL" && s.SubjectId is not null;
        switch (s.SourceCode)
        {
            case InboxSources.MyException:
                if (!s.Acknowledged) actions.Add(InboxRowActions.Acknowledge);
                actions.Add(InboxRowActions.Return);
                if (mayWrite) actions.Add(InboxRowActions.HandOff);
                break;
            case InboxSources.MyAction: if (mayWrite) actions.Add(InboxRowActions.HandOff); break;
            case InboxSources.HelpingAction: actions.Add(InboxRowActions.Open); break;
            case InboxSources.QuestionForMe: actions.Add(InboxRowActions.Answer); break;
            case InboxSources.HandoffForMe: actions.AddRange([InboxRowActions.Approve, InboxRowActions.Return]); snooze = false; break;
            case InboxSources.ApprovalForMe: actions.Add(InboxRowActions.Open); snooze = false; break;
            case InboxSources.FindingForMe: actions.Add(InboxRowActions.Acknowledge); break;
            case InboxSources.DutyForMe:
                actions.AddRange([s.StatusCode == DutyHandoffRules.Accepted ? InboxRowActions.Done : InboxRowActions.Acknowledge, InboxRowActions.Return]);
                snooze = false;
                break;
            case InboxSources.DutySent or InboxSources.DutyResult: snooze = false; break;
            case InboxSources.CaseOffer or InboxSources.Blocking or InboxSources.FigureForMe: actions.Add(InboxRowActions.Open); snooze = false; break;
            // No reminder or snooze on these: both are kept by record types the inbox already knows.
            case InboxSources.MyCase or InboxSources.BlockedOn or InboxSources.AskedFigure: actions.Add(InboxRowActions.Open); snooze = false; break;
            case InboxSources.TeamDuty or InboxSources.DeskHandoff or InboxSources.LeadNext or InboxSources.TourException:
                actions.Add(InboxRowActions.Open);
                snooze = false;
                break;
            default:
                snooze = false;
                if (s.OtherUserKey is not null && !remindedToday.Contains(RemindKey(s.RowId ?? s.SubjectId))) actions.Add(InboxRowActions.Remind);
                break;
        }
        if (snooze) actions.Add(InboxRowActions.Snooze);

        var reason = s.SourceCode switch
        {
            InboxSources.MyException => s.Acknowledged ? "You own this exception" : dueAt is null ? "Yours to acknowledge" : dueAt < nowUtc ? "Response time missed" : $"Acknowledge by {dueAt:d MMM HH:mm} UTC",
            InboxSources.MyAction or InboxSources.TeamDuty or InboxSources.LeadNext => s.DueDate is not { } due ? "Assigned to you" : due < today ? $"Overdue since {due:d MMM}" : due == today ? "Due today" : $"Due {due:d MMM}",
            InboxSources.HelpingAction => "You are helping",
            InboxSources.QuestionForMe => $"{s.WithName} asked you",
            InboxSources.HandoffForMe => $"{s.WithName} wants to hand this to you",
            InboxSources.ApprovalForMe => $"{s.WithName} asked for approval",
            InboxSources.FindingForMe => "A finding for you to act on",
            InboxSources.MyApprovalRequest => "Waiting for an approver",
            InboxSources.DutyForMe => s.StatusCode == DutyHandoffRules.Accepted ? $"You accepted this from {s.WithName}" : $"{s.WithName} passed this to {ResponsibilityRules.Label(s.DutyCode ?? "")}",
            InboxSources.DutySent => s.StatusCode == DutyHandoffRules.Accepted ? $"{s.WithName} is working on it" : $"Sent to {s.WithName} ({ResponsibilityRules.Label(s.DutyCode ?? "")}), not yet accepted",
            InboxSources.DutyResult => s.StatusCode == DutyHandoffRules.Done ? $"{s.WithName} marked it done" : $"Returned by {s.WithName}: {s.Note}",
            InboxSources.DeskHandoff => $"Shift handoff from {s.WithName}",
            InboxSources.TourException => "A tour problem you own",
            InboxSources.CaseOffer => $"{s.WithName} wants you to lead this case",
            InboxSources.MyCase => s.DueDate is not { } next ? "Your case, no next date" : next < today ? $"Next step was due {next:d MMM}" : $"Next step {next:d MMM}",
            InboxSources.Blocking => $"{s.WithName} is waiting on you",
            InboxSources.BlockedOn => $"Blocked, waiting on {s.WithName} since {s.SinceUtc:d MMM}",
            InboxSources.FigureForMe => $"{s.WithName} asked about a figure",
            InboxSources.AskedFigure => $"Asked {s.WithName} since {s.SinceUtc:d MMM}",
            _ => $"With {s.WithName} since {s.SinceUtc:d MMM}",
        };
        return new InboxRow(lane, s.SourceCode, s.SubjectType, s.SubjectId, s.RowId ?? s.SubjectId, s.Title, s.Place, s.Severity, s.DueDate, dueAt, s.SinceUtc,
            s.WaitingCount, s.WithName, reason, s.Route, actions, [], null);
    }

    private static string NoticeReason(string type) => type switch
    {
        "ACTION_ESCALATED" => "Escalated to you",
        "HANDOFF_RETURNED" => "Your hand-off was returned",
        _ => "You were mentioned",
    };

    public static string RemindKey(Guid? rowId) => rowId?.ToString("D") ?? "";

    /// <summary>One reminder per item per business day (MYW-04).</summary>
    public static string RemindDedup(long userKey, Guid rowId, DateOnly today) => $"REMIND:{userKey}:{today:yyyyMMdd}:{rowId:D}";

    public static bool CanSnoozeUntil(DateTime untilUtc, DateTime nowUtc) => untilUtc > nowUtc && untilUtc <= nowUtc.AddDays(MaxSnoozeDays);
}
