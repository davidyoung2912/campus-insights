using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>A rendered export: the bytes, how to serve them, and how many data rows they hold.</summary>
public sealed record ExportFile(string FileName, byte[] Bytes, string ContentType, int Rows);

public static class ExportFormats
{
    public const string Csv = "CSV", Xlsx = "XLSX", Pdf = "PDF";
    public static readonly IReadOnlySet<string> All = new HashSet<string>([Csv, Xlsx, Pdf], StringComparer.Ordinal);
    public static string Extension(string format) => format switch { Xlsx => "xlsx", Pdf => "pdf", _ => "csv" };
}

/// <summary>One dashboard table as it stands now: what an export prints and a snapshot keeps.</summary>
public sealed record BuiltTable(string Title, DateOnly AsOf, IReadOnlyList<string> Notes, IReadOnlyList<string> Headers, IReadOnlyList<IReadOnlyList<object?>> Rows);

public interface IExportService
{
    /// <summary>The table behind an export, with the same permission and scope checks.</summary>
    Task<BuiltTable> TableAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct, TableViewSpec? view = null);

    /// <summary>
    /// One dashboard table as CSV, XLSX or PDF for <paramref name="user"/>. The caller's permissions and scope are checked on every call (a run and a download are both calls), by the same services and
    /// stores that build the dashboard, so an export can never show more than the dashboard would.
    /// </summary>
    /// <param name="view">Optional "Export this view": filters, sorts, columns and rows shown, applied to the table the dashboard built (never to more than it holds).</param>
    Task<ExportFile> RenderAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, string format, CancellationToken ct, TableViewSpec? view = null);
}

public sealed class ExportService(ILeasingService leasing, IDashboardService dashboards, IFinanceService finance, IFinanceDashboardService financeDashboards, IFacilitiesService facilities,
    IMarketingService marketing, IFacilitiesDashboardService facilitiesDashboards, IDevelopmentDashboardService developmentDashboards, IPartnershipDashboardService partnershipDashboards, IPartnershipService partnerships, IInvestorDashboardService investorDashboards,
    ILegalDashboardService legalDashboards, IProcurementDashboardService procurementDashboards, IExpenseService expenses, IStudioService studio, IScreenTables screens, IClock clock, ISeasonStore seasons,
    IScheduledAnalysisService analyses, IDataScopeExportService pivots) : IExportService
{
    public const string SeasonMark = "Made during a simulated season: figures include the effects of choices made in it.";
    private async Task<string[]> SeasonNotesAsync(CancellationToken ct) =>
        await seasons.LatestAsync(ct) is { StateCode: not "RESET" } ? [SeasonMark] : [];
    public const string FictionalNotice = "Campus Insights export. Every property, figure and user is fictional synthetic demonstration data.";

    public async Task<ExportFile> RenderAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, string format, CancellationToken ct, TableViewSpec? view = null)
    {
        if (!ExportFormats.All.Contains(format)) throw ApiException.Invalid("That export format is not available.");
        if (spec.Dashboard == ExportCatalog.DataScope)
        {
            if (view is not null) throw ApiException.Invalid("A view cannot be applied to a saved analysis.");
            if (!ExportCatalog.Required(spec.Dashboard).All(permissions.Contains)) throw ApiException.Forbidden();
            var saved = await analyses.ResolveAsync(user, permissions, spec, ct);
            return await pivots.RenderAsync(user, permissions, saved.Spec, format, saved.Notes, ct);
        }
        var built = await TableAsync(user, permissions, spec, ct, view);
        var (title, asOf, comments, headers, rows) = built;
        var name = $"campus-insights-{spec.Dashboard}-{spec.Widget}-{asOf:yyyyMMdd}.{ExportFormats.Extension(format)}";
        switch (format)
        {
            case ExportFormats.Xlsx:
                return new ExportFile(name, XlsxWriter.Write(title, comments, headers, rows), XlsxWriter.ContentType, rows.Count);
            case ExportFormats.Pdf:
                return new ExportFile(name, PdfWriter.Write(title, comments, headers, rows.Select(r => (IReadOnlyList<string>)r.Select(Display).ToList()).ToList()), PdfWriter.ContentType, rows.Count);
            default:
                // A byte-order mark so a spreadsheet reads the UTF-8 correctly.
                var csv = CsvWriter.Write(comments, headers, rows);
                return new ExportFile(name, [.. new System.Text.UTF8Encoding(true).GetPreamble(), .. System.Text.Encoding.UTF8.GetBytes(csv)], "text/csv; charset=utf-8", rows.Count);
        }
    }

    public async Task<BuiltTable> TableAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct, TableViewSpec? view = null)
    {
        if (!ExportCatalog.Dashboards.ContainsKey(spec.Dashboard) || spec.Dashboard == ExportCatalog.DataScope) throw ApiException.Invalid("That dashboard cannot be exported.");
        if (!ExportCatalog.Required(spec.Dashboard).All(permissions.Contains)) throw ApiException.Forbidden();

        if (spec.Dashboard == ExportCatalog.Builder)
        {
            if (view is not null) throw ApiException.Invalid("A view cannot be applied to a built report.");
            return await BuilderAsync(user, permissions, spec, ct);
        }

        if (ScreenTableCatalog.Handles(spec))
        {
            var screen = await screens.BuildAsync(user, permissions, spec, ct);
            var (screenColumns, screenRows, screenNotes) = ApplyView(view, screen.Columns, screen.Rows);
            var screenComments = new List<string>
            {
                FictionalNotice,
                $"Screen: {screen.Source}. Table: {screen.Title}.",
                $"As of: {screen.AsOf:yyyy-MM-dd}. Generated (UTC): {clock.UtcNow:yyyy-MM-dd HH:mm}.",
                "Scope: " + screen.Scope + ".",
                "Filters: " + (spec.Filters.Count == 0 ? "none" : string.Join(", ", spec.Filters.Select(kv => $"{kv.Key}={kv.Value}"))) + ".",
                $"Data status: {screen.Status}.",
                "Units: " + string.Join("; ", screenColumns.Select(c => $"{c.Label} = {c.DataType}")) + ". PERCENT values are ratios (0.925 is 92.5%). An empty cell has no value.",
            };
            screenComments.InsertRange(1, await SeasonNotesAsync(ct));
            screenComments.AddRange(screen.Notes.Select(n => "Note: " + n));
            screenComments.AddRange(screen.Warnings.Select(w => "Note: " + w));
            if (view is not null) screenComments.Add("View: " + (screenNotes.Count == 0 ? "no filter, sort or row limit" : string.Join("; ", screenNotes)) + ". This file holds the exporter's view of the table, not the whole table.");
            return new BuiltTable(screen.Title, screen.AsOf, screenComments, screenColumns.Select(c => c.Label).ToList(),
                screenRows.Select(r => (IReadOnlyList<object?>)screenColumns.Select(c => r.TryGetValue(c.Key, out var v) ? v : null).ToList()).ToList());
        }
        if (ScreenTableCatalog.IsScreenOnly(spec.Dashboard)) throw ApiException.NotFound();

        var q = ToQuery(spec.Filters);
        var (asOf, termType, filter) = AnalyticsEndpoints.Common(q, clock);
        var scope = AnalyticsEndpoints.ScopeOf(filter);
        var result = await LoadAsync(user, spec, q, asOf, termType, filter, scope, ct);
        AnalyticsEndpoints.RequireProperty(q, result.PropertiesInScope);

        var widget = result.Data.Widgets.FirstOrDefault(w => w.Key == spec.Widget) ?? throw ApiException.NotFound();
        var table = widget.Table ?? throw ApiException.Invalid("That widget has no table to export.");

        var (columns, sourceRows, viewNotes) = ApplyView(view, table.Columns, table.Rows);

        var comments = new List<string>
        {
            FictionalNotice,
            $"Dashboard: {spec.Dashboard}. Table: {table.Title}.",
            $"As of: {asOf:yyyy-MM-dd}. Generated (UTC): {clock.UtcNow:yyyy-MM-dd HH:mm}.",
            "Scope: " + (result.Data.Context.PropertyName is { } scopeName ? scopeName : "every property the exporting user may see, narrowed by the filters below") + ".",
            "Filters: " + (spec.Filters.Count == 0 ? "none" : string.Join(", ", spec.Filters.Select(kv => $"{kv.Key}={kv.Value}"))) + ".",
            $"Data status: {result.Quality.Status}.",
            "Units: " + string.Join("; ", columns.Select(c => $"{c.Label} = {c.DataType}")) + ". PERCENT values are ratios (0.925 is 92.5%). An empty cell has no value.",
        };
        comments.InsertRange(1, await SeasonNotesAsync(ct));
        comments.AddRange(result.Quality.Warnings.Select(w => "Note: " + w));
        if (view is not null) comments.Add("View: " + (viewNotes.Count == 0 ? "no filter, sort or row limit" : string.Join("; ", viewNotes)) + ". This file holds the exporter's view of the table, not the whole table.");

        var rows = sourceRows.Select(r => (IReadOnlyList<object?>)columns.Select(c => r.TryGetValue(c.Key, out var v) ? v : null).ToList()).ToList();
        var headers = columns.Select(c => c.Label).ToList();
        return new BuiltTable(table.Title, asOf, comments, headers, rows);
    }

    /// <summary>The table as the person's view leaves it (or whole when there is none). A view that names a column the table lacks is refused.</summary>
    private static (IReadOnlyList<TableColumn> Columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows, IReadOnlyList<string> Notes) ApplyView(TableViewSpec? view, IReadOnlyList<TableColumn> columns, IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        if (view is null) return (columns, rows, []);
        if (TableViewRules.Validate(view, columns) is { } problem) throw ApiException.Invalid(problem);
        return TableViewRules.Apply(view, columns, rows);
    }

    /// <summary>A report-builder table, rebuilt under the exporter's own access.</summary>
    private async Task<BuiltTable> BuilderAsync(UserRecord user, IReadOnlySet<string> permissions, ExportSpec spec, CancellationToken ct)
    {
        var f = spec.Filters;
        var report = await studio.BuildAsync(user, permissions, f.GetValueOrDefault("measures"), f.GetValueOrDefault("groupBy"), f.GetValueOrDefault("compare"), ct);
        var comments = new List<string>
        {
            FictionalNotice,
            $"As of: {report.AsOfDate:yyyy-MM-dd}. Generated (UTC): {clock.UtcNow:yyyy-MM-dd HH:mm}.",
            "Scope: every property the exporting user may see.",
            report.Basis,
            "Percentages are ratios (0.925 is 92.5%). An empty cell has no value.",
        };
        comments.InsertRange(1, await SeasonNotesAsync(ct));
        var headers = report.Columns.Select(c => c.Label).Prepend("Name").ToList();
        var rows = report.Rows.Select(r => (IReadOnlyList<object?>)report.Columns.Select(c => (object?)r.Values.GetValueOrDefault(c.Key)).Prepend(r.Name).ToList()).ToList();
        return new BuiltTable("Built report", report.AsOfDate, comments, headers, rows);
    }

    /// <summary>A cell as a snapshot stores it: the same text the CSV and PDF print.</summary>
    public static string Text(object? v) => Display(v);

    /// <summary>A cell as printed text for the PDF (the same value formats the CSV uses).</summary>
    private static string Display(object? v) => v switch { null => "", string s => s, _ => CsvWriter.Cell(v) };

    private async Task<DashboardResult> LoadAsync(UserRecord user, ExportSpec spec, AnalyticsQuery q, DateOnly asOf, string termType, OccupancyFilter filter, ScopeContext scope, CancellationToken ct)
    {
        switch (spec.Dashboard)
        {
            case "finance":
                return await financeDashboards.FinanceAsync(user.Id, asOf, finance.ResolvePeriod(asOf, q.FromDate, q.ToDate), filter, scope, ct);
            case "partnerships":
            {
                var (from, to) = partnerships.ResolvePeriod(asOf, q.FromDate, q.ToDate);
                return await partnershipDashboards.PartnershipsAsync(user.Id, asOf, from, to, filter, scope, ct);
            }
            case "investor":
                return await investorDashboards.InvestorAsync(user.Id, asOf, scope, ct);
            case "legal":
                return await legalDashboards.LegalAsync(user.Id, asOf, scope, ct);
            case "development":
                return await developmentDashboards.DevelopmentAsync(user.Id, asOf, filter, scope, ct);
            case "facilities":
            {
                var (from, to) = facilities.ResolvePeriod(asOf, q.FromDate, q.ToDate);
                return await facilitiesDashboards.FacilitiesAsync(user.Id, asOf, from, to, filter, scope, ct);
            }
            case "procurement":
            {
                var (from, to) = expenses.ResolvePeriod(asOf, q.FromDate, q.ToDate);
                return await procurementDashboards.ProcurementAsync(user.Id, asOf, from, to, filter, scope, ct);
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
