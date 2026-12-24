using Dapper;

namespace CampusInsights.Api.Data;

public sealed record SavedViewRow(Guid SavedViewId, string ViewCode, string ViewName, string ModuleCode, string FilterJson, bool IsShared, bool IsOwner, DateTime CreatedAtUtc, DateTime UpdatedAtUtc);

public sealed record ReportRow(Guid ReportId, string ReportCode, string ReportName, string ModuleCode, string DefinitionJson, string AudienceCode, string ApprovalStatusCode, DateTime CreatedAtUtc);

public sealed record JobRow(Guid JobId, Guid? ReportId, string ExportTypeCode, string ExportStatusCode, string RequestJson, string? ResultFileName, DateTime CreatedAtUtc, DateTime? CompletedAtUtc,
    DateTime? ExpiresAtUtc, string? FailureCode);

/// <summary>A report's schedule. One per report; addressed through the report's public id.</summary>
public sealed record ScheduleRow(Guid ReportId, string FrequencyCode, string TimeZoneCode, string DeliveryModeCode, bool IsEnabled, DateTime? NextRunAtUtc, DateTime? LastRunAtUtc, string ExportType = "CSV");

/// <summary>A schedule that is due, with its owner's internal key (server side only).</summary>
public sealed record DueSchedule(long ScheduleKey, long UserKey, Guid ReportId, string FrequencyCode, string TimeZoneCode, DateTime NextRunAtUtc, string ExportType = "CSV");

/// <summary>A report waiting for a decision, with its author's internal key (server side only, never serialised) so the approver can be checked against the author.</summary>
public sealed record ReportForDecision(ReportRow Report, long AuthorKey);

/// <summary>A queued job as the runner sees it. The owner's internal key stays on the server: it is never serialised.</summary>
public sealed record QueuedJob(long JobKey, long UserKey, Guid JobId, Guid? ReportId, string ExportType, string RequestJson);

/// <summary>Saved views: private to their owner, or shared (readable by anyone signed in with portfolio access; only the owner may change or delete). A view holds filters only, never data.</summary>
public interface ISavedViewStore
{
    Task<IReadOnlyList<SavedViewRow>> ListAsync(long userKey, string? moduleCode, int take, CancellationToken ct);
    Task<SavedViewRow?> GetAsync(long userKey, Guid viewId, CancellationToken ct);
    Task<SavedViewRow> CreateAsync(long userKey, string name, string moduleCode, string filterJson, bool shared, CancellationToken ct);
    /// <summary>Owner only: null when the view is not the caller's own (or does not exist).</summary>
    Task<SavedViewRow?> UpdateAsync(long userKey, Guid viewId, string? name, string? filterJson, bool? shared, CancellationToken ct);
    Task<bool> DeleteAsync(long userKey, Guid viewId, CancellationToken ct);
}

public interface IReportReader
{
    Task<IReadOnlyList<ReportRow>> ListReportsAsync(long userKey, int take, CancellationToken ct);
    Task<ScheduleRow?> GetScheduleAsync(long userKey, Guid reportId, CancellationToken ct);
    Task<IReadOnlyList<JobRow>> ListJobsAsync(long userKey, Guid? reportId, int take, CancellationToken ct);
}

/// <summary>Report definitions and export jobs, owner only. A job records the request, never the data: a download runs the export again under the owner's current scope.</summary>
public interface IReportStore : IReportReader
{
    Task<ReportRow?> GetReportAsync(long userKey, Guid reportId, CancellationToken ct);
    Task<ReportRow> CreateReportAsync(long userKey, string name, string moduleCode, string definitionJson, string audienceCode, CancellationToken ct);
    /// <summary>
    /// Changes the caller's own report; a null argument is left as it is. Applies only while the report is INTERNAL or still a draft or rejected, so an approved or waiting outside report is
    /// never changed (even if it moved on since the caller read it). Null when no such report is the caller's, or it is no longer editable.
    /// </summary>
    Task<ReportRow?> UpdateReportAsync(long userKey, Guid reportId, string? name, string? definitionJson, string? audienceCode, CancellationToken ct);
    /// <summary>Moves the caller's own report from <paramref name="from"/> to <paramref name="to"/>; false when it is not theirs or not in that state.</summary>
    Task<bool> TransitionOwnAsync(long userKey, Guid reportId, string[] from, string to, CancellationToken ct);
    /// <summary>Reports waiting for approval, oldest first, across authors (the approver's queue).</summary>
    Task<IReadOnlyList<ReportRow>> ListPendingAsync(int take, CancellationToken ct);
    /// <summary>Reports waiting for approval that this person did not write, which are the ones they could decide.</summary>
    Task<int> CountPendingForApproverAsync(long approverKey, CancellationToken ct);
    Task<ReportForDecision?> GetForDecisionAsync(Guid reportId, CancellationToken ct);
    /// <summary>Records a decision on a report that is still PENDING_APPROVAL; false when it has moved on.</summary>
    Task<bool> DecideAsync(Guid reportId, string status, CancellationToken ct);
    /// <summary>Creates or replaces the schedule of the caller's own report; null when the report is not theirs.</summary>
    Task<ScheduleRow?> SaveScheduleAsync(long userKey, Guid reportId, string frequency, string timeZone, string delivery, bool enabled, DateTime? nextRunAtUtc, string exportType, CancellationToken ct);
    Task<IReadOnlyList<DueSchedule>> ListDueSchedulesAsync(DateTime now, int max, CancellationToken ct);
    /// <summary>Moves a due schedule on, only if it is still due at <paramref name="expected"/> (so two runners cannot both fire it).</summary>
    Task<bool> AdvanceScheduleAsync(long scheduleKey, DateTime expected, DateTime next, DateTime now, CancellationToken ct);
    /// <summary>An in-app notice for the owner of a finished export.</summary>
    Task NotifyAsync(long userKey, string type, string title, string summary, string route, Guid relatedId, CancellationToken ct);
    /// <summary>Queues a job for the caller's own report; null when the report is not theirs.</summary>
    Task<JobRow?> CreateJobAsync(long userKey, Guid reportId, string exportType, string requestJson, CancellationToken ct);
    Task<JobRow?> GetJobAsync(long userKey, Guid jobId, CancellationToken ct);
    /// <summary>Marks up to <paramref name="max"/> queued jobs RUNNING and returns them (oldest first).</summary>
    Task<IReadOnlyList<QueuedJob>> ClaimQueuedAsync(int max, CancellationToken ct);
    Task CompleteJobAsync(long jobKey, string statusCode, string? fileName, string? failureCode, DateTime completedAtUtc, DateTime? expiresAtUtc, CancellationToken ct);
}

public sealed class DapperSavedViewStore(IDbConnectionFactory db) : ISavedViewStore
{
    private const string Columns = """
        v.PublicId AS SavedViewId, v.ViewCode, v.ViewName, v.ModuleCode, v.FilterJson, v.IsShared, CAST(CASE WHEN v.AppUserKey = @userKey THEN 1 ELSE 0 END AS BIT) AS IsOwner,
        v.CreatedAtUtc, v.UpdatedAtUtc
        """;

    public async Task<IReadOnlyList<SavedViewRow>> ListAsync(long userKey, string? moduleCode, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<SavedViewRow>(new CommandDefinition($"""
            SELECT TOP (@take) {Columns} FROM app.SavedView v
            WHERE (v.AppUserKey = @userKey OR v.IsShared = 1 OR EXISTS(SELECT 1 FROM app.SavedViewShare s WHERE s.SavedViewKey = v.SavedViewKey AND (s.AppUserKey = @userKey
                    OR s.RoleCode IN(SELECT r.RoleCode FROM app.UserRole ur JOIN app.Role r ON r.RoleKey = ur.RoleKey WHERE ur.AppUserKey = @userKey)))) AND (@moduleCode IS NULL OR v.ModuleCode = @moduleCode)
            ORDER BY v.UpdatedAtUtc DESC, v.SavedViewKey DESC
            """, new { userKey, moduleCode, take }, cancellationToken: ct))).ToList();
    }

    public async Task<SavedViewRow?> GetAsync(long userKey, Guid viewId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<SavedViewRow>(new CommandDefinition($"""
            SELECT {Columns} FROM app.SavedView v WHERE v.PublicId = @viewId AND (v.AppUserKey = @userKey OR v.IsShared = 1 OR EXISTS(SELECT 1 FROM app.SavedViewShare s WHERE s.SavedViewKey = v.SavedViewKey AND (s.AppUserKey = @userKey
                    OR s.RoleCode IN(SELECT r.RoleCode FROM app.UserRole ur JOIN app.Role r ON r.RoleKey = ur.RoleKey WHERE ur.AppUserKey = @userKey))))
            """, new { userKey, viewId }, cancellationToken: ct));
    }

    public async Task<SavedViewRow> CreateAsync(long userKey, string name, string moduleCode, string filterJson, bool shared, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var code = "VIEW-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        return await c.QuerySingleAsync<SavedViewRow>(new CommandDefinition($"""
            DECLARE @id TABLE (PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.SavedView (AppUserKey, ViewCode, ViewName, ModuleCode, FilterJson, IsShared)
            OUTPUT inserted.PublicId INTO @id
            VALUES (@userKey, @code, @name, @moduleCode, @filterJson, @shared);
            SELECT {Columns} FROM app.SavedView v JOIN @id i ON i.PublicId = v.PublicId
            """, new { userKey, code, name, moduleCode, filterJson, shared }, cancellationToken: ct));
    }

    public async Task<SavedViewRow?> UpdateAsync(long userKey, Guid viewId, string? name, string? filterJson, bool? shared, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var changed = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.SavedView SET ViewName = COALESCE(@name, ViewName), FilterJson = COALESCE(@filterJson, FilterJson), IsShared = COALESCE(@shared, IsShared), UpdatedAtUtc = SYSUTCDATETIME()
            WHERE PublicId = @viewId AND AppUserKey = @userKey
            """, new { userKey, viewId, name, filterJson, shared }, cancellationToken: ct));
        return changed == 0 ? null : await GetAsync(userKey, viewId, ct);
    }

    public async Task<bool> DeleteAsync(long userKey, Guid viewId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("DELETE FROM app.SavedView WHERE PublicId = @viewId AND AppUserKey = @userKey", new { userKey, viewId }, cancellationToken: ct)) > 0;
    }
}

public sealed class DapperReportStore(IDbConnectionFactory db, ICommHub hub, CampusInsights.Api.Domain.IClock clock) : IReportStore
{
    private const string ReportColumns = "r.PublicId AS ReportId, r.ReportCode, r.ReportName, r.ModuleCode, r.DefinitionJson, r.AudienceCode, r.ApprovalStatusCode, r.CreatedAtUtc";

    private const string JobColumns = """
        j.PublicId AS JobId, r.PublicId AS ReportId, j.ExportTypeCode, j.ExportStatusCode, j.RequestJson, j.ResultFileName, j.CreatedAtUtc, j.CompletedAtUtc, j.ExpiresAtUtc, j.FailureCode
        """;

    public async Task<IReadOnlyList<ReportRow>> ListReportsAsync(long userKey, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ReportRow>(new CommandDefinition($"SELECT TOP (@take) {ReportColumns} FROM app.ReportDefinition r WHERE r.AppUserKey = @userKey ORDER BY r.CreatedAtUtc DESC, r.ReportDefinitionKey DESC",
            new { userKey, take }, cancellationToken: ct))).ToList();
    }

    public async Task<ReportRow?> GetReportAsync(long userKey, Guid reportId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ReportRow>(new CommandDefinition($"SELECT {ReportColumns} FROM app.ReportDefinition r WHERE r.PublicId = @reportId AND r.AppUserKey = @userKey",
            new { userKey, reportId }, cancellationToken: ct));
    }

    public async Task<ReportRow> CreateReportAsync(long userKey, string name, string moduleCode, string definitionJson, string audienceCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var code = "RPT-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        return await c.QuerySingleAsync<ReportRow>(new CommandDefinition($"""
            DECLARE @id TABLE (PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.ReportDefinition (AppUserKey, ReportCode, ReportName, ModuleCode, DefinitionJson, AudienceCode, ApprovalStatusCode)
            OUTPUT inserted.PublicId INTO @id
            VALUES (@userKey, @code, @name, @moduleCode, @definitionJson, @audienceCode, N'DRAFT');
            SELECT {ReportColumns} FROM app.ReportDefinition r JOIN @id i ON i.PublicId = r.PublicId
            """, new { userKey, code, name, moduleCode, definitionJson, audienceCode }, cancellationToken: ct));
    }

    public async Task<ReportRow?> UpdateReportAsync(long userKey, Guid reportId, string? name, string? definitionJson, string? audienceCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ReportRow>(new CommandDefinition($"""
            DECLARE @changed INT;
            UPDATE app.ReportDefinition
            SET ReportName = COALESCE(@name, ReportName), DefinitionJson = COALESCE(@definitionJson, DefinitionJson), AudienceCode = COALESCE(@audienceCode, AudienceCode)
            WHERE PublicId = @reportId AND AppUserKey = @userKey AND (AudienceCode = N'INTERNAL' OR ApprovalStatusCode IN (N'DRAFT', N'REJECTED'));
            SET @changed = @@ROWCOUNT;
            SELECT {ReportColumns} FROM app.ReportDefinition r WHERE r.PublicId = @reportId AND r.AppUserKey = @userKey AND @changed > 0;
            """, new { userKey, reportId, name, definitionJson, audienceCode }, cancellationToken: ct));
    }

    public async Task<bool> TransitionOwnAsync(long userKey, Guid reportId, string[] from, string to, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.ReportDefinition SET ApprovalStatusCode = @to WHERE PublicId = @reportId AND AppUserKey = @userKey AND ApprovalStatusCode IN @from",
            new { userKey, reportId, from, to }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<ReportRow>> ListPendingAsync(int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<ReportRow>(new CommandDefinition($"SELECT TOP (@take) {ReportColumns} FROM app.ReportDefinition r WHERE r.ApprovalStatusCode = N'PENDING_APPROVAL' ORDER BY r.CreatedAtUtc, r.ReportDefinitionKey",
            new { take }, cancellationToken: ct))).ToList();
    }

    public async Task<int> CountPendingForApproverAsync(long approverKey, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM app.ReportDefinition WHERE ApprovalStatusCode = N'PENDING_APPROVAL' AND AppUserKey <> @approverKey",
            new { approverKey }, cancellationToken: ct));
    }

    public async Task<ReportForDecision?> GetForDecisionAsync(Guid reportId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var row = await c.QuerySingleOrDefaultAsync<ReportRow>(new CommandDefinition($"SELECT {ReportColumns} FROM app.ReportDefinition r WHERE r.PublicId = @reportId", new { reportId }, cancellationToken: ct));
        if (row is null) return null;
        var author = await c.QuerySingleAsync<long>(new CommandDefinition("SELECT AppUserKey FROM app.ReportDefinition WHERE PublicId = @reportId", new { reportId }, cancellationToken: ct));
        return new ReportForDecision(row, author);
    }

    public async Task<bool> DecideAsync(Guid reportId, string status, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.ReportDefinition SET ApprovalStatusCode = @status WHERE PublicId = @reportId AND ApprovalStatusCode = N'PENDING_APPROVAL'",
            new { reportId, status }, cancellationToken: ct)) > 0;
    }

    public async Task<IReadOnlyList<JobRow>> ListJobsAsync(long userKey, Guid? reportId, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<JobRow>(new CommandDefinition($"""
            SELECT TOP (@take) {JobColumns} FROM app.ExportJob j LEFT JOIN app.ReportDefinition r ON r.ReportDefinitionKey = j.ReportDefinitionKey
            WHERE j.AppUserKey = @userKey AND (@reportId IS NULL OR r.PublicId = @reportId) ORDER BY j.CreatedAtUtc DESC, j.ExportJobKey DESC
            """, new { userKey, reportId, take }, cancellationToken: ct))).ToList();
    }

    private const string ScheduleColumns = "r.PublicId AS ReportId, s.FrequencyCode, s.TimeZoneCode, s.DeliveryModeCode, s.IsEnabled, s.NextRunAtUtc, s.LastRunAtUtc, s.ExportTypeCode AS ExportType";

    public async Task<ScheduleRow?> SaveScheduleAsync(long userKey, Guid reportId, string frequency, string timeZone, string delivery, bool enabled, DateTime? nextRunAtUtc, string exportType, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var key = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("SELECT ReportDefinitionKey FROM app.ReportDefinition WHERE PublicId = @reportId AND AppUserKey = @userKey", new { reportId, userKey }, cancellationToken: ct));
        if (key is null) return null;
        var code = "SCH-" + Guid.NewGuid().ToString("N")[..12].ToUpperInvariant();
        await c.ExecuteAsync(new CommandDefinition("""
            MERGE app.ReportSchedule AS t USING (SELECT @key AS ReportDefinitionKey) AS src ON t.ReportDefinitionKey = src.ReportDefinitionKey
            WHEN MATCHED THEN UPDATE SET FrequencyCode = @frequency, TimeZoneCode = @timeZone, DeliveryModeCode = @delivery, IsEnabled = @enabled, NextRunAtUtc = @nextRunAtUtc, ExportTypeCode = @exportType
            WHEN NOT MATCHED THEN INSERT (ReportDefinitionKey, CreatedByUserKey, ScheduleCode, FrequencyCode, TimeZoneCode, NextRunAtUtc, IsEnabled, DeliveryModeCode, ExportTypeCode)
                VALUES (@key, @userKey, @code, @frequency, @timeZone, @nextRunAtUtc, @enabled, @delivery, @exportType);
            """, new { key, userKey, code, frequency, timeZone, delivery, enabled, nextRunAtUtc, exportType }, cancellationToken: ct));
        return await GetScheduleAsync(userKey, reportId, ct);
    }

    public async Task<ScheduleRow?> GetScheduleAsync(long userKey, Guid reportId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ScheduleRow>(new CommandDefinition($"""
            SELECT {ScheduleColumns} FROM app.ReportSchedule s JOIN app.ReportDefinition r ON r.ReportDefinitionKey = s.ReportDefinitionKey WHERE r.PublicId = @reportId AND r.AppUserKey = @userKey
            """, new { reportId, userKey }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<DueSchedule>> ListDueSchedulesAsync(DateTime now, int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<DueSchedule>(new CommandDefinition("""
            SELECT TOP (@max) s.ReportScheduleKey AS ScheduleKey, r.AppUserKey AS UserKey, r.PublicId AS ReportId, s.FrequencyCode, s.TimeZoneCode, s.NextRunAtUtc, s.ExportTypeCode AS ExportType
            FROM app.ReportSchedule s JOIN app.ReportDefinition r ON r.ReportDefinitionKey = s.ReportDefinitionKey
            WHERE s.IsEnabled = 1 AND s.NextRunAtUtc IS NOT NULL AND s.NextRunAtUtc <= @now ORDER BY s.NextRunAtUtc
            """, new { now, max }, cancellationToken: ct))).ToList();
    }

    public async Task<bool> AdvanceScheduleAsync(long scheduleKey, DateTime expected, DateTime next, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.ExecuteAsync(new CommandDefinition("UPDATE app.ReportSchedule SET NextRunAtUtc = @next, LastRunAtUtc = @now WHERE ReportScheduleKey = @scheduleKey AND NextRunAtUtc = @expected",
            new { scheduleKey, expected, next, now }, cancellationToken: ct)) > 0;
    }

    public async Task NotifyAsync(long userKey, string type, string title, string summary, string route, Guid relatedId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await hub.PublishAsync(c, null, new CommMessage(type, [userKey], title, summary, clock.UtcNow) { SubjectId = relatedId, Route = route }, ct);
    }

    public async Task<JobRow?> CreateJobAsync(long userKey, Guid reportId, string exportType, string requestJson, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<JobRow>(new CommandDefinition($"""
            DECLARE @id TABLE (PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.ExportJob (AppUserKey, ReportDefinitionKey, ExportTypeCode, ExportStatusCode, RequestJson)
            OUTPUT inserted.PublicId INTO @id
            SELECT @userKey, r.ReportDefinitionKey, @exportType, N'QUEUED', @requestJson FROM app.ReportDefinition r WHERE r.PublicId = @reportId AND r.AppUserKey = @userKey;
            SELECT {JobColumns} FROM app.ExportJob j JOIN @id i ON i.PublicId = j.PublicId LEFT JOIN app.ReportDefinition r ON r.ReportDefinitionKey = j.ReportDefinitionKey
            """, new { userKey, reportId, exportType, requestJson }, cancellationToken: ct));
    }

    public async Task<JobRow?> GetJobAsync(long userKey, Guid jobId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<JobRow>(new CommandDefinition($"""
            SELECT {JobColumns} FROM app.ExportJob j LEFT JOIN app.ReportDefinition r ON r.ReportDefinitionKey = j.ReportDefinitionKey WHERE j.PublicId = @jobId AND j.AppUserKey = @userKey
            """, new { userKey, jobId }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<QueuedJob>> ClaimQueuedAsync(int max, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<QueuedJob>(new CommandDefinition("""
            DECLARE @c TABLE (JobKey BIGINT, UserKey BIGINT, JobId UNIQUEIDENTIFIER, ReportDefinitionKey BIGINT, ExportType NVARCHAR(20), RequestJson NVARCHAR(MAX));
            ;WITH next AS (SELECT TOP (@max) * FROM app.ExportJob WITH (ROWLOCK, READPAST, UPDLOCK) WHERE ExportStatusCode = N'QUEUED' ORDER BY ExportJobKey)
            UPDATE next SET ExportStatusCode = N'RUNNING'
            OUTPUT inserted.ExportJobKey, inserted.AppUserKey, inserted.PublicId, inserted.ReportDefinitionKey, inserted.ExportTypeCode, inserted.RequestJson INTO @c;
            SELECT c.JobKey, c.UserKey, c.JobId, r.PublicId AS ReportId, c.ExportType, c.RequestJson FROM @c c LEFT JOIN app.ReportDefinition r ON r.ReportDefinitionKey = c.ReportDefinitionKey ORDER BY c.JobKey;
            """, new { max }, cancellationToken: ct))).ToList();
    }

    public async Task CompleteJobAsync(long jobKey, string statusCode, string? fileName, string? failureCode, DateTime completedAtUtc, DateTime? expiresAtUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ExportJob SET ExportStatusCode = @statusCode, ResultFileName = @fileName, FailureCode = @failureCode, CompletedAtUtc = @completedAtUtc, ExpiresAtUtc = @expiresAtUtc
            WHERE ExportJobKey = @jobKey
            """, new { jobKey, statusCode, fileName, failureCode, completedAtUtc, expiresAtUtc }, cancellationToken: ct));
    }
}
