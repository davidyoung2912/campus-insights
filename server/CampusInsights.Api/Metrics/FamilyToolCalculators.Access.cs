using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// The move-in, supporter, delegate and everyone tools of Campus Family (TA3). Pure. A draft names no resident and carries no pass or pickup code; what the resident has not shared is
/// said to be not shared, never guessed.
/// </summary>
public static partial class ToolCalculators
{
    /// <summary>How far back "New notices" starts. Untuned.</summary>
    public const int FamilyNoticeDays = 14;

    private const string NotSharedArrival = "The resident has not shared the arrival time with you.";

    private static string Appointment(FamilyAppointmentData a) => $"{Day(a.Date)} at {Clock(a.StartMinute)}";

    public static ToolResultData FamilyLeaveBy(DateOnly today, bool shared, FamilyAppointmentData? appointment, int? travel, int buffer)
    {
        const string basis = "The shared arrival time less the journey and spare time you give. Traffic and queues are not known here.";
        var leave = appointment is null || travel is null ? (DateTime?)null : appointment.Date.ToDateTime(TimeOnly.MinValue).AddMinutes(appointment.StartMinute - travel.Value - buffer);
        return Living("family-leave-by", [Fact("days", "Days to arrival", "DAYS", appointment is null ? null : appointment.Date.DayNumber - today.DayNumber)],
            appointment is null ? [] : [$"Arrival is {Appointment(appointment)}.", $"{travel?.ToString(CultureInfo.InvariantCulture) ?? "No"} minutes of journey and {buffer} minutes spare."], basis,
            !shared ? NotSharedArrival : appointment is null ? "No arrival time is booked yet." : leave is { } l ? $"Leave by {l:HH:mm} on {Day(DateOnly.FromDateTime(l))}." : "Type your journey time to get a leave-by time.");
    }

    public static ToolResultData FamilyStillToDo(DateOnly today, FamilyMoveInData moveIn, FamilyTasksData tasks, FamilyChargesData charges)
    {
        List<string> lines =
        [
            .. moveIn.Checklist.Where(i => i.Status == FamilyMoveInRules.Open).Select(i => $"- Checklist: {i.Title}"),
            .. tasks.Tasks.Where(t => t.State != FamilyTaskRules.Done).OrderBy(t => t.DueDate).Select(t => $"- {t.Title}, due {Day(t.DueDate)}"),
            .. OpenCharges(charges).Select(ChargeLine),
        ];
        return Living("family-still-to-do", [Fact("open", "Open items", "COUNT", lines.Count)], [], "Your checklist, your tasks and the charges you can see.",
            lines.Count == 0 ? "Nothing of yours is open." : null, lines.Count == 0 ? null : Lines([$"Still to do as of {Day(today)}"], lines));
    }

    public static ToolResultData FamilyNewNotices(DateOnly today, IReadOnlyList<FamilyNoticeData> notices, DateOnly? since)
    {
        var from = since ?? today.AddDays(-FamilyNoticeDays);
        var found = notices.Where(n => DateOnly.FromDateTime(n.PostedUtc) >= from).OrderByDescending(n => n.PostedUtc).ToList();
        var lines = found.Select(n => $"{Day(DateOnly.FromDateTime(n.PostedUtc))}, {n.KindTitle}: {n.Title}. {n.Body}").ToList();
        return Living("family-new-notices", [Fact("count", $"Since {Day(from)}", "COUNT", found.Count)], lines, "The property's notices that your relationship is shown.",
            found.Count == 0 ? "No notice since then." : null);
    }

    public static ToolResultData FamilyCountdown(DateOnly today, FamilySupportTasksData tasks, FamilyScopeData scope)
    {
        var open = tasks.Tasks.Where(t => t.State != FamilyTaskRules.Done).OrderBy(t => t.DueDate).ToList();
        List<string> working = [.. open.Select(t => $"{t.Title}: {Away(t.DueDate, today)}.")];
        if (scope.EndsAtMoveIn) working.Add("Your access ends at move-in.");
        return Living("family-countdown",
        [
            Fact("next", "Days to your next task", "DAYS", open.Count == 0 ? null : open[0].DueDate.DayNumber - today.DayNumber),
            Fact("access", "Days of access left", "DAYS", scope.LastDay is { } l ? l.DayNumber - today.DayNumber : null),
        ], working, "Tasks the resident gave you and the last day on your access.",
            !tasks.Shared ? "The resident has not shared tasks with you." : scope.LastDay is { } d ? $"Your access runs to {Day(d)}." : null);
    }

    public static ToolResultData FamilyPackingTrip(FamilyArrivalData arrival, FamilySupportTasksData tasks)
    {
        List<string> lines = [$"Trip to {arrival.PropertyName}"];
        lines.Add(arrival.Appointment is { } a ? $"Arrival: {Appointment(a)}" : arrival.AppointmentShared ? "Arrival: not booked yet" : "Arrival time: not shared with me");
        lines.AddRange(arrival.Notices.Select(n => $"- {n.KindTitle}: {n.Body}"));
        var mine = tasks.Tasks.Where(t => t.State != FamilyTaskRules.Done).Select(t => $"- {t.Title}").ToList();
        if (mine.Count > 0) lines.AddRange(["", "My tasks:", .. mine]);
        lines.AddRange(["", "To pack or bring:", "- "]);
        return Living("family-packing-trip", [], [], "The property's arrival notices and your own tasks. Add your own packing lines.", draft: Lines(lines));
    }

    public static ToolResultData FamilyWhoHandles(string? about)
    {
        var (answer, who) = about switch
        {
            "PROPERTY" => ("Ask the property team from Support request and human contact.", "Property team"),
            "MONEY" => ("The resident decides about rent, charges and the lease. Being a supporter gives you no access to them.", "The resident"),
            "REPAIR" => ("The resident reports repairs from their own app. If anyone may be in danger, call emergency services.", "The resident"),
            "ACCESS" => ("The resident chooses what you see and can end it. The property team can help with signing in.", "The resident"),
            _ => ("Ask the property team from Support request and human contact.", "Property team"),
        };
        return Living("family-who-handles", [], [answer], "Fixed answers from your relationship's rules.", $"Ask: {who}.");
    }

    public static ToolResultData FamilyBeforeEnd(DateOnly today, FamilyScopeData scope, FamilySupportTasksData tasks, FamilyCasesData cases)
    {
        var open = tasks.Tasks.Count(t => t.State != FamilyTaskRules.Done);
        var waiting = cases.Cases.Count(c => c.Answer is null);
        List<string> lines =
        [
            open == 0 ? "No task is open." : $"Finish or tell the resident about {open} open {(open == 1 ? "task" : "tasks")}.",
            waiting == 0 ? "No question is waiting for an answer." : $"Read the answers to {waiting} waiting {(waiting == 1 ? "question" : "questions")}.",
            scope.Shared.Count == 0 ? "Nothing private is shared with you now." : $"You will stop seeing: {string.Join(", ", scope.Shared.Select(t => t.Label.ToLowerInvariant()))}.",
        ];
        return Living("family-before-end", [Fact("days", "Days of access left", "DAYS", scope.LastDay is { } l ? l.DayNumber - today.DayNumber : null)], lines,
            "Your access, your tasks and your own questions.", scope.LastDay is { } d ? $"Your last day is {Day(d)}." : scope.EndsAtMoveIn ? "Your access ends at move-in." : "No last day is set.");
    }

    private static string PickupUntil(FamilyPickupData p) => $"{p.ItemLabel}, until {Day(DateOnly.FromDateTime(p.ExpiresAtUtc))}";

    public static ToolResultData FamilyArrivalTimeline(FamilyDelegateArrivalData arrival, FamilySupportTasksData tasks, FamilyPickupsData pickups)
    {
        var rows = new List<DatedLine>();
        if (arrival.Appointment is { } a) rows.Add(new(a.Date, $"Arrive at {Clock(a.StartMinute)}"));
        rows.AddRange(tasks.Tasks.Where(t => t.State != FamilyTaskRules.Done).Select(t => new DatedLine(t.DueDate, t.Title)));
        rows.AddRange(pickups.Pickups.Where(p => p.State == FamilyDelegateRules.PickupOpen).Select(p => new DatedLine(DateOnly.FromDateTime(p.ExpiresAtUtc), $"Last day to collect: {p.ItemLabel.ToLowerInvariant()}")));
        var lines = rows.OrderBy(r => r.Date).Select(r => $"- {Day(r.Date)}: {r.Label}").ToList();
        return Living("family-arrival-timeline", [Fact("steps", "Steps", "COUNT", lines.Count)], [],
            "Only what the resident has shared. The pass and pickup codes are left out.",
            !arrival.AppointmentShared ? NotSharedArrival : lines.Count == 0 ? "Nothing is dated yet." : null,
            lines.Count == 0 ? null : Lines([$"Arrival at {arrival.PropertyName}"], lines));
    }

    public static ToolResultData FamilyDelayCheck(FamilyDelegateArrivalData arrival, DateOnly today, DateOnly? day, string? time)
    {
        const string basis = "The new time against the booked one. It reports nothing and moves no booking.";
        var booked = arrival.Appointment;
        var parsed = TimeOnly.TryParseExact(time?.Trim(), ["H:mm", "HH:mm"], CultureInfo.InvariantCulture, DateTimeStyles.None, out var t);
        int? late = booked is null || day is null || !parsed ? null : (day.Value.DayNumber - booked.Date.DayNumber) * 1440 + (t.Hour * 60 + t.Minute) - booked.StartMinute;
        var tooFar = day is { } d && (d < today || d.DayNumber - today.DayNumber > FamilyDelegateRules.MaxDelayDays);
        return Living("family-delay-check", [Fact("late", "Minutes after the booked time", "COUNT", late)],
            booked is null ? [] : [$"Booked: {Appointment(booked)}."], basis,
            !arrival.AppointmentShared ? NotSharedArrival : booked is null ? "No arrival time is booked yet." : late is null ? "Choose the new day and type the time as 14:30."
            : tooFar ? $"A delay can be reported for today up to {FamilyDelegateRules.MaxDelayDays} days ahead." : late <= 0 ? "That is not later than the booked time." : "Report it from Changes so the resident sees it.");
    }

    public static ToolResultData FamilyPickupCard(FamilyPickupsData pickups)
    {
        var open = pickups.Pickups.Where(p => p.State == FamilyDelegateRules.PickupOpen).ToList();
        return Living("family-pickup-card", [Fact("open", "Waiting for you", "COUNT", pickups.Shared ? open.Count : null)], open.Select(PickupUntil).ToList(),
            "Show the code from the pickup page at the front desk, with photo identification. The code is not copied here.",
            !pickups.Shared ? "The resident has not shared pickups with you." : open.Count == 0 ? "Nothing is waiting for you." : "Bring photo identification.");
    }

    public static ToolResultData FamilyHandoverNote(FamilySupportTasksData tasks, FamilyReceiptData receipt)
    {
        var left = tasks.Tasks.Where(t => t.State != FamilyTaskRules.Done).Select(t => $"- {t.Title}, due {Day(t.DueDate)}").ToList();
        var done = receipt.Entries.Select(e => $"- {e.Text}").ToList();
        return Living("family-handover-note",
        [
            Fact("done", "Done", "COUNT", done.Count),
            Fact("left", "Left", "COUNT", tasks.Shared ? left.Count : null),
        ], [], "Your own completed steps and open tasks. No code is included.",
            draft: Lines(["Done:"], done.Count == 0 ? ["- Nothing yet"] : done, ["", "Left:"], !tasks.Shared ? ["- Tasks are not shared with me"] : left.Count == 0 ? ["- Nothing"] : left));
    }

    public static ToolResultData FamilyMyDates(DateOnly today, IReadOnlyList<DatedLine> dates)
    {
        var lines = dates.Where(d => d.Date >= today).OrderBy(d => d.Date).Select(d => $"- {Day(d.Date)} ({Away(d.Date, today)}): {d.Label}").ToList();
        return Living("family-my-dates", [Fact("count", "Dates ahead", "COUNT", lines.Count)], lines, "Dates from your own pages, today onwards.",
            lines.Count == 0 ? "No date of yours is ahead." : null, lines.Count == 0 ? null : Lines(["My dates"], lines));
    }

    public static ToolResultData FamilyWhatCanSee(IReadOnlyList<string> sees, IReadOnlyList<string> never, DateOnly? until, bool endsAtMoveIn, DateOnly today)
    {
        return Living("family-what-can-see", [Fact("days", "Days of access left", "DAYS", until is { } u ? u.DayNumber - today.DayNumber : null)],
            [.. sees.Select(s => $"You see: {s}"), .. never.Select(s => $"You do not see: {s}")], "Your relationship's rules and the end date on file.",
            until is { } d ? $"Until {Day(d)}." : endsAtMoveIn ? "Until move-in." : "No end date is on file.");
    }

    public static ToolResultData FamilyQuestionBuilder(IReadOnlyList<(string Code, string Label)> topics, string? property, string? topic, string? question)
    {
        var (picked, chooser) = Choose("topic", "About", topics.Select(t => new ToolOption(t.Code, t.Label)).ToList(), t => t.Value, t => t.Label, topic);
        var text = question?.Trim();
        const string basis = "A starting note to paste into your help form. Never write card, bank or identity numbers.";
        if (!string.IsNullOrEmpty(text) && FamilySupporterRules.HasLongNumber(text))
            return Living("family-question-builder", [], [], basis, "Take out the long number, then try again.", chooser: chooser);
        return Living("family-question-builder", [], [], basis, string.IsNullOrEmpty(text) ? "Type your question to get the note." : null,
            string.IsNullOrEmpty(text) || picked is null ? null : Lines([$"About: {picked.Label}", $"Property: {property}", "", text]), chooser);
    }

    public static ToolResultData FamilyNotificationSummary(IReadOnlyList<(string Title, bool On)> choices, IReadOnlyList<string> wouldSend)
    {
        var on = choices.Where(c => c.On).Select(c => c.Title).ToList();
        return Living("family-notification-summary",
        [
            Fact("on", "Turned on", "COUNT", on.Count),
            Fact("off", "Turned off", "COUNT", choices.Count - on.Count),
            Fact("send", "Would be sent now", "COUNT", wouldSend.Count),
        ], [.. choices.Select(c => $"{c.Title}: {(c.On ? "on" : "off")}"), .. wouldSend.Select(w => $"Would send: {w}")], "Your own choices. The demonstration sends nothing.");
    }
}
