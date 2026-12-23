using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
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

        v1.MapGet("/datascope/datasets", async (HttpContext http, IDataScopeService svc, IClock clock, CancellationToken ct) =>
        {
            var datasets = await svc.DatasetsAsync(ct);
            var data = new DataScopeCatalogData(DataScopeRegistry.Version, datasets.Select(DataScopeMapper.Map).ToList(),
                new(DataScopeLimits.MaxRowDimensions, DataScopeLimits.MaxColumnDimensions, DataScopeLimits.MaxMeasures, DataScopeLimits.MaxRows, DataScopeLimits.MaxColumns));
            return Results.Ok(Envelope.Of(http, clock, data));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("getDataScopeDatasets").WithTags(tag);

        v1.MapPost("/datascope/query", async (AnalysisSpec body, HttpContext http, ICurrentUser current, IDataScopeService svc, IClock clock, CancellationToken ct) =>
        {
            var user = await current.LoadAsync(ct);
            var run = await svc.QueryAsync(user, body, ct);
            var s = run.Spec;
            var r = run.Result;
            var data = new DataScopeResultData(s.Dataset.Code, DataScopeRegistry.Version, s.AsOfDate, s.From, s.To, s.Basis,
                s.Rows.Select(d => d.Code).ToList(), s.Columns.Select(d => d.Code).ToList(), s.Measures.Select(DataScopeMapper.Map).ToList(), r.CurrencyCode, run.PropertiesInScope,
                r.Columns, r.Rows, r.ColumnTotals, r.GrandTotal, r.RowsTruncated, r.ColumnsTruncated);
            var asOf = DateTime.SpecifyKind(s.AsOfDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            return Results.Ok(Envelope.Of(http, clock, data, r.HasData ? DataStatuses.Illustrative : DataStatuses.Unavailable, asOf));
        }).RequirePermission(PermissionCodes.DataScopeUse).WithName("queryDataScope").WithTags(tag);

        return v1;
    }
}
