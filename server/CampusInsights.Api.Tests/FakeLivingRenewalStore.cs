using CampusInsights.Api.Data;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Tests;

/// <summary>One offer and household for the demonstration resident: offered five days before today, early for 14 days, open for 45. Another user key is "not a resident".</summary>
public sealed class FakeLivingRenewalStore : ILivingRenewalStore
{
    public long ResidentKey { get; set; }
    public int DaysSinceOffer { get; set; }
    public bool HasOffer { get; set; }
    public (string Answer, decimal? Rent, string? Reason)? Decision { get; set; }

    public FakeLivingRenewalStore() => Reset();

    public void Reset()
    {
        DaysSinceOffer = 5;
        HasOffer = true;
        Decision = null;
    }

    private bool Is(long k) => k == ResidentKey;

    public Task<RenewalRead> ReadAsync(long userKey, DateOnly today, CancellationToken ct)
    {
        if (!Is(userKey)) return Task.FromResult(new RenewalRead(false, null));
        var offered = today.AddDays(-DaysSinceOffer);
        var row = !HasOffer ? null : new RenewalOfferRow(offered, today.AddDays(90), 800m, 816m, 836m, 824m, 912m, 14, 45, 12,
            Decision?.Answer, Decision?.Rent, Decision?.Reason, Decision is null ? null : today);
        return Task.FromResult(new RenewalRead(true, row));
    }

    public Task<bool> SaveAsync(long userKey, DateOnly today, string answer, decimal? monthlyRent, string? reason, string wordingVersion, CancellationToken ct)
    {
        if (!Is(userKey) || !HasOffer) return Task.FromResult(false);
        Decision = (answer, monthlyRent, reason);
        return Task.FromResult(true);
    }

    public Task<IReadOnlyList<RenewalMemberRow>?> GroupAsync(long userKey, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<RenewalMemberRow>?>(!Is(userKey) ? null :
        [
            new(1, "Priya", false, true, Decision is not null),
            new(2, "Ari", true, false, true),
            new(3, "Hidden", false, false, false),
        ]);

    public Task<RenewalIntentions> IntentionsAsync(long userKey, DateTime now, OccupancyFilter filter, CancellationToken ct) =>
        Task.FromResult(new RenewalIntentions(1, [new("LEAVE", "PRICE", 2), new("STAY", null, 3)]));
}
