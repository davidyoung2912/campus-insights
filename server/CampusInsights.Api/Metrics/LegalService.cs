using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Every legal register view of one scope and as-of date, computed once.</summary>
public sealed record LegalResult(DateOnly AsOf, IReadOnlyList<LegalVehicleResult> Vehicles, LegalTotals Totals, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings,
    string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface ILegalService
{
    Task<LegalResult> LegalAsync(long userKey, DateOnly asOf, CancellationToken ct);
}

public sealed class LegalService(ILegalStore store, IReferenceStore reference, IClock clock) : ILegalService
{
    private const string Dataset = "LEGAL";

    public async Task<LegalResult> LegalAsync(long userKey, DateOnly asOf, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        var vehicles = LegalCalculator.Vehicles(facts, asOf);
        var totals = LegalCalculator.Totals(vehicles);
        var withData = vehicles.Count(v => v.Vehicle.DueToDate > 0);
        var warnings = new List<string>
        {
            "The register holds obligation dates, owners and statuses only. It does not hold or interpret any document, and it is not legal advice.",
            "An obligation counts as complete only when both the work and its evidence are complete or accepted.",
        };
        if (vehicles.Count > 0 && withData < vehicles.Count) warnings.Add($"{vehicles.Count - withData} of {vehicles.Count} vehicles have no obligation due yet, so they have no completion rate.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, vehicles.Count, withData, 0));
        return new LegalResult(asOf, vehicles, totals, status, freshness, warnings, MetricRegistry.Version);
    }
}
