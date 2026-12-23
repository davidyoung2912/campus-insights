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
}

public sealed class DataScopeExportService(IDataScopeService data, IAccessService access, IAuditLog audit, IClock clock) : IDataScopeExportService
{
    public async Task<ExportFile> ExportAsync(UserRecord user, DataScopeExportRequest request, CancellationToken ct)
    {
        if (!(await access.PermissionsAsync(ct)).Contains(PermissionCodes.ReportsExport)) throw ApiException.Forbidden();
        if (request.Spec is not { } spec) throw ApiException.Invalid("Give the analysis to export.");
        var format = (request.Format ?? ExportFormats.Csv).ToUpperInvariant();
        if (!ExportFormats.All.Contains(format)) throw ApiException.Invalid("That export format is not available.");

        var (valid, result) = await data.ReadAsync(user, spec, ct);
        var table = DataScopeTable.Build(valid, result);
        // A sheet name, so no characters a spreadsheet refuses.
        const string title = "DataScope";
        var notes = new List<string>
        {
            ExportService.FictionalNotice,
            $"Dataset: {valid.Dataset.Label}. From {valid.From:yyyy-MM-dd} to {valid.To:yyyy-MM-dd}.",
            $"As of: {valid.AsOfDate:yyyy-MM-dd}. Generated (UTC): {clock.UtcNow:yyyy-MM-dd HH:mm}.",
            "Scope: every property the exporting user may see, narrowed by the analysis's filters.",
            "Filters: " + (valid.Filters.Count == 0 ? "none" : string.Join(", ", valid.Filters.Select(f => $"{f.Dimension.Label} ({f.Values.Count} chosen)"))) + ".",
            "Percentages are ratios (0.925 is 92.5%). An empty cell has no value or is hidden.",
        };
        if (valid.Compare is not null) notes.Add($"Set against: {valid.Compare}.");
        if (valid.Lens is not null) notes.Add($"Shown as: {valid.Lens}.");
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
}
