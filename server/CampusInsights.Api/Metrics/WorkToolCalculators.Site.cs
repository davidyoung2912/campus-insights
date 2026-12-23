using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Announcements, incidents, resident notices, the day and field checks (TE7 part 5).</summary>
public static partial class ToolCalculators
{
    private const string NotDispatch = "This is not emergency dispatch. In an emergency call the emergency services.";
    private const string CopyOnly = "Copy. Nothing is sent.";

    public static ToolResultData ConfirmationGap(AnnouncementDetail? d, ToolChooserData chooser)
    {
        var coverage = d?.Coverage ?? [];
        var asked = coverage.Sum(c => c.Asked);
        var waiting = coverage.Where(c => c.Asked > c.Confirmed).OrderByDescending(c => c.Asked - c.Confirmed).ThenBy(c => c.PlaceName, StringComparer.Ordinal).ToList();
        return Work("announcement-gap",
        [
            Fact("asked", "Asked to confirm", "COUNT", coverage.Count == 0 ? null : asked),
            Fact("waiting", "Still to confirm", "COUNT", coverage.Count == 0 ? null : asked - coverage.Sum(c => c.Confirmed)),
        ], [], "The confirmation counts on the announcement, by place. No person is named. A reminder is sent on the announcement's page.",
            d is null ? NoAnchor : coverage.Count == 0 ? "The counts are shown to the author and to those who manage the place." : waiting.Count == 0 ? "Everyone asked has confirmed." : null,
            chooser: chooser,
            table: waiting.Count == 0 ? null : new("Still to confirm, by place", ["Asked", "Waiting"],
                waiting.Select((c, i) => new ToolTableRowData($"{i}", c.PlaceName, "COUNT", [c.Asked, c.Asked - c.Confirmed])).ToList()));
    }

    public static ToolResultData NoticeLead(IReadOnlyList<AnnouncementSummary> items, DateOnly today)
    {
        var live = items.Where(a => a.State is AnnouncementRules.Published or AnnouncementRules.Pending && a.ExpiryDate >= today).ToList();
        var ahead = live.Where(a => a.EffectiveDate > today).OrderBy(a => a.EffectiveDate).ToList();
        return Work("announcement-lead",
        [
            Fact("ahead", "Not yet in effect", "COUNT", ahead.Count),
            Fact("shortest", "Shortest notice left, days", "DAYS", ahead.Count == 0 ? null : Days(today, ahead[0].EffectiveDate)),
            Fact("running", "Already in effect", "COUNT", live.Count - ahead.Count),
        ], Some(ahead.Select(a => $"{a.Title}: from {Day(a.EffectiveDate)}, {Days(today, a.EffectiveDate)} days{(a.State == AnnouncementRules.Pending ? ", still waiting for approval" : "")}").ToList()),
            "Days from today to the date each published or waiting announcement takes effect.",
            ahead.Count == 0 ? "No announcement is still to take effect." : null);
    }

    public static ToolResultData UnansweredQuestions(IReadOnlyList<AnnouncementDetail> read, bool capped)
    {
        var open = read.SelectMany(d => d.Questions.Where(q => q.Answer is null).Select(q => (d.Announcement.Title, Question: q))).OrderBy(x => x.Question.AskedAtUtc).ToList();
        return Work("announcement-questions",
        [
            Fact("open", "Questions with no answer", "COUNT", open.Count),
        ], capped ? [$"Only the first {WorkToolParameters.DetailRead} announcements were read."] : [],
            "Questions on published staff announcements that you may see, oldest first. " + CopyOnly,
            open.Count == 0 ? "No question is waiting." : null,
            open.Count == 0 ? null : Text(open.Select(x => $"- {x.Title}: {x.Question.Text} (asked {Day(Date(x.Question.AskedAtUtc))})")));
    }

    public static ToolResultData IncidentClock(IncidentDetail? d, DateOnly today, DateTime now, ToolChooserData chooser)
    {
        var open = d?.Tasks.Where(t => !t.Done).ToList() ?? [];
        var late = open.Where(t => t.Due < today).OrderBy(t => t.Due).ToList();
        decimal? hours = d?.ReportDueAtUtc is { } due ? Math.Round((decimal)(due - now).TotalHours, 1) : null;
        return Work("incident-clock",
        [
            Fact("hours", "Hours to the next report", "NUMBER", hours),
            Fact("open", "Open tasks", "COUNT", d is null ? null : open.Count),
            Fact("late", "Tasks past their date", "COUNT", d is null ? null : late.Count),
        ], Some(late.Select(t => $"{t.Title}, due {Day(t.Due!.Value)}").ToList()), "The report due time and tasks recorded on the incident. A minus figure means the report is late. " + NotDispatch,
            d is null ? NoAnchor : hours < 0 ? "The situation report is late." : null, chooser: chooser);
    }

    public static ToolResultData IncidentHandover(IncidentDetail? d, ToolChooserData chooser)
    {
        var open = d?.Tasks.Where(t => !t.Done).ToList() ?? [];
        var last = d?.Reports.OrderByDescending(r => r.Number).FirstOrDefault();
        string? draft = d is null ? null : Text(
        [
            $"{d.Summary.Reference}: {d.Summary.Title}",
            .. d.Roles.Select(r => $"{r.Label}: {r.Holder}"),
            last is null ? "No situation report yet." : $"Report {last.Number}. Happening: {last.Happening} Doing: {last.Doing} Next: {last.Next}",
            open.Count == 0 ? "No open task." : "Open tasks:",
            .. open.Select(t => $"- {t.Title}{(t.Due is { } due ? $" (due {Day(due)})" : "")}"),
            NotDispatch,
        ]);
        return Work("incident-handover",
        [
            Fact("open", "Open tasks", "COUNT", d is null ? null : open.Count),
            Fact("reports", "Situation reports", "COUNT", d?.Reports.Count),
        ], [], "The roles, open tasks and last report on the incident. " + CopyOnly, d is null ? NoAnchor : null, draft, chooser);
    }

    public static ToolResultData IncidentRoleGaps(IncidentDetail? d, ToolChooserData chooser)
    {
        var lead = d?.Roles.FirstOrDefault(r => r.Code == IncidentRoles.Lead)?.Holder;
        var withLead = d?.Roles.Where(r => r.Code != IncidentRoles.Lead && r.Holder == lead).ToList() ?? [];
        var offered = d?.Roles.Where(r => r.OfferedTo is not null).ToList() ?? [];
        return Work("incident-roles",
        [
            Fact("lead", "Roles the lead still holds", "COUNT", d is null ? null : withLead.Count),
            Fact("offered", "Offered, not yet accepted", "COUNT", d is null ? null : offered.Count),
        ], [.. withLead.Select(r => $"{r.Label}: with the lead, {lead}"), .. offered.Select(r => $"{r.Label}: offered to {r.OfferedTo}")],
            "A role nobody was named for starts with whoever declared the incident. " + NotDispatch,
            d is null ? NoAnchor : withLead.Count + offered.Count == 0 ? "Every role has its own holder." : null, chooser: chooser);
    }

    public static ToolResultData NoticeCoverage(IncidentSummary? incident, IReadOnlyList<ResidentNoticeData> notices, ToolChooserData chooser)
    {
        var covered = notices.Where(n => n.IncidentReference == incident?.Reference && n.State == ResidentNoticeRules.Published).Select(n => n.PropertyName).ToHashSet();
        var missing = incident?.Properties.Where(p => !covered.Contains(p)).ToList() ?? [];
        return Work("notice-coverage",
        [
            Fact("properties", "Properties in the incident", "COUNT", incident?.Properties.Count),
            Fact("missing", "With no published notice", "COUNT", incident is null ? null : missing.Count),
        ], Some(missing), "Published resident notices linked to the incident, among those you may see. A notice is written on this page.",
            incident is null ? NoAnchor : missing.Count == 0 ? "Each property has a published notice." : null,
            missing.Count == 0 ? null : $"No resident notice is published yet about {incident!.Reference} for: {string.Join(", ", missing)}.", chooser);
    }

    public static ToolResultData PlainReading(ResidentNoticeData? notice, ToolChooserData chooser)
    {
        var sentences = notice?.Body.Split(['.', '!', '?', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => (Text: s, Words: s.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length)).Where(s => s.Words > 0).ToList() ?? [];
        var words = sentences.Sum(s => s.Words);
        var longOnes = sentences.Where(s => s.Words > WorkToolParameters.LongSentenceWords).ToList();
        return Work("notice-plain",
        [
            Fact("words", "Words", "COUNT", notice is null ? null : words),
            Fact("sentences", "Sentences", "COUNT", notice is null ? null : sentences.Count),
            Fact("average", "Words a sentence", "NUMBER", sentences.Count == 0 ? null : Math.Round((decimal)words / sentences.Count, 1), ZeroDenominator),
            Fact("long", "Long sentences", "COUNT", notice is null ? null : longOnes.Count),
        ], Some(longOnes.Select(s => $"{s.Words} words: {s.Text}").ToList()),
            $"Counts only. A sentence of more than {WorkToolParameters.LongSentenceWords} words is listed as long.",
            notice is null ? NoAnchor : longOnes.Count == 0 ? "No sentence is long." : null, chooser: chooser);
    }

    public static ToolResultData DayArrivalsLeft(DayBoard? b, ToolChooserData chooser) => Work("day-arrivals",
    [
        Fact("left", "Arrivals still to come", "COUNT", b is null ? null : b.Arrivals.Booked - b.Arrivals.Arrived),
        Fact("visits", "Visits today", "COUNT", b?.Visits.Count),
        Fact("tours", "Tours today", "COUNT", b?.Tours.Count),
        Fact("cover", "Cover in place", "COUNT", b?.Cover.Count),
    ], b?.Cover.Select(c => $"{c.CoverName} covers {c.AwayName} until {Day(c.Until)}").ToList() ?? [], "Today's board for the property. Arrivals are booked less arrived.",
        b is null ? NoAnchor : null, chooser: chooser);

    public static ToolResultData DayCarryOver(DayBoard? b, ToolChooserData chooser)
    {
        var carry = b?.Entries.Where(e => !e.Done && e.DueDate <= b.Date).OrderBy(e => e.DueDate).ToList() ?? [];
        return Work("day-carry",
        [
            Fact("carry", "Entries to carry over", "COUNT", b is null ? null : carry.Count),
            Fact("unticked", "Checks not ticked", "COUNT", b?.Checks.Count(c => !c.Ticked)),
        ], [], "Day book entries due by today and not done. " + CopyOnly,
            b is null ? NoAnchor : carry.Count == 0 ? "Nothing needs carrying over." : null,
            carry.Count == 0 ? null : Text(["Carried over:", .. carry.Select(e => $"- {e.DutyLabel}{(e.UnitCode is null ? "" : $", {e.UnitCode}")}: {e.Text}")]), chooser);
    }

    public static ToolResultData ShiftBrief(DayBoard? b, ToolChooserData chooser)
    {
        var open = b?.Entries.Where(e => !e.Done).ToList() ?? [];
        string? draft = b is null ? null : Text(
        [
            $"{b.PropertyName}, {Day(b.Date)}",
            $"Arrivals: {b.Arrivals.Arrived} of {b.Arrivals.Booked} in. Tours: {b.Tours.Count}. Visits: {b.Visits.Count}.",
            .. b.Urgent.Select(w => $"Urgent {w.Code}: {w.Summary}"),
            .. b.Deadlines.Select(d => $"Due {Day(d.DueDate)}{(d.Overdue ? " (late)" : "")}: {d.Title}"),
            .. open.Select(e => $"Day book, {e.DutyLabel}: {e.Text}"),
            .. b.Checks.Where(c => !c.Ticked).Select(c => $"To check: {c.Title}"),
        ]);
        return Work("day-brief",
        [
            Fact("urgent", "Urgent work", "COUNT", b?.Urgent.Count),
            Fact("open", "Open day book entries", "COUNT", b is null ? null : open.Count),
        ], [], "What the day board shows for this property. " + CopyOnly, b is null ? NoAnchor : null, draft, chooser);
    }

    public static ToolResultData StaleUnits(FieldChecksData? data, string? property, DateOnly today, IReadOnlyDictionary<string, decimal> inputs, int readCap, ToolChooserData chooser)
    {
        var days = inputs.TryGetValue("days", out var v) ? (int)v : WorkToolParameters.StaleCheckDays;
        var recent = data?.Recent.Where(c => Days(c.CheckedOn, today) < days).Select(c => c.UnitCode).ToHashSet() ?? [];
        var stale = data?.Units.Where(u => !recent.Contains(u)).ToList() ?? [];
        var capped = data?.Recent.Count >= readCap;
        return Work("field-stale",
        [
            Fact("units", "Units", "COUNT", data?.Units.Count),
            Fact("stale", "With no check in that time", "COUNT", data is null ? null : stale.Count),
        ], [.. capped ? [$"Only the last {readCap} checks are read, so a unit checked before them is listed too."] : Array.Empty<string>(), .. Some(stale)],
            $"Units at {property ?? "the property"} with no recorded check in {days} days. A check is recorded on this page.",
            data is null ? NoAnchor : stale.Count == 0 ? "Every unit has a check in that time." : null, chooser: chooser);
    }

    public static ToolResultData RepeatFindings(FieldChecksData? data, string? property, int readCap, ToolChooserData chooser)
    {
        var repeats = data?.Recent.SelectMany(c => c.Findings.Select(f => (c.UnitCode, Finding: f, c.CheckedOn))).GroupBy(x => (x.UnitCode, x.Finding))
            .Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).ThenBy(g => g.Key.UnitCode, StringComparer.Ordinal).ToList() ?? [];
        var lines = repeats.Select(g => $"{g.Key.UnitCode}: {g.Key.Finding}, {g.Count()} times, last on {Day(g.Max(x => x.CheckedOn))}").ToList();
        return Work("field-repeats",
        [
            Fact("repeats", "Repeat findings", "COUNT", data is null ? null : repeats.Count),
        ], Some(lines), $"The last {readCap} checks at {property ?? "the property"}. An action is raised on the Work pages.",
            data is null ? NoAnchor : repeats.Count == 0 ? "No finding repeats." : null,
            lines.Count == 0 ? null : Text(["Look into these repeat findings:", .. lines.Select(l => "- " + l)]), chooser);
    }
}
