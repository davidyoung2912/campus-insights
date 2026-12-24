using System.Text.Json;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Contracts;

// Saved views, reports, export jobs (Phase 11). Every id is a public GUID. A saved view and a report definition hold filters only, never data; an export job records the request, never the
// result: a download runs the export again under the owner's current permissions and scope.

public sealed record SavedViewData(Guid SavedViewId, string ViewCode, string ViewName, string ModuleCode, IReadOnlyDictionary<string, string> Filter, bool IsShared, bool IsOwner, DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record SavedViewRequest(string? ViewName, string? ModuleCode, JsonElement? Filter, bool? IsShared);

public sealed record ReportData(Guid ReportId, string ReportCode, string ReportName, string ModuleCode, JsonElement Definition, string AudienceCode, string ApprovalStatusCode, DateTime CreatedAtUtc);

public sealed record ReportCreateRequest(string? ReportName, string? ModuleCode, JsonElement? Definition, string? AudienceCode);

/// <summary>A null field means "no change". The module cannot be changed: make a new report for another module.</summary>
public sealed record ReportUpdateRequest(string? ReportName, JsonElement? Definition, string? AudienceCode);

public sealed record ScheduleRequest(string? FrequencyCode, string? TimeZoneCode, string? DeliveryModeCode, bool? IsEnabled, string? Format = null);

public sealed record ScheduleData(Guid ReportId, string FrequencyCode, string TimeZoneCode, string DeliveryModeCode, bool IsEnabled, DateTime? NextRunAtUtc, DateTime? LastRunAtUtc, string Format);

public sealed record ReportDecisionRequest(string? Reason);

public sealed record ExportCreateRequest(string? Format, JsonElement? Filters, bool? IncludeDetails);

public sealed record ExportJobData(Guid JobId, Guid? ReportId, string ExportType, string Status, DateTime CreatedAtUtc, DateTime? CompletedAtUtc, DateTime? ExpiresAtUtc, string? DownloadUrl, string? FailureCode);

public static class ReportMapper
{
    public static ScheduleData Map(ScheduleRow s) => new(s.ReportId, s.FrequencyCode, s.TimeZoneCode, s.DeliveryModeCode, s.IsEnabled,
        s.NextRunAtUtc is { } n ? DateTime.SpecifyKind(n, DateTimeKind.Utc) : null, s.LastRunAtUtc is { } l ? DateTime.SpecifyKind(l, DateTimeKind.Utc) : null, s.ExportType);

    /// <summary>How long a finished export stays downloadable (untuned starting value).</summary>
    public static readonly TimeSpan JobLifetime = TimeSpan.FromHours(24);

    public static SavedViewData Map(SavedViewRow r) =>
        new(r.SavedViewId, r.ViewCode, r.ViewName, r.ModuleCode, FilterRules.FromJson(r.FilterJson), r.IsShared, r.IsOwner, DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc), DateTime.SpecifyKind(r.UpdatedAtUtc, DateTimeKind.Utc));

    public static ReportData Map(ReportRow r)
    {
        using var doc = JsonDocument.Parse(r.DefinitionJson);
        return new ReportData(r.ReportId, r.ReportCode, r.ReportName, r.ModuleCode, doc.RootElement.Clone(), r.AudienceCode, r.ApprovalStatusCode, DateTime.SpecifyKind(r.CreatedAtUtc, DateTimeKind.Utc));
    }

    /// <summary>The job's status: a finished job past its expiry reads EXPIRED.</summary>
    public static string StatusOf(JobRow j, DateTime now) => j.ExportStatusCode == "SUCCEEDED" && j.ExpiresAtUtc is { } e && e < now ? "EXPIRED" : j.ExportStatusCode;

    public static ExportJobData Map(JobRow j, DateTime now)
    {
        var status = StatusOf(j, now);
        return new ExportJobData(j.JobId, j.ReportId, j.ExportTypeCode, status, DateTime.SpecifyKind(j.CreatedAtUtc, DateTimeKind.Utc),
            j.CompletedAtUtc is { } c ? DateTime.SpecifyKind(c, DateTimeKind.Utc) : null, j.ExpiresAtUtc is { } e ? DateTime.SpecifyKind(e, DateTimeKind.Utc) : null,
            status == "SUCCEEDED" ? $"/api/v1/jobs/{j.JobId:D}/download" : null, j.FailureCode);
    }
}
