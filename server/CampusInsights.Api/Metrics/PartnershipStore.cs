using CampusInsights.Api.Data;
using Dapper;

namespace CampusInsights.Api.Metrics;

/// <summary>
/// Partnership agreement reads. An agreement is reachable only through a PARTNERSHIP grant (<c>app.fnAllowedAgreement</c>): region, property and portfolio access never reach it. Counts come from
/// <c>sem.fnPartnershipObligations</c>; the obligation list is read row by row for the detail. Internal keys are joined on and never returned.
/// </summary>
public interface IPartnershipStore
{
    Task<PartnershipFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter filter, CancellationToken ct);
}

public sealed class DapperPartnershipStore(IDbConnectionFactory db) : IPartnershipStore
{
    private const string Scoped = """
        FROM app.fnAllowedAgreement(@userKey, @now) aa
        JOIN dw.FactPartnershipAgreement a ON a.PartnershipAgreementKey = aa.PartnershipAgreementKey
        JOIN dw.DimUniversity u ON u.UniversityKey = a.UniversityKey
        JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
        LEFT JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
        LEFT JOIN dw.DimCampus c ON c.CampusKey = p.PrimaryCampusKey
        """;

    private const string Filters = """
        (@regionId IS NULL OR r.PublicId = @regionId) AND (@marketId IS NULL OR m.PublicId = @marketId)
          AND (@campusId IS NULL OR c.PublicId = @campusId) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
        """;

    public async Task<PartnershipFacts> FactsAsync(long userKey, DateTime now, DateOnly asOf, DateOnly from, DateOnly to, OccupancyFilter f, CancellationToken ct)
    {
        await using var conn = await db.OpenAsync(ct);
        var args = new { userKey, now, asOf, from, to, horizon = PartnershipParameters.DueSoonDays, regionId = f.RegionId, marketId = f.MarketId, campusId = f.CampusId, propertyId = f.PropertyId };

        var agreements = (await conn.QueryAsync<AgreementFact>(new CommandDefinition($"""
            SELECT a.PublicId AS AgreementId, a.AgreementCode, u.UniversityName, p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, a.AgreementTypeCode AS TypeCode,
                   a.AgreementStatusCode AS StatusCode, a.EffectiveStartDate AS EffectiveStart, a.EffectiveEndDate AS EffectiveEnd,
                   ISNULL(x.DueInPeriod, 0) AS DueInPeriod, ISNULL(x.CompletedInPeriod, 0) AS CompletedInPeriod, ISNULL(x.OpenCount, 0) AS OpenCount, ISNULL(x.OverdueCount, 0) AS OverdueCount,
                   ISNULL(x.DueSoonCount, 0) AS DueSoonCount, ISNULL(x.EvidenceIncompleteCount, 0) AS EvidenceIncompleteCount
            {Scoped}
            LEFT JOIN sem.fnPartnershipObligations(@from, @to, @asOf, @horizon) x ON x.PartnershipAgreementKey = a.PartnershipAgreementKey
            WHERE {Filters}
            ORDER BY a.AgreementCode
            """, args, cancellationToken: ct))).ToList();

        var obligations = (await conn.QueryAsync<ObligationFact>(new CommandDefinition($"""
            SELECT a.PublicId AS AgreementId, o.ObligationCode AS Code, o.ObligationName AS Name, o.DueDate, o.ObligationStatusCode AS StatusCode, o.EvidenceStatusCode, o.InternalOwnerRoleCode AS OwnerRoleCode
            {Scoped}
            JOIN dw.FactPartnershipObligation o ON o.PartnershipAgreementKey = a.PartnershipAgreementKey
            WHERE {Filters}
            ORDER BY a.AgreementCode, o.DueDate, o.ObligationCode
            """, args, cancellationToken: ct))).ToList();

        return new PartnershipFacts(agreements, obligations);
    }
}
