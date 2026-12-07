using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Every capital project view of one scope and as-of date, computed once.</summary>
public sealed record DevelopmentResult(DateOnly AsOf, IReadOnlyList<ProjectResult> Projects, DevelopmentTotals Totals, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings,
    string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
    public int ProjectsInScope => Projects.Count;
}

public interface IDevelopmentService
{
    Task<DevelopmentResult> DevelopmentAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the restricted-scope store, computes with <see cref="DevelopmentCalculator"/>, and qualifies the result with <see cref="MetricStatusResolver"/>.</summary>
public sealed class DevelopmentService(IDevelopmentStore store, IReferenceStore reference, IClock clock) : IDevelopmentService
{
    private const string Dataset = "DEVELOPMENT";

    public async Task<DevelopmentResult> DevelopmentAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        var projects = DevelopmentCalculator.Projects(facts, asOf);
        var totals = DevelopmentCalculator.Totals(projects);
        var withData = projects.Count(p => p.Project.ApprovedBudget > 0 || p.Project.SpentCost + p.Project.CommittedCost > 0);
        var warnings = new List<string>
        {
            "Forecast at completion is the spent cost plus approved commitments. There is no estimate to complete in the data, so the final cost can be higher.",
        };
        if (totals.PendingChange > 0) warnings.Add($"Pending change requests of {totals.PendingChange:N0} {totals.CurrencyCode} are not counted: they are not approved.");
        if (projects.Select(p => p.Project.CurrencyCode).Distinct(StringComparer.Ordinal).Count() > 1) warnings.Add("The projects are in more than one currency, so amounts are not added together.");
        if (withData < projects.Count) warnings.Add($"{projects.Count - withData} of {projects.Count} projects have no budget or cost lines yet.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, projects.Count, withData, 0));
        return new DevelopmentResult(asOf, projects, totals, status, freshness, warnings, MetricRegistry.Version);
    }
}
