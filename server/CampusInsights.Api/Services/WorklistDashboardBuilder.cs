using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>
/// Pricing, resident collections and turns across the properties in scope, for the Home board. Pure arrangement of what each property's own page returns, so a widget never shows more
/// than the page would. No row carries an id and none lists an account or a unit.
/// </summary>
public static class WorklistDashboardBuilder
{
    private static TableColumn Col(string key, string label, string type = "TEXT") => new(key, label, type, type == "TEXT" ? "LEFT" : "RIGHT", true);
    private static IReadOnlyDictionary<string, object?> Row(params (string Key, object? Value)[] cells) => cells.ToDictionary(c => c.Key, c => c.Value);

    private static DashboardData Page(string code, string title, ScopeContext scope, DateOnly asOf, IReadOnlyList<Widget> widgets) =>
        new(code, code, title, scope, [], widgets, "Across the properties in your scope", ["regionId", "propertyId"], LastUpdatedText: $"Data as of {asOf.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}");

    private static Widget Table(string key, string title, int priority, string route, IReadOnlyList<TableColumn> columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> rows) =>
        new(key, "TABLE", title, priority, true, Table: new DataTableWidget(title, columns, rows, TotalRows: rows.Count, Route: route), Route: route);

    private static Widget Bars(string key, string title, int priority, string route, string unit, IReadOnlyList<ChartPoint> points, string empty) =>
        new(key, "BAR", title, priority, true, Chart: new ChartWidget("BAR", title, [new ChartSeries(key, title, unit, points)], EmptyMessage: empty, Route: route), Route: route);

    public static DashboardData Pricing(IReadOnlyList<PricingData> sheets, ScopeContext scope, DateOnly asOf)
    {
        var rows = sheets.Select(s => (s.PropertyName, s.PropertySignedPercent,
            Above: s.FloorPlans.Count(f => f.PositionCode == PricingPosition.AboveAndSlow), Below: s.FloorPlans.Count(f => f.PositionCode == PricingPosition.BelowAndFast),
            Waiting: s.RateChanges.Count(r => r.StatusCode == "PENDING"))).OrderByDescending(r => r.Above).ThenBy(r => r.PropertySignedPercent ?? 0).ToList();
        return Page("PRICING", "Pricing", scope, asOf,
        [
            Table("pricing-position", "Pricing position by property", 10, "/pricing",
                [Col("property", "Property"), Col("signed", "Signed", "PERCENT"), Col("above", "Above and slow", "NUMBER"), Col("below", "Below and fast", "NUMBER"), Col("waiting", "Changes waiting", "NUMBER")],
                rows.Select(r => Row(("property", r.PropertyName), ("signed", r.PropertySignedPercent / 100m), ("above", r.Above), ("below", r.Below), ("waiting", r.Waiting))).ToList()),
        ]);
    }

    public static DashboardData Collections(IReadOnlyList<ResidentCollectionsData> sheets, ScopeContext scope, DateOnly asOf)
    {
        var worst = sheets.OrderByDescending(s => s.PastDue).ToList();
        return Page("COLLECTIONS", "Resident collections", scope, asOf,
        [
            Bars("collections-past-due", "Past due by property", 10, "/collections", "CURRENCY", worst.Select(s => new ChartPoint(s.PropertyName, (double)s.PastDue)).ToList(), "Nothing is past due."),
            Table("collections-follow-up", "Collections follow-up", 20, "/collections",
                [Col("property", "Property"), Col("behind", "Accounts behind", "NUMBER"), Col("broken", "Broken promises", "NUMBER"), Col("waiting", "Write-offs waiting", "NUMBER")],
                worst.Select(s => Row(("property", s.PropertyName), ("behind", s.AccountsPastDue), ("broken", s.BrokenPromises), ("waiting", s.WriteOffs.Count))).ToList()),
        ]);
    }

    public static DashboardData Turns(IReadOnlyList<TurnBoardData> boards, ScopeContext scope, DateOnly asOf)
    {
        var rows = boards.Where(b => b.Total > 0).OrderByDescending(b => b.Late + b.AtRisk).ThenBy(b => b.PropertyName, StringComparer.Ordinal).ToList();
        return Page("TURNS", "Unit turns", scope, asOf,
        [
            Table("turn-readiness", "Turn readiness by property", 10, "/turns",
                [Col("property", "Property"), Col("total", "Turns", "NUMBER"), Col("ready", "Ready", "NUMBER"), Col("risk", "At risk", "NUMBER"), Col("late", "Late", "NUMBER")],
                rows.Select(b => Row(("property", b.PropertyName), ("total", b.Total), ("ready", b.Ready), ("risk", b.AtRisk), ("late", b.Late))).ToList()),
            Bars("turns-in-trouble", "Turns late or at risk", 20, "/turns", "COUNT", rows.Where(b => b.Late + b.AtRisk > 0).Select(b => new ChartPoint(b.PropertyName, b.Late + b.AtRisk)).ToList(), "No turn is late or at risk."),
            TurnHeat(rows),
        ]);
    }

    /// <summary>The turns of a board as the calculator reads them. No unit, building or person.</summary>
    public static IEnumerable<TurnCase> TurnCases(TurnBoardData b) =>
        b.Items.Select(i => new TurnCase(b.PropertyId, b.PropertyName, b.PropertyName, i.StageCode, i.RiskCode, i.FailedInspections, i.VendorCode is not null));

    /// <summary>
    /// Phase 27 C8b: late and at-risk turns by property and stage, worst property first. Counts only; each row is graded on its own scale by the heat map, and every cell prints its number.
    /// A property with fewer than the minimum turns is drawn but not compared, and the description says so. It carries OCC-010 so findings and next steps attach to it, and says the turn board
    /// is a separate record from that measure's own history.
    /// </summary>
    public static Widget TurnHeat(IReadOnlyList<TurnBoardData> boards)
    {
        var shown = boards.Where(b => b.Total > 0).ToList();
        var r = TurnReadinessCalculator.Calculate(shown.SelectMany(TurnCases));
        var series = shown.Select(b => new ChartSeries(b.PropertyName, b.PropertyName, "COUNT", TurnReadinessCalculator.OpenStages
            .Select(s => new ChartPoint(ReviewCatalog.Words(s), b.Items.Count(i => i.StageCode == s && TurnReadinessCalculator.NotOnTrack(i.RiskCode)), Route: "/turns")).ToList())).ToList();
        var small = r.Excluded.Count == 0 ? "" : $" {r.Excluded.Count} properties with fewer than {TurnReadinessDefaults.MinimumTurns} turns are drawn but left out of the comparison.";
        var title = "Late and at-risk turns by stage";
        return new Widget("turn-heat", "HEATMAP", title, 15, true, Route: "/turns", Chart: new ChartWidget("HEATMAP", title, series,
            TurnReadinessDefaults.Basis + small, "Stage", "Turns late or at risk", "No turn is late or at risk.", "/turns", "OCC-010"));
    }
}
