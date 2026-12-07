namespace CampusInsights.Api.Metrics;

/// <summary>One metric's governed definition (docs/02 section 1.3). The same rows are seeded into <c>ops.MetricDefinition</c>; a test fails if the two drift.</summary>
public sealed record MetricDefinitionEntry(
    string Code, string Name, string DomainCode, string Definition, string Formula, string UnitCode, string AggregationRule,
    string OwnerRoleCode, string CertificationStatusCode, string Version,
    string DateBasis, string ZeroDenominatorBehavior);

/// <summary>
/// The metric registry in code. A metric is certified here only when its hand-calculated fixture in docs/kpi-fixtures.md passes. 3a registers OCC-001..007;
/// the leasing metrics are added in 3b. Where a definition is a ratio the aggregation rule is RATIO_OF_SUMS: sums of numerators over sums of denominators,
/// never an average of property percentages.
/// </summary>
public static class MetricRegistry
{
    public const string OccupancyDomain = "OCCUPANCY";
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
    ];

    private static readonly Dictionary<string, MetricDefinitionEntry> ByCode = All.ToDictionary(m => m.Code, StringComparer.Ordinal);

    public static MetricDefinitionEntry Get(string code) =>
        ByCode.TryGetValue(code, out var m) ? m : throw new KeyNotFoundException($"Metric {code} is not in the registry.");

    public static bool TryGet(string code, out MetricDefinitionEntry? entry) => ByCode.TryGetValue(code, out entry);

    /// <summary>True for a certification that allows the SYNTHETIC / CURRENT status. Anything else makes the result PROVISIONAL.</summary>
    public static bool IsCertified(string certification) => certification is SyntheticCertified or "CERTIFIED";
}
