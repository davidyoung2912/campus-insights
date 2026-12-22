using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

public sealed class EmptyAskStore : IAskStore
{
    public Task<AskResidentRow?> ResidentAsync(long userKey, CancellationToken ct) => Task.FromResult<AskResidentRow?>(null);
    public Task<IReadOnlyList<AskRow>> MineAsync(long userKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<AskRow>>([]);
    public Task<bool> AddAsync(NewAsk ask, CancellationToken ct) => Task.FromResult(true);
    public Task<AskJobRow?> JobAsync(Guid jobId, CancellationToken ct) => Task.FromResult<AskJobRow?>(null);
    public Task<IReadOnlyList<AskFeeRow>> MandatoryFeesAsync(Guid propertyId, DateOnly today, CancellationToken ct) => Task.FromResult<IReadOnlyList<AskFeeRow>>([]);
    public Task<IReadOnlyList<AskOpeningRow>> LateOpeningsAsync(long userKey, DateTime nowUtc, DateOnly today, CancellationToken ct) => Task.FromResult<IReadOnlyList<AskOpeningRow>>([]);
}
