using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Endpoints;

/// <summary>
/// DataScope (docs/datascope-plan.md, ADR-020). <c>DATASCOPE.USE</c> opens it; each dataset also needs its own permission. A query is a typed spec of registry codes:
/// no SQL, no names of tables or columns, and no internal keys in or out. The query is a POST only because the spec is a document; it changes nothing.
/// </summary>
public static class DataScopeEndpoints
{
    public static RouteGroupBuilder MapDataScopeEndpoints(this RouteGroupBuilder v1)
    {
        const string tag = "DataScope";

        v1.MapGet("/datascope/datasets", async (HttpContext http, IDataScopeService svc, IReferenceStore reference, IClock clock, CancellationToken ct) =>
        {
            // Owner and certification can be changed by governance, so the stored definitions are read here; team apps read the registry's.
            var definitions = (await reference.MetricDefinitionsAsync(null, ct)).GroupBy(m => m.MetricCode).ToDictionary(g => g.Key, g => g.OrderByDescending(m => m.DefinitionVersion).First());
            return Results.Ok(Envelope.Of(http, clock, Catalogue(await svc.DatasetsAsync(ct), definitions)));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("getDataScopeDatasets").WithTags(tag);

        v1.MapPost("/datascope/query", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
            Answer(http, clock, await svc.QueryAsync(await current.LoadAsync(ct), body, ct))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("queryDataScope").WithTags(tag);

        // DS10: each team app has its own two routes over its own datasets (TeamDatasets); no staff dataset can be named on them.
        v1.MapGet("/leasing/team/datascope/datasets", async (HttpContext http, IDataScopeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, Catalogue(await svc.TeamDatasetsAsync(TeamDatasets.Leasing, ct))))
        ).RequireAnyPermission(PermissionCodes.LeasingTeamManage, PermissionCodes.LeasingTeamMarketing).WithName("getLeasingTeamDataScopeDatasets").WithTags(tag);

        v1.MapPost("/leasing/team/datascope/query", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
            Answer(http, clock, await svc.TeamQueryAsync(await current.LoadAsync(ct), TeamDatasets.Leasing, body, ct))
        ).RequireAnyPermission(PermissionCodes.LeasingTeamManage, PermissionCodes.LeasingTeamMarketing).WithName("queryLeasingTeamDataScope").WithTags(tag);

        v1.MapGet("/living/team/datascope/datasets", async (HttpContext http, IDataScopeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, Catalogue(await svc.TeamDatasetsAsync(TeamDatasets.Living, ct))))
        ).RequirePermission(PermissionCodes.LivingManageUse).WithName("getLivingTeamDataScopeDatasets").WithTags(tag);

        v1.MapPost("/living/team/datascope/query", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
            Answer(http, clock, await svc.TeamQueryAsync(await current.LoadAsync(ct), TeamDatasets.Living, body, ct))
        ).RequirePermission(PermissionCodes.LivingManageUse).WithName("queryLivingTeamDataScope").WithTags(tag);

        // DS11: an outside company's or partner's own datasets; the role and agreement gates are in PartnerDataScopeService.
        v1.MapGet("/crew/datascope/datasets", async (HttpContext http, ICurrentUser current, IPartnerDataScopeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, Catalogue(await svc.CrewDatasetsAsync(await current.LoadAsync(ct), ct))))
        ).RequirePermission(PermissionCodes.CrewUse).WithName("getCrewDataScopeDatasets").WithTags(tag);

        v1.MapPost("/crew/datascope/query", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IPartnerDataScopeService svc, IClock clock, CancellationToken ct) =>
            Answer(http, clock, await svc.CrewQueryAsync(await current.LoadAsync(ct), body, ct))
        ).RequirePermission(PermissionCodes.CrewUse).WithName("queryCrewDataScope").WithTags(tag);

        v1.MapGet("/connect/datascope/datasets", async (HttpContext http, ICurrentUser current, IPartnerDataScopeService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, Catalogue(await svc.ConnectDatasetsAsync(await current.LoadAsync(ct), ct))))
        ).RequirePermission(PermissionCodes.ConnectUse).WithName("getConnectDataScopeDatasets").WithTags(tag);

        v1.MapPost("/connect/datascope/query", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IPartnerDataScopeService svc, IClock clock, CancellationToken ct) =>
            Answer(http, clock, await svc.ConnectQueryAsync(await current.LoadAsync(ct), body, ct))
        ).RequirePermission(PermissionCodes.ConnectUse).WithName("queryConnectDataScope").WithTags(tag);

        v1.MapPost("/datascope/draft", async (AskRequest body, HttpContext http, ICurrentUser current, IDataScopeAskService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var run = await svc.DraftAsync(user, body, ct);
            var r = run.Result;
            var data = new DataScopeDraftData(r.Spec, r.Understood, r.NotUnderstood, r.Choices, run.Mode, r.Message, run.Notice);
            return Results.Ok(Envelope.Of(http, clock, data));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("draftDataScopeAnalysis").WithTags(tag);

        v1.MapPost("/datascope/look", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IDataScopeAskService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var cards = await svc.LookAsync(user, body, ct);
            return Results.Ok(Envelope.Of(http, clock, new DataScopeLookData(cards), cards.Count > 0 ? DataStatuses.Illustrative : DataStatuses.Unavailable));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("lookDataScope").WithTags(tag);

        v1.MapPost("/datascope/summary", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IDataScopeAskService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var run = await svc.SummariseAsync(user, body, ct);
            var s = run.Spec;
            var data = new DataScopeSummaryData(run.Sentences, run.Filters, run.Freshness, s.From, s.To, s.AsOfDate, run.Mode, run.Notice);
            return Results.Ok(Envelope.Of(http, clock, data, run.HasData ? DataStatuses.Illustrative : DataStatuses.Unavailable, AsOf(s)));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("summariseDataScope").WithTags(tag);

        v1.MapPost("/datascope/explain", async (ExplainRequest body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var run = await svc.ExplainAsync(user, body, ct);
            var s = run.Spec;
            var (compareFrom, compareTo) = EarlierDates(s);
            var data = new DataScopeExplainData(s.Dataset.Code, DataScopeRegistry.Version, s.AsOfDate, s.From, s.To, s.Compare!, compareFrom, compareTo,
                s.ComparesPeriods ? s.Dataset.CompareNote : null, DataScopeMapper.Map(s.Measures[0]), run.CurrencyCode, run.Total, run.Cuts, run.CutsTried);
            return Results.Ok(Envelope.Of(http, clock, data, run.Total.Compare is null ? DataStatuses.Unavailable : DataStatuses.Illustrative, AsOf(s)));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("explainDataScope").WithTags(tag);

        v1.MapPost("/datascope/method", async (MethodRequest body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var run = await svc.MethodAsync(user, body, ct);
            var s = run.Spec;
            var o = run.Output;
            var data = new DataScopeMethodData(s.Dataset.Code, run.Method, s.AsOfDate, s.From, s.To, run.CurrencyCode, s.ComparesPeriods ? s.Dataset.CompareNote : null,
                o.Title, o.Figures, o.Charts, o.RowHeading, o.Columns, o.Rows, o.Notes);
            return Results.Ok(Envelope.Of(http, clock, data, run.HasData ? DataStatuses.Illustrative : DataStatuses.Unavailable, AsOf(s)));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("runDataScopeMethod").WithTags(tag);

        v1.MapPost("/datascope/drillthrough", async (DrillRequest body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var run = await svc.DrillAsync(user, body, ct);
            var s = run.Spec;
            var data = new DataScopeRecordsData(s.Dataset.Code, s.Measures[0].Code, s.AsOfDate, s.From, s.To,
                run.Columns.Select(c => new RecordColumn(c.Label, c.Format)).ToList(), run.Rows.Select(r => DataScopeMapper.Map(run, r)).ToList(), run.Total);
            return Results.Ok(Envelope.Of(http, clock, data, run.Total == 0 ? DataStatuses.Unavailable : DataStatuses.Illustrative, AsOf(s)));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("drillThroughDataScope").WithTags(tag);

        v1.MapPost("/datascope/tieout", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var tie = await svc.TieOutAsync(user, body, ct);
            return Results.Ok(Envelope.Of(http, clock, new DataScopeTieData(tie.Status, tie.Source, tie.Reason, tie.Items, tie.CurrencyCode)));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("tieOutDataScope").WithTags(tag);

        v1.MapGet("/datascope/sets", async (HttpContext http, ICurrentUser current, IAnalysisSetService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, DataScopeMapper.Map(await svc.ListAsync(await current.LoadAsync(ct), ct))))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("listDataScopeSets").WithTags(tag);

        v1.MapPost("/datascope/sets", async (AnalysisSetRequest body, HttpContext http, ICurrentUser current, IAnalysisSetService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, DataScopeMapper.Map(await svc.AddAsync(await current.LoadAsync(ct), body, ct))))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("saveDataScopeSet").WithTags(tag);

        v1.MapDelete("/datascope/sets/{setId:guid}", async (Guid setId, HttpContext http, ICurrentUser current, IAnalysisSetService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, DataScopeMapper.Map(await svc.DeleteAsync(await current.LoadAsync(ct), setId, ct))))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("deleteDataScopeSet").WithTags(tag);

        v1.MapGet("/datascope/analyses", async (HttpContext http, ICurrentUser current, IAnalysisService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.ListAsync(await current.LoadAsync(ct), ct)))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("listDataScopeAnalyses").WithTags(tag);

        v1.MapGet("/datascope/analyses/{analysisId:guid}", async (Guid analysisId, HttpContext http, ICurrentUser current, IAnalysisService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.GetAsync(await current.LoadAsync(ct), analysisId, ct)))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("getDataScopeAnalysis").WithTags(tag);

        v1.MapGet("/datascope/analyses/{analysisId:guid}/versions", async (Guid analysisId, HttpContext http, ICurrentUser current, IAnalysisService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.VersionsAsync(await current.LoadAsync(ct), analysisId, ct)))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("listDataScopeAnalysisVersions").WithTags(tag);

        v1.MapPost("/datascope/analyses", async (DataScopeSaveRequest body, HttpContext http, ICurrentUser current, IAnalysisService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.AddAsync(await current.LoadAsync(ct), body, ct)))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("saveDataScopeAnalysis").WithTags(tag);

        v1.MapPut("/datascope/analyses/{analysisId:guid}", async (Guid analysisId, DataScopeSaveRequest body, HttpContext http, ICurrentUser current, IAnalysisService svc, IClock clock, CancellationToken ct) =>
            Results.Ok(Envelope.Of(http, clock, await svc.UpdateAsync(await current.LoadAsync(ct), analysisId, body, ct)))
        ).RequirePermission(PermissionCodes.DataScopeUse).WithName("updateDataScopeAnalysis").WithTags(tag);

        v1.MapDelete("/datascope/analyses/{analysisId:guid}", async (Guid analysisId, ICurrentUser current, IAnalysisService svc, CancellationToken ct) =>
        {
            await svc.DeleteAsync(await current.LoadAsync(ct), analysisId, ct);
            return Results.NoContent();
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("deleteDataScopeAnalysis").WithTags(tag);

        v1.MapPost("/datascope/export", async (DataScopeExportRequest body, HttpContext http, ICurrentUser current, IDataScopeExportService svc, CancellationToken ct) =>
        {
            var file = await svc.ExportAsync(await current.LoadAsync(ct), body, ct);
            http.Response.Headers.CacheControl = "no-store";
            return Results.File(file.Bytes, file.ContentType, file.FileName);
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("exportDataScope").WithTags(tag);

        return v1;
    }

    private static DataScopeCatalogData Catalogue(IReadOnlyList<DatasetDef> datasets, IReadOnlyDictionary<string, MetricDefinition>? definitions = null) =>
        new(DataScopeRegistry.Version, datasets.Select(d => DataScopeMapper.Map(d, definitions)).ToList(),
        new(DataScopeLimits.MaxRowDimensions, DataScopeLimits.MaxColumnDimensions, DataScopeLimits.MaxMeasures, DataScopeLimits.MaxRows, DataScopeLimits.MaxColumns));

    private static IResult Answer(HttpContext http, IClock clock, DataScopeRun run)
    {
        var s = run.Spec;
        var r = run.Result;
        var (compareFrom, compareTo) = EarlierDates(s);
        var data = new DataScopeResultData(s.Dataset.Code, DataScopeRegistry.Version, s.AsOfDate, s.From, s.To, s.Basis,
            s.Rows.Select(d => d.Code).ToList(), s.Columns.Select(d => d.Code).ToList(), s.Measures.Select(m => DataScopeMapper.Map(Lenses.Describe(s.Lens, m))).ToList(),
            r.CurrencyCode, run.PropertiesInScope, r.Columns, r.Rows, r.ColumnTotals, r.GrandTotal, r.RowsTruncated, r.ColumnsTruncated,
            s.Compare, compareFrom, compareTo, s.ComparesPeriods ? s.Dataset.CompareNote : null, s.Lens, run.Freshness, r.RowsLeftOut);
        return Results.Ok(Envelope.Of(http, clock, data, r.HasData ? DataStatuses.Illustrative : DataStatuses.Unavailable, AsOf(s)));
    }

    private static DateTime AsOf(ValidSpec s) => DateTime.SpecifyKind(s.AsOfDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);

    private static (DateOnly? From, DateOnly? To) EarlierDates(ValidSpec s)
    {
        if (!s.ComparesPeriods) return (null, null);
        var (from, to, _, _) = s.Earlier();
        return (from, to);
    }
}
