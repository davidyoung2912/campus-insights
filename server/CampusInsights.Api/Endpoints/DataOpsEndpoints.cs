using System.Text.RegularExpressions;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Data operations for the data administrator (<c>ADMIN.DATA</c>, Phase 15a). Health, dataset refresh state, pipeline run history, data quality results and metric certification are reads.
/// The two writes are the SCN-010 demonstration: start a stale, partial or failed feed on a healthy dataset, and recover it. Both are audited and both refuse a dataset in the wrong state.
/// </summary>
public static partial class DataOpsEndpoints
{
    private const string Tag = "Administration & Data Operations";

    [GeneratedRegex("^[A-Za-z]{2,4}-[0-9]{3}$")]
    private static partial Regex MetricCodePattern();

    public static RouteGroupBuilder MapDataOpsEndpoints(this RouteGroupBuilder v1)
    {
        v1.MapGet("/ops/data-health", async (HttpContext http, IDataOpsService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.HealthAsync(ct))))
            .RequirePermission(PermissionCodes.AdminData).WithName("getDataHealth").WithTags(Tag);

        v1.MapGet("/ops/dataset-refreshes", async (string? status, HttpContext http, IDataOpsService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, new DatasetRefreshListData(await svc.DatasetsAsync(status, ct)))))
            .RequirePermission(PermissionCodes.AdminData).WithName("listDatasetRefreshes").WithTags(Tag);

        v1.MapGet("/ops/pipeline-runs", async (int? limit, HttpContext http, IDataOpsService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, new PipelineRunListData(await svc.RunsAsync(limit, ct)))))
            .RequirePermission(PermissionCodes.AdminData).WithName("listPipelineRuns").WithTags(Tag);

        v1.MapGet("/ops/data-quality-results", async (string? status, HttpContext http, IDataOpsService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, new DataQualityListData(await svc.QualityAsync(status, ct)))))
            .RequirePermission(PermissionCodes.AdminData).WithName("listDataQualityResults").WithTags(Tag);

        v1.MapGet("/ops/metric-definitions/{metricCode}/certification", async (string metricCode, HttpContext http, IDataOpsService svc, IClock clock, CancellationToken ct) =>
        {
            if (!MetricCodePattern().IsMatch(metricCode)) throw ApiException.NotFound();
            return Results.Ok(Envelope.Of(http, clock, await svc.CertificationAsync(metricCode, ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("getMetricCertification").WithTags(Tag);

        v1.MapPost("/ops/dataset-refreshes/{datasetCode}/simulate-failure", async (string datasetCode, DataOpsScenarioRequest body, HttpContext http, ICurrentUser current, IDataOpsService svc, IClock clock, CancellationToken ct) =>
        {
            if (!DataOps.TryParseAction(body.Scenario, out var action) || action == DataOpsAction.Recover)
                throw ApiException.Invalid("scenario must be STALE, PARTIAL or FAILED.", new Dictionary<string, string[]> { ["scenario"] = ["Use STALE, PARTIAL or FAILED."] });
            var user = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await svc.ChangeAsync(user, datasetCode, action, ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("simulateDatasetFailure").WithTags(Tag);

        v1.MapPost("/ops/dataset-refreshes/{datasetCode}/recover", async (string datasetCode, HttpContext http, ICurrentUser current, IDataOpsService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            return Results.Ok(Envelope.Of(http, clock, await svc.ChangeAsync(user, datasetCode, DataOpsAction.Recover, ct)));
        }).RequirePermission(PermissionCodes.AdminData).WithName("recoverDataset").WithTags(Tag);
        return v1;
    }
}
