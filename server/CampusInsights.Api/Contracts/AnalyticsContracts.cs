using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Contracts;

// Leasing and occupancy analytics (Phase 3b). Every id is a public GUID. A metric that cannot be computed has a null value and an UnavailableReason; it is never 0.
// Unit PERCENT is a ratio as a decimal (0.925 is 92.5%); PERCENT_POINTS is already in points (4.0 is +4.0 pp); counts are plain numbers.

public sealed record MetricResult(string Code, string Name, string Unit, decimal? Value, decimal? Numerator, decimal? Denominator, string? UnavailableReason);

public sealed record PropertyRef(Guid PropertyId, string PropertyCode, string PropertyName);

public sealed record PaceComparisonData(MetricResult CurrentPace, MetricResult PriorYearPace, MetricResult Delta, int MatchedProperties);

public sealed record LeasingPropertySummary(PropertyRef Property, DateOnly? PaceSnapshotDate, int? DaysBeforeTermStart, IReadOnlyList<MetricResult> Metrics, PaceComparisonData PriorYear);

public sealed record LeasingSummaryData(DateOnly AsOfDate, Guid AcademicYearId, string AcademicYearCode, string TermTypeCode, string PaceBasis, IReadOnlyList<MetricResult> Metrics,
    PaceComparisonData PriorYear, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<LeasingPropertySummary> Properties);

public sealed record PacePointData(int DaysBeforeTermStart, int PropertiesWithData, MetricResult CurrentPace, PaceComparisonData PriorYear);

public sealed record LeasingPaceData(DateOnly AsOfDate, Guid AcademicYearId, string AcademicYearCode, string TermTypeCode, string PaceBasis, int PropertiesInScope,
    int PropertiesWithData, IReadOnlyList<PacePointData> Points);

public sealed record FunnelPropertyData(PropertyRef Property, IReadOnlyList<MetricResult> Metrics);

public sealed record LeasingFunnelData(DateOnly AsOfDate, DateOnly CohortStartDate, DateOnly CohortEndDate, int LeadToApplicationWindowDays, int ApplicationToLeaseWindowDays,
    IReadOnlyList<MetricResult> Metrics, long EligibleProspects, long EligibleApplications, IReadOnlyList<FunnelPropertyData> Properties);

public sealed record StageAgingStage(string StageCode, string StageName, int StageSequence, int CompletedTransitions, MetricResult AverageDays, decimal? MedianDays, decimal? P90Days);

public sealed record StageAgingData(DateOnly AsOfDate, DateOnly CohortStartDate, DateOnly CohortEndDate, IReadOnlyList<StageAgingStage> Stages);

public sealed record CancellationPropertyData(PropertyRef Property, MetricResult CancellationRate, int MatureExecutedAgreements, int MatureCancelledAgreements, int ImmatureExecutedAgreements);

public sealed record CancellationData(DateOnly AsOfDate, Guid AcademicYearId, string AcademicYearCode, string TermTypeCode, int WindowDays, MetricResult CancellationRate,
    long MatureExecutedAgreements, long MatureCancelledAgreements, long ImmatureExecutedAgreements, long MatureExecutedBeds, long MatureCancelledBeds,
    IReadOnlyList<CancellationPropertyData> Properties);

public sealed record OccupancyPropertyData(PropertyRef Property, DateOnly? SnapshotDate, IReadOnlyList<MetricResult> Metrics);

public sealed record OccupancySummaryData(DateOnly AsOfDate, IReadOnlyList<MetricResult> Metrics, MetricResult? Preleasing, Guid? PreleasingAcademicYearId, string? PreleasingTermTypeCode,
    int PropertiesInScope, int PropertiesWithData, IReadOnlyList<OccupancyPropertyData> Properties);

public sealed record OccupancyTrendPointData(DateOnly SnapshotDate, int PropertiesWithData, IReadOnlyList<MetricResult> Metrics);

public sealed record OccupancyTrendData(DateOnly FromDate, DateOnly ToDate, string Grain, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<OccupancyTrendPointData> Series);

/// <summary>One building and floor plan of a property: counts of beds only. See <c>basis</c> for how leased beds are counted.</summary>
public sealed record InventoryMixRowData(string BuildingCode, string BuildingName, string FloorPlanCode, string FloorPlanName, int BedroomCount, int Beds, int RentableBeds, int LeasedBeds);

public sealed record InventoryRegionRowData(string RegionName, string FloorPlanName, int Beds);

public sealed record InventoryRegionData(DateOnly AsOfDate, string Basis, IReadOnlyList<InventoryRegionRowData> Rows);

public sealed record InventoryMixData(DateOnly AsOfDate, PropertyRef Property, string Basis, IReadOnlyList<InventoryMixRowData> Rows);

public sealed record AvailabilityRow(PropertyRef Property, DateOnly? SnapshotDate, MetricResult RentableBeds, MetricResult LeasedOccupancy, MetricResult AvailableBeds, MetricResult OfflineBeds);

public sealed record AvailabilityData(DateOnly AsOfDate, MetricResult TotalAvailableBeds, int PropertiesInScope, int PropertiesWithData, IReadOnlyList<AvailabilityRow> Items);

/// <summary>Maps calculator results to the contract. The one place a <see cref="MetricValue"/> becomes a <see cref="MetricResult"/>.</summary>
public static class MetricMapper
{
    public static MetricResult Map(MetricValue v)
    {
        var def = MetricRegistry.Get(v.MetricCode);
        return new MetricResult(v.MetricCode, def.Name, def.UnitCode, v.Value, v.Numerator, v.Denominator, v.Reason?.ToString());
    }

    public static IReadOnlyList<MetricResult> Map(params MetricValue[] values) => values.Select(v => Map(v)).ToList();

    public static PaceComparisonData Map(PaceComparison c) => new(Map(c.CurrentPace), Map(c.PriorYearPace), Map(c.Delta), c.MatchedProperties);

    public static IReadOnlyList<MetricResult> Map(LeasingMetricSet m) =>
        Map(m.ExecutedLeaseAgreements, m.GrossLeasedBeds, m.CancelledLeasedBeds, m.NetLeasedBeds, m.LeasingPace, m.TargetAttainment, m.PriorYear.Delta);

    public static IReadOnlyList<MetricResult> Map(OccupancyMetricSet m) =>
        Map(m.TotalPhysicalInventory, m.RentableBeds, m.OfflineBeds, m.LeasedOccupancy, m.PhysicalOccupancy, m.AvailableBeds);

    public static IReadOnlyList<MetricResult> Map(FunnelMetricSet m) => m.ToursCompleted is { } tours
        ? Map(m.UniqueProspects, m.InquiryEvents, tours, m.LeadToApplication, m.ApplicationToLease)
        : Map(m.UniqueProspects, m.InquiryEvents, m.LeadToApplication, m.ApplicationToLease);
}
