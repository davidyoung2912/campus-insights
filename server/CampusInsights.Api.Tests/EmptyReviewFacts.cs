using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>No review records at all, so the tools that read them answer without a database.</summary>
public sealed class EmptyReviewFacts : IReviewFactsReader
{
    public Task<IReadOnlyList<ReviewPropertyRow>> PropertiesAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult<IReadOnlyList<ReviewPropertyRow>>([]);
    public Task<IReadOnlyList<ReviewRecordRow>> RecordsAsync(ReviewScope scope, string reviewCode, CancellationToken ct) => Task.FromResult<IReadOnlyList<ReviewRecordRow>>([]);
    public Task<ContractFacts> ContractsAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ContractFacts([], [], [], [], [], []));
    public Task<UtilityFacts> UtilitiesAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new UtilityFacts([], [], [], []));
    public Task<MarketFacts> MarketAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new MarketFacts([], [], []));
    public Task<ExperienceFacts> ExperienceAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new ExperienceFacts([], [], [], [], [], []));
    public Task<CapitalFacts> CapitalAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new CapitalFacts([], [], []));
    public Task<CloseFacts> CloseAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new CloseFacts([], [], [], []));
    public Task<PeopleFacts> PeopleAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new PeopleFacts([], [], []));
    public Task<RiskFacts> RiskAsync(ReviewScope scope, CancellationToken ct) => Task.FromResult(new RiskFacts([], [], [], [], []));
}
