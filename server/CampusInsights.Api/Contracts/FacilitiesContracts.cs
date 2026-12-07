using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Facilities and marketing analytics (Phase 10). Every id is a public GUID; there are no work-order, turn or vendor ids and no resident names (work orders are counted, not listed).
// A figure that cannot be worked out has a null value and a reason, never 0. PERCENT is a ratio as a decimal; DAYS and counts are plain numbers.

public sealed record AgeBucketsData(int Days0To7, int Days8To14, int Days15To30, int Days31Plus);

public sealed record PriorityData(string PriorityCode, string Label, int TargetDays, int Open, int Overdue, MetricResult BacklogAge, int CompletedInPeriod, MetricResult SlaCompliance);

public sealed record FacilitiesPropertyData(PropertyRef Property, bool HasData, int OpenWorkOrders, int OverdueOpenWorkOrders, MetricResult BacklogAge, MetricResult SlaCompliance,
    MetricResult ReadyByDateRate, int OverdueOpenTurns, int DueSoonTurns);

public sealed record WorkOrdersData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, IReadOnlyList<MetricResult> Metrics, AgeBucketsData Ages, int OnHold, int OverdueOpen,
    string SlaBasis, IReadOnlyList<PriorityData> Priorities, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<FacilitiesPropertyData> Properties);

public sealed record TurnsData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, IReadOnlyList<MetricResult> Metrics, decimal? MedianCycleDays, decimal? P90CycleDays,
    int OpenTurns, int OverdueOpenTurns, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<FacilitiesPropertyData> Properties);

public sealed record ExposurePropertyData(PropertyRef Property, int OverdueOpenTurns, int DueSoonTurns);

public sealed record ExposureData(DateOnly AsOfDate, int HorizonDays, MetricResult Exposure, int OpenTurns, int OpenTurnBeds, int OverdueTurns, int OverdueBeds, int DueSoonTurns, int DueSoonBeds,
    int PropertiesInScope, int PropertiesWithData, IReadOnlyList<ExposurePropertyData> Properties);

public sealed record ChannelData(string LeadSourceCode, string LeadSourceName, string ChannelGroupCode, IReadOnlyList<MetricResult> Metrics, int Prospects, int InquiryEvents, int Applications,
    int ExecutedLeases);

public sealed record MarketingChannelsData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, string AttributionBasis, IReadOnlyList<MetricResult> Metrics,
    int Prospects, int InquiryEvents, int Applications, int ExecutedLeases, IReadOnlyList<ChannelData> Channels, int PropertiesInScope, int PropertiesWithData);

/// <summary>Maps facilities and marketing results to contract shapes. It copies calculator results and adds no number of its own.</summary>
public static class FacilitiesMapper
{
    public const string SlaBasis = "Target days to complete by priority (starting values): critical 1, high 3, medium 7, low 14. The rate covers work completed in the period; open work past its target is counted separately.";

    public static PropertyRef Ref(FacilitiesProperty p) => new(p.PropertyId, p.PropertyCode, p.PropertyName);

    public static FacilitiesPropertyData Map(FacilitiesPropertyResult p) =>
        new(Ref(p.Property), p.HasData, p.Open, p.Overdue, MetricMapper.Map(p.BacklogAge), MetricMapper.Map(p.SlaCompliance), MetricMapper.Map(p.ReadyByDateRate), p.OverdueOpenTurns, p.DueSoonTurns);

    public static PriorityData Map(PriorityResult p) =>
        new(p.PriorityCode, FacilitiesParameters.Label(p.PriorityCode), p.TargetDays, p.Open, p.Overdue, MetricMapper.Map(p.BacklogAge), p.Completed, MetricMapper.Map(p.SlaCompliance));

    public static AgeBucketsData Map(AgeBuckets a) => new(a.Age0To7, a.Age8To14, a.Age15To30, a.Age31Plus);

    public static ChannelData Map(ChannelResult c) =>
        new(c.LeadSourceCode, c.LeadSourceName, c.ChannelGroupCode, MarketingMap(c.Metrics), c.Metrics.Prospects, c.Metrics.InquiryEvents, c.Metrics.Applications, c.Metrics.Leases);

    public static IReadOnlyList<MetricResult> MarketingMap(MarketingMetricSet m) =>
        MetricMapper.Map(m.Spend, m.CostPerLead, m.CostPerApplication, m.CostPerExecutedLease, m.LeadToLease);
}
