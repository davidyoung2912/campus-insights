using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>One milestone of one academic year's pace for the scope, as summed in SQL. No property is identified.</summary>
public sealed record PaceHistoryRow(string YearCode, DateOnly TermStart, int DaysBefore, int Net, int Target);

public sealed record PaceHistory(IReadOnlyList<ScopedProperty> Properties, IReadOnlyList<PaceHistoryRow> Rows);

/// <summary>One month of operating snapshots for the scope, summed in SQL.</summary>
public sealed record OccupancyHistoryRow(DateOnly Month, int Occupied, int Rentable);

public sealed record OccupancyHistory(IReadOnlyList<ScopedProperty> Properties, IReadOnlyList<OccupancyHistoryRow> Rows);

/// <summary>What the baseline forecasts read: pace snapshots and operating snapshots, through the caller's allowed properties only (counts and sums, no property row).</summary>
public interface IForecastStore
{
    Task<PaceHistory> PaceHistoryAsync(long userKey, DateTime now, DateOnly asOf, string termTypeCode, OccupancyFilter filter, CancellationToken ct);

    Task<OccupancyHistory> OccupancyHistoryAsync(long userKey, DateTime now, DateOnly asOf, int years, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperForecastStore(IDbConnectionFactory db) : IForecastStore
{
    public async Task<PaceHistory> PaceHistoryAsync(long userKey, DateTime now, DateOnly asOf, string termTypeCode, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, termTypeCode, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var properties = (await c.QueryAsync<ScopedProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopeSql.ScopedProperties}
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var rows = (await c.QueryAsync<PaceHistoryRow>(new CommandDefinition($"""
            SELECT ay.AcademicYearCode AS YearCode, MIN(t.StartDate) AS TermStart, CAST(pc.DaysBeforeTermStart AS INT) AS DaysBefore,
                   CAST(SUM(pc.NetLeasedBeds) AS INT) AS Net, CAST(SUM(pc.TargetBeds) AS INT) AS Target
            {ScopeSql.ScopedProperties}
            CROSS JOIN dw.DimAcademicYear ay
            CROSS APPLY sem.fnLeasingPaceCurve(ay.AcademicYearKey, @termTypeCode) pc
            JOIN dw.DimAcademicTerm t ON t.CampusKey = p.PrimaryCampusKey AND t.AcademicYearKey = ay.AcademicYearKey AND t.TermTypeCode = @termTypeCode
            WHERE pc.PropertyKey = p.PropertyKey AND pc.SnapshotDate <= @asOf AND {ScopeSql.Filters}
            GROUP BY ay.AcademicYearCode, pc.DaysBeforeTermStart
            ORDER BY ay.AcademicYearCode, pc.DaysBeforeTermStart DESC
            """, args, cancellationToken: ct))).ToList();
        return new PaceHistory(properties, rows);
    }

    public async Task<OccupancyHistory> OccupancyHistoryAsync(long userKey, DateTime now, DateOnly asOf, int years, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var from = asOf.AddYears(-years);
        var args = new { userKey, now, asOf, from, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var properties = (await c.QueryAsync<ScopedProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopeSql.ScopedProperties}
            WHERE {ScopeSql.Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var rows = (await c.QueryAsync<OccupancyHistoryRow>(new CommandDefinition($"""
            SELECT DATEFROMPARTS(YEAR(x.SnapshotDate), MONTH(x.SnapshotDate), 1) AS Month, CAST(SUM(x.PhysicalOccupiedBeds) AS INT) AS Occupied, CAST(SUM(x.RentableBeds) AS INT) AS Rentable
            {ScopeSql.ScopedProperties}
            JOIN sem.fnOccupancyTrend(@from, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {ScopeSql.Filters}
            GROUP BY DATEFROMPARTS(YEAR(x.SnapshotDate), MONTH(x.SnapshotDate), 1)
            ORDER BY Month
            """, args, cancellationToken: ct))).ToList();
        return new OccupancyHistory(properties, rows);
    }
}
