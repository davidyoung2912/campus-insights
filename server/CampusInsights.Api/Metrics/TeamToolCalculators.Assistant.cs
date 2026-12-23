using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The community assistant's tools (TA2). Pure. No resident is named.</summary>
public static partial class ToolCalculators
{
    /// <summary>Days of shifts counted, the rest gap below which two shifts are listed, days ahead that count as near expiry and the longest notice before a remark. Untuned.</summary>
    public const int AssistantShiftDays = 14, ShortRestHours = 10, TrainingSoonDays = 60, LongNoticeCharacters = 300;

    /// <summary>The start and end of a "h:mm tt to h:mm tt" span, in minutes after midnight. An end at or before the start is the next day.</summary>
    private static (int Start, int End)? Span(string text)
    {
        var parts = text.Split(" to ", 2);
        if (parts.Length != 2 || !TimeOnly.TryParseExact(parts[0], "h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out var a)
            || !TimeOnly.TryParseExact(parts[1], "h:mm tt", CultureInfo.InvariantCulture, DateTimeStyles.None, out var b)) return null;
        var start = a.Hour * 60 + a.Minute;
        var end = b.Hour * 60 + b.Minute;
        return (start, end <= start ? end + 1440 : end);
    }

    public static ToolResultData AssistantHours(DateOnly today, AssistantWorkspaceData w)
    {
        var shifts = w.Shifts.Where(s => s.Date >= today && s.Date < today.AddDays(AssistantShiftDays))
            .Select(s => (s.Date, s.Time, Span: Span(s.Time))).Where(s => s.Span is not null)
            .Select(s => (s.Date, s.Time, From: s.Date.DayNumber * 1440 + s.Span!.Value.Start, To: s.Date.DayNumber * 1440 + s.Span!.Value.End)).OrderBy(s => s.From).ToList();
        var gaps = shifts.Zip(shifts.Skip(1), (a, b) => (Next: b, Hours: (b.From - a.To) / 60m)).Where(g => g.Hours < ShortRestHours).ToList();
        return Living("assistant-hours",
        [
            Fact("shifts", $"Shifts in {AssistantShiftDays} days", "COUNT", shifts.Count),
            Fact("hours", "Scheduled hours", "NUMBER", Math.Round(shifts.Sum(s => s.To - s.From) / 60m, 1, MidpointRounding.AwayFromZero)),
            Fact("short", $"Gaps under {ShortRestHours} hours", "COUNT", gaps.Count),
        ], gaps.Select(g => $"{Day(g.Next.Date)}, {g.Next.Time}: {Math.Max(0, Math.Round(g.Hours, 1))} hours after the shift before.").ToList(),
            "Your scheduled shifts. It is not a record of hours worked or a legal rest rule.", shifts.Count == 0 ? "You have no shifts in this window." : null);
    }

    public static ToolResultData AssistantNextDuty(AssistantWorkspaceData w)
    {
        const string basis = "Your own tasks as they stand. Nothing is sent.";
        var next = w.Duties.Where(d => d.State != "Completed" && d.State != "Escalated").OrderBy(d => d.Due).ThenBy(d => d.DueTime, StringComparer.Ordinal).FirstOrDefault();
        if (next is null) return Living("assistant-next-duty", [], [], basis, "No task is waiting.");
        List<string> working = [$"Where: {next.Place}", $"Why: {next.Purpose}", $"Safety: {next.Safety}", $"If it cannot be done: {next.Escalation}", $"Steps left: {next.Steps.Count(s => !s.Done)} of {next.Steps.Count}."];
        if (next.Blocked is { } b) working.Add(b);
        return Living("assistant-next-duty", [Fact("steps", "Steps left", "COUNT", next.Steps.Count(s => !s.Done))], working, basis,
            $"{next.Title}, due {Day(next.Due)} at {next.DueTime}{(next.Overdue ? " (overdue)" : "")}.",
            $"I cannot finish \"{next.Title}\" ({next.Place}), due {Day(next.Due)} at {next.DueTime}. Please advise.");
    }

    public static ToolResultData AssistantEventReadiness(DateOnly today, AssistantWorkspaceData w)
    {
        var events = w.Events.Where(e => e.Date >= today).OrderBy(e => e.Date).ToList();
        var rows = events.Select(e => new ToolTableRowData(e.Id.ToString("N"), $"{e.Title}, {Day(e.Date)}", "COUNT",
            [e.Steps.Count(s => !s.Done), e.Going, e.Capacity, e.Attended])).ToList();
        return Living("assistant-event-readiness", [Fact("events", "Events ahead", "COUNT", events.Count)],
            events.SelectMany(e => e.Steps.Where(s => s.Exception is not null).Select(s => $"{e.Title}: {s.Label}: {s.Exception}")).ToList(),
            "Checklist steps and places as they stand. Attendance counts check-ins so far.", events.Count == 0 ? "No event is ahead." : null,
            table: events.Count == 0 ? null : new ToolTableData("Events", ["Steps left", "Going", "Places", "Attended"], rows));
    }

    public static ToolResultData AssistantAnnouncementCheck(string? body)
    {
        const string basis = "Fixed checks on the wording typed. An approver still decides.";
        var text = body?.Trim();
        if (string.IsNullOrEmpty(text)) return Living("assistant-announcement-check", [], [], basis, "Type the wording to check it.");
        List<string> points = [];
        if (!text.Any(char.IsAsciiDigit) && !new[] { "today", "tonight", "tomorrow", "week", "monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday" }.Any(w => text.Contains(w, StringComparison.OrdinalIgnoreCase)))
            points.Add("It gives no day or time.");
        if (text.Length > LongNoticeCharacters) points.Add($"It is over {LongNoticeCharacters} characters.");
        if (text.Count(char.IsLetter) > 10 && text.Where(char.IsLetter).All(char.IsUpper)) points.Add("It is all capitals.");
        if (System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(room|unit|apt)\s*#?\d", System.Text.RegularExpressions.RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(100)))
            points.Add("It seems to name a room or unit, which may point to a person.");
        return Living("assistant-announcement-check", [Fact("points", "Points to look at", "COUNT", points.Count)], points, basis, points.Count == 0 ? "None of the fixed checks found anything." : null);
    }

    public static ToolResultData AssistantRepeatFailures(AssistantWorkspaceData w)
    {
        var repeats = w.Inspections.SelectMany(i => i.Failed.Distinct().Select(f => (i.Area, Item: f))).GroupBy(x => x).Where(g => g.Count() > 1).OrderByDescending(g => g.Count()).ToList();
        return Living("assistant-repeat-failures",
        [
            Fact("inspections", "Inspections looked at", "COUNT", w.Inspections.Count),
            Fact("repeats", "Checks failed more than once", "COUNT", repeats.Count),
        ], repeats.Select(g => $"{g.Key.Area}: {g.Key.Item}, {g.Count()} times.").ToList(), "Your recorded inspections. It does not say why a check failed.",
            repeats.Count == 0 ? "No check has failed twice." : null);
    }

    public static ToolResultData AssistantConcernRoute(string? category)
    {
        var c = AssistantRules.Concern(category) ?? AssistantRules.Concerns[0];
        var urgent = c.Code is "SAFETY" or "MEDICAL";
        return Living("assistant-concern-route", [], urgent ? ["If anyone is in danger, call emergency services first."] : [], "The concern routing list.", $"{c.Label} goes to: {c.RouteTo}.");
    }

    public static ToolResultData AssistantTraining(DateOnly today, AssistantWorkspaceData w)
    {
        var missing = w.Training.Where(t => t.Completed is null || t.Expires < today).ToList();
        var soon = w.Training.Where(t => t.Completed is not null && t.Expires is { } e && e >= today && e <= today.AddDays(TrainingSoonDays)).ToList();
        return Living("assistant-training",
        [
            Fact("missing", "Missing or expired", "COUNT", missing.Count),
            Fact("soon", $"Expiring within {TrainingSoonDays} days", "COUNT", soon.Count),
            Fact("left", "Days left in your appointment", "DAYS", Math.Max(0, w.Assignment.DaysLeft)),
        ], missing.Select(t => $"{t.Course}: {t.State}.").Concat(soon.Select(t => $"{t.Course}: expires {Day(t.Expires!.Value)}."))
            .Concat(w.Assignment.EndsWith.Select(x => $"Ends on {Day(w.Assignment.End)}: {x}")).ToList(), "Your training record and appointment.");
    }

    public static ToolResultData AssistantHandoffDraft(AssistantWorkspaceData w)
    {
        var duties = w.Duties.Where(d => d.State != "Completed").ToList();
        var waiting = w.Announcements.Count(a => a.State != "Approved" && a.State != "Declined");
        var unread = w.Handoffs.Count(h => h.AcknowledgedBy is null);
        var draft = string.Create(CultureInfo.InvariantCulture, $"Open at handoff: {duties.Count} tasks ({duties.Count(d => d.Overdue)} overdue), {waiting} announcements waiting, {unread} handoffs not acknowledged.");
        return Living("assistant-handoff-draft", [Fact("open", "Tasks not finished", "COUNT", duties.Count)], duties.Select(d => $"{d.Title}, {d.Place}, due {Day(d.Due)}.").ToList(),
            "Counts from your shift now. No resident is named.", draft: draft);
    }
}
