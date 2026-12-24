using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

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

    public Task<ReportRow?> UpdateReportAsync(long userKey, Guid reportId, string? name, string? definitionJson, string? audienceCode, CancellationToken ct)
    {
        var i = _reports.FindIndex(r => r.Owner == userKey && r.Row.ReportId == reportId && ReportApproval.CanEdit(r.Row.AudienceCode, r.Row.ApprovalStatusCode));
        if (i < 0) return Task.FromResult<ReportRow?>(null);
        var row = _reports[i].Row with { ReportName = name ?? _reports[i].Row.ReportName, DefinitionJson = definitionJson ?? _reports[i].Row.DefinitionJson, AudienceCode = audienceCode ?? _reports[i].Row.AudienceCode };
        _reports[i] = _reports[i] with { Row = row };
        return Task.FromResult<ReportRow?>(row);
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

    public Task<int> CountPendingForApproverAsync(long approverKey, CancellationToken ct) =>
        Task.FromResult(_reports.Count(r => r.Row.ApprovalStatusCode == "PENDING_APPROVAL" && r.Owner != approverKey));

    public Task<ReportForDecision?> GetForDecisionAsync(Guid reportId, CancellationToken ct) =>
        Task.FromResult(_reports.Where(r => r.Row.ReportId == reportId).Select(r => new ReportForDecision(r.Row, r.Owner)).FirstOrDefault());

    public Task<bool> DecideAsync(Guid reportId, string status, CancellationToken ct)
    {
        var i = _reports.FindIndex(r => r.Row.ReportId == reportId && r.Row.ApprovalStatusCode == "PENDING_APPROVAL");
        if (i < 0) return Task.FromResult(false);
        _reports[i] = _reports[i] with { Row = _reports[i].Row with { ApprovalStatusCode = status } };
        return Task.FromResult(true);
    }

    private readonly List<(long Owner, ScheduleRow Row, long Key)> _schedules = [];
    private readonly List<(long Owner, string Type, string Title, Guid Related)> _notes = [];
    public IReadOnlyList<(long Owner, string Type, string Title, Guid Related)> Notices => _notes;

    public Task<IReadOnlyList<JobRow>> ListJobsAsync(long userKey, Guid? reportId, int take, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<JobRow>>(_jobs.Where(j => j.Owner == userKey && (reportId is null || j.ReportId == reportId)).Select(j => j.Row).Reverse().Take(take).ToList());

    public Task<ScheduleRow?> SaveScheduleAsync(long userKey, Guid reportId, string frequency, string timeZone, string delivery, bool enabled, DateTime? nextRunAtUtc, string exportType, CancellationToken ct)
    {
        if (!_reports.Any(r => r.Owner == userKey && r.Row.ReportId == reportId)) return Task.FromResult<ScheduleRow?>(null);
        var i = _schedules.FindIndex(s => s.Row.ReportId == reportId);
        var key = i >= 0 ? _schedules[i].Key : _schedules.Count + 1;
        var row = new ScheduleRow(reportId, frequency, timeZone, delivery, enabled, nextRunAtUtc, i >= 0 ? _schedules[i].Row.LastRunAtUtc : null, exportType);
        if (i >= 0) _schedules[i] = (userKey, row, key); else _schedules.Add((userKey, row, key));
        return Task.FromResult<ScheduleRow?>(row);
    }

    public Task<ScheduleRow?> GetScheduleAsync(long userKey, Guid reportId, CancellationToken ct) =>
        Task.FromResult(_schedules.Where(s => s.Owner == userKey && s.Row.ReportId == reportId).Select(s => s.Row).FirstOrDefault());

    public Task<IReadOnlyList<DueSchedule>> ListDueSchedulesAsync(DateTime now, int max, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<DueSchedule>>(_schedules.Where(s => s.Row.IsEnabled && s.Row.NextRunAtUtc <= now).Take(max).Select(s => new DueSchedule(s.Key, s.Owner, s.Row.ReportId, s.Row.FrequencyCode, s.Row.TimeZoneCode, s.Row.NextRunAtUtc!.Value, s.Row.ExportType)).ToList());

    public Task<bool> AdvanceScheduleAsync(long scheduleKey, DateTime expected, DateTime next, DateTime now, CancellationToken ct)
    {
        var i = _schedules.FindIndex(s => s.Key == scheduleKey && s.Row.NextRunAtUtc == expected);
        if (i < 0) return Task.FromResult(false);
        _schedules[i] = _schedules[i] with { Row = _schedules[i].Row with { NextRunAtUtc = next, LastRunAtUtc = now } };
        return Task.FromResult(true);
    }

    public Task NotifyAsync(long userKey, string type, string title, string summary, string route, Guid relatedId, CancellationToken ct)
    {
        _notes.Add((userKey, type, title, relatedId));
        return Task.CompletedTask;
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
                claimed.Add(new QueuedJob(_jobs[i].Key, _jobs[i].Owner, _jobs[i].Row.JobId, _jobs[i].ReportId, _jobs[i].Row.ExportTypeCode, _jobs[i].Row.RequestJson));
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
