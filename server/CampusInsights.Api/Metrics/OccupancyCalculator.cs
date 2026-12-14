namespace CampusInsights.Api.Metrics;

/// <summary>One in-scope property's latest operating snapshot on or before the as-of date. Counts are null (not 0) when the property has no snapshot yet.</summary>
public sealed record OccupancyInventoryRow(Guid PropertyId, string PropertyCode, string PropertyName, DateOnly? SnapshotDate,
    int? TotalBedCapacity, int? RentableBeds, int? OfflineBeds, int? PhysicalOccupiedBeds, int? LeasedBeds, int? AvailableBeds, Guid RegionId = default, string? RegionName = null)
{
    public bool HasSnapshot => SnapshotDate.HasValue;
}

/// <summary>One in-scope property that has a term of the requested type in the requested academic year, with its latest pace snapshot and its rentable beds.</summary>
public sealed record PreleasingRow(Guid PropertyId, string PropertyCode, string PropertyName, DateOnly TermStartDate, DateOnly? PaceSnapshotDate,
    int? NetLeasedBeds, int? RentableBeds)
{
    /// <summary>The ratio needs both parts; a property missing either one is unknown, not 0%.</summary>
    public bool HasData => PaceSnapshotDate.HasValue && NetLeasedBeds.HasValue && RentableBeds.HasValue;
}

/// <summary>Summed building blocks over the properties that have a snapshot. Counts add across properties on the same as-of date.</summary>
public sealed record OccupancyTotals(int PropertiesWithData, long TotalBedCapacity, long RentableBeds, long OfflineBeds, long PhysicalOccupiedBeds, long LeasedBeds);

/// <summary>One property's operating snapshot on one date, for the trend.</summary>
public sealed record OccupancyTrendRow(Guid PropertyId, DateOnly SnapshotDate, int TotalBedCapacity, int RentableBeds, int OfflineBeds, int PhysicalOccupiedBeds, int LeasedBeds, int AvailableBeds);

public sealed record OccupancyTrendSet(int PropertiesInScope, IReadOnlyList<OccupancyTrendRow> Rows);

/// <summary>The group metrics on one snapshot date, over the properties that have a snapshot on that exact date.</summary>
public sealed record OccupancyTrendPoint(DateOnly SnapshotDate, int PropertiesWithData, OccupancyMetricSet Metrics);

/// <summary>The OCC-001..005 and OCC-007 results for one property or for a group of properties.</summary>
public sealed record OccupancyMetricSet(MetricValue TotalPhysicalInventory, MetricValue RentableBeds, MetricValue OfflineBeds, MetricValue LeasedOccupancy,
    MetricValue PhysicalOccupancy, MetricValue AvailableBeds);

/// <summary>
/// The OCC metric formulas, framework-free so they are tested without a database. Every ratio is a ratio of sums: the portfolio percentage is the sum of the
/// numerators over the sum of the denominators, never the average of property percentages. A group with no data returns UNAVAILABLE, never 0.
/// </summary>
public static class OccupancyCalculator
{
    public static OccupancyTotals Sum(IEnumerable<OccupancyInventoryRow> rows)
    {
        var n = 0;
        long total = 0, rentable = 0, offline = 0, physical = 0, leased = 0;
        foreach (var r in rows)
        {
            if (!r.HasSnapshot) continue;
            n++;
            total += r.TotalBedCapacity.GetValueOrDefault();
            rentable += r.RentableBeds.GetValueOrDefault();
            offline += r.OfflineBeds.GetValueOrDefault();
            physical += r.PhysicalOccupiedBeds.GetValueOrDefault();
            leased += r.LeasedBeds.GetValueOrDefault();
        }
        return new OccupancyTotals(n, total, rentable, offline, physical, leased);
    }

    public static OccupancyMetricSet Compute(OccupancyTotals t)
    {
        if (t.PropertiesWithData == 0) return NoData();
        return new OccupancyMetricSet(
            MetricValue.Count(MetricRegistry.TotalPhysicalInventory, t.TotalBedCapacity),
            MetricValue.Count(MetricRegistry.RentableBeds, t.RentableBeds),
            MetricValue.Count(MetricRegistry.OfflineBeds, t.OfflineBeds),
            MetricValue.Ratio(MetricRegistry.LeasedOccupancy, t.LeasedBeds, t.RentableBeds),
            MetricValue.Ratio(MetricRegistry.PhysicalOccupancy, t.PhysicalOccupiedBeds, t.RentableBeds),
            // OCC-007: rentable minus leased minus held. No held or reserved beds are modelled, so held is 0 and is not subtracted twice.
            MetricValue.Count(MetricRegistry.AvailableBeds, t.RentableBeds - t.LeasedBeds));
    }

    /// <summary>
    /// One point per snapshot date. Snapshots are semi-additive: counts add across properties on the same date, never across dates, and each ratio is the ratio of
    /// that date's sums. A property with no snapshot on a date is absent from that point (see <see cref="OccupancyTrendPoint.PropertiesWithData"/>).
    /// </summary>
    public static IReadOnlyList<OccupancyTrendPoint> Trend(IEnumerable<OccupancyTrendRow> rows) =>
        rows.GroupBy(r => r.SnapshotDate).OrderBy(g => g.Key)
            .Select(g => new OccupancyTrendPoint(g.Key, g.Count(), Compute(new OccupancyTotals(g.Count(), g.Sum(r => (long)r.TotalBedCapacity), g.Sum(r => (long)r.RentableBeds),
                g.Sum(r => (long)r.OfflineBeds), g.Sum(r => (long)r.PhysicalOccupiedBeds), g.Sum(r => (long)r.LeasedBeds)))))
            .ToList();

    public static OccupancyMetricSet Compute(OccupancyInventoryRow row) => Compute(Sum([row]));

    public static OccupancyMetricSet Compute(IEnumerable<OccupancyInventoryRow> rows) => Compute(Sum(rows));

    /// <summary>OCC-006 over a group: the sum of net leased beds over the sum of rentable beds, for the properties that have both.</summary>
    public static MetricValue Preleasing(IEnumerable<PreleasingRow> rows)
    {
        decimal net = 0, rentable = 0;
        var any = false;
        foreach (var r in rows)
        {
            if (!r.HasData) continue;
            any = true;
            net += r.NetLeasedBeds!.Value;
            rentable += r.RentableBeds!.Value;
        }
        return any ? MetricValue.Ratio(MetricRegistry.PreleasingPercentage, net, rentable) : MetricValue.Unavailable(MetricRegistry.PreleasingPercentage, UnavailableReason.NoData);
    }

    public static MetricValue Preleasing(PreleasingRow row) => Preleasing([row]);

    private static OccupancyMetricSet NoData() => new(
        MetricValue.Unavailable(MetricRegistry.TotalPhysicalInventory, UnavailableReason.NoData),
        MetricValue.Unavailable(MetricRegistry.RentableBeds, UnavailableReason.NoData),
        MetricValue.Unavailable(MetricRegistry.OfflineBeds, UnavailableReason.NoData),
        MetricValue.Unavailable(MetricRegistry.LeasedOccupancy, UnavailableReason.NoData),
        MetricValue.Unavailable(MetricRegistry.PhysicalOccupancy, UnavailableReason.NoData),
        MetricValue.Unavailable(MetricRegistry.AvailableBeds, UnavailableReason.NoData));
}
