using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

public sealed record MarketingResult(DateOnly AsOf, DateOnly From, DateOnly To, string CurrencyCode, MarketingMetricSet Metrics, IReadOnlyList<ChannelResult> Channels, int PropertiesInScope,
    int PropertiesWithData, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
    public IReadOnlyList<CampaignRun> Campaigns { get; init; } = [];
}

public interface IMarketingService
{
    (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);

    Task<MarketingResult> ChannelsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class MarketingService(IMarketingStore store, IReferenceStore reference, IClock clock) : IMarketingService
{
    private const string Dataset = "MARKETING";

    public (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var end = to ?? asOf;
        var start = from ?? end.AddDays(-MarketingParameters.DefaultPeriodDays);
        if (end > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (start > end) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (end.DayNumber - start.DayNumber > MarketingParameters.MaxPeriodDays) throw ApiException.Invalid($"The date range must not be longer than {MarketingParameters.MaxPeriodDays} days.");
        return (start, end);
    }

    public async Task<MarketingResult> ChannelsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        // One currency per answer; amounts in another are left out and said so, never converted.
        var currency = facts.Rows.Where(r => r.Spend != 0m).GroupBy(r => r.CurrencyCode).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "USD";
        var rows = facts.Rows.Where(r => r.CurrencyCode == currency).ToList();
        var warnings = new List<string> { MarketingParameters.AttributionBasis };
        if (rows.Count < facts.Rows.Count) warnings.Add($"{facts.Rows.Count - rows.Count} channel rows in a currency other than {currency} are not included; nothing is converted.");
        var withData = rows.Where(r => r.Spend != 0m || r.Prospects > 0).Select(r => r.PropertyId).Distinct().Count();
        var inScope = facts.Properties.Count;
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no marketing spend or prospects in this period and are not in the figures.");
        var metrics = MarketingCalculator.Metrics(rows);
        if (metrics.Spend.HasValue && metrics.Leases == 0) warnings.Add("No executed leases are attributed to this period's applications yet, so cost per executed lease has no value.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        return new MarketingResult(asOf, from, to, currency, metrics, MarketingCalculator.Channels(rows), inScope, withData, status, freshness, warnings, MetricRegistry.Version) { Campaigns = facts.Campaigns };
    }
}
