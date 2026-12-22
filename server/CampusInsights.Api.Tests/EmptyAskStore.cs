using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

public sealed class EmptyAskStore : IAskStore
{
    public Task<AskResidentRow?> ResidentAsync(long userKey, CancellationToken ct) => Task.FromResult<AskResidentRow?>(null);
    public Task<IReadOnlyList<AskRow>> MineAsync(long userKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<AskRow>>([]);
    public Task<bool> AddAsync(NewAsk ask, CancellationToken ct) => Task.FromResult(true);
}
