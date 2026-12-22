using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>Relationships held in memory, keyed by the person and the app. A test adds the rows it needs; nothing else is returned.</summary>
public sealed class FakeConstituentStore : IConstituentStore
{
    private readonly List<(long User, string Product, RelationshipRow Row)> _rows = [];

    public void Add(long userKey, string product, string code, Guid id, string? organization = null, string? property = null) =>
        _rows.Add((userKey, product, new RelationshipRow { PublicId = id, RelationshipCode = code, OrganizationName = organization, PropertyName = property }));

    public Task<IReadOnlyList<string>> AssignedPropertiesAsync(long userKey, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<string>>(["Harborstone"]);

    public Task<IReadOnlyList<RelationshipRow>> ActiveAsync(long userKey, string product, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RelationshipRow>>(_rows.Where(r => r.User == userKey && r.Product == product).Select(r => r.Row).ToList());
}
