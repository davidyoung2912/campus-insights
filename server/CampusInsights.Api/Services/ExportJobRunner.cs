using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>
/// Runs queued export jobs inside the API process (Phase 11b; a separate Worker project waits for work that needs one, such as external delivery). Each job runs as its owner, with the
/// owner's permissions and scope read fresh, through the same <see cref="IExportService"/> a download uses. A finished job keeps only its file name and an expiry: no data is stored.
/// Switched off with <c>Jobs:RunnerEnabled</c> = false (the tests do).
/// </summary>
public sealed class ExportJobRunner(IServiceScopeFactory scopes, IClock clock, ILogger<ExportJobRunner> log) : BackgroundService
{
    /// <summary>Untuned starting values: how often the queue is looked at, and how many jobs one look takes.</summary>
    public static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    public const int BatchSize = 5;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try { await RunOnceAsync(stoppingToken); }
            catch (Exception e) when (e is not OperationCanceledException) { log.LogError(e, "Export job runner pass failed"); }
            try { await Task.Delay(PollInterval, stoppingToken); }
            catch (OperationCanceledException) { break; }
        }
    }

    /// <summary>One pass over the queue. Public so a test or an operator can drive it.</summary>
    public async Task<int> RunOnceAsync(CancellationToken ct)
    {
        IReadOnlyList<QueuedJob> jobs;
        await using (var claim = scopes.CreateAsyncScope())
            jobs = await claim.ServiceProvider.GetRequiredService<IReportStore>().ClaimQueuedAsync(BatchSize, ct);
        foreach (var job in jobs) await RunJobAsync(job, ct);
        return jobs.Count + await QueueDueSchedulesAsync(ct);
    }

    /// <summary>Turns every due schedule into a queued job for its owner (the job then runs on the next pass, with the same checks as any other). Returns how many were queued.</summary>
    public async Task<int> QueueDueSchedulesAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<IReportStore>();
        var now = clock.UtcNow;
        var queued = 0;
        foreach (var due in await store.ListDueSchedulesAsync(now, BatchSize, ct))
        {
            var zone = ScheduleRules.Zone(due.TimeZoneCode);
            if (zone is null) continue;
            if (!await store.AdvanceScheduleAsync(due.ScheduleKey, due.NextRunAtUtc, ScheduleRules.Next(due.FrequencyCode, zone, due.NextRunAtUtc, now), now, ct)) continue;
            var report = await store.GetForDecisionAsync(due.ReportId, ct);
            if (report is null) continue;
            await store.CreateJobAsync(due.UserKey, due.ReportId, due.ExportType, report.Report.DefinitionJson, ct);
            queued++;
            // Each approved recipient gets a job of their own and a delivery record: the run is under the recipient's access, never the owner's.
            queued += await scope.ServiceProvider.GetRequiredService<IReportCollabStore>().QueueDeliveriesAsync(due.ReportId, report.Report.DefinitionJson, due.ExportType, now, ct);
        }
        return queued;
    }

    private static string WhyNotProduced(string failure) => failure switch
    {
        "NOT_FOUND" => "the saved analysis was removed or is no longer shared with that person.",
        "FORBIDDEN" => "that person no longer has the access it needs.",
        "PERIOD_FIXED" => "the analysis now has chosen dates. Schedule it again to confirm repeating them.",
        "INVALID" => "the saved analysis can no longer be run as a table.",
        _ => "the run failed.",
    };

    private async Task RunJobAsync(QueuedJob job, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var store = sp.GetRequiredService<IReportStore>();
        var audit = sp.GetRequiredService<IAuditLog>();
        string? failure = null;
        string? fileName = null;
        string actor = "system";
        ReportForDecision? report = null;
        var dataScope = false;
        try
        {
            var user = await sp.GetRequiredService<IUserStore>().FindByIdAsync(job.UserKey, ct);
            if (user is null || user.UserStatusCode != CampusInsights.Api.Auth.UserStatuses.Active) failure = "OWNER_INACTIVE";
            else
            {
                actor = user.ExternalSubject;
                using var doc = JsonDocument.Parse(job.RequestJson);
                var (spec, problem) = ExportSpec.Parse(doc.RootElement);
                if (spec is null) failure = "INVALID";
                else
                {
                    dataScope = spec.Dashboard == ExportCatalog.DataScope;
                    var permissions = (await sp.GetRequiredService<IIdentityStore>().PermissionsAsync(user.Id, clock.UtcNow, ct)).ToHashSet(StringComparer.Ordinal);
                    report = job.ReportId is { } rid ? await store.GetForDecisionAsync(rid, ct) : null;
                    if (report is not null && (!ReportApproval.MayExport(report.Report.AudienceCode, report.Report.ApprovalStatusCode)
                        || (ReportApproval.AuthorPermission(report.Report.AudienceCode) is { } needed && !permissions.Contains(needed)))) throw ApiException.Forbidden();
                    fileName = (await sp.GetRequiredService<IExportService>().RenderAsync(user, permissions, spec, job.ExportType, ct)).FileName;
                }
            }
        }
        catch (ApiException e) { failure = e.Code switch { ErrorCodes.Forbidden => "FORBIDDEN", ErrorCodes.NotFound => "NOT_FOUND", ErrorCodes.Invalid => "INVALID", ScheduledAnalysisService.FixedPeriodCode => "PERIOD_FIXED", _ => "REFUSED" }; }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Export job {JobId} failed", job.JobId);
            failure = "ERROR";
        }

        var now = clock.UtcNow;
        await store.CompleteJobAsync(job.JobKey, failure is null ? "SUCCEEDED" : "FAILED", failure is null ? fileName : null, failure, now, failure is null ? now + ReportMapper.JobLifetime : null, ct);
        if (failure is null)
            await store.NotifyAsync(job.UserKey, "EXPORT_READY", "Your report is ready", "A report you exported, or one scheduled for you, is ready to download.", "/me/reports", job.JobId, ct);
        // A saved analysis can stop being runnable long after it was scheduled, so the schedule's owner is told why (P6). A recipient's run tells the owner too.
        else if (dataScope && report is not null)
            await store.NotifyAsync(report.AuthorKey, "EXPORT_FAILED", "A scheduled report was not produced",
                $"{report.Report.ReportName}{(report.AuthorKey == job.UserKey ? "" : " (for a recipient)")}: {WhyNotProduced(failure)}", "/me/reports", job.ReportId!.Value, ct);
        await audit.WriteAsync(actor, failure is null ? "EXPORT_COMPLETED" : "EXPORT_FAILED", "EXPORT_JOB", job.JobId, failure is null ? AuditOutcome.Success : AuditOutcome.Failure,
            failure is null ? null : new { failure }, ct);
    }
}
