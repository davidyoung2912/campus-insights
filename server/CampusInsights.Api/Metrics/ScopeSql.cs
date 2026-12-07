namespace CampusInsights.Api.Metrics;

/// <summary>
/// The scope join every analytic read starts from: the caller's allowed properties (<c>app.fnAllowedProperty</c>), so an out-of-scope property is never read,
/// then the optional public-id narrowing. Aliases: p property, a allowed, r region, m market, c campus. Parameters: @userKey, @now, @regionId, @marketId, @campusId, @propertyId.
/// </summary>
internal static class ScopeSql
{
    public const string AllowedJoins = """
        JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
        JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
        JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
        JOIN dw.DimCampus c ON c.CampusKey = p.PrimaryCampusKey
        """;

    public const string ScopedProperties = "FROM dw.DimProperty p\n" + AllowedJoins;

    public const string Filters = """
        p.IsActive = 1
          AND (@regionId IS NULL OR r.PublicId = @regionId) AND (@marketId IS NULL OR m.PublicId = @marketId)
          AND (@campusId IS NULL OR c.PublicId = @campusId) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
        """;
}
