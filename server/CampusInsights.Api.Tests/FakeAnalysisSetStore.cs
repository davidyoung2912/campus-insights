using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Sets in memory, with the same two properties and scope as <see cref="FakeDataScopeStore"/>.</summary>
public sealed class FakeAnalysisSetStore : IAnalysisSetStore
{
    private readonly List<(long User, Guid Id, string Name, List<Guid> Properties)> _sets = [];

    private static bool Visible(long userKey, Guid id) => id == FakeDataScopeStore.Alder || (id == FakeDataScopeStore.Birch && userKey != FakeDataScopeStore.FacilitiesUserKey);

    public Task<IReadOnlyList<AnalysisSetRow>> ListAsync(long userKey, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<AnalysisSetRow>>(_sets.Where(s => s.User == userKey)
            .SelectMany(s => s.Properties.Where(p => Visible(userKey, p)).Select(p => new AnalysisSetRow(s.Id, s.Name, p, p == FakeDataScopeStore.Alder ? "Alder House" : "Birch Hall"))).ToList());

    public Task<(int Count, bool NameTaken)> CountAsync(long userKey, string name, CancellationToken ct) =>
        Task.FromResult((_sets.Count(s => s.User == userKey), _sets.Any(s => s.User == userKey && s.Name == name)));

    public Task<Guid?> AddAsync(long userKey, string name, IReadOnlyList<Guid> propertyIds, DateTime nowUtc, CancellationToken ct)
    {
        if (!propertyIds.All(p => Visible(userKey, p))) return Task.FromResult<Guid?>(null);
        var id = Guid.NewGuid();
        _sets.Add((userKey, id, name, propertyIds.ToList()));
        return Task.FromResult<Guid?>(id);
    }

    public Task<bool> DeleteAsync(long userKey, Guid setId, CancellationToken ct) => Task.FromResult(_sets.RemoveAll(s => s.Id == setId && s.User == userKey) > 0);
}
