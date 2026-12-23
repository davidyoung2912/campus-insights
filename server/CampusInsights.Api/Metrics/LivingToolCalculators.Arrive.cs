using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Home, updates, getting ready, inspection and paying.</summary>
public static partial class ToolCalculators
{
    public static ToolResultData LivingMyWeek(DateOnly today, BalanceData balance, AmenitiesData amenities, EventsData events, GuestsData guests, PackagesData parcels)
    {
        var end = today.AddDays(LivingWeekDays);
        var dues = balance.Lines.Where(l => l.Open > 0m && l.DueDate <= end).ToList();
        var bookings = amenities.Bookings.Where(b => b.Date >= today && b.Date <= end && b.Status is "BOOKED" or "CHECKED_IN").ToList();
        var going = events.Items.Where(e => e.Status == "GOING" && e.Date >= today && e.Date <= end).ToList();
        var visits = guests.Items.Where(g => g.Status == "ACTIVE" && g.VisitDate <= end).ToList();
        List<DatedLine> dated =
        [
            .. dues.Select(l => new DatedLine(l.DueDate, $"{l.Label}: {Money(l.Open)}{(l.DueDate < today ? " (overdue)" : "")}")),
            .. bookings.Select(b => new DatedLine(b.Date, $"{b.AmenityLabel} at {Clock(b.StartMinute)}")),
            .. going.Select(e => new DatedLine(e.Date, $"{e.Title} at {Clock(e.StartMinute)}, {e.Place}")),
            .. visits.Select(g => new DatedLine(g.VisitDate, $"A guest, {g.Nights} {(g.Nights == 1 ? "night" : "nights")}")),
        ];
        var working = dated.OrderBy(d => d.Date).Select(d => $"{Day(d.Date)}: {d.Label}").ToList();
        if (parcels.Waiting > 0) working.Add($"Parcels waiting for you now: {parcels.Waiting}.");
        return Living("living-my-week",
        [
            Fact("due", "Falls due or overdue", "CURRENCY", dues.Sum(l => l.Open)),
            Fact("bookings", "Bookings", "COUNT", bookings.Count),
            Fact("events", "Events you are going to", "COUNT", going.Count),
            Fact("guests", "Guest visits", "COUNT", visits.Count),
            Fact("parcels", "Parcels waiting", "COUNT", parcels.Waiting),
        ], working, $"Your charges, bookings, events, guest passes and parcels, from today to {Day(end)}.", dated.Count == 0 ? "Nothing is dated in the next 7 days." : null);
    }

    public static ToolResultData LivingKeyDates(DateOnly today, LivingProfileData profile, ArrivalData arrival, LivingRenewalData renewal, MoveOutData moveOut, BalanceData balance)
    {
        List<DatedLine> dates =
        [
            new(profile.LeaseStart, "Lease starts"),
            new(profile.MoveInDate, "Move-in day"),
            new(profile.LeaseEnd, "Lease ends"),
        ];
        if (arrival.Booking is { } slot) dates.Add(new(slot.Date, $"Your move-in time, {Clock(slot.StartMinute)}"));
        if (renewal.Offer is { } offer)
        {
            dates.Add(new(offer.EarlyBy, "Last day of the early renewal rate"));
            dates.Add(new(offer.ClosesOn, "Renewal offer closes"));
        }
        dates.AddRange(moveOut.Bookings.Select(b => new DatedLine(b.Date, $"Move-out booking ({Words(b.Kind)}), {Clock(b.StartMinute)}")));
        if (balance.Lines.Where(l => l.Open > 0m && l.DueDate >= today).MinBy(l => l.DueDate) is { } next) dates.Add(new(next.DueDate, $"Next charge due: {next.Label}"));
        var ahead = dates.Where(d => d.Date >= today).OrderBy(d => d.Date).ToList();
        return Living("living-key-dates",
        [
            Fact("next", "Next date in", "DAYS", ahead.Count == 0 ? null : ahead[0].Date.DayNumber - today.DayNumber),
            Fact("leaseEnd", "Days to lease end", "DAYS", profile.LeaseEnd >= today ? profile.LeaseEnd.DayNumber - today.DayNumber : null),
        ], dates.OrderBy(d => d.Date).Select(d => $"{Day(d.Date)}: {d.Label}, {Away(d.Date, today)}").ToList(),
            "Your lease, move-in slot, renewal offer, move-out bookings and next charge.",
            ahead.Count == 0 ? "No dates are still ahead." : $"Next: {ahead[0].Label}, {Away(ahead[0].Date, today)}.");
    }

    private static string Words(string code) => code.Replace('_', ' ').Replace('-', ' ').ToLowerInvariant();

    /// <summary>Overdue money first, then items that ask for you, then required readiness items, then parcels to collect soon.</summary>
    public static ToolResultData LivingDoFirst(BalanceData balance, IReadOnlyList<TouchpointItemData> updates, ReadinessData? readiness, PackagesData parcels)
    {
        List<string> list = [];
        list.AddRange(balance.Lines.Where(l => l.Status == "OVERDUE").OrderBy(l => l.DueDate).Select(l => $"Overdue since {Day(l.DueDate)}: {l.Label}, {Money(l.Open)}"));
        list.AddRange(updates.Where(u => u.NeedsYou).OrderBy(u => u.DueOn ?? DateOnly.MaxValue).Select(u => $"Waiting for your answer: {u.Title}{(u.DueOn is { } d ? $", by {Day(d)}" : "")}"));
        if (readiness is not null)
            list.AddRange(readiness.Groups.SelectMany(g => g.Items).Where(i => i.Required && !ReadinessStatuses.IsDone(i.Status)).Select(i => $"Before move-in: {i.Label}"));
        list.AddRange(parcels.Items.Where(p => p.CollectSoon).Select(p => $"Collect a parcel from {p.Carrier}, waiting {p.DaysWaiting} days"));
        return Living("living-do-first", [Fact("waiting", "Waiting for you", "COUNT", list.Count)], list.Select((l, i) => $"{i + 1}. {l}").ToList(),
            "Overdue charges, updates that need you, required move-in items and parcels to collect, in that order.", list.Count == 0 ? "Nothing is waiting for you." : $"First: {list[0]}.");
    }

    public static ToolResultData LivingCopyNotice(IReadOnlyList<TouchpointItemData> updates, string? wanted)
    {
        var (item, chooser) = Choose("notice", "Notice or update", updates, u => u.Id.ToString("N"), u => $"{u.Title} ({Day(u.IssuedOn)})", wanted);
        const string basis = "The notice as it was issued to you.";
        if (item is null) return Living("living-copy-notice", [], [], basis, "There is no notice to copy.", chooser: chooser);
        List<string> lines = [item.Title, $"{(item.Issuer is null ? "Issued" : $"From {item.Issuer}, issued")} {Day(item.IssuedOn)}"];
        if (item.DueOn is { } due) lines.Add($"Due {Day(due)}");
        lines.Add("");
        lines.Add(item.Body);
        if (item.ReplacedByTitle is not null) lines.Add($"Since replaced by: {item.ReplacedByTitle}");
        return Living("living-copy-notice", [], [], basis, draft: Lines(lines), chooser: chooser);
    }

    public static ToolResultData LivingReadyPerDay(ReadinessData readiness, int daysToMoveIn)
    {
        var open = readiness.Groups.SelectMany(g => g.Items).Where(i => i.Required && !ReadinessStatuses.IsDone(i.Status)).ToList();
        return Living("living-ready-per-day",
        [
            Fact("open", "Required items still open", "COUNT", open.Count),
            Fact("days", "Days to move-in", "DAYS", daysToMoveIn >= 0 ? daysToMoveIn : null),
            Fact("perDay", "Items a day", "NUMBER", daysToMoveIn > 0 ? Math.Round((decimal)open.Count / daysToMoveIn, 2) : null, ZeroDenominator),
        ], open.Select(i => $"{i.Label}: {i.Why}").ToList(), "Required items on your readiness checklist that are not submitted or verified.",
            open.Count == 0 ? "Every required item is in." : $"{open.Count} required {(open.Count == 1 ? "item blocks" : "items block")} ready.");
    }

    public static ToolResultData LivingLeaveBy(ArrivalData arrival, int? travel, int buffer)
    {
        const string basis = "Your booked move-in time less the journey and spare time you give. Traffic and queues are not known here.";
        var booking = arrival.Booking;
        var leave = booking is null || travel is null ? (DateTime?)null : booking.Date.ToDateTime(TimeOnly.MinValue).AddMinutes(booking.StartMinute - travel.Value - buffer);
        List<string> working = [];
        if (booking is not null) working.Add($"Your time is {Day(booking.Date)}, {Clock(booking.StartMinute)} to {Clock(booking.EndMinute)}; unloading until {Clock(booking.LoadingEndMinute)}.");
        if (travel is { } t) working.Add($"{t} minutes of journey and {buffer} minutes spare.");
        return Living("living-leave-by",
            [Fact("days", "Days to your time", "DAYS", booking is null ? null : booking.Date.DayNumber - arrival.Today.DayNumber)],
            working, basis,
            booking is null ? "Book a move-in time first." : leave is { } l ? $"Leave by {l:HH:mm} on {Day(DateOnly.FromDateTime(l))}." : "Type your journey time to get a leave-by time.");
    }

    public static ToolResultData LivingArrivalSheet(LivingProfileData profile, ArrivalData arrival, ReadinessData readiness, PackingData packing)
    {
        var open = readiness.Groups.SelectMany(g => g.Items).Where(i => i.Required && !ReadinessStatuses.IsDone(i.Status)).Select(i => $"- {i.Label}").ToList();
        var mine = packing.Items.Where(p => p.Mine).Select(p => $"- {p.Label}").ToList();
        List<string> lines = [$"Move-in: {Day(profile.MoveInDate)}", $"{profile.PropertyName}, unit {profile.UnitCode}"];
        lines.Add(arrival.Booking is { } b ? $"Time: {Clock(b.StartMinute)} to {Clock(b.EndMinute)}, unloading until {Clock(b.LoadingEndMinute)}" : "Time: not booked yet");
        lines.Add("");
        lines.Add(open.Count == 0 ? "Required items: all in." : "Still to do:");
        lines.AddRange(open);
        if (mine.Count > 0) { lines.Add(""); lines.Add("I am bringing for the home:"); lines.AddRange(mine); }
        return Living("living-arrival-sheet", [], [], "Your move-in time, required readiness items and your packing claims. The pass code is left out.", draft: Lines(lines));
    }

    public static ToolResultData LivingUnclaimedPacking(PackingData packing)
    {
        var free = packing.HasHousehold ? packing.Items.Where(p => p.ClaimedBy is null && !p.Mine).ToList() : [];
        return Living("living-unclaimed-packing",
            [Fact("unclaimed", "Nobody bringing", "COUNT", packing.HasHousehold ? free.Count : null)],
            free.Select(p => $"{p.Group}: {p.Label}").ToList(), "The shared packing list for your home.",
            !packing.HasHousehold ? "You have no shared home to pack for." : free.Count == 0 ? "Everything on the list has someone." : null,
            free.Count == 0 ? null : Lines(["Nobody has said they will bring these yet:"], free.Select(p => $"- {p.Label}")));
    }

    public static ToolResultData LivingCoverageCheck(InspectionData inspection)
    {
        var unanswered = inspection.Areas.Where(a => a.Condition is null).ToList();
        var defects = inspection.Areas.Where(a => a.Condition == InspectionCatalog.Defect).ToList();
        var noNote = defects.Where(a => string.IsNullOrWhiteSpace(a.Note)).ToList();
        var noPhoto = defects.Where(a => a.PhotoCode is null).ToList();
        List<string> working =
        [
            .. unanswered.Select(a => $"Not answered: {a.Label}"),
            .. noNote.Select(a => $"Defect with no note: {a.Label}"),
            .. noPhoto.Select(a => $"Defect with no photo: {a.Label}"),
        ];
        return Living("living-coverage-check",
        [
            Fact("unanswered", "Areas not answered", "COUNT", unanswered.Count),
            Fact("noNote", "Defects with no note", "COUNT", noNote.Count),
            Fact("noPhoto", "Defects with no photo", "COUNT", noPhoto.Count),
        ], working, "Your move-in inspection as it is saved.",
            inspection.Submitted ? "Your inspection is submitted." : working.Count == 0 ? "Nothing is missing. It can be submitted." : null);
    }

    public static ToolResultData LivingDueBy(DateOnly today, BalanceData balance, DateOnly? by)
    {
        var day = by ?? today.AddDays(LivingDueByDays);
        var lines = balance.Lines.Where(l => l.Open > 0m && l.DueDate <= day).OrderBy(l => l.DueDate).ToList();
        return Living("living-due-by",
        [
            Fact("total", $"Due by {Day(day)}", "CURRENCY", lines.Sum(l => l.Open)),
            Fact("overdue", "Of it overdue", "CURRENCY", lines.Where(l => l.Status == "OVERDUE").Sum(l => l.Open)),
            Fact("charges", "Charges", "COUNT", lines.Count),
        ], lines.Select(l => $"{Day(l.DueDate)}: {l.Label}, {Money(l.Open)}").ToList(),
            "Open amounts on charges already raised. Charges not yet raised are not in it.");
    }

    public static ToolResultData LivingExplainCharge(BalanceData balance, string? wanted)
    {
        var (line, chooser) = Choose("charge", "Charge", balance.Lines, l => $"{l.TypeCode}|{l.DueDate:yyyy-MM-dd}", l => $"{l.Label}, due {Day(l.DueDate)}", wanted);
        const string basis = "Your ledger line and the sentence the balance page gives it.";
        if (line is null) return Living("living-explain-charge", [], [], basis, "There is no charge to explain.", chooser: chooser);
        return Living("living-explain-charge",
        [
            Fact("billed", "Billed", "CURRENCY", line.Amount),
            Fact("paid", "Paid", "CURRENCY", line.Paid),
            Fact("open", "Still open", "CURRENCY", line.Open),
        ], [line.Explanation], basis, line.Explanation,
            Lines([$"{line.Label}, due {Day(line.DueDate)}", $"Billed {Money(line.Amount)}, paid {Money(line.Paid)}, open {Money(line.Open)}.", line.Explanation]), chooser);
    }

    public static ToolResultData LivingMonthBudget(BalanceData balance)
    {
        var months = balance.Lines.Where(l => l.Open > 0m).GroupBy(l => new DateOnly(l.DueDate.Year, l.DueDate.Month, 1)).OrderBy(g => g.Key).ToList();
        var table = months.Count == 0 ? null : new ToolTableData("By month due", ["Open"],
            months.Select(g => new ToolTableRowData($"{g.Key:yyyy-MM}", g.Key.ToString("MMMM yyyy", System.Globalization.CultureInfo.InvariantCulture), "CURRENCY", [g.Sum(l => l.Open)])).ToList());
        return Living("living-month-budget", [Fact("total", "Open in all", "CURRENCY", balance.Lines.Sum(l => l.Open))], [],
            $"Charges already raised, up to {DailyParameters.UpcomingChargeDays} days ahead. Later rent is not on your ledger yet.", table: table);
    }
}
