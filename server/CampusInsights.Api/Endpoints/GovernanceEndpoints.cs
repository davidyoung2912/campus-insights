using CampusInsights.Api.Domain;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// Governance and operations (Phase 16 part C). Administrators (<c>ADMIN.DATA</c>) read and change notices, freshness classes, ownership, review dates, assumptions, mappings, lineage and the
/// quality scorecard. Everyone signed in reads the active service notices; anyone with <c>PORTFOLIO.READ</c> reads the glossary and the assumption register.
/// </summary>
public static class GovernanceEndpoints
{
    private const string Tag = "Governance";

    public static RouteGroupBuilder MapGovernanceEndpoints(this RouteGroupBuilder v1)
    {
        const string admin = PermissionCodes.AdminData;

        v1.MapGet("/service-notices", async (HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ActiveNoticesAsync(ct))))
            .RequirePermission().WithName("listActiveServiceNotices").WithTags(Tag);

        v1.MapGet("/ops/service-notices", async (HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AllNoticesAsync(ct))))
            .RequirePermission(admin).WithName("listServiceNotices").WithTags(Tag);

        v1.MapPost("/ops/service-notices", async (ServiceNoticeCreateRequest body, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
        {
            var created = await svc.CreateNoticeAsync(await current.LoadAsync(ct), body, ct);
            return Results.Created($"/api/v1/ops/service-notices/{created.NoticeId}", Envelope.Of(http, clock, created));
        }).RequirePermission(admin).WithName("createServiceNotice").WithTags(Tag);

        v1.MapPost("/ops/service-notices/{noticeId:guid}/resolve", async (Guid noticeId, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ResolveNoticeAsync(await current.LoadAsync(ct), noticeId, ct))))
            .RequirePermission(admin).WithName("resolveServiceNotice").WithTags(Tag);

        v1.MapGet("/ops/data-governance", async (HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.DataGovernanceAsync(ct))))
            .RequirePermission(admin).WithName("getDataGovernance").WithTags(Tag);

        v1.MapPatch("/ops/data-governance/classes/{classCode}", async (string classCode, FreshnessClassUpdateRequest body, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.UpdateClassAsync(await current.LoadAsync(ct), classCode, body, ct))))
            .RequirePermission(admin).WithName("updateFreshnessClass").WithTags(Tag);

        v1.MapPatch("/ops/data-governance/datasets/{datasetCode}", async (string datasetCode, DatasetGovernanceUpdateRequest body, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.UpdateDatasetAsync(await current.LoadAsync(ct), datasetCode, body, ct))))
            .RequirePermission(admin).WithName("updateDatasetGovernance").WithTags(Tag);

        v1.MapGet("/ops/certification-calendar", async (HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.CalendarAsync(ct))))
            .RequirePermission(admin).WithName("getCertificationCalendar").WithTags(Tag);

        v1.MapPatch("/ops/metric-definitions/{metricCode}/governance", async (string metricCode, MetricGovernanceUpdateRequest body, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.UpdateMetricAsync(await current.LoadAsync(ct), metricCode, body, ct))))
            .RequirePermission(admin).WithName("updateMetricGovernance").WithTags(Tag);

        v1.MapPost("/ops/metric-definitions/{metricCode}/review", async (string metricCode, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ReviewAsync(await current.LoadAsync(ct), metricCode, ct))))
            .RequirePermission(admin).WithName("recordMetricReview").WithTags(Tag);

        v1.MapGet("/governance/assumptions", async (HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AssumptionsAsync(ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("listAssumptions").WithTags(Tag);

        v1.MapPatch("/ops/assumptions/{assumptionCode}", async (string assumptionCode, AssumptionUpdateRequest body, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.SetAssumptionAsync(await current.LoadAsync(ct), assumptionCode, body, ct))))
            .RequirePermission(admin).WithName("updateAssumption").WithTags(Tag);

        v1.MapGet("/governance/glossary", async (string? search, HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.GlossaryAsync(search, ct))))
            .RequirePermission(PermissionCodes.PortfolioRead).WithName("searchGlossary").WithTags(Tag);

        v1.MapGet("/ops/lineage", async (string? metricCode, HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.LineageAsync(metricCode, ct))))
            .RequirePermission(admin).WithName("getLineage").WithTags(Tag);

        v1.MapGet("/ops/source-contracts", (HttpContext http, IGovernanceService svc, IClock clock) =>
            Results.Ok(Envelope.Of(http, clock, svc.Contracts())))
            .RequirePermission(admin).WithName("listSourceContracts").WithTags(Tag);

        v1.MapGet("/ops/mappings", async (string? type, DateOnly? asOfDate, HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.MappingsAsync(type, asOfDate, ct))))
            .RequirePermission(admin).WithName("listMappings").WithTags(Tag);

        v1.MapPost("/ops/mappings", async (MappingCreateRequest body, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
        {
            var created = await svc.CreateMappingAsync(await current.LoadAsync(ct), body, ct);
            return Results.Created($"/api/v1/ops/mappings/{created.MappingId}", Envelope.Of(http, clock, created));
        }).RequirePermission(admin).WithName("createMapping").WithTags(Tag);

        v1.MapPost("/ops/mappings/{mappingId:guid}/end", async (Guid mappingId, MappingEndRequest body, HttpContext http, ICurrentUser current, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.EndMappingAsync(await current.LoadAsync(ct), mappingId, body, ct))))
            .RequirePermission(admin).WithName("endMapping").WithTags(Tag);

        v1.MapGet("/ops/data-quality-scorecard", async (DateOnly? asOfDate, HttpContext http, IGovernanceService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ScorecardAsync(asOfDate, ct))))
            .RequirePermission(admin).WithName("getDataQualityScorecard").WithTags(Tag);
        return v1;
    }
}
