using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The front desk's tools (TA2). Pure. No result names a resident or a guest, and none carries a pass or pickup code.</summary>
public static partial class ToolCalculators
{
    /// <summary>Minutes after the start of a room booking before it is listed as a no-show. Untuned.</summary>
    public const int NoShowMinutes = 15;

    private static string Joined(string text, int max) => text.Length <= max ? text : text[..(max - 1)].TrimEnd() + "…";

    public static ToolResultData DeskShiftPriorities(DeskWorkspaceData w)
    {
        var rows = w.Queue.OrderBy(q => q.Priority.Equals("High", StringComparison.OrdinalIgnoreCase) ? 0 : 1).ThenBy(q => q.Kind, StringComparer.Ordinal).ToList();
        var counts = rows.GroupBy(q => q.Kind).Select(g => new ToolTableRowData(g.Key, g.Key, "COUNT", [g.Count()])).ToList();
        return Living("desk-shift-priorities", [Fact("waiting", "Waiting", "COUNT", rows.Count)],
            counts.Select(c => $"{c.Label}: {c.Values[0]}").ToList(), "The desk queue as it stands, high priority first.",
            rows.Count == 0 ? "Nothing is waiting." : $"Start with {rows[0].Kind.ToLowerInvariant()}.", table: rows.Count == 0 ? null : new ToolTableData("By kind", ["Waiting"], counts));
    }

    public static ToolResultData DeskOverdueShelf(DeskWorkspaceData w)
    {
        var old = w.Packages.Where(p => p.DaysHeld >= DailyParameters.PackageHoldDays).OrderByDescending(p => p.DaysHeld).ToList();
        var lines = old.Select(p => $"- Shelf {p.Shelf ?? "not recorded"}: {p.Carrier}, {p.DaysHeld} days").ToList();
        return Living("desk-overdue-shelf",
        [
            Fact("held", "Parcels held", "COUNT", w.Packages.Count),
            Fact("overdue", $"Held {DailyParameters.PackageHoldDays} days or more", "COUNT", old.Count),
        ], lines, "Parcels on the desk now. No names or codes are listed.", old.Count == 0 ? "No parcel is past the hold period." : null,
            old.Count == 0 ? null : Lines(["Parcels past the hold period"], lines));
    }

    public static ToolResultData DeskGuestRule(DeskWorkspaceData w, int? nights)
    {
        var n = nights ?? 1;
        var within = n <= DailyParameters.MaxGuestNights;
        return Living("desk-guest-rule",
        [
            Fact("limit", "Nights a pass covers", "COUNT", DailyParameters.MaxGuestNights),
            Fact("over", "Passes listed that are longer", "COUNT", w.Guests.Count(g => g.Nights > DailyParameters.MaxGuestNights)),
        ], w.GuestGuidance, "The desk's guest guidance. It does not admit or refuse anyone.",
            within ? $"{n} {(n == 1 ? "night is" : "nights are")} within the rule." : $"{n} nights is longer than a pass covers.");
    }

    public static ToolResultData DeskNoShow(DeskWorkspaceData w, int minute)
    {
        var late = w.Bookings.Where(b => !b.Arrived && !b.Released && b.StartMinute + NoShowMinutes <= minute).OrderBy(b => b.StartMinute).ToList();
        return Living("desk-no-show", [Fact("late", "Not checked in", "COUNT", late.Count)],
            late.Select(b => $"{b.Amenity}, {b.Time}").ToList(), $"Today's bookings with no check-in {NoShowMinutes} minutes after the start. You decide whether to release.",
            late.Count == 0 ? "No booking is waiting for a check-in." : null);
    }

    public static ToolResultData DeskRouteQuestion(string? category)
    {
        var c = DeskRules.CategoryOf(category) ?? DeskRules.Categories[0];
        List<string> working = [$"Goes to: {c.RouteTo}"];
        if (c.Sensitive) working.Add("Do not write any detail down.");
        return Living("desk-route-question", [], working, "The desk's approved answers.", $"{c.Label}: {c.RouteTo}.", c.Answer);
    }

    public static ToolResultData DeskOutageScript(DeskWorkspaceData w, string? what)
    {
        var thing = what?.Trim();
        var call = w.Directory.FirstOrDefault(d => d.Kind == "ON_CALL");
        var emergency = w.Directory.FirstOrDefault(d => d.Kind == "EMERGENCY");
        const string basis = "A fixed script with the directory's contacts. It promises no repair time.";
        if (string.IsNullOrEmpty(thing)) return Living("desk-outage-script", [], [], basis, "Say what is down to get a script.");
        return Living("desk-outage-script", [], [], basis, draft: Lines(
            [$"We know about a problem with {thing} and it has been passed on.", "We do not have a time for it yet. Watch the building notices for updates."],
            emergency is null ? [] : [$"If anyone may be hurt: {emergency.Contact}."],
            call is null ? [] : [$"Urgent maintenance: {call.Contact}."]));
    }

    public static ToolResultData DeskCallbackWindows(DeskWorkspaceData w)
    {
        var open = w.Callbacks.Where(c => c.State is "Open" or "Attempted").ToList();
        var rows = DeskRules.Windows.Values.Select(v => new ToolTableRowData(v, v, "COUNT", [open.Count(c => c.Window == v), open.Count(c => c.Window == v && c.Urgency == DeskRules.Urgencies["URGENT"])])).ToList();
        return Living("desk-callback-windows", [Fact("open", "Open callbacks", "COUNT", open.Count)], [], "Callbacks not yet completed or passed on.",
            open.Count == 0 ? "No callback is open." : null, table: open.Count == 0 ? null : new ToolTableData("By window", ["Open", "Urgent"], rows));
    }

    public static ToolResultData DeskHandoffDraft(DeskWorkspaceData w)
    {
        var parcels = w.Packages.Count(p => p.DaysHeld >= DailyParameters.PackageHoldDays);
        var issues = w.Packages.Count(p => p.IssueId is not null);
        var calls = w.Callbacks.Count(c => c.State is "Open" or "Attempted");
        var questions = w.Questions.Count(q => !q.Closed);
        var draft = string.Create(CultureInfo.InvariantCulture, $"Open at handoff: {calls} callbacks, {questions} questions, {issues} parcel issues, {parcels} parcels past the hold period.");
        return Living("desk-handoff-draft", [Fact("unread", "Handoffs not acknowledged", "COUNT", w.Summary.UnacknowledgedHandoffs)], [],
            "Counts from the desk now. No resident is named.", draft: Joined(draft, DeskRules.MaxHandoff));
    }
}
