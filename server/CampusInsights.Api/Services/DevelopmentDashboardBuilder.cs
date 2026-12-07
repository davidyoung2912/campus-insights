using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>Turns a development result into a <see cref="DashboardData"/>. Pure; it never calculates a metric, every number is a calculator result, shown or arranged.</summary>
public static class DevelopmentDashboardBuilder
{
    private static string Money(decimal v, string currency) => (v < 0 ? "-" : "") + (currency == "USD" ? "$" : currency + " ") + Math.Abs(v).ToString("N0", CultureInfo.InvariantCulture);
    private static string Percent(decimal v) => (v * 100m).ToString("0.0", CultureInfo.InvariantCulture) + "%";
    private static string Date(DateOnly d) => d.ToString("d MMMM yyyy", CultureInfo.InvariantCulture);
    private static TableColumn Col(string key, string label, string type, bool numeric = true) => new(key, label, type, numeric ? "RIGHT" : "LEFT", true);

    public static IReadOnlyList<KpiCard> Cards(DevelopmentResult r)
    {
        var t = r.Totals;
        return
        [
            new("cost-variance", MetricRegistry.Get(MetricRegistry.DevelopmentCostVariance).Name, FinanceDashboardBuilder.Metric(t.CostVariance, r.Status),
                t.CostVariance.HasValue ? $"{Money(t.ForecastAtCompletion, t.CurrencyCode)} forecast against {Money(t.Budget, t.CurrencyCode)} approved" + (t.CostVarianceRatio is { } ratio ? $" ({Percent(ratio)})" : "") : "No value for this scope",
                t.CostVariance.Value > 0 ? "WARNING" : null),
            new("schedule-variance", MetricRegistry.Get(MetricRegistry.DevelopmentScheduleVariance).Name, FinanceDashboardBuilder.Metric(t.ScheduleVariance, r.Status),
                t.ScheduleVariance.HasValue ? $"{t.AtRiskCount} of {t.ProjectCount} projects at risk, {t.OverdueMilestones} milestones overdue" : "No value for this scope", t.AtRiskCount > 0 ? "WARNING" : null),
        ];
    }

    public static string Briefing(DevelopmentResult r)
    {
        var t = r.Totals;
        if (r.Projects.Count == 0) return "No capital projects are in your scope.";
        var text = $"{t.ProjectCount} {(t.ProjectCount == 1 ? "project" : "projects")}: {Money(t.Budget, t.CurrencyCode)} approved, {Money(t.Spent, t.CurrencyCode)} spent, {Money(t.Committed, t.CurrencyCode)} committed.";
        text += t.PendingChange > 0 ? $" {Money(t.PendingChange, t.CurrencyCode)} of change requests are pending and not counted." : "";
        text += t.AtRiskCount > 0 ? $" {t.AtRiskCount} at risk." : " None at risk.";
        return text;
    }

    public static Widget ProjectTable(DevelopmentResult r)
    {
        var rows = r.Projects.Select(p => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["project"] = p.Project.ProjectName, ["property"] = p.Project.PropertyName, ["status"] = p.AtRisk ? "At risk" : p.Project.StatusCode, ["budget"] = p.Project.ApprovedBudget, ["spent"] = p.Project.SpentCost,
            ["committed"] = p.Project.CommittedCost, ["pending"] = p.Project.PendingChange, ["forecast"] = p.ForecastAtCompletion, ["variance"] = p.CostVariance, ["variancePct"] = p.CostVarianceRatio,
            ["slip"] = p.ScheduleVariance.Value,
        }).ToList();
        var table = new DataTableWidget("Capital projects",
        [
            Col("project", "Project", "TEXT", false), Col("property", "Property", "TEXT", false), Col("status", "Status", "TEXT", false), Col("budget", "Approved budget", "CURRENCY"), Col("spent", "Spent", "CURRENCY"),
            Col("committed", "Committed", "CURRENCY"), Col("pending", "Pending changes", "CURRENCY"), Col("forecast", "Forecast at completion", "CURRENCY"), Col("variance", "Cost variance", "CURRENCY"),
            Col("variancePct", "Variance of budget", "PERCENT"), Col("slip", "Critical slip (days)", "COUNT"),
        ], rows, TotalRows: rows.Count);
        return new Widget("capital-projects", "TABLE", "Capital projects", 40, true, "Largest overrun first. Forecast at completion is a floor: spent plus approved commitments.", Table: table);
    }

    public static Widget MilestoneTable(DevelopmentResult r)
    {
        var rows = r.Projects.SelectMany(p => p.Milestones.Where(m => m.IsCritical).Select(m => (IReadOnlyDictionary<string, object?>)new Dictionary<string, object?>
        {
            ["project"] = p.Project.ProjectName, ["milestone"] = m.Name, ["baseline"] = m.Baseline.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["forecast"] = (m.Actual ?? m.Forecast).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), ["state"] = m.IsOpen ? (m.IsOverdue ? "Overdue" : "Open") : "Complete", ["slip"] = m.SlipDays,
        })).ToList();
        var table = new DataTableWidget("Critical milestones",
        [
            Col("project", "Project", "TEXT", false), Col("milestone", "Milestone", "TEXT", false), Col("baseline", "Baseline", "TEXT", false), Col("forecast", "Forecast or actual", "TEXT", false),
            Col("state", "State", "TEXT", false), Col("slip", "Slip (days)", "COUNT"),
        ], rows, TotalRows: rows.Count);
        return new Widget("critical-milestones", "TABLE", "Critical milestones", 50, true, "Positive slip is late. A milestone is complete when its actual date is on or before the as-of date.", Table: table);
    }

    public static DashboardData Development(DevelopmentResult r, ScopeContext scope)
    {
        var cards = Cards(r);
        var widgets = new List<Widget>
        {
            new("development-kpis", "KPI_STRIP", "Capital projects scorecard", 10, true, "Cost and schedule against the approved baseline.", Kpis: cards),
            new("development-basis", "NARRATIVE", "Briefing and basis", 20, true, Text: $"{Briefing(r)} As of {Date(r.AsOf)}. {DevelopmentMapper.Basis} The data is synthetic."),
        };
        if (r.Projects.Count > 0) { widgets.Add(ProjectTable(r)); widgets.Add(MilestoneTable(r)); }
        var title = scope.PropertyName ?? "Capital projects";
        return new DashboardData("DEVELOPMENT", "P13", title, scope, cards, widgets.OrderBy(w => w.Priority ?? int.MaxValue).ToList(), $"{r.Projects.Count} {(r.Projects.Count == 1 ? "project" : "projects")} in your scope",
            ["regionId", "marketId", "campusId", "propertyId", "asOfDate"], LastUpdatedText: $"Data as of {Date(r.AsOf)}");
    }
}

public interface IDevelopmentDashboardService
{
    Task<DashboardResult> DevelopmentAsync(long userKey, DateOnly asOf, OccupancyFilter filter, ScopeContext scope, CancellationToken ct);
}

/// <summary>Composes the development result into its dashboard. It adds no calculation and no data access, so scope is enforced where the store enforces it.</summary>
public sealed class DevelopmentDashboardService(IDevelopmentService development) : IDevelopmentDashboardService
{
    public async Task<DashboardResult> DevelopmentAsync(long userKey, DateOnly asOf, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        var result = await development.DevelopmentAsync(userKey, asOf, filter, ct);
        return new DashboardResult(DevelopmentDashboardBuilder.Development(result, scope), result.Quality, result.Projects.Count > 0, result.ProjectsInScope);
    }
}
