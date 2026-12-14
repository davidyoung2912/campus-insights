using System.Globalization;
using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Services;

/// <summary>
/// Resident communications for the Home board. Pure arrangement of what the page itself returns, so a widget never shows more than the page would. A row names a property and a unit
/// code, never a resident, and carries no id.
/// </summary>
public static class ResidentCommsDashboardBuilder
{
    private static TableColumn Col(string key, string label, string type = "TEXT") => new(key, label, type, type == "TEXT" ? "LEFT" : "RIGHT", true);
    private static IReadOnlyDictionary<string, object?> Row(params (string Key, object? Value)[] cells) => cells.ToDictionary(c => c.Key, c => c.Value);

    public static DashboardData Build(ResidentCommsData data, ScopeContext scope, DateOnly asOf)
    {
        const string route = "/resident-comms";
        var byProperty = data.ByProperty.OrderByDescending(l => l.Overdue + l.Disputed).ThenByDescending(l => l.Open).ThenBy(l => l.PropertyName, StringComparer.Ordinal).ToList();
        var overview = new DataTableWidget("Resident communications by property",
            [Col("property", "Property"), Col("open", "Open", "NUMBER"), Col("overdue", "Overdue", "NUMBER"), Col("disputed", "Disputed", "NUMBER"), Col("ack", "Acknowledged", "PERCENT"), Col("answer", "Answer days", "NUMBER")],
            byProperty.Select(l => Row(("property", l.PropertyName), ("open", l.Open), ("overdue", l.Overdue), ("disputed", l.Disputed), ("ack", l.AcknowledgementRatePercent / 100m), ("answer", l.AnswerDays))).ToList(),
            TotalRows: byProperty.Count, Route: route);
        var oldest = new DataTableWidget("Oldest open resident items",
            [Col("property", "Property"), Col("unit", "Unit"), Col("item", "Item"), Col("status", "Status"), Col("days", "Days open", "NUMBER")],
            data.OldestOpen.Select(o => Row(("property", o.PropertyName), ("unit", o.UnitCode), ("item", o.Title), ("status", o.Status), ("days", o.DaysOpen))).ToList(),
            TotalRows: data.OldestOpen.Count, Route: route);
        IReadOnlyList<Widget> widgets =
        [
            new("comms-by-property", "TABLE", overview.Title, 10, true, Table: overview, Route: route),
            new("comms-oldest-open", "TABLE", oldest.Title, 20, true, Table: oldest, Route: route),
        ];
        return new("RESIDENT_COMMS", "RESIDENT_COMMS", "Resident communications", scope, [], widgets, "Across the properties in your scope", ["regionId", "propertyId"],
            LastUpdatedText: $"Data as of {asOf.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}");
    }
}
