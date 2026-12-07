using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Renewal and rent analytics (Phase 12.5). Every id is a public GUID; there are no lease, resident or offer ids. A figure that cannot be worked out has a null value and a reason,
// never 0. PERCENT is a ratio as a decimal; counts are beds.

public sealed record RenewalPropertyData(PropertyRef Property, bool HasCohort, bool CohortMature, int EligibleBeds, int ExecutedBeds, int PendingBeds, int DeclinedBeds, MetricResult ConversionRate,
    MetricResult OfferRate);

public sealed record RenewalSummaryData(DateOnly AsOfDate, string CohortBasis, int MaturityDays, IReadOnlyList<MetricResult> Metrics, int PendingBeds, int DeclinedBeds, bool AllCohortsMature,
    int PropertiesInScope, int PropertiesWithData, IReadOnlyList<RenewalPropertyData> Properties);

public sealed record RentPropertyData(PropertyRef Property, bool HasData, int InForceBeds, MetricResult AverageRent, MetricResult EffectiveRent, MetricResult ConcessionRate, decimal ScheduledRent,
    decimal Concessions);

public sealed record RentRealizationData(DateOnly AsOfDate, DateOnly PeriodStart, DateOnly PeriodEnd, string CurrencyCode, string RentBasis, IReadOnlyList<MetricResult> Metrics, int InForceLeases,
    int InForceBeds, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<RentPropertyData> Properties);

/// <summary>Maps renewal and rent results to contract shapes. It copies calculator results and adds no number of its own.</summary>
public static class RenewalMapper
{
    public static PropertyRef Ref(RenewalProperty p) => new(p.PropertyId, p.PropertyCode, p.PropertyName);

    public static RenewalPropertyData Map(RenewalPropertyResult p) =>
        new(Ref(p.Property), p.HasCohort, p.IsMature, p.Eligible, p.Executed, p.Pending, p.Declined, MetricMapper.Map(p.ConversionRate), MetricMapper.Map(p.OfferRate));

    public static RentPropertyData Map(RentPropertyResult p) =>
        new(Ref(p.Property), p.HasData, p.InForceBeds, MetricMapper.Map(p.AverageRent), MetricMapper.Map(p.EffectiveRent), MetricMapper.Map(p.ConcessionRate), p.ScheduledRent, p.Concessions);

    public static IReadOnlyList<MetricResult> Map(RenewalMetricSet m) => MetricMapper.Map(m.Eligible, m.Offers, m.Accepted, m.Executed, m.ConversionRate, m.OfferRate, m.Maturity);

    public static IReadOnlyList<MetricResult> Map(RentMetricSet m) =>
        MetricMapper.Map(m.AverageRent, m.EffectiveRent, m.ConcessionRate, m.ScheduledRent, m.Concessions, m.EffectiveContractualRent);
}
