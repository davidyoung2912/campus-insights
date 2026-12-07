using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Every partnership view of one scope, period and as-of date, computed once.</summary>
public sealed record PartnershipResult(DateOnly AsOf, DateOnly From, DateOnly To, IReadOnlyList<AgreementResult> Agreements, PartnershipTotals Totals, MetricStatus Status, DataFreshness Freshness,
    IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
    public int AgreementsInScope => Agreements.Count;
}

public interface IPartnershipService
{
    (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);
    Task<PartnershipResult> PartnershipsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class PartnershipService(IPartnershipStore store, IReferenceStore reference, IClock clock) : IPartnershipService
{
    private const string Dataset = "PARTNERSHIPS";

    public (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var end = to ?? asOf;
        var start = from ?? end.AddDays(-PartnershipParameters.DefaultPeriodDays);
        if (end > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (start > end) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (end.DayNumber - start.DayNumber > PartnershipParameters.MaxPeriodDays) throw ApiException.Invalid($"The date range must not be longer than {PartnershipParameters.MaxPeriodDays} days.");
        return (start, end);
    }

    public async Task<PartnershipResult> PartnershipsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        var agreements = PartnershipCalculator.Agreements(facts, asOf);
        var totals = PartnershipCalculator.Totals(agreements);
        var withData = agreements.Count(a => a.Agreement.DueInPeriod > 0);
        var warnings = new List<string>
        {
            "Obligation definitions and evidence rules are assumptions for this synthetic demonstration; the real agreement governs.",
            "An obligation counts as complete only when both the work and its evidence are complete or accepted.",
        };
        if (agreements.Count > 0 && withData < agreements.Count) warnings.Add($"{agreements.Count - withData} of {agreements.Count} agreements have no obligation due in the period, so they have no completion rate.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, agreements.Count, withData, 0));
        return new PartnershipResult(asOf, from, to, agreements, totals, status, freshness, warnings, MetricRegistry.Version);
    }
}
