using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Saved views in memory with the real store's visibility rules: own views, plus shared ones; only the owner changes or deletes.</summary>
public sealed class InMemorySavedViewStore : ISavedViewStore
{
    private sealed record Entry(long Owner, SavedViewRow Row);
    private readonly List<Entry> _all = [];

    private SavedViewRow For(long userKey, Entry e) => e.Row with { IsOwner = e.Owner == userKey };

    public Task<IReadOnlyList<SavedViewRow>> ListAsync(long userKey, string? moduleCode, int take, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<SavedViewRow>>(_all.Where(e => (e.Owner == userKey || e.Row.IsShared) && (moduleCode is null || e.Row.ModuleCode == moduleCode))
            .OrderByDescending(e => e.Row.UpdatedAtUtc).Take(take).Select(e => For(userKey, e)).ToList());

    public Task<SavedViewRow?> GetAsync(long userKey, Guid viewId, CancellationToken ct) =>
        Task.FromResult(_all.Where(e => e.Row.SavedViewId == viewId && (e.Owner == userKey || e.Row.IsShared)).Select(e => For(userKey, e)).FirstOrDefault());

    public Task<SavedViewRow> CreateAsync(long userKey, string name, string moduleCode, string filterJson, bool shared, CancellationToken ct)
    {
        var row = new SavedViewRow(Guid.NewGuid(), "VIEW-" + _all.Count, name, moduleCode, filterJson, shared, true, DateTime.UtcNow, DateTime.UtcNow);
        _all.Add(new Entry(userKey, row));
        return Task.FromResult(row);
    }

    public Task<SavedViewRow?> UpdateAsync(long userKey, Guid viewId, string? name, string? filterJson, bool? shared, CancellationToken ct)
    {
        var i = _all.FindIndex(e => e.Row.SavedViewId == viewId && e.Owner == userKey);
        if (i < 0) return Task.FromResult<SavedViewRow?>(null);
        var r = _all[i].Row;
        _all[i] = _all[i] with { Row = r with { ViewName = name ?? r.ViewName, FilterJson = filterJson ?? r.FilterJson, IsShared = shared ?? r.IsShared, UpdatedAtUtc = DateTime.UtcNow } };
        return Task.FromResult<SavedViewRow?>(For(userKey, _all[i]));
    }

    public Task<bool> DeleteAsync(long userKey, Guid viewId, CancellationToken ct) => Task.FromResult(_all.RemoveAll(e => e.Row.SavedViewId == viewId && e.Owner == userKey) > 0);
}

/// <summary>Report definitions and jobs in memory, owner only, like the real store.</summary>
public sealed class InMemoryReportStore : IReportStore
{
    private sealed record Report(long Owner, ReportRow Row);
    private sealed record Job(long Key, long Owner, Guid? ReportId, JobRow Row);
    private readonly List<Report> _reports = [];
    private readonly List<Job> _jobs = [];

    public Task<IReadOnlyList<ReportRow>> ListReportsAsync(long userKey, int take, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ReportRow>>(_reports.Where(r => r.Owner == userKey).Select(r => r.Row).Take(take).ToList());

    public Task<ReportRow?> GetReportAsync(long userKey, Guid reportId, CancellationToken ct) =>
        Task.FromResult(_reports.Where(r => r.Owner == userKey && r.Row.ReportId == reportId).Select(r => r.Row).FirstOrDefault());

    public Task<ReportRow> CreateReportAsync(long userKey, string name, string moduleCode, string definitionJson, string audienceCode, CancellationToken ct)
    {
        var row = new ReportRow(Guid.NewGuid(), "RPT-" + _reports.Count, name, moduleCode, definitionJson, audienceCode, "DRAFT", DateTime.UtcNow);
        _reports.Add(new Report(userKey, row));
        return Task.FromResult(row);
    }

    public Task<bool> TransitionOwnAsync(long userKey, Guid reportId, string[] from, string to, CancellationToken ct)
    {
        var i = _reports.FindIndex(r => r.Owner == userKey && r.Row.ReportId == reportId && from.Contains(r.Row.ApprovalStatusCode));
        if (i < 0) return Task.FromResult(false);
        _reports[i] = _reports[i] with { Row = _reports[i].Row with { ApprovalStatusCode = to } };
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<ReportRow>> ListPendingAsync(int take, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<ReportRow>>(_reports.Where(r => r.Row.ApprovalStatusCode == "PENDING_APPROVAL").Select(r => r.Row).Take(take).ToList());

    public Task<ReportForDecision?> GetForDecisionAsync(Guid reportId, CancellationToken ct) =>
        Task.FromResult(_reports.Where(r => r.Row.ReportId == reportId).Select(r => new ReportForDecision(r.Row, r.Owner)).FirstOrDefault());

    public Task<bool> DecideAsync(Guid reportId, string status, CancellationToken ct)
    {
        var i = _reports.FindIndex(r => r.Row.ReportId == reportId && r.Row.ApprovalStatusCode == "PENDING_APPROVAL");
        if (i < 0) return Task.FromResult(false);
        _reports[i] = _reports[i] with { Row = _reports[i].Row with { ApprovalStatusCode = status } };
        return Task.FromResult(true);
    }

    public Task<JobRow?> CreateJobAsync(long userKey, Guid reportId, string exportType, string requestJson, CancellationToken ct)
    {
        if (!_reports.Any(r => r.Owner == userKey && r.Row.ReportId == reportId)) return Task.FromResult<JobRow?>(null);
        var row = new JobRow(Guid.NewGuid(), reportId, exportType, "QUEUED", requestJson, null, DateTime.UtcNow, null, null, null);
        _jobs.Add(new Job(_jobs.Count + 1, userKey, reportId, row));
        return Task.FromResult<JobRow?>(row);
    }

    public Task<JobRow?> GetJobAsync(long userKey, Guid jobId, CancellationToken ct) =>
        Task.FromResult(_jobs.Where(j => j.Owner == userKey && j.Row.JobId == jobId).Select(j => j.Row).FirstOrDefault());

    public Task<IReadOnlyList<QueuedJob>> ClaimQueuedAsync(int max, CancellationToken ct)
    {
        var claimed = new List<QueuedJob>();
        for (var i = 0; i < _jobs.Count && claimed.Count < max; i++)
            if (_jobs[i].Row.ExportStatusCode == "QUEUED")
            {
                _jobs[i] = _jobs[i] with { Row = _jobs[i].Row with { ExportStatusCode = "RUNNING" } };
                claimed.Add(new QueuedJob(_jobs[i].Key, _jobs[i].Owner, _jobs[i].Row.JobId, _jobs[i].ReportId, _jobs[i].Row.RequestJson));
            }
        return Task.FromResult<IReadOnlyList<QueuedJob>>(claimed);
    }

    public Task CompleteJobAsync(long jobKey, string statusCode, string? fileName, string? failureCode, DateTime completedAtUtc, DateTime? expiresAtUtc, CancellationToken ct)
    {
        var i = _jobs.FindIndex(j => j.Key == jobKey);
        _jobs[i] = _jobs[i] with { Row = _jobs[i].Row with { ExportStatusCode = statusCode, ResultFileName = fileName, FailureCode = failureCode, CompletedAtUtc = completedAtUtc, ExpiresAtUtc = expiresAtUtc } };
        return Task.CompletedTask;
    }
}
