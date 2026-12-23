using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Places, what is ahead, shared outside, handovers, saved answers and approvals (TE7 part 6).</summary>
public static partial class ToolCalculators
{
    public static ToolResultData PlaceBrief(PlacePage? p, ToolChooserData chooser)
    {
        string? draft = p is null ? null : Text(
        [
            p.Place.Name,
            .. p.People.Select(x => $"{x.DutyLabel}: {x.Name}{(x.BackupName is null ? "" : $", backup {x.BackupName}")}"),
            .. p.Cases.Select(c => $"Case: {c.Title} ({c.Stage.ToLowerInvariant()})"),
            .. p.Dates.Select(d => $"{Day(d.Date)}: {d.Title}"),
            .. p.Notes.Select(n => $"Note: {n.Text}"),
        ]);
        return Work("place-brief",
        [
            Fact("cases", "Open cases", "COUNT", p?.Cases.Count),
            Fact("dates", "Coming dates", "COUNT", p?.Dates.Count),
            Fact("threads", "Conversations", "COUNT", p?.Threads.Count),
        ], [], "What the place's page holds for you. " + CopyOnly, p is null ? NoAnchor : null, draft, chooser);
    }

    public static ToolResultData QuietPlaces(IReadOnlyList<PlaceSummary> places, DateOnly today, IReadOnlyDictionary<string, decimal> inputs)
    {
        var days = inputs.TryGetValue("days", out var v) ? (int)v : WorkToolParameters.QuietDays;
        var open = places.Where(p => !p.Archived).ToList();
        var quiet = open.Where(p => p.LastAtUtc is not { } at || Days(Date(at), today) >= days).OrderBy(p => p.LastAtUtc ?? DateTime.MinValue).ThenBy(p => p.Name, StringComparer.Ordinal).ToList();
        return Work("place-quiet",
        [
            Fact("places", "Places", "COUNT", open.Count),
            Fact("quiet", "Quiet", "COUNT", quiet.Count),
        ], Some(quiet.Select(p => $"{p.Name}: {(p.LastAtUtc is { } at ? $"last on {Day(Date(at))}" : "no conversation yet")}").ToList()),
            $"Places with no conversation in {days} days. Quiet is not a fault.", quiet.Count == 0 ? "No place has been quiet that long." : null);
    }

    public static ToolResultData ThreadToAction(ThreadView? view, ToolChooserData chooser)
    {
        var messages = view?.Messages.Where(m => !m.Withdrawn && m.Text is not null).ToList() ?? [];
        var questions = messages.Where(m => m.OpenQuestion).ToList();
        string? draft = view is null ? null : Text(
        [
            $"Follow up: {view.SubjectTitle}",
            .. view.Stands is null ? Array.Empty<string>() : [$"Where it stands: {view.Stands}"],
            .. questions.Select(m => $"Open question from {m.AuthorName}: {m.Text}"),
            .. messages.Where(m => !m.OpenQuestion).TakeLast(WorkToolParameters.QuotedMessages).Select(m => $"{m.AuthorName}: {m.Text}"),
        ]);
        return Work("thread-action",
        [
            Fact("messages", "Messages", "COUNT", view is null ? null : messages.Count),
            Fact("questions", "Open questions", "COUNT", view is null ? null : questions.Count),
        ], [], "The conversation as you see it. Raise the action on the Work pages; nothing is raised here.", view is null ? NoAnchor : null, draft, chooser);
    }

    public static ToolResultData CrunchWeeks(Horizon h)
    {
        var weeks = h.Load.GroupBy(l => l.WeekStart).Select(g => (Week: g.Key, Count: g.Sum(x => x.Count), Top: g.OrderByDescending(x => x.Count).First()))
            .OrderByDescending(w => w.Count).ThenBy(w => w.Week).Take(WorkToolParameters.CrunchWeeks).ToList();
        return Work("ahead-crunch",
        [
            Fact("most", "Most due in one week", "COUNT", weeks.Count == 0 ? null : weeks[0].Count),
        ], weeks.Select(w => $"Week of {Day(w.Week)}: mostly {w.Top.DutyLabel.ToLowerInvariant()} ({w.Top.Count})").ToList(),
            $"Things falling due in the next {h.Days} days, added by week. A count says nothing about how long each takes.",
            weeks.Count == 0 ? "Nothing is dated ahead." : $"The busiest week starts {Day(weeks[0].Week)}.",
            table: weeks.Count == 0 ? null : new("Busiest weeks", ["Things due"], weeks.Select((w, i) => new ToolTableRowData($"{i}", $"Week of {Day(w.Week)}", "COUNT", [w.Count])).ToList()));
    }

    private static int WorkingDays(DateOnly from, DateOnly to)
    {
        var n = 0;
        for (var d = from.AddDays(1); d <= to; d = d.AddDays(1))
            if (d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday)) n++;
        return n;
    }

    public static ToolResultData WorkingDaysTo(Horizon h)
    {
        var ahead = h.Items.Where(i => i.Date >= h.AsOf).OrderBy(i => i.Date).ToList();
        return Work("ahead-workdays",
        [
            Fact("dates", "Dates ahead", "COUNT", ahead.Count),
            Fact("next", "Working days to the next", "DAYS", ahead.Count == 0 ? null : WorkingDays(h.AsOf, ahead[0].Date)),
            Fact("past", "Dates already past", "COUNT", h.Items.Count - ahead.Count),
        ], Some(ahead.Select(i => $"{Day(i.Date)}, {WorkingDays(h.AsOf, i.Date)} working days: {i.Label} ({i.PropertyName ?? "company-wide"})").ToList()),
            "Monday to Friday days after today up to and including each date. Holidays are not known.", ahead.Count == 0 ? "Nothing is dated ahead." : null);
    }

    public static ToolResultData KnockOn(HorizonItem? item, IReadOnlyList<HorizonItem> all, ToolChooserData chooser)
    {
        var after = item is null ? [] : all.Where(i => !ReferenceEquals(i, item) && i.PropertyId == item.PropertyId && i.Date >= item.Date && Days(item.Date, i.Date) <= WorkToolParameters.KnockOnDays).ToList();
        var where = item?.PropertyName ?? "company-wide";
        return Work("ahead-knockon",
        [
            Fact("after", "Other dates soon after", "COUNT", item is null ? null : after.Count),
        ], Some(after.Select(i => $"{Day(i.Date)}: {i.Label}").ToList()),
            $"Dates at the same place in the {WorkToolParameters.KnockOnDays} days from this one. Being close in time does not show that one depends on another. " + CopyOnly,
            item is null ? NoAnchor : null,
            item is null ? null : Text([$"Prepare for {item.Label} ({where}), {Day(item.Date)}. Owner: {item.DutyLabel}.", .. after.Select(i => $"- Also due {Day(i.Date)}: {i.Label}")]), chooser);
    }

    public static ToolResultData ReplyClock(IReadOnlyList<PublicationTarget> targets, DateOnly today)
    {
        var waiting = targets.Where(t => t.WaitingSinceUtc is not null).OrderBy(t => t.ReplyDueUtc ?? DateTime.MaxValue).ThenBy(t => t.WaitingSinceUtc).ToList();
        return Work("share-reply-clock",
        [
            Fact("waiting", "Waiting for a reply", "COUNT", waiting.Count),
            Fact("late", "Past the reply time", "COUNT", waiting.Count(t => t.Late)),
            Fact("longest", "Longest wait, days", "DAYS", waiting.Count == 0 ? null : waiting.Max(t => Days(Date(t.WaitingSinceUtc!.Value), today))),
        ], Some(waiting.Select(t => $"{t.Title} ({t.AudienceName}): since {Day(Date(t.WaitingSinceUtc!.Value))}{(t.ReplyDueUtc is { } due ? $", reply by {Day(Date(due))}" : "")}{(t.Late ? ", late" : "")}").ToList()),
            "The conversations with people outside that you may see, soonest reply time first.", waiting.Count == 0 ? "Nobody is waiting for a reply." : null);
    }

    public static ToolResultData HandoverWeight(IReadOnlyList<HandoverDetail> offered, bool capped)
    {
        // By name, never by size: this is what would move, not a comparison of people.
        var receivers = offered.GroupBy(h => (h.Pack.ToId, h.Pack.ToName)).OrderBy(g => g.Key.ToName, StringComparer.Ordinal).ToList();
        return Work("handover-weight",
        [
            Fact("offered", "Handovers waiting", "COUNT", offered.Count),
            Fact("items", "Items that would move", "COUNT", offered.Sum(h => h.Items.Count(i => i.Moves))),
        ], capped ? [$"Only the first {WorkToolParameters.DetailRead} handovers were read."] : [], "Offered handovers not yet answered, with what each would move. Items have no due date here.",
            offered.Count == 0 ? "No handover is waiting." : null,
            table: receivers.Count == 0 ? null : new("Offered, by receiver", ["Handovers", "Items"],
                receivers.Select((g, i) => new ToolTableRowData($"{i}", g.Key.ToName, "COUNT", [g.Count(), g.Sum(h => h.Items.Count(x => x.Moves))])).ToList()));
    }

    public static ToolResultData AnswersDue(IReadOnlyList<KnowledgeNoteData> notes, DateOnly today)
    {
        var due = notes.Where(n => Days(today, n.ReviewDate) <= WorkToolParameters.SoonDays).OrderBy(n => n.ReviewDate).ToList();
        return Work("answers-review",
        [
            Fact("notes", "Saved answers", "COUNT", notes.Count),
            Fact("past", "Past their review date", "COUNT", notes.Count(n => n.ReviewDate < today)),
            Fact("soon", "Due within a week", "COUNT", due.Count(n => n.ReviewDate >= today)),
        ], Some(due.Select(n => $"{n.Title}: {Day(n.ReviewDate)}, {n.OwnerName}").ToList()), "The saved answers you may see. An answer is edited on this page.",
            due.Count == 0 ? "No answer is due for review." : null);
    }

    public static ToolResultData DutyGaps(IReadOnlyList<KnowledgeNoteData> notes)
    {
        var covered = notes.Select(n => n.DutyCode).OfType<string>().ToHashSet();
        var missing = ResponsibilityRules.Duties.Where(d => !covered.Contains(d.Code)).Select(d => d.Label).ToList();
        return Work("answers-gaps",
        [
            Fact("duties", "Duties", "COUNT", ResponsibilityRules.Duties.Count),
            Fact("missing", "With no saved answer", "COUNT", missing.Count),
        ], missing, "Duties that none of the saved answers you may see is filed under. A new answer is added on this page.",
            missing.Count == 0 ? "Every duty has a saved answer." : null);
    }

    public static ToolResultData ApprovalOrder(IReadOnlyList<ApprovalItemData> items, DateOnly today)
    {
        var ordered = items.OrderBy(i => i.DueDate ?? DateOnly.MaxValue).ThenByDescending(i => i.AgeDays).ToList();
        return Work("approvals-order",
        [
            Fact("waiting", "Waiting for you", "COUNT", items.Count),
            Fact("late", "Past the date needed", "COUNT", items.Count(i => i.DueDate < today)),
            Fact("oldest", "Longest waiting, days", "DAYS", items.Count == 0 ? null : items.Max(i => i.AgeDays)),
        ], Some(ordered.Select(i => $"{i.Title}: {i.AgeDays} days waiting{(i.DueDate is { } d ? $", needed {Day(d)}" : "")}").ToList()),
            "Your approvals, by the date needed and then by age. A decision is made on the item's own page.",
            ordered.Count == 0 ? "Nothing waits for your approval." : $"Start with {ordered[0].Title}.");
    }
}
