using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;

namespace CampusInsights.Api.Services;

public interface IPartnerDataScopeService
{
    Task<IReadOnlyList<DatasetDef>> CrewDatasetsAsync(UserRecord user, CancellationToken ct);
    Task<DataScopeRun> CrewQueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
    Task<IReadOnlyList<DatasetDef>> ConnectDatasetsAsync(UserRecord user, CancellationToken ct);
    Task<DataScopeRun> ConnectQueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct);
}

/// <summary>
/// DataScope DS11: the gates an outside account passes before its own datasets. A vendor person must be an administrator, dispatcher or supervisor of their own company.
/// A partner is offered a dataset only where an agreement of their own organization is in force, permits viewing that data product and their role may see it, and every
/// query is narrowed to those agreements. The SQL functions scope to the company or organization again, so each check fails closed on its own.
/// </summary>
public sealed class PartnerDataScopeService(IDataScopeService dataScope, IVendorService vendors, IConnectStore connect, IClock clock) : IPartnerDataScopeService
{
    private const string Agreement = "AGREEMENT";

    public async Task<IReadOnlyList<DatasetDef>> CrewDatasetsAsync(UserRecord user, CancellationToken ct)
    {
        await RequireManagerAsync(user, ct);
        return await dataScope.TeamDatasetsAsync(TeamDatasets.Crew, ct);
    }

    public async Task<DataScopeRun> CrewQueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        await RequireManagerAsync(user, ct);
        return await dataScope.TeamQueryAsync(user, TeamDatasets.Crew, spec, ct);
    }

    private async Task RequireManagerAsync(UserRecord user, CancellationToken ct)
    {
        var company = await vendors.CompanyAsync(user, null, ct);
        if (!CrewJobRules.IsManager(company.RoleCode)) throw ApiException.Forbidden("Only an administrator, dispatcher or supervisor explores the company's jobs.");
    }

    public async Task<IReadOnlyList<DatasetDef>> ConnectDatasetsAsync(UserRecord user, CancellationToken ct)
    {
        var allowed = await AllowedAsync(user, ct);
        return (await dataScope.TeamDatasetsAsync(TeamDatasets.Connect, ct)).Where(d => allowed[d.Code].Count > 0).ToList();
    }

    public async Task<DataScopeRun> ConnectQueryAsync(UserRecord user, AnalysisSpec spec, CancellationToken ct)
    {
        var allowed = await AllowedAsync(user, ct);
        return await dataScope.TeamQueryAsync(user, TeamDatasets.Connect, spec, ct, valid => Narrow(valid, allowed[valid.Dataset.Code]));
    }

    /// <summary>By dataset code, the public ids of the person's agreements it may read now.</summary>
    private async Task<IReadOnlyDictionary<string, IReadOnlyList<Guid>>> AllowedAsync(UserRecord user, CancellationToken ct)
    {
        var rows = await connect.LoadOwnAsync(user.Id, null, clock.UtcNow, ct) ?? throw ApiException.NotFound();
        IReadOnlyList<Guid> Reading(string product) => rows.Agreements.Where(a =>
        {
            var state = ConnectRules.State(a.StatusCode, Day(a.EntitlementEndDate), Day(a.AgreementEndDate), DateOnly.FromDateTime(a.NextReviewDate), clock.Today);
            return ConnectRules.InForce(state) && ConnectRules.RoleCanSee(rows.RelationshipRoleCode, product) && ConnectRules.Permits(state, a.Entitlements, product, ConnectRules.View);
        }).Select(a => a.PublicId).ToList();
        return new Dictionary<string, IReadOnlyList<Guid>>(StringComparer.Ordinal)
        {
            [DataScopeRegistry.ConnectPackages.Code] = Reading(ConnectRules.ReportPackage),
            [DataScopeRegistry.ConnectObligations.Code] = Reading(ConnectRules.Obligations),
        };
    }

    /// <summary>Replaces any agreement filter with its overlap with what may be read. With nothing left, an id that matches no agreement: an empty answer, never everything.</summary>
    private static ValidSpec Narrow(ValidSpec spec, IReadOnlyList<Guid> allowed)
    {
        if (allowed.Count == 0) throw ApiException.Forbidden("No agreement permits this for your role.");
        var asked = spec.Filters.FirstOrDefault(f => f.Dimension.Code == Agreement);
        // Leaving agreements out is applied here too, so the filter sent on is always the ones to keep.
        var ids = asked is null ? allowed.ToList() : allowed.Where(id => asked.Ids.Contains(id) != asked.Exclude).ToList();
        if (ids.Count == 0) ids = [Guid.Empty];
        var only = new ValidFilter(spec.Dataset.Dimension(Agreement)!, ids.Select(i => i.ToString()).ToList(), ids, false);
        return spec with { Filters = [.. spec.Filters.Where(f => f.Dimension.Code != Agreement), only] };
    }

    private static DateOnly? Day(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;
}
