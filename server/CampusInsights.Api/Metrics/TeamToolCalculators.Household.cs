using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The roommate's tools (TA2). Pure; only what the household chose to share, and no draft names a roommate.</summary>
public static partial class ToolCalculators
{
    private const string Left = "You have left this household, so there is nothing to show.";

    public static ToolResultData HouseTaskLoad(HouseholdWorkspaceData w)
    {
        const string basis = "Open shared tasks as they stand. Private tasks are not counted.";
        if (w.State != "ACTIVE") return Living("house-task-load", [], [], basis, Left);
        var open = w.Tasks.Where(t => !t.Done && !t.Private).ToList();
        var rows = w.Members.Select(m => new ToolTableRowData($"m{m.No}", m.IsMe ? "You" : $"Roommate {m.No}", "COUNT", [open.Count(t => t.AssigneeNo == m.No)]))
            .Append(new ToolTableRowData("none", "No one yet", "COUNT", [open.Count(t => t.AssigneeNo is null)])).ToList();
        return Living("house-task-load", [Fact("open", "Open shared tasks", "COUNT", open.Count)], [], basis,
            open.Count == 0 ? "No shared task is open." : null, table: new ToolTableData("Open tasks", ["Tasks"], rows));
    }

    public static ToolResultData HouseSharedCalendar(DateOnly today, HouseholdWorkspaceData w)
    {
        const string basis = "Bookings, arrivals and due dates the household shares, from today.";
        if (w.State != "ACTIVE") return Living("house-shared-calendar", [], [], basis, Left);
        var lines = w.Bookings.Select(b => new DatedLine(b.Date, $"{b.Amenity}, {b.Time}"))
            .Concat(w.Arrivals.Where(a => a.Date is not null).Select(a => new DatedLine(a.Date!.Value, a.IsMe ? "Your arrival" : "A roommate arrives")))
            .Concat(w.Tasks.Where(t => !t.Done && !t.Private && t.Due is not null).Select(t => new DatedLine(t.Due!.Value, $"Task due: {t.Title}")))
            .Where(l => l.Date >= today).OrderBy(l => l.Date).ThenBy(l => l.Label, StringComparer.Ordinal).Select(l => $"{Day(l.Date)}: {l.Label}").ToList();
        return Living("house-shared-calendar", [Fact("items", "Dates ahead", "COUNT", lines.Count)], lines, basis,
            lines.Count == 0 ? "Nothing shared is ahead." : null, lines.Count == 0 ? null : Lines(["Household dates"], lines));
    }

    public static ToolResultData HouseArrivalOverlap(DateOnly today, HouseholdWorkspaceData w)
    {
        const string basis = "Arrival times that have been shared, with your own. Anyone who has not shared is not counted.";
        if (w.State != "ACTIVE") return Living("house-arrival-overlap", [], [], basis, Left);
        var dated = w.Arrivals.Where(a => a.Date >= today).ToList();
        var days = dated.GroupBy(a => a.Date!.Value).Where(g => g.Count() > 1).OrderBy(g => g.Key).ToList();
        return Living("house-arrival-overlap",
        [
            Fact("shared", "Arrivals with a date", "COUNT", dated.Count),
            Fact("days", "Days with more than one", "COUNT", days.Count),
        ], days.Select(g => $"{Day(g.Key)}: {g.Count()} people ({string.Join(", ", g.Select(a => a.When ?? "no time").Distinct())}).").ToList(), basis,
            dated.Count < 2 ? "Fewer than two arrivals have a date, so there is nothing to compare." : days.Count == 0 ? "No two arrivals share a day." : null);
    }

    public static ToolResultData HouseMissingAreas(HouseholdWorkspaceData w)
    {
        const string basis = "Your own room observations.";
        if (w.State != "ACTIVE") return Living("house-missing-areas", [], [], basis, Left);
        var missing = w.Observations.Where(o => o.Condition is null).Select(o => o.Area).ToList();
        return Living("house-missing-areas",
        [
            Fact("done", "Areas recorded", "COUNT", w.Observations.Count - missing.Count),
            Fact("missing", "Still to record", "COUNT", missing.Count),
        ], missing, basis, missing.Count == 0 ? "Every area is recorded." : null);
    }

    public static ToolResultData HouseCopyGuide(HouseholdWorkspaceData w)
    {
        const string basis = "The property's general guide, as shown to you.";
        if (w.Guide is not { } g) return Living("house-copy-guide", [], [], basis, w.State != "ACTIVE" ? Left : "There is no guide for this building yet.");
        return Living("house-copy-guide", [], [], basis, draft: Lines([$"{w.PropertyName} guide, reviewed {Day(g.ReviewedOn)}", $"Arrival: {g.Arrival}", $"Parking: {g.Parking}", $"Loading: {g.Loading}", $"Services: {g.Services}"]));
    }

    public static ToolResultData HouseLeaving(HouseholdWorkspaceData w)
    {
        const string basis = "What this account can see now. Leaving ends access at once. What the residents keep is not changed by this tool.";
        if (w.State != "ACTIVE") return Living("house-leaving", [], [], basis, Left);
        return Living("house-leaving",
        [
            Fact("tasks", "Open tasks you would lose sight of", "COUNT", w.Tasks.Count(t => !t.Done)),
            Fact("private", "Of them, private to you", "COUNT", w.Tasks.Count(t => !t.Done && t.Private)),
            Fact("bookings", "Shared bookings", "COUNT", w.Bookings.Count),
            Fact("requests", "Shared repair requests", "COUNT", w.Requests.Count),
        ], ["The household list, the board, shared bookings and requests.", "The building guide and notices shown to you.", "Your arrival, room observations and introduction are no longer shown to you."], basis);
    }
}
