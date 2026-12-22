using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>Optional narrowing by public ids. Resolved to internal keys only inside the store's SQL, after the scope join.</summary>
public sealed record OccupancyFilter(Guid? RegionId = null, Guid? MarketId = null, Guid? CampusId = null, Guid? PropertyId = null);

/// <summary>
/// Occupancy reads. Both queries start from the caller's allowed properties (<c>app.fnAllowedProperty</c>), so an out-of-scope property is never read, and they
/// return counts only; the ratios are computed by <see cref="OccupancyCalculator"/>. The date arithmetic lives in <c>sem.fnOccupancyInventoryAsOf</c> and
/// <c>sem.fnPreleasingAsOf</c>.
/// </summary>
public interface IOccupancyStore
{
    /// <summary>One row for every in-scope active property, with null counts and a null snapshot date for a property that has no snapshot on or before <paramref name="asOf"/>.</summary>
    Task<IReadOnlyList<OccupancyInventoryRow>> InventoryAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);

    /// <summary>One row for every in-scope active property whose campus has the term. Empty when the academic year or term type does not exist.</summary>
    Task<IReadOnlyList<PreleasingRow>> PreleasingAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter filter, CancellationToken ct);

    /// <summary>Every operating snapshot of the in-scope active properties between the two dates (inclusive), plus how many properties are in scope.</summary>
    Task<OccupancyTrendSet> TrendAsync(long userKey, DateTime now, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperOccupancyStore(IDbConnectionFactory db) : IOccupancyStore
{
    private const string ScopedProperties = ScopeSql.ScopedProperties;
    private const string Filters = ScopeSql.Filters;

    public async Task<IReadOnlyList<OccupancyInventoryRow>> InventoryAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<OccupancyInventoryRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, i.SnapshotDate,
                   i.TotalBedCapacity, i.RentableBeds, i.OfflineBeds, i.PhysicalOccupiedBeds, i.LeasedBeds, i.AvailableBeds,
                   r.PublicId AS RegionId, r.RegionName
            {ScopedProperties}
            LEFT JOIN sem.fnOccupancyInventoryAsOf(@asOf) i ON i.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, new { userKey, now, asOf, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<PreleasingRow>> PreleasingAsync(long userKey, DateTime now, DateOnly asOf, Guid academicYearId, string termTypeCode, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<PreleasingRow>(new CommandDefinition($"""
            DECLARE @yearKey BIGINT = (SELECT AcademicYearKey FROM dw.DimAcademicYear WHERE PublicId = @academicYearId);
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, l.TermStartDate, l.PaceSnapshotDate, l.NetLeasedBeds, i.RentableBeds
            {ScopedProperties}
            JOIN sem.fnPreleasingAsOf(@asOf, @yearKey, @termTypeCode) l ON l.PropertyKey = p.PropertyKey
            LEFT JOIN sem.fnOccupancyInventoryAsOf(@asOf) i ON i.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, new { userKey, now, asOf, academicYearId, termTypeCode, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId },
            cancellationToken: ct))).ToList();
    }

    public async Task<OccupancyTrendSet> TrendAsync(long userKey, DateTime now, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, from, to, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var inScope = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) {ScopedProperties} WHERE {Filters}", args, cancellationToken: ct));
        var rows = (await c.QueryAsync<OccupancyTrendRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, tr.SnapshotDate, tr.TotalBedCapacity, tr.RentableBeds, tr.OfflineBeds, tr.PhysicalOccupiedBeds, tr.LeasedBeds, tr.AvailableBeds
            {ScopedProperties}
            JOIN sem.fnOccupancyTrend(@from, @to) tr ON tr.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY tr.SnapshotDate, p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        return new OccupancyTrendSet(inScope, rows);
    }
}
