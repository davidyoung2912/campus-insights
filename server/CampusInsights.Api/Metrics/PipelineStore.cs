using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// Occupancy-readiness and lead reads. Every query starts from the caller's allowed properties (<see cref="ScopeSql"/>); only counts and sums leave the store (the property's internal key
/// is joined on and never returned), and no prospect, application, lease or resident is identified.
/// </summary>
public interface IPipelineStore
{
    Task<ReadinessFacts> ReadinessAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);

    Task<LeadFacts> LeadsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperPipelineStore(IDbConnectionFactory db) : IPipelineStore
{
    private const string ScopedProperties = ScopeSql.ScopedProperties;
    private const string Filters = ScopeSql.Filters;

    private static object Args(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f) =>
        new
        {
            userKey, now, asOf, from, to, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId,
            horizon = PipelineParameters.ExpectedVacancyHorizonDays, aging = PipelineParameters.ApplicationAgingDays, window = PipelineParameters.LeadWindowDays,
        };

    private static async Task<List<ScopedProperty>> PropertiesAsync(System.Data.Common.DbConnection c, object args, CancellationToken ct) =>
        (await c.QueryAsync<ScopedProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopedProperties}
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();

    public async Task<ReadinessFacts> ReadinessAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = Args(userKey, now, asOf, from, to, f);
        var properties = await PropertiesAsync(c, args, ct);
        var vacancy = (await c.QueryAsync<ExpectedVacancyRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.ExpiringLeases AS INT) AS ExpiringLeases, CAST(x.ExpiringBeds AS INT) AS ExpiringBeds
            {ScopedProperties}
            JOIN sem.fnExpectedVacancy(@asOf, @horizon) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var readiness = (await c.QueryAsync<ReadinessRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.DueTurns AS INT) AS DueTurns, CAST(x.DueBeds AS INT) AS DueBeds, CAST(x.ReadyOnTimeTurns AS INT) AS ReadyOnTimeTurns,
                   CAST(x.ReadyOnTimeBeds AS INT) AS ReadyOnTimeBeds, CAST(x.ReadyTurns AS INT) AS ReadyTurns, CAST(x.TotalCycleDays AS INT) AS TotalCycleDays
            {ScopedProperties}
            JOIN sem.fnTurnReadiness(@from, @to, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var utilization = (await c.QueryAsync<UtilizationRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.Snapshots AS INT) AS Snapshots, CAST(x.OccupiedBeds AS BIGINT) AS OccupiedBeds, CAST(x.RentableBeds AS BIGINT) AS RentableBeds
            {ScopedProperties}
            JOIN sem.fnInventoryUtilization(@from, @to, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        return new ReadinessFacts(properties, vacancy, readiness, utilization);
    }

    public async Task<LeadFacts> LeadsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = Args(userKey, now, asOf, from, to, f);
        var properties = await PropertiesAsync(c, args, ct);
        var applications = (await c.QueryAsync<OpenApplicationRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.OpenApplications AS INT) AS OpenApplications, CAST(x.TotalAgeDays AS BIGINT) AS TotalAgeDays, CAST(x.OverAgingCount AS INT) AS OverAgingCount
            {ScopedProperties}
            JOIN sem.fnOpenApplications(@asOf, @aging) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var responses = (await c.QueryAsync<LeadResponseRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.Responses AS INT) AS Responses, CAST(x.TotalMinutes AS BIGINT) AS TotalMinutes
            {ScopedProperties}
            JOIN sem.fnLeadResponse(@from, @to, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var toLease = (await c.QueryAsync<LeadToLeaseRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.MatureProspects AS INT) AS MatureProspects, CAST(x.ConvertedProspects AS INT) AS ConvertedProspects, CAST(x.ImmatureProspects AS INT) AS ImmatureProspects
            {ScopedProperties}
            JOIN sem.fnLeadToLease(@from, @to, @asOf, @window) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var percentiles = await c.QuerySingleOrDefaultAsync<ResponsePercentiles>(new CommandDefinition($"""
            WITH Done AS (
                SELECT t.Minutes
                FROM sem.fnLeadResponseMinutes(@from, @to, @asOf) t
                JOIN dw.DimProperty p ON p.PropertyKey = t.PropertyKey
                {ScopeSql.AllowedJoins}
                WHERE {Filters}
            )
            SELECT TOP(1) CAST(PERCENTILE_CONT(0.5) WITHIN GROUP (ORDER BY Minutes) OVER () AS DECIMAL(19,6)) AS Median,
                          CAST(PERCENTILE_CONT(0.9) WITHIN GROUP (ORDER BY Minutes) OVER () AS DECIMAL(19,6)) AS P90
            FROM Done
            """, args, cancellationToken: ct)) ?? new ResponsePercentiles(null, null);
        return new LeadFacts(properties, applications, responses, toLease, percentiles);
    }
}
