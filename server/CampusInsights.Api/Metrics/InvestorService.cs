using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Every ownership vehicle view of one scope and as-of date, computed once.</summary>
public sealed record InvestorResult(DateOnly AsOf, IReadOnlyList<VehicleResult> Vehicles, InvestorTotals Totals, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings,
    string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IInvestorService
{
    Task<InvestorResult> InvestorAsync(long userKey, DateOnly asOf, CancellationToken ct);
}

public sealed class InvestorService(IInvestorStore store, IReferenceStore reference, IClock clock) : IInvestorService
{
    private const string Dataset = "OWNERSHIP";

    public async Task<InvestorResult> InvestorAsync(long userKey, DateOnly asOf, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        var vehicles = InvestorCalculator.Vehicles(facts);
        var totals = InvestorCalculator.Totals(vehicles);
        var withData = totals.VehiclesWithPosition;
        var warnings = new List<string>
        {
            "Commitments, contributions and distributions are synthetic. Distributions to paid-in capital is a realised measure only and says nothing of the value still held.",
        };
        if (totals.MixedCurrency) warnings.Add("The vehicles are in more than one currency, so no portfolio total is shown.");
        if (vehicles.Count > 0 && withData < vehicles.Count) warnings.Add($"{vehicles.Count - withData} of {vehicles.Count} vehicles have no commitment snapshot on or before the as-of date, so they have no value and are left out of the total.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, vehicles.Count, withData, 0));
        return new InvestorResult(asOf, vehicles, totals, status, freshness, warnings, MetricRegistry.Version);
    }
}
