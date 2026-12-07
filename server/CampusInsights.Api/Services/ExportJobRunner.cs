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
        return jobs.Count;
    }

    private async Task RunJobAsync(QueuedJob job, CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var store = sp.GetRequiredService<IReportStore>();
        var audit = sp.GetRequiredService<IAuditLog>();
        string? failure = null;
        string? fileName = null;
        string actor = "system";
        try
        {
            var user = await sp.GetRequiredService<IUserStore>().FindByIdAsync(job.UserKey, ct);
            if (user is null || user.UserStatusCode != "ACTIVE") failure = "OWNER_INACTIVE";
            else
            {
                actor = user.ExternalSubject;
                using var doc = JsonDocument.Parse(job.RequestJson);
                var (spec, problem) = ExportSpec.Parse(doc.RootElement);
                if (spec is null) failure = "INVALID";
                else
                {
                    var permissions = (await sp.GetRequiredService<IIdentityStore>().PermissionsAsync(user.Id, clock.UtcNow, ct)).ToHashSet(StringComparer.Ordinal);
                    var report = job.ReportId is { } rid ? await store.GetForDecisionAsync(rid, ct) : null;
                    if (report is not null && (!ReportApproval.MayExport(report.Report.AudienceCode, report.Report.ApprovalStatusCode)
                        || (ReportApproval.AuthorPermission(report.Report.AudienceCode) is { } needed && !permissions.Contains(needed)))) throw ApiException.Forbidden();
                    fileName = (await sp.GetRequiredService<IExportService>().CsvAsync(user, permissions, spec, ct)).FileName;
                }
            }
        }
        catch (ApiException e) { failure = e.Code switch { ErrorCodes.Forbidden => "FORBIDDEN", ErrorCodes.NotFound => "NOT_FOUND", ErrorCodes.Invalid => "INVALID", _ => "REFUSED" }; }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Export job {JobId} failed", job.JobId);
            failure = "ERROR";
        }

        var now = clock.UtcNow;
        await store.CompleteJobAsync(job.JobKey, failure is null ? "SUCCEEDED" : "FAILED", failure is null ? fileName : null, failure, now, failure is null ? now + ReportMapper.JobLifetime : null, ct);
        await audit.WriteAsync(actor, failure is null ? "EXPORT_COMPLETED" : "EXPORT_FAILED", "EXPORT_JOB", job.JobId, failure is null ? AuditOutcome.Success : AuditOutcome.Failure,
            failure is null ? null : new { failure }, ct);
    }
}
