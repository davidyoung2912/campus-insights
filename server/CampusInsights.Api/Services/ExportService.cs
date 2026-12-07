using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

public sealed record ExportFile(string FileName, string Content, int Rows);

public interface IExportService
{
    /// <summary>
    /// One dashboard table as CSV for <paramref name="user"/>. The caller's permissions and scope are checked on every call (a run and a download are both calls), by the same services and
    /// stores that build the dashboard, so an export can never show more than the dashboard would.
    /// </summary>
    Task<ExportFile> CsvAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct);
}

public sealed class ExportService(ILeasingService leasing, IDashboardService dashboards, IFinanceService finance, IFinanceDashboardService financeDashboards, IFacilitiesService facilities,
    IMarketingService marketing, IFacilitiesDashboardService facilitiesDashboards, IClock clock) : IExportService
{
    public const string FictionalNotice = "Campus Insights export. Every property, figure and user is fictional synthetic demonstration data.";

    public async Task<ExportFile> CsvAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct)
    {
        if (!ExportCatalog.Dashboards.ContainsKey(spec.Dashboard)) throw ApiException.Invalid("That dashboard cannot be exported.");
        if (!ExportCatalog.Required(spec.Dashboard).All(permissions.Contains)) throw ApiException.Forbidden();

        var q = ToQuery(spec.Filters);
        var (asOf, termType, filter) = AnalyticsEndpoints.Common(q, clock);
        var scope = AnalyticsEndpoints.ScopeOf(filter);
        var result = await LoadAsync(user, spec, q, asOf, termType, filter, scope, ct);
        AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);

        var widget = result.Data.Widgets.FirstOrDefault(w => w.Key == spec.Widget) ?? throw ApiException.NotFound();
        var table = widget.Table ?? throw ApiException.Invalid("That widget has no table to export.");

        var comments = new List<string>
        {
            FictionalNotice,
            $"Dashboard: {spec.Dashboard}. Table: {table.Title}.",
            $"As of: {asOf:yyyy-MM-dd}. Generated (UTC): {clock.UtcNow:yyyy-MM-dd HH:mm}.",
            "Scope: " + (result.Data.Context.PropertyName is { } name ? name : "every property the exporting user may see, narrowed by the filters below") + ".",
            "Filters: " + (spec.Filters.Count == 0 ? "none" : string.Join(", ", spec.Filters.Select(kv => $"{kv.Key}={kv.Value}"))) + ".",
            $"Data status: {result.Quality.Status}.",
            "Units: " + string.Join("; ", table.Columns.Select(c => $"{c.Label} = {c.DataType}")) + ". PERCENT values are ratios (0.925 is 92.5%). An empty cell has no value.",
        };
        comments.AddRange(result.Quality.Warnings.Select(w => "Note: " + w));

        var rows = table.Rows.Select(r => (IReadOnlyList<object?>)table.Columns.Select(c => r.TryGetValue(c.Key, out var v) ? v : null).ToList()).ToList();
        var csv = CsvWriter.Write(comments, table.Columns.Select(c => c.Label).ToList(), rows);
        return new ExportFile($"campus-insights-{spec.Dashboard}-{spec.Widget}-{asOf:yyyyMMdd}.csv", csv, rows.Count);
    }

    private async Task<DashboardResult> LoadAsync(UserRecord user, ExportSpec spec, AnalyticsQuery q, DateOnly asOf, string termType, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        switch (spec.Dashboard)
        {
            case "finance":
                return await financeDashboards.FinanceAsync(user.Id, asOf, finance.ResolvePeriod(asOf, q.FromDate, q.ToDate), filter, scope, ct);
            case "facilities":
            {
                var (from, to) = facilities.ResolvePeriod(asOf, q.FromDate, q.ToDate);
                return await facilitiesDashboards.FacilitiesAsync(user.Id, asOf, from, to, filter, scope, ct);
            }
            case "marketing":
            {
                var (from, to) = marketing.ResolvePeriod(asOf, q.FromDate, q.ToDate);
                return await facilitiesDashboards.MarketingAsync(user.Id, asOf, from, to, filter, scope, ct);
            }
            default:
            {
                var year = await AnalyticsEndpoints.RequireYearAsync(leasing, q, termType, asOf, ct);
                var request = new DashboardRequest(asOf, year, termType, filter, AnalyticsEndpoints.Cohort(q, asOf), scope);
                return spec.Dashboard == "regional" ? await dashboards.RegionalAsync(user.Id, request, ct) : await dashboards.LeasingAsync(user.Id, request, ct);
            }
        }
    }

    /// <summary>The analytics query for validated filters (every value was checked by <see cref="FilterRules"/>).</summary>
    public static AnalyticsQuery ToQuery(IReadOnlyDictionary<string, string> f)
    {
        Guid? G(string k) => f.TryGetValue(k, out var v) && Guid.TryParse(v, out var g) ? g : null;
        DateOnly? D(string k) => f.TryGetValue(k, out var v) && DateOnly.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d) ? d : null;
        return new AnalyticsQuery(G("regionId"), G("marketId"), G("campusId"), G("propertyId"), G("academicYearId"), f.GetValueOrDefault("termType"), D("fromDate"), D("toDate"), D("asOfDate"));
    }
}
