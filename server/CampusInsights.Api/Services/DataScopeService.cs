using CampusInsights.Api.Auth;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Services;

public sealed record DataScopeRun(ValidSpec Spec, ShapedResult Result, int PropertiesInScope);

public interface IDataScopeService
{
    /// <summary>The datasets the caller's permissions allow, each with only the figures they may see.</summary>
    Task<IReadOnlyList<DatasetDef>> DatasetsAsync(CancellationToken ct);
    Task<DataScopeRun> QueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
}

public sealed class DataScopeService(IDataScopeStore store, IAccessService access, IAuditLog audit, IClock clock) : IDataScopeService
{
    public async Task<IReadOnlyList<DatasetDef>> DatasetsAsync(CancellationToken ct)
    {
        var have = await access.PermissionsAsync(ct);
        return DataScopeRegistry.Datasets.Where(d => have.Contains(d.Permission))
            .Select(d => d with { Measures = d.Measures.Where(m => Allowed(m, have)).ToList() }).ToList();
    }

    private static bool Allowed(MeasureDef m, IReadOnlySet<string> have) => m.Permission is null || have.Contains(m.Permission);

    public async Task<DataScopeRun> QueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        var valid = SpecValidator.Validate(spec, clock.Today);
        var have = await access.PermissionsAsync(ct);
        if (!have.Contains(valid.Dataset.Permission) || !valid.Measures.All(m => Allowed(m, have))) throw ApiException.Forbidden();
        var groups = await store.QueryAsync(QueryCompiler.Compile(valid), user.Id, clock.UtcNow, ct);
        var result = ResultShaper.Shape(valid, groups);
        var inScope = await store.PropertiesInScopeAsync(user.Id, clock.UtcNow, ct);
        // The spec is kept, never the results.
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_QUERY", "DATASCOPE_DATASET", null, AuditOutcome.Success, new { spec }, ct);
        return new(valid, result, inScope);
    }
}
