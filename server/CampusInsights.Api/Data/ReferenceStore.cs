using CampusInsights.Api.Contracts;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed record PropertyQuery(Guid? RegionId, Guid? MarketId, Guid? CampusId, int Skip, int Take, string OrderBy);

/// <summary>
/// Reference reads. Every query that touches properties, or anything derived from them, joins <c>app.fnAllowedProperty(@userKey, @now)</c>, so the caller's scope is
/// applied in the SQL WHERE and an out-of-scope row is simply never returned. Public GUIDs from the caller are resolved to internal keys only inside these queries.
/// </summary>
public interface IReferenceStore
{
    Task<IReadOnlyList<Region>> RegionsAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<Market>> MarketsAsync(long userKey, DateTime now, Guid? regionId, CancellationToken ct);
    Task<IReadOnlyList<University>> UniversitiesAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<Campus>> CampusesAsync(long userKey, DateTime now, Guid? marketId, CancellationToken ct);
    Task<(IReadOnlyList<PropertySummary> Items, int Total)> PropertiesAsync(long userKey, DateTime now, PropertyQuery query, CancellationToken ct);
    /// <summary>Null when the property does not exist or is outside the caller's scope (the two are indistinguishable by design).</summary>
    Task<PropertyDetail?> PropertyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct);
    Task<InventorySummary?> InventoryAsync(long userKey, DateTime now, Guid propertyId, DateOnly? asOf, CancellationToken ct);
    Task<IReadOnlyList<AcademicYear>> AcademicYearsAsync(long userKey, DateTime now, CancellationToken ct);
    Task<IReadOnlyList<AcademicTerm>> AcademicTermsAsync(long userKey, DateTime now, Guid? academicYearId, Guid? campusId, CancellationToken ct);
    Task<IReadOnlyList<MetricDefinition>> MetricDefinitionsAsync(string? domainCode, CancellationToken ct);
    Task<MetricDefinition?> MetricDefinitionAsync(string metricCode, CancellationToken ct);
    Task<DataFreshness> FreshnessAsync(string datasetCode, CancellationToken ct);
}

public sealed class DapperReferenceStore(IDbConnectionFactory db) : IReferenceStore
{
    /// <summary>Allow-listed ORDER BY fragments; the caller's sort text is only ever a key into this map, never concatenated.</summary>
    public static readonly IReadOnlyDictionary<string, string> PropertyOrders = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["propertyName:asc"] = "p.PropertyName ASC, p.PropertyCode ASC",
        ["propertyName:desc"] = "p.PropertyName DESC, p.PropertyCode ASC",
        ["propertyCode:asc"] = "p.PropertyCode ASC",
        ["propertyCode:desc"] = "p.PropertyCode DESC",
        ["regionName:asc"] = "r.SortOrder ASC, p.PropertyName ASC, p.PropertyCode ASC",
        ["bedCapacity:desc"] = "p.TotalBedCapacity DESC, p.PropertyCode ASC",
        ["bedCapacity:asc"] = "p.TotalBedCapacity ASC, p.PropertyCode ASC",
    };

    private const string PropertySelect = """
        SELECT p.PublicId AS PropertyId, p.PropertyCode, p.PropertyName, r.PublicId AS RegionId, r.RegionName, m.PublicId AS MarketId, m.MarketName,
               c.PublicId AS CampusId, c.CampusName, p.PropertyTypeCode, p.ArchetypeCode, p.OperatingStageCode,
               p.TotalBedCapacity AS BedCapacity, p.TargetRentableBeds AS RentableBeds, cur.CurrencyCode
        FROM dw.DimProperty p
        JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
        JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
        JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
        JOIN dw.DimCampus c ON c.CampusKey = p.PrimaryCampusKey
        JOIN ref.Currency cur ON cur.CurrencyId = p.CurrencyId
        """;

    public async Task<IReadOnlyList<Region>> RegionsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<Region>(new CommandDefinition("""
            SELECT r.PublicId AS RegionId, r.RegionCode, r.RegionName, COUNT(*) AS PropertyCount, SUM(p.TotalBedCapacity) AS BedCapacity
            FROM dw.DimRegion r
            JOIN dw.DimProperty p ON p.RegionKey = r.RegionKey
            JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
            GROUP BY r.PublicId, r.RegionCode, r.RegionName, r.SortOrder
            ORDER BY r.SortOrder
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<Market>> MarketsAsync(long userKey, DateTime now, Guid? regionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<Market>(new CommandDefinition("""
            SELECT m.PublicId AS MarketId, m.MarketCode, m.MarketName, r.PublicId AS RegionId, r.RegionName
            FROM dw.DimMarket m
            JOIN dw.DimRegion r ON r.RegionKey = m.RegionKey
            WHERE (@regionId IS NULL OR r.PublicId = @regionId)
              AND EXISTS(SELECT 1 FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.MarketKey = m.MarketKey)
            ORDER BY r.SortOrder, m.MarketName
            """, new { userKey, now, regionId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<University>> UniversitiesAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<University>(new CommandDefinition("""
            SELECT u.PublicId AS UniversityId, u.UniversityCode, u.UniversityName
            FROM dw.DimUniversity u
            WHERE EXISTS(SELECT 1 FROM dw.DimCampus c JOIN dw.DimProperty p ON p.PrimaryCampusKey = c.CampusKey
                         JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE c.UniversityKey = u.UniversityKey)
            ORDER BY u.UniversityName
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<Campus>> CampusesAsync(long userKey, DateTime now, Guid? marketId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<Campus>(new CommandDefinition("""
            SELECT c.PublicId AS CampusId, c.CampusCode, c.CampusName, u.PublicId AS UniversityId, u.UniversityName, m.PublicId AS MarketId, c.CalendarProfileCode
            FROM dw.DimCampus c
            JOIN dw.DimUniversity u ON u.UniversityKey = c.UniversityKey
            JOIN dw.DimMarket m ON m.MarketKey = c.MarketKey
            WHERE (@marketId IS NULL OR m.PublicId = @marketId)
              AND EXISTS(SELECT 1 FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PrimaryCampusKey = c.CampusKey)
            ORDER BY c.CampusName
            """, new { userKey, now, marketId }, cancellationToken: ct))).ToList();
    }

    public async Task<(IReadOnlyList<PropertySummary> Items, int Total)> PropertiesAsync(long userKey, DateTime now, PropertyQuery q, CancellationToken ct)
    {
        const string filter = """
            WHERE (@regionId IS NULL OR r.PublicId = @regionId) AND (@marketId IS NULL OR m.PublicId = @marketId) AND (@campusId IS NULL OR c.PublicId = @campusId)
            """;
        await using var conn = await db.OpenAsync(ct);
        var p = new { userKey, now, regionId = q.RegionId, marketId = q.MarketId, campusId = q.CampusId, skip = q.Skip, take = q.Take };
        // q.OrderBy is one of the allow-listed fragments in PropertyOrders (checked by the caller), never user text.
        var items = (await conn.QueryAsync<PropertySummary>(new CommandDefinition(
            $"{PropertySelect} {filter} ORDER BY {q.OrderBy} OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY", p, cancellationToken: ct))).ToList();
        var total = await conn.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*)
            FROM dw.DimProperty p
            JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
            JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
            JOIN dw.DimMarket m ON m.MarketKey = p.MarketKey
            JOIN dw.DimCampus c ON c.CampusKey = p.PrimaryCampusKey
            WHERE (@regionId IS NULL OR r.PublicId = @regionId) AND (@marketId IS NULL OR m.PublicId = @marketId) AND (@campusId IS NULL OR c.PublicId = @campusId)
            """, p, cancellationToken: ct));
        return (items, total);
    }

    public async Task<PropertyDetail?> PropertyAsync(long userKey, DateTime now, Guid propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var summary = await c.QuerySingleOrDefaultAsync<PropertySummary>(new CommandDefinition(
            $"{PropertySelect} WHERE p.PublicId = @propertyId", new { userKey, now, propertyId }, cancellationToken: ct));
        if (summary is null) return null;
        // Resolved after the scope check above, inside this layer; the internal key never leaves it.
        var extra = await c.QuerySingleAsync<PropertyExtraRow>(new CommandDefinition(
            "SELECT PropertyKey, PropertyTimeZone, OpenedDate, StabilizedDate FROM dw.DimProperty WHERE PublicId = @propertyId", new { propertyId }, cancellationToken: ct));
        var management = (await c.QueryAsync<PropertyRelationship>(new CommandDefinition("""
            SELECT o.OrganizationName AS Name, bm.ManagementTypeCode AS TypeCode, bm.EffectiveStartDate AS StartDate, bm.EffectiveEndDate AS EndDate
            FROM dw.BridgePropertyManagement bm JOIN dw.DimOrganization o ON o.OrganizationKey = bm.OrganizationKey
            WHERE bm.PropertyKey = @key ORDER BY bm.EffectiveStartDate
            """, new { key = extra.PropertyKey }, cancellationToken: ct))).ToList();
        var campuses = (await c.QueryAsync<PropertyRelationship>(new CommandDefinition("""
            SELECT cm.CampusName AS Name, bc.RelationshipCode AS TypeCode, bc.EffectiveStartDate AS StartDate, bc.EffectiveEndDate AS EndDate
            FROM dw.BridgePropertyCampus bc JOIN dw.DimCampus cm ON cm.CampusKey = bc.CampusKey
            WHERE bc.PropertyKey = @key ORDER BY bc.IsPrimary DESC, cm.CampusName
            """, new { key = extra.PropertyKey }, cancellationToken: ct))).ToList();
        var freshness = await FreshnessAsync(c, "PROPERTY_MASTER", ct);
        return new PropertyDetail(summary, extra.PropertyTimeZone, ToDateOnly(extra.OpenedDate), ToDateOnly(extra.StabilizedDate), management, campuses, freshness);
    }

    public async Task<InventorySummary?> InventoryAsync(long userKey, DateTime now, Guid propertyId, DateOnly? asOf, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // DateKey is the date as YYYYMMDD, so "on or before" is a plain comparison on the fact.
        long? asOfKey = asOf is { } d ? d.Year * 10000L + d.Month * 100 + d.Day : null;
        return await c.QueryFirstOrDefaultAsync<InventorySummary>(new CommandDefinition("""
            SELECT TOP(1) p.PublicId AS PropertyId, d.DateValue AS AsOfDate, s.TotalBedCapacity, s.RentableBeds, s.OfflineBeds, s.PhysicalOccupiedBeds,
                   s.LeasedBeds, s.AvailableBeds, s.ReadyVacantBeds,
                   CAST(100.0 * s.PhysicalOccupiedBeds / NULLIF(s.RentableBeds, 0) AS DECIMAL(9,2)) AS PhysicalOccupancyPct,
                   CAST(100.0 * s.LeasedBeds / NULLIF(s.RentableBeds, 0) AS DECIMAL(9,2)) AS LeasedOccupancyPct
            FROM dw.DimProperty p
            JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey
            JOIN dw.FactPropertyOperatingSnapshot s ON s.PropertyKey = p.PropertyKey
            JOIN dw.DimDate d ON d.DateKey = s.SnapshotDateKey
            WHERE p.PublicId = @propertyId AND (@asOfKey IS NULL OR s.SnapshotDateKey <= @asOfKey)
            ORDER BY s.SnapshotDateKey DESC
            """, new { userKey, now, propertyId, asOfKey }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<AcademicYear>> AcademicYearsAsync(long userKey, DateTime now, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AcademicYear>(new CommandDefinition("""
            SELECT y.PublicId AS AcademicYearId, y.AcademicYearCode, y.AcademicYearName, y.StartDate, y.EndDate
            FROM dw.DimAcademicYear y
            WHERE EXISTS(SELECT 1 FROM dw.DimAcademicTerm t JOIN dw.DimProperty p ON p.PrimaryCampusKey = t.CampusKey
                         JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE t.AcademicYearKey = y.AcademicYearKey)
            ORDER BY y.StartDate
            """, new { userKey, now }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<AcademicTerm>> AcademicTermsAsync(long userKey, DateTime now, Guid? academicYearId, Guid? campusId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<AcademicTerm>(new CommandDefinition("""
            SELECT t.PublicId AS AcademicTermId, t.AcademicTermCode, t.AcademicTermName, y.PublicId AS AcademicYearId, y.AcademicYearCode, c.PublicId AS CampusId, c.CampusName,
                   t.TermTypeCode, t.StartDate, t.EndDate, t.MoveInDate, t.MoveOutDate, t.PaceAnchorDate
            FROM dw.DimAcademicTerm t
            JOIN dw.DimAcademicYear y ON y.AcademicYearKey = t.AcademicYearKey
            JOIN dw.DimCampus c ON c.CampusKey = t.CampusKey
            WHERE (@academicYearId IS NULL OR y.PublicId = @academicYearId) AND (@campusId IS NULL OR c.PublicId = @campusId)
              AND EXISTS(SELECT 1 FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) a ON a.PropertyKey = p.PropertyKey WHERE p.PrimaryCampusKey = t.CampusKey)
            ORDER BY t.StartDate, c.CampusName
            """, new { userKey, now, academicYearId, campusId }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<MetricDefinition>> MetricDefinitionsAsync(string? domainCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return (await c.QueryAsync<MetricDefinition>(new CommandDefinition("""
            SELECT MetricCode, MetricName, DomainCode, DefinitionText, FormulaText, UnitCode, AggregationRule, OwnerRoleCode, CertificationStatusCode, DefinitionVersion
            FROM ops.MetricDefinition WHERE (@domainCode IS NULL OR DomainCode = @domainCode)
            ORDER BY DomainCode, MetricCode
            """, new { domainCode }, cancellationToken: ct))).ToList();
    }

    public async Task<MetricDefinition?> MetricDefinitionAsync(string metricCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QueryFirstOrDefaultAsync<MetricDefinition>(new CommandDefinition("""
            SELECT TOP(1) MetricCode, MetricName, DomainCode, DefinitionText, FormulaText, UnitCode, AggregationRule, OwnerRoleCode, CertificationStatusCode, DefinitionVersion
            FROM ops.MetricDefinition WHERE MetricCode = @metricCode ORDER BY DefinitionVersion DESC
            """, new { metricCode }, cancellationToken: ct));
    }

    public async Task<DataFreshness> FreshnessAsync(string datasetCode, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await FreshnessAsync(c, datasetCode, ct);
    }

    private static async Task<DataFreshness> FreshnessAsync(System.Data.Common.DbConnection c, string datasetCode, CancellationToken ct)
    {
        var r = await c.QuerySingleOrDefaultAsync<FreshnessRow>(new CommandDefinition(
            "SELECT DataStatusCode, LastRefreshAtUtc, NextExpectedAtUtc FROM ops.DatasetRefresh WHERE DatasetCode = @datasetCode", new { datasetCode }, cancellationToken: ct));
        // No refresh record means the freshness is not known: say so rather than claim CURRENT.
        if (r is null) return new DataFreshness(DataStatuses.Unavailable, AffectedDatasets: [datasetCode], Message: "No refresh has been recorded for this dataset.");
        return new DataFreshness(r.DataStatusCode, DateTime.SpecifyKind(r.LastRefreshAtUtc, DateTimeKind.Utc), ExpectedRefreshUtc: r.NextExpectedAtUtc is { } n ? DateTime.SpecifyKind(n, DateTimeKind.Utc) : null);
    }

    private static DateOnly? ToDateOnly(DateTime? d) => d is { } v ? DateOnly.FromDateTime(v) : null;

    private sealed class PropertyExtraRow
    {
        public long PropertyKey { get; set; }
        public string PropertyTimeZone { get; set; } = "";
        public DateTime? OpenedDate { get; set; }
        public DateTime? StabilizedDate { get; set; }
    }

    private sealed class FreshnessRow
    {
        public string DataStatusCode { get; set; } = "";
        public DateTime LastRefreshAtUtc { get; set; }
        public DateTime? NextExpectedAtUtc { get; set; }
    }
}
