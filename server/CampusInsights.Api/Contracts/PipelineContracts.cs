using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Occupancy readiness and lead performance (Phase 12.5 part B). Every id is a public GUID; there are no prospect, application, lease or unit ids. A figure that cannot be worked out has a null
// value and a reason, never 0. PERCENT is a ratio as a decimal; LEA-019 is in hours.

public sealed record ReadinessPropertyData(PropertyRef Property, bool HasData, int ExpiringLeases, MetricResult ExpectedVacancy, MetricResult ReadinessRate, MetricResult Utilization);

public sealed record OccupancyReadinessData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, int VacancyHorizonDays, string VacancyBasis, string UtilizationBasis,
    IReadOnlyList<MetricResult> Metrics, int ExpiringLeases, int DueTurns, int ReadyTurns, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<ReadinessPropertyData> Properties);

public sealed record LeadPropertyData(PropertyRef Property, bool HasData, int OpenApplications, int AgingApplications, MetricResult ApplicationAge, MetricResult ResponseTime, MetricResult LeadToLease);

public sealed record LeadPerformanceData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, int AgingDays, int WindowDays, string Basis, IReadOnlyList<MetricResult> Metrics,
    int OpenApplications, int AgingApplications, int ResponsesInPeriod, decimal? MedianResponseMinutes, decimal? P90ResponseMinutes, int MatureProspects, int ImmatureProspects,
    int PropertiesInScope, int PropertiesWithData, IReadOnlyList<LeadPropertyData> Properties);

/// <summary>Maps readiness and lead results to contract shapes. It copies calculator results and adds no number of its own.</summary>
public static class PipelineMapper
{
    public static PropertyRef Ref(ScopedProperty p) => new(p.PropertyId, p.PropertyCode, p.PropertyName);

    public static ReadinessPropertyData Map(ReadinessPropertyResult p) =>
        new(Ref(p.Property), p.HasData, p.ExpiringLeases, MetricMapper.Map(p.ExpectedVacancy), MetricMapper.Map(p.ReadinessRate), MetricMapper.Map(p.Utilization));

    public static LeadPropertyData Map(LeadPropertyResult p) =>
        new(Ref(p.Property), p.HasData, p.OpenApplications, p.AgingApplications, MetricMapper.Map(p.ApplicationAge), MetricMapper.Map(p.ResponseTime), MetricMapper.Map(p.LeadToLease));

    public static IReadOnlyList<MetricResult> Map(ReadinessMetricSet m) => MetricMapper.Map(m.ExpectedVacancy, m.ReadinessRate, m.DaysToReady, m.Utilization);

    public static IReadOnlyList<MetricResult> Map(LeadMetricSet m) => MetricMapper.Map(m.ApplicationAge, m.ResponseTime, m.LeadToLease);
}
