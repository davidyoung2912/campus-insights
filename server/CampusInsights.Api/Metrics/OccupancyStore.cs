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
}

public sealed class DapperOccupancyStore(IDbConnectionFactory db) : IOccupancyStore
{
    private const string ScopedProperties = """
        FROM dw.DimProperty p
        JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
        JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
        JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
        JOIN dw.DimCampus c ON c.CampusKey = p.PrimaryCampusKey
        """;

    private const string Filters = """
        p.IsActive = 1
          AND (@regionId IS NULL OR r.PublicId = @regionId) AND (@marketId IS NULL OR m.PublicId = @marketId)
          AND (@campusId IS NULL OR c.PublicId = @campusId) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
        """;

    public async Task<IReadOnlyList<OccupancyInventoryRow>> InventoryAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<OccupancyInventoryRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, i.SnapshotDate,
                   i.TotalBedCapacity, i.RentableBeds, i.OfflineBeds, i.PhysicalOccupiedBeds, i.LeasedBeds, i.AvailableBeds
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
}
