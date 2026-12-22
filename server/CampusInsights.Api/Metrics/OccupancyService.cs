using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

public sealed record PropertyOccupancy(Guid PropertyId, string PropertyCode, string PropertyName, DateOnly? SnapshotDate, OccupancyMetricSet Metrics, Guid RegionId = default, string? RegionName = null);

/// <summary>The occupancy answer for the caller's scope: group metrics, per-property metrics, and the status and warnings that qualify them.</summary>
public sealed record OccupancyResult(DateOnly AsOf, OccupancyMetricSet Metrics, IReadOnlyList<PropertyOccupancy> Properties, int PropertiesInScope, int PropertiesWithData,
    MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion);

public sealed record PreleasingResult(DateOnly AsOf, MetricValue Preleasing, IReadOnlyList<(PreleasingRow Row, MetricValue Value)> Properties, int PropertiesInScope,
    int PropertiesWithData, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion);

public sealed record OccupancyTrendResult(DateOnly AsOf, DateOnly From, DateOnly To, IReadOnlyList<OccupancyTrendPoint> Points, int PropertiesInScope, int PropertiesWithData,
    MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion, IReadOnlyList<PropertyOccupancyTrend>? Properties = null);

/// <summary>One property's own snapshots over the trend period.</summary>
public sealed record PropertyOccupancyTrend(Guid PropertyId, IReadOnlyList<OccupancyTrendPoint> Points);

public interface IOccupancyService
{
    Task<OccupancyTrendResult> TrendAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
    Task<OccupancyResult> OccupancyAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);
    Task<PreleasingResult> PreleasingAsync(long userKey, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads through the scoped store, computes with <see cref="OccupancyCalculator"/>, and qualifies the result with <see cref="MetricStatusResolver"/>.</summary>
public sealed class OccupancyService(IOccupancyStore store, IReferenceStore reference, IClock clock) : IOccupancyService
{
    private const string InventoryDataset = "INVENTORY";
    private const string LeasingDataset = "LEASING";

    public async Task<OccupancyResult> OccupancyAsync(long userKey, DateOnly asOf, OccupancyFilter filter, CancellationToken ct)
    {
        var rows = await store.InventoryAsync(userKey, clock.UtcNow, asOf, filter, ct);
        var freshness = await reference.FreshnessAsync(InventoryDataset, ct);
        var withData = rows.Where(r => r.HasSnapshot).ToList();
        var stale = withData.Count(r => IsStale(r.SnapshotDate!.Value, asOf));
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, rows.Count, withData.Count, stale));
        var warnings = Warnings(rows.Count, withData.Count, stale);
        warnings.AddRange(withData.Where(r => r.RentableBeds + r.OfflineBeds != r.TotalBedCapacity)
            .Select(r => $"{r.PropertyCode}: rentable plus offline beds do not equal total physical inventory."));
        return new OccupancyResult(asOf, OccupancyCalculator.Compute(withData),
            rows.Select(r => new PropertyOccupancy(r.PropertyId, r.PropertyCode, r.PropertyName, r.SnapshotDate, OccupancyCalculator.Compute(r), r.RegionId, r.RegionName)).ToList(),
            rows.Count, withData.Count, status, freshness, warnings, MetricRegistry.Version);
    }

    public async Task<OccupancyTrendResult> TrendAsync(long userKey, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct)
    {
        var set = await store.TrendAsync(userKey, clock.UtcNow, from, to, filter, ct);
        var freshness = await reference.FreshnessAsync(InventoryDataset, ct);
        var points = OccupancyCalculator.Trend(set.Rows);
        var withData = set.Rows.Select(r => r.PropertyId).Distinct().Count();
        var latest = set.Rows.GroupBy(r => r.PropertyId).Select(g => g.Max(r => r.SnapshotDate)).ToList();
        var stale = latest.Count(d => IsStale(d, asOf));
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, set.PropertiesInScope, withData, stale));
        var warnings = Warnings(set.PropertiesInScope, withData, stale);
        if (points.Any(p => p.PropertiesWithData < withData)) warnings.Add("Some snapshot dates have fewer properties than others; each point covers only the properties that have a snapshot on that date.");
        return new OccupancyTrendResult(asOf, from, to, points, set.PropertiesInScope, withData, status, freshness, warnings, MetricRegistry.Version,
            set.Rows.GroupBy(r => r.PropertyId).Select(g => new PropertyOccupancyTrend(g.Key, OccupancyCalculator.Trend(g.ToList()))).ToList());
    }

    public async Task<PreleasingResult> PreleasingAsync(long userKey, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct)
    {
        var rows = await store.PreleasingAsync(userKey, clock.UtcNow, asOf, academicYearId, termTypeCode, filter, ct);
        // The pace snapshots live in the LEASING dataset; the rentable beds come from INVENTORY. The weaker of the two sets the status.
        var leasing = await reference.FreshnessAsync(LeasingDataset, ct);
        var inventory = await reference.FreshnessAsync(InventoryDataset, ct);
        var freshness = Rank(leasing.Status) >= Rank(inventory.Status) ? leasing : inventory;
        var withData = rows.Where(r => r.HasData).ToList();
        var stale = withData.Count(r => IsStale(r.PaceSnapshotDate!.Value, asOf));
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, rows.Count, withData.Count, stale));
        var warnings = Warnings(rows.Count, withData.Count, stale);
        if (rows.Count == 0) warnings.Add("No property in scope has this academic term.");
        if (rows.Any(r => r.TermStartDate <= asOf)) warnings.Add("The term has already started at the as-of date; preleasing is a future-term measure.");
        return new PreleasingResult(asOf, OccupancyCalculator.Preleasing(withData), rows.Select(r => (Row: r, Value: OccupancyCalculator.Preleasing(r))).ToList(),
            rows.Count, withData.Count, status, freshness, warnings, MetricRegistry.Version);
    }

    private static bool IsStale(DateOnly snapshot, DateOnly asOf) => asOf.DayNumber - snapshot.DayNumber > MetricStatusResolver.MaxSnapshotAgeDays;

    private static List<string> Warnings(int inScope, int withData, int stale)
    {
        var warnings = new List<string>();
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no data on or before the as-of date and are not in the totals.");
        if (stale > 0) warnings.Add($"{stale} properties have data older than {MetricStatusResolver.MaxSnapshotAgeDays} days before the as-of date.");
        return warnings;
    }

    private static int Rank(string status) => status switch
    {
        DataStatuses.Unavailable => 4,
        DataStatuses.Stale => 3,
        DataStatuses.Partial => 2,
        DataStatuses.Uncertified => 1,
        _ => 0,
    };
}
