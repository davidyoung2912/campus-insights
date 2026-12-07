using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Hand-calculated facilities and marketing fixtures (docs/kpi-fixtures.md section 14). As-of 2026-12-06, period 2026-09-07 to 2026-12-06. Two properties, A and B.
/// </summary>
public static class FacilitiesFixtures
{
    public static readonly Guid A = Guid.Parse("a0000000-0000-0000-0000-00000000000a");
    public static readonly Guid B = Guid.Parse("b0000000-0000-0000-0000-00000000000b");

    public static readonly FacilitiesProperty PropA = new(A, "FX-A", "Fixture A");
    public static readonly FacilitiesProperty PropB = new(B, "FX-B", "Fixture B");

    public static readonly IReadOnlyList<BacklogRow> Backlog =
    [
        new(A, "CRITICAL", 1, 4, 1, 1, 0, 0, 0, 0),
        new(A, "MEDIUM", 3, 30, 2, 1, 1, 1, 0, 1),
        new(B, "HIGH", 2, 50, 2, 0, 0, 2, 0, 0),
        new(B, "LOW", 1, 40, 1, 0, 0, 0, 1, 0),
    ];

    public static readonly IReadOnlyList<CompletionRow> Completions =
    [
        new(A, "CRITICAL", 2, 1, 3),
        new(A, "MEDIUM", 6, 5, 24),
        new(B, "HIGH", 2, 0, 10),
    ];

    public static readonly IReadOnlyList<TurnRow> Turns =
    [
        new(A, 4, 40, 3, 2000m, 2, 6, 1, 3, 1, 2),
        new(B, 6, 66, 6, 3000m, 0, 0, 0, 0, 0, 0),
    ];

    public static FacilitiesFacts Facts() => new([PropA, PropB], Backlog, Completions, Turns, new TurnPercentiles(10m, 15m));

    public static readonly IReadOnlyList<MarketingProperty> MarketingProperties = [new(A, "FX-A", "Fixture A"), new(B, "FX-B", "Fixture B")];

    public static readonly IReadOnlyList<ChannelRow> Channels =
    [
        new(A, "WEB", "Website", "DIGITAL", "USD", 1000m, 50, 80, 20, 10),
        new(A, "REF", "Referral", "COMMUNITY", "USD", 200m, 10, 12, 6, 4),
        new(B, "WEB", "Website", "DIGITAL", "USD", 500m, 30, 40, 10, 5),
        new(B, "REF", "Referral", "COMMUNITY", "USD", 0m, 5, 5, 2, 1),
    ];
}

/// <summary>Facilities fixture store: the COO (101) sees both properties, the facilities user (104) only A; everyone else nothing.</summary>
public sealed class FixtureFacilitiesStore : IFacilitiesStore
{
    public long? LastUserKey { get; private set; }

    private static bool Visible(long userKey, Guid property, OccupancyFilter f) =>
        (userKey == 101 || (userKey == 104 && property == FacilitiesFixtures.A)) && (f.PropertyId is null || f.PropertyId == property);

    public Task<FacilitiesFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        LastUserKey = userKey;
        var all = FacilitiesFixtures.Facts();
        return Task.FromResult(new FacilitiesFacts(
            all.Properties.Where(p => Visible(userKey, p.PropertyId, f)).ToList(), all.Backlog.Where(r => Visible(userKey, r.PropertyId, f)).ToList(),
            all.Completions.Where(r => Visible(userKey, r.PropertyId, f)).ToList(), all.Turns.Where(r => Visible(userKey, r.PropertyId, f)).ToList(), all.Percentiles));
    }
}

/// <summary>Marketing fixture store: the analyst (100), COO (101) and marketing user (105) see both properties; everyone else nothing.</summary>
public sealed class FixtureMarketingStore : IMarketingStore
{
    private static bool Visible(long userKey, Guid property, OccupancyFilter f) => userKey is 100 or 101 or 105 && (f.PropertyId is null || f.PropertyId == property);

    public Task<MarketingFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct) =>
        Task.FromResult(new MarketingFacts(FacilitiesFixtures.MarketingProperties.Where(p => Visible(userKey, p.PropertyId, f)).ToList(),
            FacilitiesFixtures.Channels.Where(r => Visible(userKey, r.PropertyId, f)).ToList()));
}
