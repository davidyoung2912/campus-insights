using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Every facilities view of one scope, period and as-of date, computed once. The endpoints and the dashboard pick what they show; none of them calculates.</summary>
public sealed record FacilitiesResult(DateOnly AsOf, DateOnly From, DateOnly To, FacilitiesMetricSet Metrics, AgeBuckets Ages, int OnHold, int OverdueOpen, IReadOnlyList<PriorityResult> Priorities,
    TurnExposure Exposure, TurnPercentiles Percentiles, IReadOnlyList<FacilitiesPropertyResult> Properties, int PropertiesInScope, int PropertiesWithData, MetricStatus Status,
    DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion, WorkShapes? Shapes = null)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IFacilitiesService
{
    /// <summary>The period for a request: the dates given, else the default number of days ending on the as-of date. It cannot reach past the as-of date.</summary>
    (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);

    Task<FacilitiesResult> FacilitiesAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the scoped store, computes with <see cref="FacilitiesCalculator"/>, and qualifies the result with <see cref="MetricStatusResolver"/>.</summary>
public sealed class FacilitiesService(IFacilitiesStore store, IReferenceStore reference, IClock clock) : IFacilitiesService
{
    private const string Dataset = "FACILITIES";

    public (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var end = to ?? asOf;
        var start = from ?? end.AddDays(-FacilitiesParameters.DefaultPeriodDays);
        if (end > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (start > end) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (end.DayNumber - start.DayNumber > FacilitiesParameters.MaxPeriodDays) throw ApiException.Invalid($"The date range must not be longer than {FacilitiesParameters.MaxPeriodDays} days.");
        return (start, end);
    }

    public async Task<FacilitiesResult> FacilitiesAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.FactsAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);
        var properties = facts.Properties.Select(p => FacilitiesCalculator.PropertyResult(p, facts.Backlog, facts.Completions, facts.Turns)).ToList();
        var withData = properties.Count(p => p.HasData);
        var inScope = facts.Properties.Count;
        var warnings = new List<string>();
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no work orders or unit turns in this view and are not in the figures.");

        var exposure = FacilitiesCalculator.Exposure(facts.Turns);
        var metrics = FacilitiesCalculator.Metrics(facts.Backlog, facts.Completions, facts.Turns);
        var overdueOpen = facts.Backlog.Sum(r => r.OverdueCount);
        if (overdueOpen > 0) warnings.Add($"{overdueOpen} open work orders are already past their target days; they stay in the backlog and are not in the SLA rate, which covers completed work only.");
        if (exposure.OverdueTurns > 0) warnings.Add($"{exposure.OverdueTurns} unit turns are still open past their required-ready date.");
        warnings.Add("Work-order status is the latest recorded one: a completion after the as-of date is treated as still open on it, but a later cancellation is not undone.");

        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        return new FacilitiesResult(asOf, from, to, metrics, FacilitiesCalculator.Ages(facts.Backlog), facts.Backlog.Sum(r => r.OnHoldCount), overdueOpen,
            FacilitiesCalculator.Priorities(facts.Backlog, facts.Completions), exposure, facts.Percentiles, properties, inScope, withData, status, freshness, warnings, MetricRegistry.Version, facts.Shapes);
    }
}
