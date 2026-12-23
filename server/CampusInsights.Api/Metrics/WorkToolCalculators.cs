using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values of the Work tools, untuned.</summary>
public static class WorkToolParameters
{
    /// <summary>Days back the completion rate is taken over.</summary>
    public const int RateDays = 28;
    /// <summary>Days ahead counted as due soon.</summary>
    public const int SoonDays = 7;
    /// <summary>Days a new due date starts at, past the current one.</summary>
    public const int DefaultMoveDays = 7;
    /// <summary>Records read in full by a tool that needs each one.</summary>
    public const int DetailRead = 30;
    /// <summary>Pages of actions or exceptions read at most.</summary>
    public const int ReadPages = 5;
    /// <summary>Lines listed in a tool's working before the rest are counted.</summary>
    public const int ListedLines = 15;
    /// <summary>Days without a recorded check before a unit is listed.</summary>
    public const int StaleCheckDays = 90;
    /// <summary>Days without a conversation before a place counts as quiet.</summary>
    public const int QuietDays = 30;
    /// <summary>Days ahead read from the horizon.</summary>
    public const int HorizonDays = 90;
    /// <summary>Days after a date in which other dates at the same place are listed.</summary>
    public const int KnockOnDays = 14;
    /// <summary>Weeks listed as the busiest ones.</summary>
    public const int CrunchWeeks = 6;
    /// <summary>Words above which a sentence is listed as long.</summary>
    public const int LongSentenceWords = 20;
    /// <summary>Messages of a conversation quoted in an action draft.</summary>
    public const int QuotedMessages = 3;
}

/// <summary>The words and counts of the Work tools. Pure; rows are already limited to the person's scope. Owners are listed by name and never ranked.</summary>
public static partial class ToolCalculators
{
    private const string NoAnchor = "No item to work on.";

    private static bool Done(ActionItem a) => a.StatusCode is Lifecycle.Completed or Lifecycle.Cancelled;

    private static bool Done(ExceptionSummary e) => e.StatusCode is Lifecycle.Resolved or Lifecycle.Dismissed;

    private static DateOnly Date(DateTime utc) => DateOnly.FromDateTime(utc);

    private static int Days(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber;

    private static IReadOnlyList<string> Some(IReadOnlyList<string> lines) =>
        lines.Count <= WorkToolParameters.ListedLines ? lines : [.. lines.Take(WorkToolParameters.ListedLines), $"And {lines.Count - WorkToolParameters.ListedLines} more."];

    private static string Text(IEnumerable<string> lines) => string.Join("\n", lines);

    private static ToolResultData Work(string code, IReadOnlyList<ToolFactData> facts, IReadOnlyList<string> working, string basis, string? summary = null, string? draft = null,
        ToolChooserData? chooser = null, ToolTableData? table = null, IReadOnlyList<ToolInputValueData>? inputs = null) =>
        new(code, false, null, inputs ?? [], facts, null, table, working, basis, summary, draft, chooser is null ? null : [chooser]);

    // ---- inbox ----

    private static bool Late(InboxRow r, DateOnly today, DateTime now) => r.DueDate < today || r.DueAtUtc < now;

    private static DateOnly? DueOn(InboxRow r) => r.DueDate ?? (r.DueAtUtc is { } at ? Date(at) : null);

    private static IEnumerable<InboxRow> InOrder(IEnumerable<InboxRow> rows, DateOnly today, DateTime now) =>
        rows.OrderByDescending(r => Late(r, today, now)).ThenBy(r => DueOn(r) ?? DateOnly.MaxValue).ThenBy(r => r.SinceUtc);

    public static ToolResultData ClearQueue(IReadOnlyList<InboxRow> needsMe, DateOnly today, DateTime now)
    {
        var ordered = InOrder(needsMe, today, now).ToList();
        return Work("inbox-clear",
        [
            Fact("needs", "Need you", "COUNT", needsMe.Count),
            Fact("late", "Late", "COUNT", needsMe.Count(r => Late(r, today, now))),
            Fact("soon", "Due within a week", "COUNT", needsMe.Count(r => !Late(r, today, now) && DueOn(r) is { } d && Days(today, d) <= WorkToolParameters.SoonDays)),
            Fact("oldest", "Longest waiting, days", "DAYS", needsMe.Count == 0 ? null : needsMe.Max(r => Days(Date(r.SinceUtc), today))),
        ], Some(ordered.Select(r => $"{r.Title}: {r.Reason}{(DueOn(r) is { } d ? $", due {Day(d)}" : "")}").ToList()),
            "The rows under Needs me in your inbox. Late ones come first, then by date, then by how long they have waited.",
            ordered.Count == 0 ? "Nothing needs you." : $"Start with {ordered[0].Title}.");
    }

    public static ToolResultData WeekPlan(IReadOnlyList<InboxRow> rows, DateOnly today, DateTime now)
    {
        var plan = new List<string>();
        var within = 0;
        for (var i = 0; i < WorkToolParameters.SoonDays; i++)
        {
            var day = today.AddDays(i);
            var due = InOrder(rows.Where(r => i == 0 ? Late(r, today, now) || DueOn(r) == day : !Late(r, today, now) && DueOn(r) == day), today, now).ToList();
            if (due.Count == 0) continue;
            within += due.Count;
            plan.Add(i == 0 ? $"Today, {Day(day)}" : Day(day));
            plan.AddRange(due.Select(r => $"- {r.Title}{(Late(r, today, now) ? " (late)" : "")}"));
        }
        var undated = rows.Count(r => DueOn(r) is null);
        return Work("week-plan",
        [
            Fact("due", "Due in seven days or late", "COUNT", within),
            Fact("undated", "With no date", "COUNT", undated),
        ], [], "Needs me and Coming up in your inbox, by due date. An item with no date is counted and not placed.",
            within == 0 ? "Nothing is due in the next seven days." : $"{within} to do in the next seven days.", plan.Count == 0 ? null : Text(plan));
    }

    public static ToolResultData AbsenceGap(IReadOnlyList<InboxRow> mine, IReadOnlyList<InboxRow> waiting, IReadOnlyList<AbsenceData> absences, DateOnly today, DateTime now, DateOnly from, DateOnly to)
    {
        const string basis = "Needs me and Coming up rows that are late or due in those days, what you are waiting on, and your cover dates. Set cover on the inbox page.";
        if (to < from)
            return Work("absence-gap", [Fact("due", "Due while away", "COUNT", null)], [], basis, "The last day is before the first.");
        var due = InOrder(mine.Where(r => Late(r, today, now) || DueOn(r) is { } d && d >= from && d <= to), today, now).ToList();
        var days = Days(from, to) + 1;
        var uncovered = Enumerable.Range(0, days).Select(from.AddDays).Count(d => !absences.Any(a => !a.Cancelled && a.StartDate <= d && a.EndDate >= d));
        return Work("absence-gap",
        [
            Fact("due", "Late or due while away", "COUNT", due.Count),
            Fact("waiting", "You are waiting on", "COUNT", waiting.Count),
            Fact("uncovered", "Days away with no cover set", "DAYS", uncovered),
        ], Some(due.Select(r => $"{r.Title}{(DueOn(r) is { } d ? $", due {Day(d)}" : "")}").ToList()), basis,
            uncovered == 0 ? "Cover is set for every day." : $"{uncovered} of {days} days have no cover set.");
    }

    // ---- actions ----

    public static ToolResultData WillFinish(IReadOnlyList<ActionItem> actions, DateOnly today, bool capped)
    {
        var open = actions.Where(a => !Done(a)).ToList();
        var finished = actions.Count(a => a.StatusCode == Lifecycle.Completed && a.CompletedAtUtc is { } at && Days(Date(at), today) is >= 0 and < WorkToolParameters.RateDays);
        var rate = finished * 7m / WorkToolParameters.RateDays;
        decimal? weeks = open.Count == 0 ? 0m : rate == 0 ? null : Math.Ceiling(open.Count / rate);
        var soon = open.Count(a => a.DueDate is { } d && Days(today, d) <= WorkToolParameters.RateDays);
        List<string> working = [$"{finished} completed in the last {WorkToolParameters.RateDays} days."];
        if (capped) working.Add("There are more actions than are read here, so these are of those read.");
        return Work("actions-finish",
        [
            Fact("open", "Open", "COUNT", open.Count),
            Fact("blocked", "Blocked", "COUNT", open.Count(a => a.StatusCode == Lifecycle.Blocked)),
            Fact("rate", "Completed a week", "NUMBER", Math.Round(rate, 1, MidpointRounding.AwayFromZero)),
            Fact("weeks", "Weeks to clear at that rate", "NUMBER", weeks, ZeroDenominator),
            Fact("soon", "Late or due in four weeks", "COUNT", soon),
        ], working, "Actions you can see in the page's property scope. The rate is what was completed, which says nothing about how large each one is.",
            weeks is null ? "Nothing was completed lately, so there is no rate to go by." : $"About {N0(weeks.Value)} weeks at the recent rate.");
    }

    public static ToolResultData ActionLoad(IReadOnlyList<ActionItem> actions, Guid me, DateOnly today, bool capped)
    {
        var mine = actions.Where(a => !Done(a) && (a.CreatedByUserId == me || a.AssignedToUserId == me)).ToList();
        int Bucket(ActionItem a) => a.DueDate is not { } d ? 4 : d < today ? 0 : Days(today, d) < 7 ? 1 : Days(today, d) < 14 ? 2 : 3;
        var rows = mine.GroupBy(a => a.AssignedToName ?? "Nobody").OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new ToolTableRowData(g.Key, g.Key, "COUNT", Enumerable.Range(0, 5).Select(i => (decimal?)g.Count(a => Bucket(a) == i)).ToList())).ToList();
        return Work("action-load",
        [
            Fact("open", "Open", "COUNT", mine.Count),
            Fact("nobody", "With nobody", "COUNT", mine.Count(a => a.AssignedToName is null)),
        ], capped ? ["There are more actions than are read here, so the counts are of those read."] : [],
            "Open actions you raised or are assigned to. Owners are listed by name. These are counts, not a measure of anyone.",
            mine.Count == 0 ? "You raised and hold no open action." : null,
            table: rows.Count == 0 ? null : new("Open actions by owner and due week", ["Late", "Next 7 days", "Days 8 to 14", "Later", "No date"], rows));
    }

    public static ToolResultData OverdueChase(IReadOnlyList<ActionItem> actions, DateOnly today, bool capped)
    {
        var late = actions.Where(a => !Done(a) && a.DueDate < today).OrderBy(a => a.DueDate).ThenBy(a => a.Title, StringComparer.Ordinal).ToList();
        var lines = late.Select(a => $"- {a.Title}{(a.PropertyName is null ? "" : $" ({a.PropertyName})")}: due {Day(a.DueDate!.Value)}, {Days(a.DueDate!.Value, today)} days ago, with {a.AssignedToName ?? "nobody"}").ToList();
        return Work("overdue-chase",
        [
            Fact("overdue", "Past their date", "COUNT", late.Count),
            Fact("oldest", "Furthest past, days", "DAYS", late.Count == 0 ? null : Days(late[0].DueDate!.Value, today)),
        ], capped ? ["There are more actions than are read here, so some may be missing."] : [],
            "Open actions you can see whose due date has passed, earliest first. Copy. Nothing is sent.",
            late.Count == 0 ? "No action is past its date." : null,
            late.Count == 0 ? null : Text(["These are past their date. Could you say where each stands?", .. lines]));
    }

    public static ToolResultData ActionWorked(ActionItem? action, ActionOutcome? outcome, DateOnly today, ToolChooserData chooser)
    {
        const string basis = "The watch on this action's measure. The verdict describes the measure, not whether the action caused it.";
        int? left = outcome is null || outcome.VerdictCode is not null ? null : Math.Max(0, Days(today, outcome.ObserveOnDate));
        return Work("action-worked",
        [
            Fact("baseline", "Gap when watching began, points", "NUMBER", outcome?.BaselineValue),
            Fact("verdict", "Gap when read, points", "NUMBER", outcome?.VerdictValue),
            Fact("left", "Days until it is read", "DAYS", left),
        ], outcome is null ? [] : [$"Watching {outcome.MetricCode} from {Day(outcome.BaselineDate)}, to be read on {Day(outcome.ObserveOnDate)}."], basis,
            action is null ? NoAnchor : outcome is null ? "This action is not being watched, so there is nothing to read." : outcome.VerdictText ?? $"Not read yet: due {Day(outcome.ObserveOnDate)}.", chooser: chooser);
    }

    public static ToolResultData DateMove(ActionItem? action, DateOnly? newDate, IReadOnlyList<string> waiting, ActionOutcome? outcome, DateOnly today, ToolChooserData chooser)
    {
        var moved = action?.DueDate is { } old && newDate is { } next ? Days(old, next) : (int?)null;
        List<string> working = [.. waiting.Select(w => $"Waiting on it: {w}")];
        if (outcome is { VerdictCode: null } && newDate is { } n && n > outcome.ObserveOnDate) working.Add($"The new date is after the measure is read on {Day(outcome.ObserveOnDate)}.");
        return Work("date-move",
        [
            Fact("moved", "Days the date moves", "DAYS", moved),
            Fact("left", "Days from today to the new date", "DAYS", action is null || newDate is null ? null : Days(today, newDate.Value)),
            Fact("waiting", "Items waiting on it", "COUNT", action is null ? null : waiting.Count),
        ], working, "The action's date, and the blocked actions and cases at its property that name it as what they wait on. Change the date on the action page.",
            action is null ? NoAnchor : action.DueDate is null ? "The action has no due date to move from." : newDate < today ? "The new date is in the past." : null,
            chooser: chooser);
    }

    public static ToolResultData StatusDraft(ActionItem? action, IReadOnlyList<BlockerData> blockers, ActionComment? last, DateOnly today, ToolChooserData chooser)
    {
        const string basis = "The action, what it is waiting on and the latest comment. Edit it, then add it as a comment on the action page. Nothing is sent.";
        if (action is null) return Work("status-draft", [], [], basis, NoAnchor, chooser: chooser);
        List<string> draft = [$"{action.Title}: {Words(action.StatusCode)}."];
        if (action.DueDate is { } due) draft.Add(due < today && !Done(action) ? $"It was due {Day(due)}, {Days(due, today)} days ago." : $"Due {Day(due)}.");
        draft.AddRange(blockers.Where(b => b.First).Select(b => $"Waiting on {b.OnTitle ?? b.OnName ?? b.Note ?? Words(b.Kind)}."));
        if (last is not null) draft.Add($"Last noted {Day(Date(last.CreatedAtUtc))}: {last.CommentText}");
        draft.Add("Next step: ");
        return Work("status-draft", [], [], basis, draft: Text(draft), chooser: chooser);
    }

    // ---- cases ----

    public static ToolResultData CaseAgeing(IReadOnlyList<CaseSummary> open, DateOnly today)
    {
        var rows = CaseRules.Stages.Where(s => s != CaseRules.Closed).Select(stage =>
        {
            var at = open.Where(c => c.Stage == stage).ToList();
            return new ToolTableRowData(stage, char.ToUpperInvariant(stage[0]) + Words(stage)[1..], "COUNT",
            [
                at.Count,
                at.Count == 0 ? null : at.Max(c => Days(Date(c.OpenedAtUtc), today)),
                at.Count(c => c.NextDate < today),
                at.Count(c => c.OpenBlockers > 0),
            ]);
        }).ToList();
        return Work("case-ageing",
        [
            Fact("open", "Open cases", "COUNT", open.Count),
            Fact("past", "Past their next date", "COUNT", open.Count(c => c.NextDate < today)),
        ], [], "Open cases you can see. Oldest is days since the case was opened, not days at that stage.",
            table: open.Count == 0 ? null : new("Open cases by stage", ["Open", "Oldest, days", "Past next date", "Blocked"], rows));
    }

    public static ToolResultData CaseStake(IReadOnlyList<CaseDetail> cases, int open)
    {
        var stated = cases.Where(c => c.StakeAmount is not null).ToList();
        List<string> working = [.. stated.GroupBy(c => c.CurrencyCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{Money(g.Sum(c => c.StakeAmount!.Value), g.Key)} over {g.Count()} cases")];
        working.AddRange(Some(stated.OrderByDescending(c => c.StakeAmount).Select(c => $"{c.Title}: {Money(c.StakeAmount!.Value, c.CurrencyCode)}{(c.StakeBasis is null ? "" : $", {c.StakeBasis}")}").ToList()));
        if (cases.Count < open) working.Add($"Only {cases.Count} of {open} open cases were read.");
        return Work("case-stake",
        [
            Fact("stated", "Cases with a stake stated", "COUNT", stated.Count),
            Fact("unstated", "Cases with none", "COUNT", cases.Count - stated.Count),
        ], working, "The stake a person wrote on each open case, added within a currency. It is not an estimate of loss.");
    }

    /// <summary>Days at each stage, from the stage moves in the case's timeline. The first stretch is the first stage of a case.</summary>
    public static IReadOnlyList<(string Stage, int Days)> StageDays(CaseDetail c, DateOnly today)
    {
        var total = new Dictionary<string, int>(StringComparer.Ordinal);
        var stage = CaseRules.Stages[0];
        var since = Date(c.OpenedAtUtc);
        void Add(DateOnly until) => total[stage] = total.GetValueOrDefault(stage) + Math.Max(0, Days(since, until));
        foreach (var move in c.Timeline.Where(t => t.Kind == "STAGE").OrderBy(t => t.AtUtc))
        {
            if (CaseRules.Stages.FirstOrDefault(s => move.Text.EndsWith(s, StringComparison.OrdinalIgnoreCase)) is not { } to) continue;
            Add(Date(move.AtUtc));
            (stage, since) = (to, Date(move.AtUtc));
        }
        if (stage != CaseRules.Closed) Add(c.ClosedAtUtc is { } closed ? Date(closed) : today);
        return CaseRules.Stages.Where(total.ContainsKey).Select(s => (s, total[s])).ToList();
    }

    public static ToolResultData CaseStages(CaseDetail? c, DateOnly today, ToolChooserData chooser)
    {
        var stages = c is null ? [] : StageDays(c, today);
        return Work("case-stages",
        [
            Fact("age", "Days open", "DAYS", c is null ? null : Days(Date(c.OpenedAtUtc), c.ClosedAtUtc is { } closed ? Date(closed) : today)),
            Fact("current", "Days at the current stage", "DAYS", c is null || c.Stage == CaseRules.Closed ? null : stages.FirstOrDefault(s => s.Stage == c.Stage).Days),
        ], stages.Select(s => $"{char.ToUpperInvariant(s.Stage[0])}{Words(s.Stage)[1..]}: {s.Days} days").ToList(),
            "Calendar days between the stage moves on the case's timeline. A stage returned to is added up.", c is null ? NoAnchor : null, chooser: chooser);
    }

    public static ToolResultData CaseSummaryText(CaseDetail? c, DateOnly today, ToolChooserData chooser)
    {
        const string basis = "What the case file says. Edit it, then paste it into a decision request. Nothing is sent.";
        if (c is null) return Work("case-summary", [], [], basis, NoAnchor, chooser: chooser);
        List<string> draft = [$"{c.Title} ({c.PropertyName})", $"Stage: {Words(c.Stage)}. Lead: {c.LeadName}. Open {Days(Date(c.OpenedAtUtc), today)} days."];
        if (c.Stands is not null) draft.Add($"Where it stands: {c.Stands}");
        draft.Add($"Cause: {(c.CauseUnknown ? "unknown" : c.Cause ?? "not stated")}");
        if (c.StakeAmount is { } stake) draft.Add($"At stake: {Money(stake, c.CurrencyCode)}{(c.StakeBasis is null ? "" : $" ({c.StakeBasis})")}");
        if (c.NextDate is { } next) draft.Add($"Next date: {Day(next)}{(c.TurnName is null ? "" : $", with {c.TurnName}")}");
        if (c.Links.Count > 0) draft.Add("Linked: " + string.Join("; ", c.Links.Select(l => l.Title)));
        draft.Add("Decision asked for: ");
        return Work("case-summary", [], [], basis, draft: Text(draft), chooser: chooser);
    }

    // ---- exceptions ----

    public static ToolResultData ExposureRanking(IReadOnlyList<ExceptionSummary> open, bool capped)
    {
        var stated = open.Where(e => e.EstimatedExposure is not null && e.CurrencyCode is not null).ToList();
        var byCurrency = stated.GroupBy(e => e.CurrencyCode!).OrderBy(g => g.Key, StringComparer.Ordinal).ToList();
        List<string> working = [.. byCurrency.Select(g => $"{Money((decimal)g.Sum(e => e.EstimatedExposure!.Value), g.Key)} stated over {g.Count()} exceptions")];
        working.AddRange(Some(byCurrency.SelectMany(g => g.OrderByDescending(e => e.EstimatedExposure))
            .Select(e => $"{e.Title}{(e.PropertyName is null ? "" : $" ({e.PropertyName})")}: {Money((decimal)e.EstimatedExposure!.Value, e.CurrencyCode!)}").ToList()));
        if (capped) working.Add("There are more exceptions than are read here.");
        return Work("exception-exposure",
        [
            Fact("stated", "With exposure stated", "COUNT", stated.Count),
            Fact("unstated", "With none", "COUNT", open.Count - stated.Count),
        ], working, "Open exceptions you can see, largest stated exposure first within each currency. An exception with none is not ranked as zero.");
    }

    public static ToolResultData Repeats(IReadOnlyList<ExceptionSummary> all, bool capped)
    {
        var groups = all.GroupBy(e => (What: e.MetricCode ?? e.Title, e.PropertyName)).Where(g => g.Count() > 1)
            .OrderByDescending(g => g.Count()).ThenBy(g => g.Key.What, StringComparer.Ordinal).ToList();
        List<string> working = [.. Some(groups.Select(g => $"{g.Key.What}{(g.Key.PropertyName is null ? "" : $" at {g.Key.PropertyName}")}: {g.Count()} times, {g.Count(e => !Done(e))} still open").ToList())];
        if (capped) working.Add("There are more exceptions than are read here.");
        return Work("exception-repeats",
        [
            Fact("repeats", "Repeating", "COUNT", groups.Count),
            Fact("within", "Exceptions in them", "COUNT", groups.Sum(g => g.Count())),
        ], working, "Exceptions you can see, open or closed, grouped by measure (or title) and property. A repeat can be opened as a case.",
            groups.Count == 0 ? "Nothing has been raised twice." : null);
    }

    public static ToolResultData Unowned(IReadOnlyList<ExceptionSummary> open, IReadOnlySet<Guid> withOpenAction, bool capped)
    {
        var rows = open.Where(e => e.OwnerName is null || !withOpenAction.Contains(e.ExceptionId)).OrderBy(e => e.DetectedAtUtc).ToList();
        List<string> working = [.. Some(rows.Select(e => $"{e.Title}{(e.PropertyName is null ? "" : $" ({e.PropertyName})")}: {(e.OwnerName is null ? "no owner" : "no open action")}").ToList())];
        if (capped) working.Add("There are more items than are read here, so an action may have been missed.");
        return Work("exception-unowned",
        [
            Fact("noOwner", "With no owner", "COUNT", open.Count(e => e.OwnerName is null)),
            Fact("noAction", "With no open action", "COUNT", open.Count(e => !withOpenAction.Contains(e.ExceptionId))),
        ], working, "Open exceptions you can see, earliest found first, against the open actions raised from them.",
            rows.Count == 0 ? "Every open exception has an owner and an action." : null);
    }

    public static ToolResultData ExceptionWaiting(ExceptionDetail? e, DateOnly today, ToolChooserData chooser)
    {
        var open = e?.Actions.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).ToList() ?? [];
        var next = open.Min(a => a.DueDate);
        List<string> working = [];
        if (e?.EstimatedExposure is { } amount && e.CurrencyCode is { } currency) working.Add($"Stated exposure: {Money(amount, currency)}");
        if (next is { } due) working.Add($"Earliest open action is due {Day(due)}.");
        return Work("exception-waiting",
        [
            Fact("days", "Days since it was found", "DAYS", e is null ? null : Days(Date(e.DetectedAtUtc), e.ResolvedAtUtc is { } at ? Date(at) : today)),
            Fact("actions", "Open actions", "COUNT", e is null ? null : open.Count),
        ], working, "The exception's own record. The exposure is the figure stated on it and does not grow with time.", e is null ? NoAnchor : null, chooser: chooser);
    }

    public static ToolResultData Similar(ExceptionDetail? e, IReadOnlyList<ExceptionSummary> others, IReadOnlyList<ActionItem> actions, bool capped, ToolChooserData chooser)
    {
        var ids = others.Select(o => o.ExceptionId).ToHashSet();
        var done = actions.Where(a => a.ExceptionId is { } id && ids.Contains(id) && a.StatusCode == Lifecycle.Completed).OrderByDescending(a => a.CompletedAtUtc).ToList();
        List<string> working = [.. Some(done.Select(a => $"{a.Title}{(a.PropertyName is null ? "" : $" ({a.PropertyName})")}: {a.OutcomeNote ?? "no outcome recorded"}").ToList())];
        if (capped) working.Add("There are more items than are read here.");
        return Work("exception-similar",
        [
            Fact("similar", "Earlier on the same measure", "COUNT", e is null ? null : others.Count),
            Fact("actions", "Actions completed on them", "COUNT", e is null ? null : done.Count),
            Fact("noted", "With an outcome recorded", "COUNT", e is null ? null : done.Count(a => a.OutcomeNote is not null)),
        ], working, "Exceptions you can see on the same measure (or with the same title), and what was written when their actions were completed. It does not say an action worked.",
            e is null ? NoAnchor : others.Count == 0 ? "Nothing like it has been raised that you can see." : null, chooser: chooser);
    }

    // ---- cycles and roll-outs ----

    public static ToolResultData CycleFinish(CycleBoard? board, ToolChooserData chooser)
    {
        var slip = board is { PlannedEnd: { } planned, ExpectedEnd: { } expected } ? Days(planned, expected) : (int?)null;
        List<string> working = [];
        if (board?.PlannedEnd is { } p) working.Add($"Planned end {Day(p)}.");
        if (board?.ExpectedEnd is { } x) working.Add($"Expected end {Day(x)}.");
        working.AddRange(Some(board?.Steps.Where(s => s.Late).OrderBy(s => s.DueDate)
            .Select(s => $"Late: {s.Title}{(s.PropertyName is null ? "" : $" ({s.PropertyName})")}{(s.HoldsUp.Count == 0 ? "" : $", holds up {string.Join(", ", s.HoldsUp)}")}").ToList() ?? []));
        return Work("cycle-finish",
        [
            Fact("left", "Steps left", "COUNT", board is null ? null : board.Cycle.Total - board.Cycle.Done),
            Fact("late", "Late", "COUNT", board?.Cycle.Late),
            Fact("slip", "Days past the planned end", "DAYS", slip),
        ], working, "The cycle's own expected dates: a late step moves what waits on it.",
            board is null ? NoAnchor : board.Cycle.Complete ? "This cycle is complete." : slip > 0 ? $"On the present dates it ends {slip} days late." : "On the present dates it ends as planned.", chooser: chooser);
    }

    public static ToolResultData CycleSlow(CycleBoard? board, ToolChooserData chooser)
    {
        var slower = board?.Times.Where(t => t.Days > t.PreviousDays).OrderByDescending(t => t.Days - t.PreviousDays).ToList() ?? [];
        var compared = board?.Times.Count(t => t.Days is not null && t.PreviousDays is not null);
        return Work("cycle-slow",
        [
            Fact("slower", "Steps that took longer", "COUNT", compared > 0 ? slower.Count : null),
            Fact("compared", "Steps with both times", "COUNT", compared),
        ], [], "Days from a step opening to its completion, averaged over properties, against the period before. Steps are compared, not people.",
            board is null ? NoAnchor : compared == 0 ? "There is no earlier period to compare with yet." : null, chooser: chooser,
            table: slower.Count == 0 ? null : new("Slower than last time, in days", ["This time", "Last time"], slower.Select(t => new ToolTableRowData(t.Code, t.Title, "NUMBER", [t.Days, t.PreviousDays])).ToList()));
    }

    public static ToolResultData BackPlan(CycleTemplateData? template, DateOnly start, ToolChooserData chooser)
    {
        var rule = template is null ? null : new CycleTemplate(template.Code, template.Label, template.Rhythm, template.FromStart, []);
        var steps = template?.Steps.Select(s => (s.Title, s.OwnerLabel, Due: CycleRules.Due(rule!, start, s.DueDay))).OrderBy(s => s.Due).ToList() ?? [];
        return Work("cycle-backplan",
        [
            Fact("steps", "Steps", "COUNT", template is null ? null : steps.Count),
            Fact("length", "Days to the last one", "DAYS", steps.Count == 0 ? null : Days(start, steps[^1].Due)),
        ], [], "The cycle's step offsets applied to a period starting on that day. A real cycle starts on the first day of its month, quarter or year.",
            template is null ? "No cycle is set up." : null,
            steps.Count == 0 ? null : Text([$"{template!.Label}, period from {Day(start)}", .. steps.Select(s => $"- {Day(s.Due)}: {s.Title} ({s.OwnerLabel})")]), chooser);
    }

    public static ToolResultData RollOutForecast(RollOutDetail? d, DateOnly today, ToolChooserData chooser)
    {
        var rows = d?.Rows ?? [];
        var open = rows.Count(r => r.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled));
        var finished = rows.Count(r => r.CompletedAtUtc is { } at && r.StatusCode == Lifecycle.Completed && Days(Date(at), today) is >= 0 and < WorkToolParameters.RateDays);
        var rate = finished * 7m / WorkToolParameters.RateDays;
        DateOnly? expected = d is null ? null : open == 0 ? today : rate == 0 ? null : today.AddDays((int)Math.Ceiling(open / rate * 7m));
        var past = d?.Summary.DueDate is { } due && expected is { } e ? Days(due, e) : (int?)null;
        List<string> working = d is null ? [] : [$"{finished} completed in the last {WorkToolParameters.RateDays} days."];
        if (expected is { } on && open > 0) working.Add($"Finished about {Day(on)}.");
        if (d is { Summary.Hidden: > 0 }) working.Add($"{d.Summary.Hidden} more properties are outside what you can see.");
        return Work("rollout-forecast",
        [
            Fact("open", "Properties left", "COUNT", d is null ? null : open),
            Fact("weeks", "Weeks at the recent rate", "NUMBER", expected is null ? null : Math.Ceiling(Days(today, expected.Value) / 7m), ZeroDenominator),
            Fact("past", "Days past the due date", "DAYS", past),
        ], working, "Completions over the last four weeks, carried forward. It is a straight-line figure, not a promise.",
            d is null ? NoAnchor : expected is null ? "Nothing was completed lately, so there is no rate to go by." : null, chooser: chooser);
    }

    public static ToolResultData RollOutChase(RollOutDetail? d, DateOnly today, ToolChooserData chooser)
    {
        var chase = d?.Rows.Where(r => r.Late || r.StatusCode == Lifecycle.Blocked).OrderBy(r => r.DueDate).ThenBy(r => r.PropertyName, StringComparer.Ordinal).ToList() ?? [];
        var lines = chase.Select(r => $"- {r.PropertyName}: {(r.StatusCode == Lifecycle.Blocked ? "blocked" : $"{Days(r.DueDate!.Value, today)} days late")}, with {r.OwnerName ?? "nobody"}").ToList();
        return Work("rollout-chase",
        [
            Fact("late", "Late", "COUNT", d is null ? null : d.Rows.Count(r => r.Late)),
            Fact("blocked", "Blocked", "COUNT", d is null ? null : d.Rows.Count(r => r.StatusCode == Lifecycle.Blocked)),
        ], [], "Properties you can see that are past their date or blocked. Copy. Nothing is sent.",
            d is null ? NoAnchor : chase.Count == 0 ? "No property is late or blocked." : null,
            chase.Count == 0 ? null : Text([$"{d!.Summary.Title}: could you say where these stand?", .. lines]), chooser);
    }
}
