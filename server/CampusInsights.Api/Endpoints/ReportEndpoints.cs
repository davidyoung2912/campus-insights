using System.Text;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>The query of the table export: a dashboard and one of its table widgets, with the same filters as the dashboard.</summary>
public sealed record TableExportQuery(string? Dashboard, string? Widget, Guid? RegionId, Guid? MarketId, Guid? CampusId, Guid? PropertyId, Guid? AcademicYearId, string? TermType, DateOnly? FromDate,
    DateOnly? ToDate, DateOnly? AsOfDate, string? Format, string? View = null, Guid? AgreementId = null);

/// <summary>
/// Saved views, CSV export, report definitions and export jobs (Phase 11). Saved views need <c>PORTFOLIO.READ</c> and belong to their owner (a shared view is readable by others, changed only
/// by its owner). Every export needs <c>REPORTS.EXPORT</c> plus the permissions of the dashboard it comes from, and is checked again on every run and every download. A report or view
/// that is not the caller's is a 404 that reveals nothing.
/// </summary>
public static class ReportEndpoints
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;

    public static RouteGroupBuilder MapReportEndpoints(this RouteGroupBuilder v1)
    {
        const string viewTag = "Saved Views & Reports";

        v1.MapGet("/saved-views", async (string? moduleCode, int? pageSize, HttpContext http, ICurrentUser current, ISavedViewStore store, IClock clock, CancellationToken ct) =>
        {
            if (moduleCode is not null && SavedViewRules.ValidateModule(moduleCode) is { } problem) throw ApiException.Invalid(problem);
            var take = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
            var user = await current.LoadAsync(ct);
            var rows = await store.ListAsync(user.Id, moduleCode, take + 1, ct);
            var page = new PagedData<SavedViewData>(rows.Take(take).Select(x => ReportMapper.Map(x)).ToList(), new PageInfo(take, rows.Count > take));
            return Results.Ok(Envelope.Of(http, clock, page, DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("listSavedViews").WithTags(viewTag);

        v1.MapPost("/saved-views", async (SavedViewRequest body, HttpContext http, ICurrentUser current, ISavedViewStore store, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (SavedViewRules.ValidateName(body.ViewName) is { } n) errors["viewName"] = [n];
            if (SavedViewRules.ValidateModule(body.ModuleCode) is { } m) errors["moduleCode"] = [m];
            var (filters, filterProblem) = Filters(body.Filter);
            if (filterProblem is not null) errors["filter"] = [filterProblem];
            if (errors.Count > 0) throw ApiException.Invalid("The saved view is not valid.", errors);
            var user = await current.LoadAsync(ct);
            var row = await store.CreateAsync(user.Id, body.ViewName!.Trim(), body.ModuleCode!, FilterRules.ToJson(filters!), body.IsShared == true, ct);
            await audit.WriteAsync(user.ExternalSubject, "SAVED_VIEW_CREATED", "SAVED_VIEW", row.SavedViewId, AuditOutcome.Success, new { module = row.ModuleCode, shared = row.IsShared }, ct);
            return Results.Created($"/api/v1/saved-views/{row.SavedViewId:D}", Envelope.Of(http, clock, ReportMapper.Map(row), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("createSavedView").WithTags(viewTag);

        v1.MapGet("/saved-views/{viewId:guid}", async (Guid viewId, HttpContext http, ICurrentUser current, ISavedViewStore store, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var row = await store.GetAsync(user.Id, viewId, ct) ?? throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(row), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getSavedView").WithTags(viewTag);

        v1.MapPatch("/saved-views/{viewId:guid}", async (Guid viewId, SavedViewRequest body, HttpContext http, ICurrentUser current, ISavedViewStore store, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (body.ViewName is not null && SavedViewRules.ValidateName(body.ViewName) is { } n) errors["viewName"] = [n];
            IReadOnlyDictionary<string, string>? filters = null;
            if (body.Filter is not null)
            {
                var (f, problem) = Filters(body.Filter);
                if (problem is not null) errors["filter"] = [problem]; else filters = f;
            }
            if (errors.Count > 0) throw ApiException.Invalid("The saved view is not valid.", errors);
            var user = await current.LoadAsync(ct);
            var row = await store.UpdateAsync(user.Id, viewId, body.ViewName?.Trim(), filters is null ? null : FilterRules.ToJson(filters), body.IsShared, ct) ?? throw ApiException.NotFound();
            await audit.WriteAsync(user.ExternalSubject, "SAVED_VIEW_UPDATED", "SAVED_VIEW", row.SavedViewId, AuditOutcome.Success, new { module = row.ModuleCode, shared = row.IsShared }, ct);
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(row), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("updateSavedView").WithTags(viewTag);

        v1.MapDelete("/saved-views/{viewId:guid}", async (Guid viewId, ICurrentUser current, ISavedViewStore store, IAuditLog audit, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            if (!await store.DeleteAsync(user.Id, viewId, ct)) throw ApiException.NotFound();
            await audit.WriteAsync(user.ExternalSubject, "SAVED_VIEW_DELETED", "SAVED_VIEW", viewId, AuditOutcome.Success, null, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("deleteSavedView").WithTags(viewTag);

        v1.MapGet("/exports/table", async ([AsParameters] TableExportQuery q, ICurrentUser current, IAccessService access, IExportService exports, IAuditLog audit, HttpContext http, CancellationToken ct) =>
        {
            var spec = SpecOf(q);
            var (view, viewProblem) = TableViewRules.Parse(q.View);
            if (viewProblem is not null) throw ApiException.Invalid(viewProblem);
            var user = await current.LoadAsync(ct);
            var file = await exports.RenderAsync(user, await access.PermissionsAsync(ct), spec, (q.Format ?? ExportFormats.Csv).ToUpperInvariant(), ct, view);
            await audit.WriteAsync(user.ExternalSubject, "EXPORT_DOWNLOADED", "EXPORT", null, AuditOutcome.Success, new { dashboard = spec.Dashboard, widget = spec.Widget, rows = file.Rows, view = view is not null }, ct);
            return Download(http, file);
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("downloadTableCsv").WithTags("Exports");

        v1.MapGet("/reports", async (int? pageSize, HttpContext http, ICurrentUser current, IReportStore store, IClock clock, CancellationToken ct) =>
        {
            var take = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
            var user = await current.LoadAsync(ct);
            var rows = await store.ListReportsAsync(user.Id, take + 1, ct);
            return Results.Ok(Envelope.Of(http, clock, new PagedData<ReportData>(rows.Take(take).Select(x => ReportMapper.Map(x)).ToList(), new PageInfo(take, rows.Count > take)), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("listReports").WithTags(viewTag);

        v1.MapPost("/reports", async (ReportCreateRequest body, HttpContext http, ICurrentUser current, IAccessService access, IReportStore store, IScheduledAnalysisService analyses, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (SavedViewRules.ValidateName(body.ReportName) is { } n) errors["reportName"] = [n];
            if (SavedViewRules.ValidateModule(body.ModuleCode) is { } m) errors["moduleCode"] = [m];
            var audience = body.AudienceCode ?? ReportApproval.Internal;
            if (!ReportApproval.Audiences.Contains(audience)) errors["audienceCode"] = ["The audience must be INTERNAL, PARTNER or INVESTOR."];
            ExportSpec? spec = null;
            if (body.Definition is null) errors["definition"] = ["The report needs a definition."];
            else if (ExportSpec.Parse(body.Definition.Value) is var (parsed, problem)) { spec = parsed; if (problem is not null) errors["definition"] = [problem]; }
            if (errors.Count > 0) throw ApiException.Invalid("The report is not valid.", errors);
            // A report can only be defined over a dashboard the author may export.
            var held = await access.PermissionsAsync(ct);
            if (!ExportCatalog.Required(spec!.Dashboard).All(held.Contains)) throw ApiException.Forbidden();
            // An outside audience is a separate grant: portfolio access never covers it.
            if (ReportApproval.AuthorPermission(audience) is { } needed && !held.Contains(needed)) throw ApiException.Forbidden("You do not hold the access needed to write a report for that audience.");
            var user = await current.LoadAsync(ct);
            // A DataScope report is only kept over an analysis its author can run now.
            if (spec.Dashboard == ExportCatalog.DataScope) await analyses.ResolveAsync(user, held, spec, ct);
            var row = await store.CreateReportAsync(user.Id, body.ReportName!.Trim(), body.ModuleCode!, spec.ToJson(), audience, ct);
            await audit.WriteAsync(user.ExternalSubject, "REPORT_CREATED", "REPORT", row.ReportId, AuditOutcome.Success, new { dashboard = spec.Dashboard, widget = spec.Widget, audience }, ct);
            return Results.Created($"/api/v1/reports/{row.ReportId:D}", Envelope.Of(http, clock, ReportMapper.Map(row), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("createReport").WithTags(viewTag);

        v1.MapGet("/reports/{reportId:guid}", async (Guid reportId, HttpContext http, ICurrentUser current, IReportStore store, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var row = await store.GetReportAsync(user.Id, reportId, ct) ?? throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(row), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.PortfolioRead).WithName("getReport").WithTags(viewTag);

        v1.MapPatch("/reports/{reportId:guid}", async (Guid reportId, ReportUpdateRequest body, HttpContext http, ICurrentUser current, IAccessService access, IReportStore store, IScheduledAnalysisService analyses, IAuditLog audit,
            IClock clock, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            if (body.ReportName is not null && SavedViewRules.ValidateName(body.ReportName) is { } n) errors["reportName"] = [n];
            if (body.AudienceCode is not null && !ReportApproval.Audiences.Contains(body.AudienceCode)) errors["audienceCode"] = ["The audience must be INTERNAL, PARTNER or INVESTOR."];
            if (body.ReportName is null && body.Definition is null && body.AudienceCode is null) errors["body"] = ["Give a reportName, a definition or an audienceCode to change."];
            ExportSpec? spec = null;
            if (body.Definition is { } definition && ExportSpec.Parse(definition) is var (parsed, problem)) { spec = parsed; if (problem is not null) errors["definition"] = [problem]; }
            if (errors.Count > 0) throw ApiException.Invalid("The change is not valid.", errors);

            var user = await current.LoadAsync(ct);
            var report = await store.GetReportAsync(user.Id, reportId, ct) ?? throw ApiException.NotFound();
            if (!ReportApproval.CanEdit(report.AudienceCode, report.ApprovalStatusCode)) throw ApiException.Conflict("A report that is waiting for approval, or approved, cannot be changed. Make a new report instead.");

            // The same rules as creating one: the author must be allowed to export the dashboard, and an outside audience is a separate grant.
            var held = await access.PermissionsAsync(ct);
            if (spec is not null && !ExportCatalog.Required(spec.Dashboard).All(held.Contains)) throw ApiException.Forbidden();
            var audience = body.AudienceCode ?? report.AudienceCode;
            if (ReportApproval.AuthorPermission(audience) is { } needed && !held.Contains(needed)) throw ApiException.Forbidden("You do not hold the access needed to write a report for that audience.");

            if (spec?.Dashboard == ExportCatalog.DataScope) await analyses.ResolveAsync(user, held, spec, ct);
            var updated = await store.UpdateReportAsync(user.Id, reportId, body.ReportName?.Trim(), spec?.ToJson(), body.AudienceCode, ct) ?? throw ApiException.Conflict("The report changed while you were editing it. Reload and try again.");
            await audit.WriteAsync(user.ExternalSubject, "REPORT_UPDATED", "REPORT", reportId, AuditOutcome.Success,
                new { renamed = body.ReportName is not null, redefined = spec is not null, audience = body.AudienceCode is null ? null : audience }, ct);
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(updated), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("updateReport").WithTags(viewTag);

        v1.MapPost("/reports/{reportId:guid}/exports", async (Guid reportId, ExportCreateRequest body, HttpContext http, ICurrentUser current, IAccessService access, IReportStore store, IAuditLog audit,
            IClock clock, CancellationToken ct) =>
        {
            var format = (body.Format ?? "").ToUpperInvariant();
            if (!ExportFormats.All.Contains(format)) throw ApiException.Invalid("The export format is not available.", new Dictionary<string, string[]> { ["format"] = ["Use CSV, XLSX or PDF."] });
            var user = await current.LoadAsync(ct);
            var report = await store.GetReportAsync(user.Id, reportId, ct) ?? throw ApiException.NotFound();
            if (!ReportApproval.MayExport(report.AudienceCode, report.ApprovalStatusCode)) throw ApiException.Conflict("This report must be approved before it can be exported.");
            IReadOnlyDictionary<string, string>? overrides = null;
            if (body.Filters is not null)
            {
                var (f, problem) = Filters(body.Filters);
                if (problem is not null) throw ApiException.Invalid("The filters are not valid.", new Dictionary<string, string[]> { ["filters"] = [problem] });
                overrides = f;
            }
            using var def = JsonDocument.Parse(report.DefinitionJson);
            var (spec, specProblem) = ExportSpec.Parse(def.RootElement, overrides);
            if (spec is null) throw ApiException.Invalid(specProblem!);
            if (!ExportCatalog.Required(spec.Dashboard).All((await access.PermissionsAsync(ct)).Contains)) throw ApiException.Forbidden();
            var job = await store.CreateJobAsync(user.Id, reportId, format, spec.ToJson(), ct) ?? throw ApiException.NotFound();
            await audit.WriteAsync(user.ExternalSubject, "EXPORT_QUEUED", "EXPORT_JOB", job.JobId, AuditOutcome.Success, new { dashboard = spec.Dashboard, widget = spec.Widget }, ct);
            return Results.Accepted($"/api/v1/jobs/{job.JobId:D}", Envelope.Of(http, clock, ReportMapper.Map(job, clock.UtcNow), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("createReportExport").WithTags(viewTag);

        v1.MapPost("/reports/{reportId:guid}/submit", async (Guid reportId, HttpContext http, ICurrentUser current, IReportStore store, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var report = await store.GetReportAsync(user.Id, reportId, ct) ?? throw ApiException.NotFound();
            if (!ReportApproval.CanSubmit(report.AudienceCode, report.ApprovalStatusCode)) throw ApiException.Conflict("Only a draft or rejected PARTNER or INVESTOR report can be submitted.");
            if (!await store.TransitionOwnAsync(user.Id, reportId, [ReportApproval.Draft, ReportApproval.Rejected], ReportApproval.Pending, ct)) throw ApiException.Conflict();
            await audit.WriteAsync(user.ExternalSubject, "REPORT_SUBMITTED", "REPORT", reportId, AuditOutcome.Success, new { audience = report.AudienceCode }, ct);
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map((await store.GetReportAsync(user.Id, reportId, ct))!), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("submitReport").WithTags(viewTag);

        v1.MapGet("/reports/approvals", async (int? pageSize, HttpContext http, IReportStore store, IClock clock, CancellationToken ct) =>
        {
            var take = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
            var rows = await store.ListPendingAsync(take + 1, ct);
            return Results.Ok(Envelope.Of(http, clock, new PagedData<ReportData>(rows.Take(take).Select(x => ReportMapper.Map(x)).ToList(), new PageInfo(take, rows.Count > take)), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsApprove).WithName("listReportApprovals").WithTags(viewTag);

        v1.MapPost("/reports/{reportId:guid}/approve", (Guid reportId, HttpContext http, ICurrentUser current, IReportStore store, IAuditLog audit, IClock clock, CancellationToken ct)
            => Decide(reportId, ReportApproval.Approved, null, http, current, store, audit, clock, ct)).RequirePermission(PermissionCodes.ReportsApprove).WithName("approveReport").WithTags(viewTag);

        v1.MapPost("/reports/{reportId:guid}/reject", (Guid reportId, ReportDecisionRequest body, HttpContext http, ICurrentUser current, IReportStore store, IAuditLog audit, IClock clock, CancellationToken ct)
            => Decide(reportId, ReportApproval.Rejected, body.Reason, http, current, store, audit, clock, ct)).RequirePermission(PermissionCodes.ReportsApprove).WithName("rejectReport").WithTags(viewTag);

        v1.MapGet("/jobs", async (Guid? reportId, int? pageSize, HttpContext http, ICurrentUser current, IReportStore store, IClock clock, CancellationToken ct) =>
        {
            var take = Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize);
            var user = await current.LoadAsync(ct);
            var rows = await store.ListJobsAsync(user.Id, reportId, take + 1, ct);
            return Results.Ok(Envelope.Of(http, clock, new PagedData<ExportJobData>(rows.Take(take).Select(x => ReportMapper.Map(x, clock.UtcNow)).ToList(), new PageInfo(take, rows.Count > take)), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("listJobs").WithTags(viewTag);

        v1.MapGet("/reports/{reportId:guid}/schedule", async (Guid reportId, HttpContext http, ICurrentUser current, IReportStore store, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var row = await store.GetScheduleAsync(user.Id, reportId, ct) ?? throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(row), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("getReportSchedule").WithTags(viewTag);

        v1.MapPut("/reports/{reportId:guid}/schedule", async (Guid reportId, ScheduleRequest body, HttpContext http, ICurrentUser current, IReportStore store, IAuditLog audit, IClock clock, CancellationToken ct) =>
        {
            var errors = new Dictionary<string, string[]>();
            var frequency = (body.FrequencyCode ?? "").ToUpperInvariant();
            var delivery = (body.DeliveryModeCode ?? "IN_APP").ToUpperInvariant();
            if (!ScheduleRules.Frequencies.Contains(frequency)) errors["frequencyCode"] = ["Use DAILY, WEEKLY, MONTHLY or QUARTERLY."];
            if (!ScheduleRules.Deliveries.Contains(delivery)) errors["deliveryModeCode"] = ["Only IN_APP delivery is available; sending outside the app is not built."];
            var zone = ScheduleRules.Zone(body.TimeZoneCode);
            var format = body.Format?.ToUpperInvariant();
            if (format is not null && !ExportFormats.All.Contains(format)) errors["format"] = ["Use CSV, XLSX or PDF."];
            if (zone is null) errors["timeZoneCode"] = ["Use a time zone id such as America/Denver."];
            if (errors.Count > 0) throw ApiException.Invalid("The schedule is not valid.", errors);
            var user = await current.LoadAsync(ct);
            var report = await store.GetReportAsync(user.Id, reportId, ct) ?? throw ApiException.NotFound();
            if (!ReportApproval.MayExport(report.AudienceCode, report.ApprovalStatusCode)) throw ApiException.Conflict("This report must be approved before it can be scheduled.");
            var enabled = body.IsEnabled ?? true;
            // A change that says nothing about the format keeps the one the schedule has.
            format ??= (await store.GetScheduleAsync(user.Id, reportId, ct))?.ExportType ?? ExportFormats.Csv;
            var row = await store.SaveScheduleAsync(user.Id, reportId, frequency, body.TimeZoneCode!, delivery, enabled, enabled ? ScheduleRules.FirstRun(zone!, clock.UtcNow) : null, format, ct) ?? throw ApiException.NotFound();
            await audit.WriteAsync(user.ExternalSubject, "REPORT_SCHEDULED", "REPORT", reportId, AuditOutcome.Success, new { frequency, enabled }, ct);
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(row), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("saveReportSchedule").WithTags(viewTag);

        v1.MapGet("/jobs/{jobId:guid}", async (Guid jobId, HttpContext http, ICurrentUser current, IReportStore store, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var job = await store.GetJobAsync(user.Id, jobId, ct) ?? throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(job, clock.UtcNow), DataStatuses.Illustrative));
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("getJob").WithTags(viewTag);

        v1.MapGet("/jobs/{jobId:guid}/download", async (Guid jobId, ICurrentUser current, IAccessService access, IReportStore store, IExportService exports, IAuditLog audit, IClock clock, HttpContext http,
            CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var job = await store.GetJobAsync(user.Id, jobId, ct) ?? throw ApiException.NotFound();
            switch (ReportMapper.StatusOf(job, clock.UtcNow))
            {
                case "SUCCEEDED": break;
                case "EXPIRED": throw new ApiException("expired", "This export has expired. Run it again.", StatusCodes.Status410Gone);
                default: throw ApiException.Conflict("This export is not ready.");
            }
            var held = await access.PermissionsAsync(ct);
            if (job.ReportId is { } rid && await store.GetForDecisionAsync(rid, ct) is { } current2)
            {
                if (!ReportApproval.MayExport(current2.Report.AudienceCode, current2.Report.ApprovalStatusCode)) throw ApiException.Conflict("This report is no longer approved for export.");
                if (ReportApproval.AuthorPermission(current2.Report.AudienceCode) is { } needed && !held.Contains(needed)) throw ApiException.Forbidden();
            }
            using var doc = JsonDocument.Parse(job.RequestJson);
            var (spec, problem) = ExportSpec.Parse(doc.RootElement);
            if (spec is null) throw ApiException.Invalid(problem!);
            // Scope and permissions are checked again here, not trusted from the run: a person whose access ended since gets nothing.
            var file = await exports.RenderAsync(user, held, spec, job.ExportTypeCode, ct);
            await audit.WriteAsync(user.ExternalSubject, "EXPORT_DOWNLOADED", "EXPORT_JOB", jobId, AuditOutcome.Success, new { dashboard = spec.Dashboard, widget = spec.Widget, rows = file.Rows }, ct);
            return Download(http, file);
        }).RequirePermission(PermissionCodes.ReportsExport).WithName("downloadJob").WithTags(viewTag);

        return v1;
    }

    private static async Task<IResult> Decide(Guid reportId, string status, string? reason, HttpContext http, ICurrentUser current, IReportStore store, IAuditLog audit, IClock clock, CancellationToken ct)
    {
        if (status == ReportApproval.Rejected && (string.IsNullOrWhiteSpace(reason) || reason.Length > 500))
            throw ApiException.Invalid("A rejection needs a reason of up to 500 characters.", new Dictionary<string, string[]> { ["reason"] = ["Say why, in 500 characters or fewer."] });
        var user = await current.LoadAsync(ct);
        var found = await store.GetForDecisionAsync(reportId, ct) ?? throw ApiException.NotFound();
        if (ReportApproval.DecisionProblem(found.Report.ApprovalStatusCode, found.AuthorKey == user.Id) is { } problem)
            throw found.AuthorKey == user.Id ? ApiException.Forbidden(problem) : ApiException.Conflict(problem);
        if (!await store.DecideAsync(reportId, status, ct)) throw ApiException.Conflict("The report has already been decided.");
        await audit.WriteAsync(user.ExternalSubject, status == ReportApproval.Approved ? "REPORT_APPROVED" : "REPORT_REJECTED", "REPORT", reportId, AuditOutcome.Success,
            new { audience = found.Report.AudienceCode, reason = status == ReportApproval.Rejected ? reason!.Trim() : null }, ct);
        return Results.Ok(Envelope.Of(http, clock, ReportMapper.Map(found.Report with { ApprovalStatusCode = status }), DataStatuses.Illustrative));
    }

    private static (IReadOnlyDictionary<string, string>? Filters, string? Problem) Filters(JsonElement? filter)
    {
        if (filter is null) return (new Dictionary<string, string>(), null);
        if (filter.Value.ValueKind != JsonValueKind.Object) return (null, "The filter must be an object.");
        return FilterRules.Normalize(filter.Value.EnumerateObject().Select(p => KeyValuePair.Create(p.Name, p.Value)));
    }

    private static ExportSpec SpecOf(TableExportQuery q)
    {
        if (q.Dashboard is null || !ExportCatalog.Dashboards.ContainsKey(q.Dashboard)) throw ApiException.Invalid("dashboard must be one of: " + string.Join(", ", ExportCatalog.Dashboards.Keys) + ".");
        if (!ExportCatalog.IsWidgetKey(q.Widget)) throw ApiException.Invalid("widget must be a widget key (lower-case letters, digits and hyphens).");
        var filters = new SortedDictionary<string, string>(StringComparer.Ordinal);
        void Add(string key, object? value) { if (value is not null) filters[key] = value switch { Guid g => g.ToString("D"), DateOnly d => d.ToString("yyyy-MM-dd"), _ => value.ToString()! }; }
        Add("regionId", q.RegionId); Add("marketId", q.MarketId); Add("campusId", q.CampusId); Add("propertyId", q.PropertyId); Add("academicYearId", q.AcademicYearId);
        Add("fromDate", q.FromDate); Add("toDate", q.ToDate); Add("asOfDate", q.AsOfDate); Add("agreementId", q.AgreementId);
        if (q.TermType is not null)
        {
            var (checkedFilters, problem) = FilterRules.Normalize([KeyValuePair.Create("termType", JsonSerializer.SerializeToElement(q.TermType))]);
            if (problem is not null) throw ApiException.Invalid(problem);
            foreach (var kv in checkedFilters!) filters[kv.Key] = kv.Value;
        }
        return new ExportSpec(q.Dashboard, q.Widget!, filters);
    }

    /// <summary>The file as a download, never cached.</summary>
    private static IResult Download(HttpContext http, ExportFile file)
    {
        http.Response.Headers.CacheControl = "no-store";
        return Results.File(file.Bytes, file.ContentType, file.FileName);
    }
}
