using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Services;

/// <summary>A pivot as a file (docs/datascope-plan.md, DS8c): run again for the exporter, with the same permissions, scope and suppression as the screen.</summary>
public interface IDataScopeExportService
{
    Task<ExportFile> ExportAsync(UserRecord user, DataScopeExportRequest request, CancellationToken ct);
    /// <summary>
    /// The same file for a report run, where the person it is for may not be the caller, so their permissions are given. The caller has checked
    /// <c>REPORTS.EXPORT</c>; the dataset and figures are checked here.
    /// </summary>
    Task<ExportFile> RenderAsync(UserRecord user, IReadOnlySet<string> permissions, AnalysisSpec spec, string format, IReadOnlyList<string> extraNotes, CancellationToken ct);
}

public sealed class DataScopeExportService(IDataScopeService data, IAccessService access, IAuditLog audit, IClock clock) : IDataScopeExportService
{
    public async Task<ExportFile> ExportAsync(UserRecord user, DataScopeExportRequest request, CancellationToken ct)
    {
        var permissions = await access.PermissionsAsync(ct);
        if (!permissions.Contains(PermissionCodes.ReportsExport)) throw ApiException.Forbidden();
        if (request.Spec is not { } spec) throw ApiException.Invalid("Give the analysis to export.");
        return await RenderAsync(user, permissions, spec, (request.Format ?? ExportFormats.Csv).ToUpperInvariant(), [], ct);
    }

    public async Task<ExportFile> RenderAsync(UserRecord user, IReadOnlySet<string> permissions, AnalysisSpec spec, string format, IReadOnlyList<string> extraNotes, CancellationToken ct)
    {
        if (!ExportFormats.All.Contains(format)) throw ApiException.Invalid("That export format is not available.");

        var valid = SpecValidator.Validate(spec, clock.Today);
        var result = await data.ReadAsAsync(user, permissions, spec, ct);
        var table = DataScopeTable.Build(valid, result);
        // A sheet name, so no characters a spreadsheet refuses.
        const string title = "DataScope";
        var notes = new List<string>
        {
            ExportService.FictionalNotice,
            $"Dataset: {valid.Dataset.Label}. From {valid.From:yyyy-MM-dd} to {valid.To:yyyy-MM-dd}.",
            $"As of: {valid.AsOfDate:yyyy-MM-dd}. Generated (UTC): {clock.UtcNow:yyyy-MM-dd HH:mm}.",
            "Scope: every property the exporting user may see, narrowed by the analysis's filters.",
            "Filters: " + (valid.Filters.Count == 0 ? "none" : string.Join("; ", await FilterNamesAsync(data, user, permissions, spec, valid, ct))) + ".",
            "Freshness: " + (await data.FreshnessAsync(valid, ct)).Note,
            "Percentages are ratios (0.925 is 92.5%). An empty cell has no value or is hidden.",
        };
        notes.InsertRange(1, extraNotes);
        notes.AddRange(valid.Measures.Where(m => m.Formula.Length > 0).Select(m => $"{m.Label}: {m.Formula.TrimEnd('.')}."));
        if (valid.Compare is not null) notes.Add($"Set against: {valid.Compare}.");
        if (valid.Lens is not null) notes.Add($"Shown as: {valid.Lens}.");
        foreach (var keep in valid.Keep ?? [])
            notes.Add($"Rows kept: {keep.Measure.Label}{(keep.Min is { } min ? $" at least {min.ToString(CultureInfo.InvariantCulture)}" : "")}{(keep.Max is { } max ? $" at most {max.ToString(CultureInfo.InvariantCulture)}" : "")}.");
        if (result.RowsLeftOut > 0) notes.Add($"Rows left out by figure: {result.RowsLeftOut}. The totals include them.");
        if (result.RowsTruncated || result.ColumnsTruncated) notes.Add("Note: the table is longer or wider than the limit, so part of it is left out.");

        var bytes = format switch
        {
            ExportFormats.Xlsx => XlsxWriter.Write(title, notes, table.Headers, table.Rows),
            ExportFormats.Pdf => PdfWriter.Write(title, notes, table.Headers, table.Rows.Select(r => (IReadOnlyList<string>)r.Select(ExportService.Text).ToList()).ToList()),
            _ => [.. new System.Text.UTF8Encoding(true).GetPreamble(), .. System.Text.Encoding.UTF8.GetBytes(CsvWriter.Write(notes, table.Headers, table.Rows))],
        };
        var type = format switch { ExportFormats.Xlsx => XlsxWriter.ContentType, ExportFormats.Pdf => PdfWriter.ContentType, _ => "text/csv; charset=utf-8" };
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_EXPORT", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec, format, rows = table.Rows.Count }, ct);
        return new ExportFile($"campus-insights-datascope-{valid.Dataset.Code.ToLowerInvariant()}-{valid.AsOfDate:yyyyMMdd}.{ExportFormats.Extension(format)}", bytes, type, table.Rows.Count);
    }

    /// <summary>
    /// Each filter as "Field: names", or "Field: all but names". A member's name is read from the data under the other filters, so it is one the exporter
    /// may see; a value with nothing in the period has no name to give and is counted instead.
    /// </summary>
    internal static async Task<IReadOnlyList<string>> FilterNamesAsync(IDataScopeService data, UserRecord user, IReadOnlySet<string> permissions, AnalysisSpec spec, ValidSpec valid, CancellationToken ct)
    {
        var lines = new List<string>();
        foreach (var filter in valid.Filters)
        {
            var code = filter.Dimension.Code;
            var members = spec with
            {
                Rows = [code], Columns = null, Measures = [valid.Measures[0].Code], Filters = (spec.Filters ?? []).Where(f => f.Dimension != code).ToArray(),
                Sort = null, Top = null, Compare = null, Lens = null, Keep = null,
            };
            var result = await data.ReadAsAsync(user, permissions, members, ct);
            var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in result.Rows.Where(r => !r.IsOther && r.Path.Count == 1)) names[row.Path[0].Key] = row.Path[0].Label;
            var found = filter.Values.Where(names.ContainsKey).Select(v => names[v]).ToList();
            var others = filter.Values.Count - found.Count;
            if (others > 0) found.Add($"{others} with no data in the period");
            lines.Add($"{filter.Dimension.Label}: {(filter.Exclude ? "all but " : "")}{string.Join(", ", found)}");
        }
        return lines;
    }
}
