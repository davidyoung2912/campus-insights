using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>
/// The platform briefing (Phase 26 H3), the Data Administrator's Home: dataset refresh state, failing quality rules and access that wants a decision or a review. Pure arrangement of what
/// the data operations and access services already return. It has no KPI cards, because none of these counts is a registered measure, and no row carries an id.
/// </summary>
public static class PlatformDashboardBuilder
{
    /// <summary>Starting value, untuned: rows per table; the Data health and Access screens have the rest.</summary>
    public const int RowLimit = 10;

    private static TableColumn Col(string key, string label, string type = "TEXT") => new(key, label, type, type == "NUMBER" ? "RIGHT" : "LEFT", true);

    private static IReadOnlyDictionary<string, object?> Row(params (string Key, object? Value)[] cells) => cells.ToDictionary(c => c.Key, c => c.Value);

    private static string Words(string code) => code.Replace('_', ' ').ToLowerInvariant();

    private static Widget Table(string key, string title, int priority, string description, string route, IReadOnlyList<TableColumn> columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> rows) =>
        new(key, "TABLE", title, priority, true, description, Table: new DataTableWidget(title, columns, rows.Take(RowLimit).ToList(), TotalRows: rows.Count, Route: route), Route: route);

    /// <param name="review">Null when the person may not administer access; the access table is then left out rather than shown empty.</param>
    public static DashboardData Build(DataHealthData health, AccessReviewData? review, int? delegationsToDecide, ScopeContext scope, DateOnly asOf)
    {
        var attention = health.Datasets.Where(d => d.StatusCode != DataOps.Current).OrderByDescending(d => DataOps.Rank(d.StatusCode)).ThenBy(d => d.DatasetCode, StringComparer.Ordinal).ToList();
        var text = attention.Count == 0 ? $"All {health.Datasets.Count} datasets are current." : $"{attention.Count} of {health.Datasets.Count} datasets {(attention.Count == 1 ? "needs" : "need")} attention.";
        text += health.QualityFailures == 0 ? $" None of the {health.QualityRules} quality rules is failing." : $" {health.QualityFailures} of {health.QualityRules} quality rules {(health.QualityFailures == 1 ? "is" : "are")} failing.";
        if (review is not null) text += review.Flagged == 0 ? " No access grant is flagged for review." : $" {review.Flagged} access {(review.Flagged == 1 ? "grant is" : "grants are")} flagged for review.";
        if (delegationsToDecide is > 0 and var waiting) text += $" {waiting} access {(waiting == 1 ? "delegation is" : "delegations are")} waiting for your decision.";

        var widgets = new List<Widget>
        {
            new("platform-basis", "NARRATIVE", "Briefing and basis", 10, true, Text: $"{text} {health.Notice}"),
            // Every dataset, those needing attention first.
            Table("platform-datasets", "Datasets", 20, "Those needing attention come first.", "/me/data-health",
                [Col("dataset", "Dataset"), Col("source", "Source"), Col("status", "Status", "STATUS"), Col("refreshed", "Last refresh", "DATE")],
                health.Datasets.OrderByDescending(d => DataOps.Rank(d.StatusCode)).ThenBy(d => d.DatasetCode, StringComparer.Ordinal)
                    .Select(d => Row(("dataset", d.DatasetCode), ("source", d.SourceName), ("status", d.StatusCode), ("refreshed", d.LastRefreshAtUtc.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)))).ToList()),
            Table("platform-quality", "Failing quality rules", 30, "Rules whose latest result did not pass.", "/me/data-health",
                [Col("rule", "Rule"), Col("dataset", "Dataset"), Col("severity", "Severity", "STATUS"), Col("failed", "Failed records", "NUMBER")],
                health.FailingRules.Select(r => Row(("rule", r.RuleName), ("dataset", r.DatasetCode), ("severity", r.SeverityCode), ("failed", r.FailedRecordCount))).ToList()),
        };
        if (review is not null)
            widgets.Add(Table("platform-access", "Access to review", 40, "Grants the access review flags. Open Access to certify or revoke one.", "/me/access",
                [Col("person", "Person"), Col("scope", "Scope"), Col("why", "Why")],
                review.Items.Where(g => g.Flags.Count > 0).Select(g => Row(("person", g.UserName), ("scope", g.ScopeName), ("why", string.Join(", ", g.Flags.Select(Words))))).ToList()));

        return new DashboardData("PLATFORM", "P15", "Platform briefing", scope, [], widgets, "Data operations and access", ["asOfDate"],
            LastUpdatedText: $"Data as of {asOf.ToString("d MMMM yyyy", CultureInfo.InvariantCulture)}");
    }
}
