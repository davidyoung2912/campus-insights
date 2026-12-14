using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;

namespace CampusInsights.Api.Mycroft.Findings;

/// <summary>
/// Phase 27 C4 (pure): findings to chart marks. A finding gives an OPENED mark at the time it was opened and, once closed, a RECOVERED mark at the time it recovered. A mark says what
/// Mycroft recorded and when; it never says why. Marks come back oldest first so a chart can lay them along its axis.
/// </summary>
public static class ChartMarkerRules
{
    public const int MaxMarkers = 30;
    public const string Opened = "OPENED";
    public const string Recovered = "RECOVERED";

    private static readonly string[] Closed = ["RECOVERED", "RESOLVED"];

    /// <summary>A metric code is a registry code such as LEA-012; anything else is refused before it reaches a query.</summary>
    public static bool ValidMetricCode(string? code) => code is { Length: >= 5 and <= 12 } && System.Text.RegularExpressions.Regex.IsMatch(code, "^[A-Z]{2,4}-[0-9]{3}$");

    public static IReadOnlyList<MycroftChartMarker> Build(IEnumerable<ChartMarkerRow> rows)
    {
        var marks = new List<MycroftChartMarker>();
        foreach (var r in rows)
        {
            marks.Add(new MycroftChartMarker(r.Id, Opened, r.OpenedAtUtc, r.Severity, r.Title, r.State, r.PropertyId, r.PropertyName));
            // A recovery date counts only for a finding that is closed now, and never before it opened.
            if (Closed.Contains(r.State) && r.ClosedAtUtc is { } at && at >= r.OpenedAtUtc)
                marks.Add(new MycroftChartMarker(r.Id, Recovered, at, r.Severity, r.Title, r.State, r.PropertyId, r.PropertyName));
        }
        return marks.OrderBy(m => m.AtUtc).ThenBy(m => m.Kind == Opened ? 0 : 1).TakeLast(MaxMarkers).ToList();
    }
}
