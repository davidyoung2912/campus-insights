namespace CampusInsights.Api.Metrics;

/// <summary>One metric's governed definition (docs/02 section 1.3). The same rows are seeded into <c>ops.MetricDefinition</c>; a test fails if the two drift.</summary>
public sealed record MetricDefinitionEntry(
    string Code, string Name, string DomainCode, string Definition, string Formula, string UnitCode, string AggregationRule,
    string OwnerRoleCode, string CertificationStatusCode, string Version,
    string DateBasis, string ZeroDenominatorBehavior);

/// <summary>
/// The metric registry in code. A metric is certified here only when its hand-calculated fixture in docs/kpi-fixtures.md passes. 3a registers OCC-001..007;
/// 3b adds the leasing metrics LEA-001, 002, 004..013 and 015 (LEA-003 tours completed is not modelled: the seed records bookings only). Where a definition is a ratio the aggregation rule is RATIO_OF_SUMS: sums of numerators over sums of denominators,
/// never an average of property percentages.
/// </summary>
public static class MetricRegistry
{
    public const string OccupancyDomain = "OCCUPANCY";
    public const string LeasingDomain = "LEASING";
    public const string SyntheticCertified = "SYNTHETIC_CERTIFIED";
    public const string Illustrative = "ILLUSTRATIVE";
    public const string Version = "1.0";

    public const string TotalPhysicalInventory = "OCC-001";
    public const string RentableBeds = "OCC-002";
    public const string OfflineBeds = "OCC-003";
    public const string LeasedOccupancy = "OCC-004";
    public const string PhysicalOccupancy = "OCC-005";
    public const string PreleasingPercentage = "OCC-006";
    public const string AvailableBeds = "OCC-007";

    public const string UniqueProspects = "LEA-001";
    public const string InquiryEvents = "LEA-002";
    public const string LeadToApplication = "LEA-004";
    public const string ApplicationToLease = "LEA-005";
    public const string ExecutedLeaseAgreements = "LEA-006";
    public const string GrossLeasedBeds = "LEA-007";
    public const string CancelledLeasedBeds = "LEA-008";
    public const string NetLeasedBeds = "LEA-009";
    public const string LeasingPace = "LEA-010";
    public const string TargetAttainment = "LEA-011";
    public const string PriorYearPaceDelta = "LEA-012";
    public const string AverageDaysInStage = "LEA-013";
    public const string CancellationRate = "LEA-015";

    private const string SnapshotBasis = "Latest property operating snapshot on or before the as-of date (property time zone dates).";
    private const string RatioZero = "UNAVAILABLE (no value, never 0) when the denominator is 0.";
    private const string CountZero = "A true 0 is a value; a property with no snapshot contributes nothing and lowers coverage.";

    public static IReadOnlyList<MetricDefinitionEntry> All { get; } =
    [
        new(TotalPhysicalInventory, "Total Physical Inventory", OccupancyDomain,
            "Count of physical beds under the bed inventory basis, rentable or offline.",
            "TotalBedCapacity at the latest snapshot on or before the as-of date", "BEDS", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(RentableBeds, "Rentable Beds", OccupancyDomain,
            "Beds considered rentable under the inventory policy at the snapshot date.",
            "RentableBeds", "BEDS", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(OfflineBeds, "Offline Beds", OccupancyDomain,
            "Beds excluded from rentable inventory for an approved reason at the snapshot date.",
            "OfflineBeds (Total Physical Inventory - Rentable Beds)", "BEDS", "SEMI_ADDITIVE_SUM",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(LeasedOccupancy, "Leased Occupancy", OccupancyDomain,
            "Share of rentable beds covered by qualifying leases at the as-of date.",
            "LeasedBeds / RentableBeds", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, SnapshotBasis, RatioZero),
        new(PhysicalOccupancy, "Physical Occupancy", OccupancyDomain,
            "Share of rentable beds physically occupied at the snapshot date.",
            "PhysicalOccupiedBeds / RentableBeds", "PERCENT", "RATIO_OF_SUMS",
            "PROPERTY_MANAGER", SyntheticCertified, Version, SnapshotBasis, RatioZero),
        new(PreleasingPercentage, "Preleasing Percentage", OccupancyDomain,
            "Share of rentable beds covered by net executed leases for a future academic term, as of a snapshot date.",
            "NetLeasedBeds (term, latest pace snapshot on or before as-of) / RentableBeds", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version,
            "Latest leasing pace snapshot for the term on or before the as-of date; rentable beds from the operating snapshot on the same as-of date.", RatioZero),
        new(AvailableBeds, "Available Beds", OccupancyDomain,
            "Rentable beds not committed under a qualifying lease at the as-of date.",
            "RentableBeds - LeasedBeds - HeldBeds (HeldBeds = 0, not modelled)", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, SnapshotBasis, CountZero),
        new(UniqueProspects, "Unique Prospects", LeasingDomain,
            "Count of distinct prospect identities whose first qualifying inquiry falls in the selected period and scope.",
            "COUNT(DISTINCT ProspectKey) where first inquiry date is in the period", "COUNT", "DISTINCT_COUNT_PER_PROPERTY",
            "LEASING_MANAGER", SyntheticCertified, Version, "First inquiry date (acquisition cohort).", "A true 0 is a value. Prospects are attributed to one property, so counts add across properties."),
        new(InquiryEvents, "Inquiry / Lead Events", LeasingDomain,
            "Number of qualifying inquiry events (web and phone inquiries) received during the selected period.",
            "COUNT(LeadEventKey) where EventTypeCode IN (WEB_INQUIRY, PHONE_INQUIRY) and event date is in the period", "COUNT", "SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Event date.", "A true 0 is a value."),
        new(LeadToApplication, "Lead-to-Application Conversion", LeasingDomain,
            "Share of eligible prospect cohort members who submit an application within the conversion window.",
            "Prospects with an application within LeadToApplicationWindowDays / Prospects whose window has fully elapsed at the as-of date", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "First inquiry date, fixed conversion window (30 days, untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(ApplicationToLease, "Application-to-Executed-Lease Conversion", LeasingDomain,
            "Share of eligible submitted applications that result in an executed lease within the conversion window.",
            "Applications with an EXECUTED stage outcome within ApplicationToLeaseWindowDays / Applications whose window has fully elapsed at the as-of date", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Application created date, fixed conversion window (60 days, untuned).", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(ExecutedLeaseAgreements, "Executed Lease Agreements", LeasingDomain,
            "Count of distinct lease agreements executed for the term, cumulative at the pace snapshot.",
            "ExecutedLeaseCount at the latest pace snapshot on or before the as-of date", "COUNT", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(GrossLeasedBeds, "Gross Executed Leased Beds", LeasingDomain,
            "Beds covered by qualifying executed leases for the term, before cancellations, cumulative at the pace snapshot.",
            "GrossLeasedBeds at the latest pace snapshot on or before the as-of date", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(CancelledLeasedBeds, "Cancelled Leased Beds", LeasingDomain,
            "Beds from executed leases for the term that were subsequently cancelled, cumulative at the pace snapshot.",
            "CancelledBeds at the latest pace snapshot on or before the as-of date", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(NetLeasedBeds, "Net Leased Beds", LeasingDomain,
            "Gross executed leased beds less cancelled leased beds for the term.",
            "Gross Executed Leased Beds - Cancelled Leased Beds", "BEDS", "SEMI_ADDITIVE_SUM",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "A true 0 is a value; a property with no pace snapshot contributes nothing and lowers coverage."),
        new(LeasingPace, "Leasing Pace", LeasingDomain,
            "Net leased beds for an academic term at a pace snapshot, as a share of the term's rentable bed basis (the property's target rentable beds).",
            "Net Leased Beds / TargetRentableBeds (basis stated in every response)", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(TargetAttainment, "Leasing Target Attainment", LeasingDomain,
            "Net leased beds compared with the approved leasing target for the same scope and snapshot.",
            "Net Leased Beds / TargetBeds (leasing target, which is not the rentable basis)", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Latest leasing pace snapshot for the term on or before the as-of date.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
        new(PriorYearPaceDelta, "Prior-Year Leasing Pace Delta", LeasingDomain,
            "Difference between current and prior-year leasing pace at the matched academic milestone, in percentage points, over the properties that have both.",
            "Current pace - prior-year pace at the same DaysBeforeTermStart, over the matched property cohort", "PERCENT_POINTS", "RATIO_OF_SUMS_DIFFERENCE",
            "LEASING_MANAGER", SyntheticCertified, Version, "Matched DaysBeforeTermStart of the latest pace snapshot on or before the as-of date; same term type, prior academic year.", "UNAVAILABLE (N/A, never 0) when no property has both a current and a matched prior-year snapshot, or a basis is 0."),
        new(AverageDaysInStage, "Average Days in Funnel Stage", LeasingDomain,
            "Average elapsed days from entering a funnel stage to the next stage, for completed transitions.",
            "SUM(NextStageAt - StageEntryAt) / COUNT(completed transitions); median and 90th percentile reported alongside", "DAYS", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Applications created in the period; the transition completed on or before the as-of date.", "UNAVAILABLE (no value, never 0) when the stage has no completed transitions."),
        new(CancellationRate, "Lease Cancellation Rate", LeasingDomain,
            "Share of the mature executed lease cohort cancelled within the cancellation window after execution.",
            "Mature executed agreements cancelled within CancellationWindowDays / Mature executed agreements (executed at least the window before the as-of date)", "PERCENT", "RATIO_OF_SUMS",
            "LEASING_MANAGER", SyntheticCertified, Version, "Lease execution date; cancellation event within 30 days (untuned) of execution.", "UNAVAILABLE (no value, never 0) when the denominator is 0."),
    ];

    private static readonly Dictionary<string, MetricDefinitionEntry> ByCode = All.ToDictionary(m => m.Code, StringComparer.Ordinal);

    public static MetricDefinitionEntry Get(string code) =>
        ByCode.TryGetValue(code, out var m) ? m : throw new KeyNotFoundException($"Metric {code} is not in the registry.");

    public static bool TryGet(string code, out MetricDefinitionEntry? entry) => ByCode.TryGetValue(code, out entry);

    /// <summary>True for a certification that allows the SYNTHETIC / CURRENT status. Anything else makes the result PROVISIONAL.</summary>
    public static bool IsCertified(string certification) => certification is SyntheticCertified or "CERTIFIED";
}
