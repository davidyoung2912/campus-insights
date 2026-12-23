using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The community manager's tools (TA2). Pure. Residents are never named; a small group stays in words.</summary>
public static partial class ToolCalculators
{
    private const string ManagerBasis = "Your property's records as they stand.";

    private static ToolChooserData PropertyChooser(LivingManagerWorkspaceData w) =>
        new("property", "Property", w.PropertyId.ToString("N"), w.Properties.Select(p => new ToolOptionData(p.Id.ToString("N"), p.Name)).ToList());

    private static ToolResultData Managed(LivingManagerWorkspaceData w, string code, IReadOnlyList<ToolFactData> facts, IReadOnlyList<string> working, string basis, string? summary = null, string? draft = null,
        ToolTableData? table = null, ToolChooserData? also = null) =>
        Living(code, facts, working, basis, summary, draft, table: table) with { Choosers = also is null ? [PropertyChooser(w)] : [PropertyChooser(w), also] };

    public static ToolResultData ManagerDirectoryDue(DateOnly today, LivingManagerWorkspaceData w)
    {
        var due = w.Directory.Where(d => d.Review <= today.AddDays(LivingManagerRules.ReviewSoonDays)).OrderBy(d => d.Review).ToList();
        return Managed(w, "manager-directory-due",
        [
            Fact("due", "Review date reached", "COUNT", due.Count(d => d.Review <= today)),
            Fact("soon", $"Due within {LivingManagerRules.ReviewSoonDays} days", "COUNT", due.Count(d => d.Review > today)),
        ], due.Select(d => $"{d.Title} ({d.Owner}): review {Day(d.Review)}.").ToList(), ManagerBasis, due.Count == 0 ? "No entry is due for review." : null);
    }

    public static ToolResultData ManagerCalendarClashes(DateOnly today, LivingManagerWorkspaceData w)
    {
        var live = w.Events.Where(e => !e.Cancelled && e.Date >= today).Select(e => (Event: e, At: Span(e.Time))).OrderBy(x => x.Event.Date).ThenBy(x => x.At?.Start).ToList();
        var clashes = (from i in Enumerable.Range(0, live.Count)
                       from j in Enumerable.Range(i + 1, live.Count - i - 1)
                       let a = live[i]
                       let b = live[j]
                       where a.Event.Date == b.Event.Date && a.At is not null && b.At is not null && a.At.Value.Start < b.At.Value.End && b.At.Value.Start < a.At.Value.End
                       select $"{Day(a.Event.Date)}: {a.Event.Title} and {b.Event.Title}{(a.Event.Place == b.Event.Place ? $", both in {a.Event.Place}" : "")}.").ToList();
        return Managed(w, "manager-calendar-clashes",
        [
            Fact("events", "Events ahead", "COUNT", live.Count),
            Fact("clashes", "Overlapping pairs", "COUNT", clashes.Count),
            Fact("busy", "Days with more than one", "COUNT", live.GroupBy(x => x.Event.Date).Count(g => g.Count() > 1)),
        ], clashes, "Events not cancelled, from today. Messages sent outside this calendar are not checked.", clashes.Count == 0 ? "No two events overlap." : null);
    }

    public static ToolResultData ManagerTouchpointPreview(LivingManagerWorkspaceData w) =>
        Managed(w, "manager-touchpoint-preview", [Fact("paused", "Rules paused", "COUNT", w.Lifecycle.Count(r => r.Paused))],
            w.Lifecycle.Select(r => $"{r.Label}, {r.DaysBefore} days before {r.Anchor}: {r.Due}{(r.Paused ? " (paused)" : "")}. {r.Suppression}").ToList(),
            "The lifecycle plan. Nothing is sent from it.");

    public static ToolResultData ManagerClosureImpact(LivingManagerWorkspaceData w, string? wanted)
    {
        var (a, chooser) = Choose("amenity", "Shared space", w.Amenities, x => x.Id.ToString("N"), x => x.Name, wanted);
        const string basis = "All bookings ahead for the space, not only those in the days you might close it.";
        if (a is null) return Managed(w, "manager-closure-impact", [], [], basis, "There is no shared space.", also: chooser);
        return Managed(w, "manager-closure-impact",
        [
            Fact("bookings", "Bookings ahead", "COUNT", a.BookingsAhead),
            Fact("waiting", "On the waitlist", "COUNT", a.Waiting),
            Fact("capacity", "People it holds", "COUNT", a.Capacity),
        ], a.Closures.Select(c => $"Already closed {Day(c.From)} to {Day(c.To)}: {c.Reason}.").ToList(), basis, also: chooser);
    }

    public static ToolResultData ManagerRecoveryAgeing(LivingManagerWorkspaceData w)
    {
        var open = w.Recovery.Where(r => !r.State.Equals("Closed", StringComparison.OrdinalIgnoreCase)).OrderByDescending(r => r.DaysOpen).ToList();
        const int limit = LivingManagerRules.OverdueRecoveryDays;
        List<ToolTableRowData> rows =
        [
            new("new", "Up to 2 days", "COUNT", [open.Count(r => r.DaysOpen <= 2)]),
            new("mid", $"3 to {limit} days", "COUNT", [open.Count(r => r.DaysOpen > 2 && r.DaysOpen <= limit)]),
            new("old", $"Over {limit} days", "COUNT", [open.Count(r => r.DaysOpen > limit)]),
        ];
        return Managed(w, "manager-recovery-ageing", [Fact("open", "Open cases", "COUNT", open.Count), Fact("oldest", "Oldest, days", "DAYS", open.Count == 0 ? null : open[0].DaysOpen)],
            open.Select(r => $"{r.Category}: {r.DaysOpen} days.").ToList(), ManagerBasis, open.Count == 0 ? "No recovery case is open." : null,
            table: open.Count == 0 ? null : new ToolTableData("By age", ["Cases"], rows));
    }

    public static ToolResultData ManagerPatternCompare(LivingManagerWorkspaceData w) =>
        Managed(w, "manager-pattern-compare",
        [
            Fact("findings", "Findings", "COUNT", w.Findings.Count),
            Fact("waiting", "Not yet handed on", "COUNT", w.Findings.Count(f => f.HandedTo is null)),
        ], w.Patterns.Select(p => $"{p.Source}, {p.Label}: {p.Count}.").Concat(w.Findings.Select(f => $"{f.Title}. {f.Basis}{(f.HandedTo is null ? "" : $" Handed to {f.HandedTo}.")}")).ToList(),
            $"Counts over the last {LivingManagerRules.PatternDays} days. They do not say why anything recurs.", w.Findings.Count == 0 ? "Nothing recurs often enough to list." : null);

    public static ToolResultData ManagerPulseResponse(LivingManagerWorkspaceData w)
    {
        var small = w.Pulses.Count(p => p.ResponsePercent is null);
        var rows = w.Pulses.Select(p => new ToolTableRowData(p.Id.ToString("N"), p.Question, "NUMBER", [p.Sent, p.ResponsePercent, p.AverageRating])).ToList();
        return Managed(w, "manager-pulse-response", [Fact("pulses", "Questions asked", "COUNT", w.Pulses.Count)],
            small == 0 ? [] : [$"{small} {(small == 1 ? "question has" : "questions have")} too few answers to show a figure."], "Pulse answers as totals. Small groups are not shown as numbers.",
            w.Pulses.Count == 0 ? "No pulse question has been asked." : null, table: w.Pulses.Count == 0 ? null : new ToolTableData("Pulses", ["Sent", "Answered, %", "Average rating"], rows));
    }

    public static ToolResultData ManagerDutyLoad(DateOnly today, LivingManagerWorkspaceData w)
    {
        var rows = w.Duties.GroupBy(d => d.State).Select(g => new ToolTableRowData(g.Key, g.Key, "COUNT", [g.Count(), g.Count(d => d.State != "Completed" && d.Due < today)])).ToList();
        return Managed(w, "manager-duty-load",
        [
            Fact("tasks", "Staff tasks", "COUNT", w.Duties.Count),
            Fact("shifts", "Shift requests waiting", "COUNT", w.ShiftRequests.Count(s => s.State is "Requested" or "Open" or "Waiting")),
        ], [], "Tasks by state for the property. No person is ranked.", w.Duties.Count == 0 ? "No staff task is listed." : null,
            table: rows.Count == 0 ? null : new ToolTableData("By state", ["Tasks", "Past due"], rows));
    }

    public static ToolResultData ManagerYouSaid(LivingManagerWorkspaceData w, string? wanted, string? said)
    {
        var (a, chooser) = Choose("action", "Completed action", w.CompletedActions, x => x.Id.ToString("N"), x => x.Label, wanted);
        const string basis = "A starting draft. It claims no result; you write and publish it.";
        if (a is null) return Managed(w, "manager-you-said", [], [], basis, "No completed action to report.", also: chooser);
        return Managed(w, "manager-you-said", [], [], basis, draft: Lines([$"You said: {(string.IsNullOrWhiteSpace(said) ? "[what residents said]" : said.Trim())}", $"We did: {a.Label}"]), also: chooser);
    }

    public static ToolResultData ManagerMeasureWorking(LivingManagerWorkspaceData w, string? wanted)
    {
        var (m, chooser) = Choose("measure", "Measure", w.Measures, x => x.Label, x => x.Label, wanted);
        const string basis = "The definition and counts behind the figure on the Performance page.";
        if (m is null) return Managed(w, "manager-measure-working", [], [], basis, "There is no measure.", also: chooser);
        return Managed(w, "manager-measure-working",
        [
            Fact("part", "Counted", "COUNT", m.Numerator, "Unavailable"),
            Fact("whole", "Out of", "COUNT", m.Denominator, "Unavailable"),
        ], [m.Definition], basis, $"{m.Label}: {m.Value}.", also: chooser);
    }

    public static ToolResultData TeamOpenItems(InboxData inbox)
    {
        var lines = inbox.NeedsMe.Select(r => $"Needs you: {r.Title}{(r.DueDate is { } d ? $", due {Day(d)}" : "")}")
            .Concat(inbox.Waiting.Select(r => $"Waiting on others: {r.Title}")).Concat(inbox.ComingUp.Select(r => $"Coming up: {r.Title}")).ToList();
        return Living("team-open-items",
        [
            Fact("needs", "Need you", "COUNT", inbox.NeedsMe.Count),
            Fact("waiting", "Waiting on others", "COUNT", inbox.Waiting.Count),
            Fact("coming", "Coming up", "COUNT", inbox.ComingUp.Count),
        ], lines, "Your own team inbox.", lines.Count == 0 ? "Nothing is open." : null, lines.Count == 0 ? null : Lines(["Open items"], lines));
    }

    public static ToolResultData TeamUnconfirmed(AnnouncementList list)
    {
        var waiting = list.Items.Where(a => a.MustConfirm && !a.Confirmed).OrderBy(a => a.EffectiveDate).ToList();
        return Living("team-unconfirmed", [Fact("waiting", "Waiting for your confirmation", "COUNT", waiting.Count)],
            waiting.Select(a => $"{a.Title}, from {a.ByName}, effective {Day(a.EffectiveDate)}.").ToList(), "Announcements addressed to you. Confirm each on its own page.",
            waiting.Count == 0 ? "Nothing is waiting to be confirmed." : null);
    }
}
