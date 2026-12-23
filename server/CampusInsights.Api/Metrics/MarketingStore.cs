using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>Marketing reads. Every query starts from the caller's allowed properties, so an out-of-scope property is never read; amounts and counts only (see <c>sem.fnMarketingChannels</c>).</summary>
public interface IMarketingStore
{
    Task<MarketingFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperMarketingStore(IDbConnectionFactory db) : IMarketingStore
{
    private const string ScopedProperties = ScopeSql.ScopedProperties;
    private const string Filters = ScopeSql.Filters;

    public async Task<MarketingFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, from, to, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };
        var properties = (await c.QueryAsync<MarketingProperty>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName
            {ScopedProperties}
            WHERE {Filters}
            ORDER BY p.PropertyCode
            """, args, cancellationToken: ct))).ToList();
        var rows = (await c.QueryAsync<ChannelRow>(new CommandDefinition($"""
            SELECT p.PublicId AS PropertyId, x.LeadSourceCode, x.LeadSourceName, x.ChannelGroupCode, CAST(x.CurrencyCode AS NVARCHAR(3)) AS CurrencyCode,
                   CAST(x.Spend AS DECIMAL(19,4)) AS Spend, CAST(x.Prospects AS INT) AS Prospects, CAST(x.InquiryEvents AS INT) AS InquiryEvents,
                   CAST(x.Applications AS INT) AS Applications, CAST(COALESCE(x.Leases, 0) AS INT) AS Leases
            {ScopedProperties}
            JOIN sem.fnMarketingChannels(@from, @to, @asOf) x ON x.PropertyKey = p.PropertyKey
            WHERE {Filters}
            ORDER BY p.PropertyCode, x.LeadSourceCode
            """, args, cancellationToken: ct))).ToList();
        // Campaigns begun by the as-of date that ran in the period, latest first. An end date after it is the planned one.
        var campaigns = (await c.QueryAsync<CampaignRun>(new CommandDefinition($"""
            SELECT TOP (40) x.CampaignCode, p.PropertyName, x.ChannelCode, x.StartDate, x.EndDate
            {ScopedProperties}
            JOIN dw.FactCampaign x ON x.PropertyKey = p.PropertyKey AND x.StartDate <= @asOf AND x.EndDate >= @from AND x.StartDate <= @to
            WHERE {Filters}
            ORDER BY x.StartDate DESC, x.CampaignCode
            """, args, cancellationToken: ct))).ToList();
        return new MarketingFacts(properties, rows) { Campaigns = campaigns };
    }
}
