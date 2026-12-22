using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>An empty map, or whatever a test puts in it.</summary>
public sealed class FakeResponsibilityStore : IResponsibilityStore
{
    public OwnershipRow? Ownership { get; set; }
    public OwnershipResult Result { get; set; } = OwnershipResult.Ok;
    public List<ScopeRow> Scopes { get; } = [];
    public List<WhoRow> Who { get; } = [];
    public int Routed { get; private set; }
    public int Writes { get; private set; }

    private Task<OwnershipResult> Write() { Writes++; return Task.FromResult(Result); }

    public Task<IReadOnlyDictionary<Guid, long>> RouteUnownedAsync(DateTime now, CancellationToken ct) { Routed++; return Task.FromResult<IReadOnlyDictionary<Guid, long>>(new Dictionary<Guid, long>()); }
    public Task<int> SweepMissedAsync(DateTime now, CancellationToken ct) => Task.FromResult(0);
    public Task<OwnershipRow?> OwnershipAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct) => Task.FromResult(Ownership);
    public Task<IReadOnlyList<AssignmentHistoryRow>> HistoryAsync(Guid exceptionId, CancellationToken ct) => Task.FromResult<IReadOnlyList<AssignmentHistoryRow>>([]);
    public Task<OwnershipResult> AcknowledgeAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct) => Write();
    public Task<OwnershipResult> AssignAsync(long userKey, DateTime now, Guid exceptionId, Guid toUserId, string? reason, bool isManager, CancellationToken ct) => Write();
    public Task<OwnershipResult> NotMineAsync(long userKey, DateTime now, Guid exceptionId, string reason, CancellationToken ct) => Write();
    public Task<IReadOnlyList<ScopeRow>> ScopesAsync(long userKey, DateTime now, CancellationToken ct) => Task.FromResult<IReadOnlyList<ScopeRow>>(Scopes);
    public Task<IReadOnlyList<PlaceRow>> PlacesAsync(long userKey, DateTime now, CancellationToken ct) => Task.FromResult<IReadOnlyList<PlaceRow>>([]);
    public Task<IReadOnlyList<EntryRow>> EntriesAsync(IReadOnlyCollection<Guid> scopeIds, DateTime now, CancellationToken ct) => Task.FromResult<IReadOnlyList<EntryRow>>([]);
    public Task<IReadOnlyList<WhoRow>?> WhoAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct) => Task.FromResult<IReadOnlyList<WhoRow>?>(Who);
    public Task<IReadOnlyList<AssigneeRow>> PeopleAsync(DateTime now, string scopeType, Guid scopeId, int take, CancellationToken ct) => Task.FromResult<IReadOnlyList<AssigneeRow>>([]);
    public Task<bool> SetAsync(long userKey, DateTime now, string scopeType, Guid scopeId, string dutyCode, Guid? primaryUserId, Guid? backupUserId, CancellationToken ct) { Writes++; return Task.FromResult(true); }
}
