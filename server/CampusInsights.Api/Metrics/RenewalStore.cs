using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// Renewal and rent reads. Every query starts from the caller's allowed properties (<see cref="ScopeSql"/>); only counts and sums leave the store, and the property's internal
/// key is joined on and never returned. Ratios are computed by <see cref="RenewalCalculator"/>.
/// </summary>
public interface IRenewalStore
{
    Task<RenewalFacts> RenewalsAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter filter, CancellationToken ct);

    Task<RentFacts> RentAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperRenewalStore(IDbConnectionFactory db) : IRenewalStore
{
    private const string ScopedProperties = ScopeSql.ScopedProperties;
    private const string Filters = ScopeSql.Filters;

    private static object Args(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f) =>
        new { userKey, now, asOf, from, to, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId, maturity = RenewalParameters.MaturityDays };

    private static Task<IEnumerable<RenewalProperty>> PropertiesAsync(System.Data.Common.DbConnection c, object args, CancellationToken ct) =>
        c.QueryAsync<RenewalProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopedProperties}
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct));

    public async Task<RenewalFacts> RenewalsAsync(long userKey, DateTime now, DateOnly asOf, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = Args(userKey, now, asOf, asOf, asOf, f);
        var properties = (await PropertiesAsync(c, args, ct)).ToList();
        var cohorts = (await c.QueryAsync<RenewalRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.HasCohort AS BIT) AS HasCohort, CAST(x.IsMature AS BIT) AS IsMature, CAST(x.EligibleBeds AS INT) AS EligibleBeds,
                   CAST(x.OffersSentBeds AS INT) AS OffersSentBeds, CAST(x.AcceptedBeds AS INT) AS AcceptedBeds, CAST(x.ExecutedRenewalBeds AS INT) AS ExecutedRenewalBeds,
                   CAST(x.DeclinedBeds AS INT) AS DeclinedBeds, CAST(x.PendingBeds AS INT) AS PendingBeds
            {ScopedProperties}
            JOIN sem.fnRenewalCohorts(@asOf, @maturity) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        return new RenewalFacts(properties, cohorts);
    }

    public async Task<RentFacts> RentAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = Args(userKey, now, asOf, from, to, f);
        var properties = (await PropertiesAsync(c, args, ct)).ToList();
        var rows = (await c.QueryAsync<RentRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, CAST(x.CurrencyCode AS NVARCHAR(3)) AS CurrencyCode, CAST(x.InForceLeases AS INT) AS InForceLeases, CAST(x.InForceBeds AS INT) AS InForceBeds,
                   CAST(x.InForceMonthlyRent AS DECIMAL(19,4)) AS InForceMonthlyRent, CAST(x.ScheduledRent AS DECIMAL(19,4)) AS ScheduledRent,
                   CAST(x.Concessions AS DECIMAL(19,4)) AS Concessions, CAST(x.BedMonths AS INT) AS BedMonths
            {ScopedProperties}
            JOIN sem.fnLeaseRent(@from, @to, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        return new RentFacts(properties, rows);
    }
}
