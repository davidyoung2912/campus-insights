using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>The datasets' recorded state, for callers that must not be able to change it.</summary>
public interface IDatasetReader
{
    Task<IReadOnlyList<DatasetRefreshData>> DatasetsAsync(string? status, CancellationToken ct);
}

public interface IDataOpsService : IDatasetReader
{
    Task<DataHealthData> HealthAsync(CancellationToken ct);
    Task<IReadOnlyList<PipelineRunData>> RunsAsync(int? limit, CancellationToken ct);
    Task<IReadOnlyList<DataQualityResultData>> QualityAsync(string? status, CancellationToken ct);
    Task<MetricCertificationData> CertificationAsync(string metricCode, CancellationToken ct);
    Task<DataOpsChangeData> ChangeAsync(UserRecord user, string datasetCode, DataOpsAction action, CancellationToken ct);
}

/// <summary>Data operations for the administrator (Phase 15a): health, refresh history, quality results, metric certification, and the SCN-010 demonstration. Every change is audited.</summary>
public sealed class DataOpsService(IDataOpsStore store, IReferenceStore reference, IAuditLog audit, IClock clock) : IDataOpsService
{
    public const int DefaultRuns = 25;
    public const int MaxRuns = 100;

    public async Task<DataHealthData> HealthAsync(CancellationToken ct)
    {
        var datasets = await store.DatasetsAsync(null, ct);
        var quality = await store.QualityAsync(null, ct);
        var latest = (await store.RunsAsync(1, ct)).FirstOrDefault();
        return DataOpsMapper.Health(datasets, quality, latest);
    }

    public async Task<IReadOnlyList<DatasetRefreshData>> DatasetsAsync(string? status, CancellationToken ct) =>
        (await store.DatasetsAsync(Status(status, DataOps.Statuses), ct)).Select(DataOpsMapper.Map).ToList();

    public async Task<IReadOnlyList<PipelineRunData>> RunsAsync(int? limit, CancellationToken ct) =>
        (await store.RunsAsync(Math.Clamp(limit ?? DefaultRuns, 1, MaxRuns), ct)).Select(DataOpsMapper.Map).ToList();

    public async Task<IReadOnlyList<DataQualityResultData>> QualityAsync(string? status, CancellationToken ct) =>
        (await store.QualityAsync(Status(status, DataOps.QualityStatuses), ct)).Select(DataOpsMapper.Map).ToList();

    public async Task<MetricCertificationData> CertificationAsync(string metricCode, CancellationToken ct)
    {
        var def = await reference.MetricDefinitionAsync(metricCode.Trim().ToUpperInvariant(), ct) ?? throw ApiException.NotFound();
        return DataOpsMapper.Certification(def);
    }

    public async Task<DataOpsChangeData> ChangeAsync(UserRecord user, string datasetCode, DataOpsAction action, CancellationToken ct)
    {
        if (!DataOps.IsDatasetCode(datasetCode)) throw ApiException.NotFound();
        var result = await store.ChangeAsync(datasetCode, action, clock.UtcNow, ct);
        if (!result.Found) throw ApiException.NotFound();
        if (result.Problem is { } problem)
        {
            await audit.WriteAsync(user.ExternalSubject, "DATA_FEED_CHANGE_REFUSED", "DATASET", null, AuditOutcome.Failure, new { datasetCode, action = action.ToString(), reason = problem }, ct);
            throw ApiException.Conflict(problem);
        }
        await audit.WriteAsync(user.ExternalSubject, action == DataOpsAction.Recover ? "DATA_FEED_RECOVERED" : "DATA_FEED_SIMULATED", "DATASET", null, AuditOutcome.Success,
            new { datasetCode, action = action.ToString(), status = result.NewStatus }, ct);
        var message = action == DataOpsAction.Recover
            ? "Recovered: a new load ran and passed validation. Dashboards read this dataset as current again."
            : $"Simulated: {DataOps.Guidance(result.NewStatus!)}";
        return new DataOpsChangeData(datasetCode, result.NewStatus!, message);
    }

    private static string? Status(string? status, IReadOnlySet<string> allowed)
    {
        if (string.IsNullOrWhiteSpace(status)) return null;
        var s = status.Trim().ToUpperInvariant();
        return allowed.Contains(s) ? s : throw ApiException.Invalid("status is not a recognised value.", new Dictionary<string, string[]> { ["status"] = [$"Use one of: {string.Join(", ", allowed.Order())}."] });
    }
}
