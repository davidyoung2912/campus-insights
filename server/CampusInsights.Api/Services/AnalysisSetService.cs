using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public sealed record AnalysisSetRequest(string? Name, Guid[]? PropertyIds);

/// <summary>Saved property sets (docs/datascope-plan.md, DS6d): a person's own, holding properties only. A set is applied as an ordinary property filter.</summary>
public interface IAnalysisSetService
{
    Task<IReadOnlyList<AnalysisSetRow>> ListAsync(UserRecord user, CancellationToken ct);
    Task<IReadOnlyList<AnalysisSetRow>> AddAsync(UserRecord user, AnalysisSetRequest request, CancellationToken ct);
    Task<IReadOnlyList<AnalysisSetRow>> DeleteAsync(UserRecord user, Guid setId, CancellationToken ct);
}

/// <summary>Starting values, untuned.</summary>
public static class AnalysisSetLimits
{
    public const int MaxSets = 20;
    public const int MinProperties = 2;
    public const int MaxProperties = 100;
    public const int MaxName = 80;
}

public sealed class AnalysisSetService(IAnalysisSetStore store, IAuditLog audit, IClock clock) : IAnalysisSetService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    public Task<IReadOnlyList<AnalysisSetRow>> ListAsync(UserRecord user, CancellationToken ct) => store.ListAsync(user.Id, clock.UtcNow, ct);

    public async Task<IReadOnlyList<AnalysisSetRow>> AddAsync(UserRecord user, AnalysisSetRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim() ?? "";
        if (name.Length is 0 or > AnalysisSetLimits.MaxName) throw Bad("name", $"Give a name of up to {AnalysisSetLimits.MaxName} characters.");
        var ids = (request.PropertyIds ?? []).Distinct().ToList();
        if (ids.Count is < AnalysisSetLimits.MinProperties or > AnalysisSetLimits.MaxProperties)
            throw Bad("propertyIds", $"Choose {AnalysisSetLimits.MinProperties} to {AnalysisSetLimits.MaxProperties} properties.");
        var (count, taken) = await store.CountAsync(user.Id, name, ct);
        if (taken) throw Bad("name", "You already have a set with that name.");
        if (count >= AnalysisSetLimits.MaxSets) throw ApiException.Conflict($"You have {AnalysisSetLimits.MaxSets} sets. Delete one first.");
        // The same answer for a property that does not exist and one outside the person's access.
        var id = await store.AddAsync(user.Id, name, ids, clock.UtcNow, ct) ?? throw Bad("propertyIds", "Choose properties from your own results.");
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_SET_SAVE", "ANALYSIS_SET", id, AuditOutcome.Success, new { name, properties = ids.Count }, ct);
        return await ListAsync(user, ct);
    }

    public async Task<IReadOnlyList<AnalysisSetRow>> DeleteAsync(UserRecord user, Guid setId, CancellationToken ct)
    {
        if (!await store.DeleteAsync(user.Id, setId, ct)) throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "DATASCOPE_SET_DELETE", "ANALYSIS_SET", setId, AuditOutcome.Success, null, ct);
        return await ListAsync(user, ct);
    }
}
