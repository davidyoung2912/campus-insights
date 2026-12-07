using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

public sealed record RenewalResult(DateOnly AsOf, RenewalMetricSet Metrics, int Pending, int Declined, IReadOnlyList<RenewalPropertyResult> Properties, int PropertiesInScope, int PropertiesWithData,
    bool AllMature, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public sealed record RentResult(DateOnly AsOf, DateOnly From, DateOnly To, string CurrencyCode, RentMetricSet Metrics, int InForceLeases, int InForceBeds, IReadOnlyList<RentPropertyResult> Properties,
    int PropertiesInScope, int PropertiesWithData, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IRenewalService
{
    (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);

    Task<RenewalResult> RenewalsAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);

    Task<RentResult> RentAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the scoped store, computes with <see cref="RenewalCalculator"/>, and qualifies the result with <see cref="MetricStatusResolver"/>.</summary>
public sealed class RenewalService(IRenewalStore store, IReferenceStore reference, IClock clock) : IRenewalService
{
    private const string Dataset = "LEASING";

    public (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var end = to ?? asOf;
        var start = from ?? end.AddDays(-RenewalParameters.DefaultPeriodDays);
        if (end > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (start > end) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (end.DayNumber - start.DayNumber > RenewalParameters.MaxPeriodDays) throw ApiException.Invalid($"The date range must not be longer than {RenewalParameters.MaxPeriodDays} days.");
        return (start, end);
    }

    public async Task<RenewalResult> RenewalsAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.RenewalsAsync(userKey, clock.UtcNow, asOf, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        var properties = facts.Properties.Select(p => RenewalCalculator.Property(p, facts.Cohorts)).ToList();
        var withData = properties.Count(p => p.HasCohort);
        var inScope = facts.Properties.Count;
        var cohorts = facts.Cohorts.Where(r => r.HasCohort).ToList();
        var allMature = cohorts.Count > 0 && cohorts.All(r => r.IsMature);
        var warnings = new List<string> { RenewalParameters.CohortBasis };
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no renewal cohort on or before this date and are not in the figures.");
        if (cohorts.Count > 0 && !allMature) warnings.Add($"{cohorts.Count(r => !r.IsMature)} of {cohorts.Count} cohorts are still inside their maturity window, so the conversion rate is provisional: pending beds are not declined.");
        // A cohort still inside its window makes the answer PROVISIONAL; the registry certification is otherwise unchanged.
        var certification = cohorts.Count > 0 && !allMature ? "PROVISIONAL" : MetricRegistry.SyntheticCertified;
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(certification, freshness.Status, inScope, withData, 0));
        return new RenewalResult(asOf, RenewalCalculator.Metrics(facts.Cohorts), cohorts.Sum(r => r.PendingBeds), cohorts.Sum(r => r.DeclinedBeds), properties, inScope, withData, allMature, status, freshness, warnings,
            MetricRegistry.Version);
    }

    public async Task<RentResult> RentAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.RentAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        // One currency per answer; rent in another is left out and said so, never converted.
        var currency = facts.Rows.Where(RenewalCalculator.HasRentData).GroupBy(r => r.CurrencyCode).OrderByDescending(g => g.Count()).Select(g => g.Key).FirstOrDefault() ?? "USD";
        var rows = facts.Rows.Where(r => r.CurrencyCode == currency).ToList();
        var warnings = new List<string> { RenewalParameters.RentBasis };
        if (rows.Count < facts.Rows.Count) warnings.Add($"{facts.Rows.Count - rows.Count} properties report in a currency other than {currency} and are not included; nothing is converted.");
        var withData = rows.Count(RenewalCalculator.HasRentData);
        var inScope = facts.Properties.Count;
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no leases in force or scheduled charges in this view and are not in the figures.");
        var properties = facts.Properties.Select(p => RenewalCalculator.RentProperty(p, rows)).ToList();
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        return new RentResult(asOf, from, to, currency, RenewalCalculator.Rent(rows), rows.Sum(r => r.InForceLeases), rows.Sum(r => r.InForceBeds), properties, inScope, withData, status, freshness, warnings,
            MetricRegistry.Version);
    }
}
