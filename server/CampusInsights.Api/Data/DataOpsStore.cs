using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class DatasetRefreshRow
{
    public string DatasetCode { get; set; } = "";
    public string SourceCode { get; set; } = "";
    public string SourceName { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateTime LastRefreshAtUtc { get; set; }
    public DateTime? NextExpectedAtUtc { get; set; }
    public long RowsLoaded { get; set; }
    public string DataVersion { get; set; } = "";
    public string? LastRunStatus { get; set; }
    public string? LastRunError { get; set; }
}

public sealed class PipelineRunRow
{
    public string PipelineCode { get; set; } = "";
    public DateTime StartedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string StatusCode { get; set; } = "";
    public long RowsRead { get; set; }
    public long RowsWritten { get; set; }
    public long RowsRejected { get; set; }
    public string? ErrorSummary { get; set; }
}

public sealed class DataQualityRow
{
    public string RuleCode { get; set; } = "";
    public string DatasetCode { get; set; } = "";
    public string RuleName { get; set; } = "";
    public string SeverityCode { get; set; } = "";
    public string? StatusCode { get; set; }
    public long? FailedRecordCount { get; set; }
    public string? ResultSummary { get; set; }
    public DateTime? EvaluatedAtUtc { get; set; }
}

/// <summary>Outcome of a demonstration change: no such dataset, refused because of its current status, or applied with the status it now has.</summary>
public sealed record DataOpsChangeResult(bool Found, string? Problem, string? NewStatus);

/// <summary>Reads the operations tables and applies a planned change in one transaction. Counts and codes only; no internal key leaves this class.</summary>
public interface IDataOpsStore
{
    Task<IReadOnlyList<DatasetRefreshRow>> DatasetsAsync(string? status, CancellationToken ct);
    Task<IReadOnlyList<PipelineRunRow>> RunsAsync(int limit, CancellationToken ct);
    Task<IReadOnlyList<DataQualityRow>> QualityAsync(string? status, CancellationToken ct);
    Task<DataOpsChangeResult> ChangeAsync(string datasetCode, DataOpsAction action, DateTime nowUtc, CancellationToken ct);
}

public sealed class DapperDataOpsStore(IDbConnectionFactory db) : IDataOpsStore
{
    public async Task<IReadOnlyList<DatasetRefreshRow>> DatasetsAsync(string? status, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<DatasetRefreshRow>(new CommandDefinition("""
            SELECT d.DatasetCode, s.SourceCode, s.SourceName, d.DataStatusCode AS StatusCode, d.LastRefreshAtUtc, d.NextExpectedAtUtc, d.RowsLoaded, d.DataVersion,
                   r.StatusCode AS LastRunStatus, r.ErrorSummary AS LastRunError
            FROM ops.DatasetRefresh d
            JOIN ref.SourceSystem s ON s.SourceSystemId = d.SourceSystemId
            LEFT JOIN ops.PipelineRun r ON r.PipelineRunKey = d.PipelineRunKey
            WHERE (@status IS NULL OR d.DataStatusCode = @status)
            ORDER BY d.DatasetCode
            """, new { status }, cancellationToken: ct))).ToList();
        foreach (var r in rows)
        {
            r.LastRefreshAtUtc = DateTime.SpecifyKind(r.LastRefreshAtUtc, DateTimeKind.Utc);
            if (r.NextExpectedAtUtc is { } n) r.NextExpectedAtUtc = DateTime.SpecifyKind(n, DateTimeKind.Utc);
        }
        return rows;
    }

    public async Task<IReadOnlyList<PipelineRunRow>> RunsAsync(int limit, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<PipelineRunRow>(new CommandDefinition("""
            SELECT TOP (@limit) PipelineCode, StartedAtUtc, CompletedAtUtc, StatusCode, RowsRead, RowsWritten, RowsRejected, ErrorSummary
            FROM ops.PipelineRun ORDER BY StartedAtUtc DESC, PipelineRunKey DESC
            """, new { limit }, cancellationToken: ct))).ToList();
        foreach (var r in rows)
        {
            r.StartedAtUtc = DateTime.SpecifyKind(r.StartedAtUtc, DateTimeKind.Utc);
            if (r.CompletedAtUtc is { } d) r.CompletedAtUtc = DateTime.SpecifyKind(d, DateTimeKind.Utc);
        }
        return rows;
    }

    public async Task<IReadOnlyList<DataQualityRow>> QualityAsync(string? status, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = (await c.QueryAsync<DataQualityRow>(new CommandDefinition("""
            SELECT r.RuleCode, r.DatasetCode, r.RuleName, r.SeverityCode, x.StatusCode, x.FailedRecordCount, x.ResultSummary, x.EvaluatedAtUtc
            FROM ops.DataQualityRule r
            OUTER APPLY (SELECT TOP (1) q.StatusCode, q.FailedRecordCount, q.ResultSummary, q.EvaluatedAtUtc
                         FROM ops.DataQualityResult q WHERE q.DataQualityRuleKey = r.DataQualityRuleKey
                         ORDER BY q.EvaluatedAtUtc DESC, q.DataQualityResultKey DESC) x
            WHERE r.IsActive = 1 AND (@status IS NULL OR x.StatusCode = @status)
            ORDER BY r.RuleCode
            """, new { status }, cancellationToken: ct))).ToList();
        foreach (var r in rows) if (r.EvaluatedAtUtc is { } e) r.EvaluatedAtUtc = DateTime.SpecifyKind(e, DateTimeKind.Utc);
        return rows;
    }

    private sealed class CurrentRow
    {
        public string StatusCode { get; set; } = "";
        public long RowsLoaded { get; set; }
    }

    public async Task<DataOpsChangeResult> ChangeAsync(string datasetCode, DataOpsAction action, DateTime nowUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var current = await c.QuerySingleOrDefaultAsync<CurrentRow>(new CommandDefinition(
            "SELECT DataStatusCode AS StatusCode, RowsLoaded FROM ops.DatasetRefresh WITH (UPDLOCK, HOLDLOCK) WHERE DatasetCode = @datasetCode", new { datasetCode }, tx, cancellationToken: ct));
        if (current is null) return new DataOpsChangeResult(false, null, null);
        if (DataOps.Problem(action, current.StatusCode) is { } problem) return new DataOpsChangeResult(true, problem, current.StatusCode);

        var plan = DataOps.Plan(action, nowUtc, current.RowsLoaded);
        var runKey = await c.QuerySingleAsync<long>(new CommandDefinition("""
            INSERT INTO ops.PipelineRun(PipelineCode, StartedAtUtc, CompletedAtUtc, StatusCode, RowsRead, RowsWritten, RowsRejected, ErrorSummary)
            OUTPUT INSERTED.PipelineRunKey
            VALUES(@code, @started, @completed, @status, @read, @written, @rejected, @error)
            """, new { code = DataOps.PipelineCode(action, datasetCode), started = nowUtc.AddMinutes(-1), completed = nowUtc, status = plan.RunStatus, read = plan.RowsRead, written = plan.RowsWritten,
                rejected = plan.RowsRejected, error = plan.ErrorSummary }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            UPDATE ops.DatasetRefresh
            SET PipelineRunKey = @runKey, DataStatusCode = @status, NextExpectedAtUtc = @next,
                LastRefreshAtUtc = CASE WHEN @touch = 1 THEN @now ELSE LastRefreshAtUtc END
            WHERE DatasetCode = @datasetCode
            """, new { runKey, status = plan.DatasetStatus, next = plan.NextExpectedAtUtc, touch = plan.TouchLastRefresh, now = nowUtc, datasetCode }, tx, cancellationToken: ct));
        await c.ExecuteAsync(new CommandDefinition("""
            INSERT INTO ops.DataQualityResult(DataQualityRuleKey, PipelineRunKey, EvaluatedAtUtc, StatusCode, FailedRecordCount, ResultSummary)
            SELECT r.DataQualityRuleKey, @runKey, @now, @qStatus, @qFailed, @qSummary FROM ops.DataQualityRule r WHERE r.DatasetCode = @datasetCode AND r.IsActive = 1
            """, new { runKey, now = nowUtc, qStatus = plan.QualityStatus, qFailed = plan.QualityFailed, qSummary = plan.QualitySummary, datasetCode }, tx, cancellationToken: ct));
        await tx.CommitAsync(ct);
        return new DataOpsChangeResult(true, null, plan.DatasetStatus);
    }
}
