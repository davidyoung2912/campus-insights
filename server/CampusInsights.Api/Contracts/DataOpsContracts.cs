using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

public sealed record DatasetRefreshData(string DatasetCode, string SourceCode, string SourceName, string StatusCode, DateTime LastRefreshAtUtc, DateTime? NextExpectedAtUtc, long RowsLoaded,
    string DataVersion, string? LastRunStatus, string? LastRunError, string Guidance);

public sealed record PipelineRunData(string PipelineCode, DateTime StartedAtUtc, DateTime? CompletedAtUtc, string StatusCode, long RowsRead, long RowsWritten, long RowsRejected, string? ErrorSummary);

public sealed record DataQualityResultData(string RuleCode, string DatasetCode, string RuleName, string SeverityCode, string? StatusCode, long? FailedRecordCount, string? ResultSummary, DateTime? EvaluatedAtUtc);

public sealed record StatusCountData(string StatusCode, int Count);

/// <summary>Enterprise data health: the worst dataset status, the dataset list, the data quality picture and the latest pipeline run. SCN-010 is exercised by changing a dataset's status and recovering it.</summary>
public sealed record DataHealthData(string OverallStatus, bool NeedsAttention, IReadOnlyList<StatusCountData> DatasetCounts, int QualityRules, int QualityFailures,
    IReadOnlyList<DatasetRefreshData> Datasets, IReadOnlyList<DataQualityResultData> FailingRules, PipelineRunData? LatestRun, string Notice);

public sealed record DatasetRefreshListData(IReadOnlyList<DatasetRefreshData> Items);
public sealed record PipelineRunListData(IReadOnlyList<PipelineRunData> Items);
public sealed record DataQualityListData(IReadOnlyList<DataQualityResultData> Items);

public sealed record DataOpsScenarioRequest(string? Scenario);

public sealed record DataOpsChangeData(string DatasetCode, string StatusCode, string Message);

/// <summary>Does a metric's recorded certification agree with the code that calculates it? <see cref="Caveats"/> are plain statements the reader should see.</summary>
public sealed record MetricCertificationData(string MetricCode, string MetricName, string? DomainCode, string DefinitionVersion, string? CertificationStatusCode, string? OwnerRoleCode,
    bool IsCertified, bool Implemented, bool RegistryAgrees, string? RegistryCertification, IReadOnlyList<string> Caveats);

public static class DataOpsMapper
{
    public static DatasetRefreshData Map(DatasetRefreshRow r) => new(r.DatasetCode, r.SourceCode, r.SourceName, r.StatusCode, r.LastRefreshAtUtc, r.NextExpectedAtUtc, r.RowsLoaded, r.DataVersion,
        r.LastRunStatus, r.LastRunError, DataOps.Guidance(r.StatusCode));

    public static PipelineRunData Map(PipelineRunRow r) => new(r.PipelineCode, r.StartedAtUtc, r.CompletedAtUtc, r.StatusCode, r.RowsRead, r.RowsWritten, r.RowsRejected, r.ErrorSummary);

    public static DataQualityResultData Map(DataQualityRow r) => new(r.RuleCode, r.DatasetCode, r.RuleName, r.SeverityCode, r.StatusCode, r.FailedRecordCount, r.ResultSummary, r.EvaluatedAtUtc);

    public static DataHealthData Health(IReadOnlyList<DatasetRefreshRow> datasets, IReadOnlyList<DataQualityRow> quality, PipelineRunRow? latest)
    {
        var overall = DataOps.Worst(datasets.Select(d => d.StatusCode));
        var failing = quality.Where(q => q.StatusCode == "FAIL").ToList();
        var counts = datasets.GroupBy(d => d.StatusCode).OrderByDescending(g => DataOps.Rank(g.Key)).Select(g => new StatusCountData(g.Key, g.Count())).ToList();
        var attention = overall != DataOps.Current || failing.Count > 0;
        return new DataHealthData(overall, attention, counts, quality.Count, failing.Count, datasets.Select(Map).ToList(), failing.Select(Map).ToList(), latest is null ? null : Map(latest),
            "The data is synthetic. A feed problem here is a demonstration an administrator started, and dashboards show it through the same freshness path as a real one.");
    }

    public static MetricCertificationData Certification(MetricDefinition def)
    {
        var entry = MetricRegistry.All.FirstOrDefault(m => m.Code == def.MetricCode);
        var caveats = new List<string>();
        if (entry is null) caveats.Add("The API does not calculate this metric yet; the definition is documented only.");
        var agrees = entry is not null && entry.CertificationStatusCode == def.CertificationStatusCode && entry.Version == def.DefinitionVersion;
        if (entry is not null && !agrees) caveats.Add("The recorded certification or version differs from the code that calculates this metric. Review before relying on it.");
        return new MetricCertificationData(def.MetricCode, def.MetricName, def.DomainCode, def.DefinitionVersion, def.CertificationStatusCode, def.OwnerRoleCode,
            def.CertificationStatusCode is { } s && MetricRegistry.IsCertified(s), entry is not null, agrees, entry?.CertificationStatusCode, caveats);
    }
}
