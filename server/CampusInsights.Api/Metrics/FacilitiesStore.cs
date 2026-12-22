using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// Facilities reads. Every query starts from the caller's allowed properties (<see cref="ScopeSql"/>), so an out-of-scope property is never read, and returns counts and
/// day sums only; the averages and rates are computed by <see cref="FacilitiesCalculator"/>. The SLA targets and the exposure horizon come from <see cref="FacilitiesParameters"/>.
/// The property's internal key is joined on and never returned.
/// </summary>
public interface IFacilitiesStore
{
    /// <summary>Open work orders at the as-of date, work orders completed and unit turns made ready between the two dates, open turns at the as-of date, and the in-scope properties.</summary>
    Task<FacilitiesFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperFacilitiesStore(IDbConnectionFactory db) : IFacilitiesStore
{
    private const string ScopedProperties = ScopeSql.ScopedProperties;
    private const string Filters = ScopeSql.Filters;

    public async Task<FacilitiesFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new
        {
            userKey, now, asOf, from, to, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId,
            critical = FacilitiesParameters.CriticalSlaDays, high = FacilitiesParameters.HighSlaDays, medium = FacilitiesParameters.MediumSlaDays, low = FacilitiesParameters.LowSlaDays,
            horizon = FacilitiesParameters.ExposureHorizonDays,
        };

        var properties = (await c.QueryAsync<FacilitiesProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopedProperties}
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();

        var backlog = (await c.QueryAsync<BacklogRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, b.PriorityCode, CAST(b.OpenCount AS INT) AS OpenCount, CAST(b.TotalAgeDays AS INT) AS TotalAgeDays, CAST(b.OverdueCount AS INT) AS OverdueCount,
                   CAST(b.Age0To7 AS INT) AS Age0To7, CAST(b.Age8To14 AS INT) AS Age8To14, CAST(b.Age15To30 AS INT) AS Age15To30, CAST(b.Age31Plus AS INT) AS Age31Plus,
                   CAST(b.OnHoldCount AS INT) AS OnHoldCount
            {ScopedProperties}
            JOIN sem.fnWorkOrderBacklog(@asOf, @critical, @high, @medium, @low) b ON b.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode, b.PriorityCode
            """, args, cancellationToken: ct))).ToList();

        var completions = (await c.QueryAsync<CompletionRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, x.PriorityCode, CAST(x.CompletedCount AS INT) AS CompletedCount, CAST(x.OnTimeCount AS INT) AS OnTimeCount,
                   CAST(x.TotalResolutionDays AS INT) AS TotalResolutionDays
            {ScopedProperties}
            JOIN sem.fnWorkOrderCompletions(@from, @to, @asOf, @critical, @high, @medium, @low) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode, x.PriorityCode
            """, args, cancellationToken: ct))).ToList();

        var turns = (await c.QueryAsync<TurnRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(t.ReadyTurns AS INT) AS ReadyTurns, CAST(t.TotalCycleDays AS INT) AS TotalCycleDays, CAST(t.ReadyOnTime AS INT) AS ReadyOnTime,
                   CAST(t.TotalTurnCost AS DECIMAL(19,4)) AS TotalTurnCost, CAST(t.OpenTurns AS INT) AS OpenTurns, CAST(t.OpenTurnBeds AS INT) AS OpenTurnBeds,
                   CAST(t.OverdueOpenTurns AS INT) AS OverdueOpenTurns, CAST(t.OverdueOpenBeds AS INT) AS OverdueOpenBeds, CAST(t.DueSoonTurns AS INT) AS DueSoonTurns,
                   CAST(t.DueSoonBeds AS INT) AS DueSoonBeds
            {ScopedProperties}
            JOIN sem.fnUnitTurns(@from, @to, @asOf, @horizon) t ON t.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();

        // Median and 90th percentile over the ready turns in scope (the same selection as the turn sums).
        var percentiles = await c.QuerySingleOrDefaultAsync<TurnPercentiles>(new CommandDefinition($"""
            WITH Done AS (
                SELECT t.Days
                FROM sem.fnTurnCycleDays(@from, @to, @asOf) t
                JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey
                {ScopeSql.AllowedJoins}
                WHERE {Filters}
            )
            SELECT TOP(1) CAST(PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY Days) OVER () AS DECIMAL(19,6)) AS Median,
                          CAST(PERCENTILE_CONT(0.9) WITHIN GROUP (ORDER BY Days) OVER () AS DECIMAL(19,6)) AS P90
            FROM Done
            """, args, cancellationToken: ct)) ?? new TurnPercentiles(null, null);

        var days = (await c.QueryAsync<CompletionDaysRow>(new CommandDefinition($"""
            SELECT v.VendorName, DATEDIFF(DAY, o.DateValue, d.DateValue) AS Days, COUNT(*) AS Orders
            {ScopedProperties}
            JOIN dw.FactWorkOrder w ON w.PropertyKey = p.PropertyKey AND w.StatusCode = N'COMPLETED'
            JOIN dw.DimDate o ON o.DateKey = w.OpenedDateKey
            JOIN dw.DimDate d ON d.DateKey = w.CompletedDateKey AND d.DateValue BETWEEN @from AND @to AND d.DateValue <= @asOf
            LEFT JOIN dw.DimVendor v ON v.VendorKey = w.VendorKey
            WHERE {Filters}
            GROUP BY v.VendorName, DATEDIFF(DAY, o.DateValue, d.DateValue)
            """, args, cancellationToken: ct))).ToList();

        var turnDays = (await c.QueryAsync<TurnDaysRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, x.Days, COUNT(*) AS Turns
            {ScopedProperties}
            JOIN sem.fnTurnCycleDays(@from, @to, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            GROUP BY p.PublicId, x.Days
            """, args, cancellationToken: ct))).ToList();

        var opened = (await c.QueryAsync<OpenedRow>(new CommandDefinition($"""
            SELECT DATEFROMPARTS(YEAR(o.DateValue), MONTH(o.DateValue), 1) AS MonthStart, w.CategoryCode, COUNT(*) AS Orders
            {ScopedProperties}
            JOIN dw.FactWorkOrder w ON w.PropertyKey = p.PropertyKey AND w.StatusCode <> N'CANCELLED'
            JOIN dw.DimDate o ON o.DateKey = w.OpenedDateKey AND o.DateValue > DATEADD(MONTH, -12, @asOf) AND o.DateValue <= @asOf
            WHERE {Filters}
            GROUP BY DATEFROMPARTS(YEAR(o.DateValue), MONTH(o.DateValue), 1), w.CategoryCode
            """, args, cancellationToken: ct))).ToList();

        return new FacilitiesFacts(properties, backlog, completions, turns, percentiles, new WorkShapes(days, turnDays, opened));
    }
}
