using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>Beds in one building and floor plan of one property. Counts only; <c>LeasedBeds</c> is on the lease-record basis (see <see cref="InventoryMixRules.Basis"/>).</summary>
public sealed record InventoryMixRow(string BuildingCode, string BuildingName, string FloorPlanCode, string FloorPlanName, int BedroomCount, int Beds, int RentableBeds, int LeasedBeds);

public static class InventoryMixRules
{
    public const string Basis =
        "Beds are the property's inventory by building and floor plan. Leased beds are the beds under executed leases on the as-of date, counted from the lease records, " +
        "so they can differ from the month-end snapshot behind the occupancy figures. A unit never counts more leased beds than it has.";
}

/// <summary>Reads the building and floor-plan breakdown of the in-scope properties. Starts from <c>app.fnAllowedProperty</c>, so an out-of-scope property returns nothing.</summary>
public interface IInventoryMixStore
{
    Task<IReadOnlyList<InventoryMixRow>> MixAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperInventoryMixStore(IDbConnectionFactory db) : IInventoryMixStore
{
    public async Task<IReadOnlyList<InventoryMixRow>> MixAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<InventoryMixRow>(new CommandDefinition($"""
            WITH alc AS (
                SELECT al.UnitKey, SUM(CAST(al.AllocationQuantity AS INT)) AS Qty
                FROM dw.BridgeLeaseSpaceAllocation al
                JOIN dw.FactLeaseAgreement l ON l.LeaseKey = al.LeaseKey
                WHERE l.LeaseStatusCode = N'EXECUTED' AND al.UnitKey IS NOT NULL AND al.EffectiveStartDate <= @asOf AND al.EffectiveEndDate >= @asOf
                GROUP BY al.UnitKey),
            ub AS (
                SELECT bed.UnitKey, COUNT(*) AS Beds, SUM(CASE WHEN bed.IsRentable = 1 THEN 1 ELSE 0 END) AS Rentable
                FROM dw.DimBed bed GROUP BY bed.UnitKey)
            SELECT b.BuildingCode, b.BuildingName, fp.FloorPlanCode, fp.FloorPlanName, CAST(fp.BedroomCount AS INT) AS BedroomCount,
                   CAST(SUM(ub.Beds) AS INT) AS Beds, CAST(SUM(ub.Rentable) AS INT) AS RentableBeds,
                   CAST(SUM(CASE WHEN alc.Qty IS NULL THEN 0 WHEN alc.Qty > ub.Beds THEN ub.Beds ELSE alc.Qty END) AS INT) AS LeasedBeds
            {ScopeSql.ScopedProperties}
            JOIN dw.DimUnit u ON u.PropertyKey = p.PropertyKey
            JOIN ub ON ub.UnitKey = u.UnitKey
            JOIN dw.DimBuilding b ON b.BuildingKey = u.BuildingKey
            JOIN dw.DimFloorPlan fp ON fp.FloorPlanKey = u.FloorPlanKey
            LEFT JOIN alc ON alc.UnitKey = u.UnitKey
            WHERE {ScopeSql.Filters}
            GROUP BY b.BuildingCode, b.BuildingName, fp.FloorPlanCode, fp.FloorPlanName, fp.BedroomCount
            ORDER BY b.BuildingCode, fp.FloorPlanCode
            """, new { userKey, now, asOf, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId }, cancellationToken: ct))).ToList();
    }
}
