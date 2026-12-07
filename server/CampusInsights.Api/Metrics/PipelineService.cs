using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

public sealed record ReadinessResult(DateOnly AsOf, DateOnly From, DateOnly To, ReadinessMetricSet Metrics, int ExpiringLeases, int DueTurns, int ReadyTurns, IReadOnlyList<ReadinessPropertyResult> Properties,
    int PropertiesInScope, int PropertiesWithData, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public sealed record LeadResult(DateOnly AsOf, DateOnly From, DateOnly To, LeadMetricSet Metrics, int OpenApplications, int AgingApplications, int Responses, ResponsePercentiles Percentiles,
    int MatureProspects, int ImmatureProspects, IReadOnlyList<LeadPropertyResult> Properties, int PropertiesInScope, int PropertiesWithData, MetricStatus Status,
    DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IPipelineService
{
    (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to);

    Task<ReadinessResult> ReadinessAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);

    Task<LeadResult> LeadsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the scoped store, computes with <see cref="PipelineCalculator"/>, and qualifies the result with <see cref="MetricStatusResolver"/>.</summary>
public sealed class PipelineService(IPipelineStore store, IReferenceStore reference, IClock clock) : IPipelineService
{
    public (DateOnly From, DateOnly To) ResolvePeriod(DateOnly asOf, DateOnly? from, DateOnly? to)
    {
        var end = to ?? asOf;
        var start = from ?? end.AddDays(-PipelineParameters.DefaultPeriodDays);
        if (end > asOf) throw ApiException.Invalid("toDate must not be after asOfDate.");
        if (start > end) throw ApiException.Invalid("fromDate must not be after toDate.");
        if (end.DayNumber - start.DayNumber > PipelineParameters.MaxPeriodDays) throw ApiException.Invalid($"The date range must not be longer than {PipelineParameters.MaxPeriodDays} days.");
        return (start, end);
    }

    public async Task<ReadinessResult> ReadinessAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.ReadinessAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync("INVENTORY", ct);
        var properties = facts.Properties.Select(p => PipelineCalculator.ReadinessProperty(p, facts.Vacancy, facts.Readiness, facts.Utilization)).ToList();
        var withData = properties.Count(p => p.HasData);
        var inScope = facts.Properties.Count;
        var warnings = new List<string> { PipelineParameters.VacancyBasis, PipelineParameters.UtilizationBasis };
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no leases ending soon, due turns or snapshots in this view and are not in the figures.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        return new ReadinessResult(asOf, from, to, PipelineCalculator.Readiness(facts.Vacancy, facts.Readiness, facts.Utilization), facts.Vacancy.Sum(x => x.ExpiringLeases), facts.Readiness.Sum(x => x.DueTurns),
            facts.Readiness.Sum(x => x.ReadyTurns), properties, inScope, withData, status, freshness, warnings, MetricRegistry.Version);
    }

    public async Task<LeadResult> LeadsAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var facts = await store.LeadsAsync(userKey, clock.UtcNow, asOf, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync("LEASING", ct);
        var properties = facts.Properties.Select(p => PipelineCalculator.LeadProperty(p, facts.Applications, facts.Responses, facts.ToLease)).ToList();
        var withData = properties.Count(p => p.HasData);
        var inScope = facts.Properties.Count;
        var mature = facts.ToLease.Sum(x => x.MatureProspects);
        var immature = facts.ToLease.Sum(x => x.ImmatureProspects);
        var warnings = new List<string> { PipelineParameters.LeadBasis };
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no open applications, inquiry responses or prospects in this view and are not in the figures.");
        var aging = facts.Applications.Sum(x => x.OverAgingCount);
        if (aging > 0) warnings.Add($"{aging} open applications have had no stage movement for more than {PipelineParameters.ApplicationAgingDays} days (untuned).");
        if (immature > 0) warnings.Add($"{immature} prospects are still inside the {PipelineParameters.LeadWindowDays}-day window; they join lead-to-lease when it ends and are not counted as lost.");
        if (mature == 0) warnings.Add("No prospect's window ended in this period, so lead-to-lease has no value.");
        var certification = MetricRegistry.SyntheticCertified;
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(certification, freshness.Status, inScope, withData, 0));
        return new LeadResult(asOf, from, to, PipelineCalculator.Leads(facts.Applications, facts.Responses, facts.ToLease), facts.Applications.Sum(x => x.OpenApplications), aging, facts.Responses.Sum(x => x.Responses),
            facts.Percentiles, mature, immature, properties, inScope, withData, status, freshness, warnings, MetricRegistry.Version);
    }
}
