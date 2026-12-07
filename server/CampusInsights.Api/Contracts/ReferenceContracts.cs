namespace CampusInsights.Api.Contracts;

// Reference data the screens filter by. Every id is a public GUID; counts are business measures over the caller's scope only.

public sealed record Region(Guid RegionId, string RegionCode, string RegionName, int PropertyCount, int BedCapacity);

public sealed record Market(Guid MarketId, string MarketCode, string MarketName, Guid RegionId, string? RegionName);

public sealed record University(Guid UniversityId, string? UniversityCode, string UniversityName);

public sealed record Campus(Guid CampusId, string? CampusCode, string CampusName, Guid UniversityId, string? UniversityName, Guid? MarketId, string? CalendarProfileCode);

public sealed record PropertySummary(Guid PropertyId, string PropertyCode, string PropertyName, Guid RegionId, string? RegionName, Guid MarketId, string? MarketName,
    Guid? CampusId, string? CampusName, string? PropertyTypeCode, string? ArchetypeCode, string? OperatingStageCode, int BedCapacity, int? RentableBeds, string? CurrencyCode);

public sealed record PropertyRelationship(string Name, string TypeCode, DateOnly StartDate, DateOnly? EndDate);

public sealed record PropertyDetail(PropertySummary Property, string? TimeZone, DateOnly? OpenedDate, DateOnly? StabilizedDate,
    IReadOnlyList<PropertyRelationship> ManagementRelationships, IReadOnlyList<PropertyRelationship> CampusRelationships, DataFreshness? DataFreshness);

public sealed record InventorySummary(Guid PropertyId, DateOnly AsOfDate, int TotalBedCapacity, int RentableBeds, int? OfflineBeds, int? PhysicalOccupiedBeds,
    int? LeasedBeds, int? AvailableBeds, int? ReadyVacantBeds, decimal? PhysicalOccupancyPct, decimal? LeasedOccupancyPct);

public sealed record AcademicYear(Guid AcademicYearId, string AcademicYearCode, string? AcademicYearName, DateOnly StartDate, DateOnly EndDate);

public sealed record AcademicTerm(Guid AcademicTermId, string AcademicTermCode, string? AcademicTermName, Guid? AcademicYearId, string? AcademicYearCode, Guid CampusId,
    string? CampusName, string TermTypeCode, DateOnly StartDate, DateOnly EndDate, DateOnly? MoveInDate, DateOnly? MoveOutDate, DateOnly? PaceAnchorDate);

public sealed record MetricDefinition(string MetricCode, string MetricName, string? DomainCode, string DefinitionText, string? FormulaText, string UnitCode,
    string? AggregationRule, string? OwnerRoleCode, string? CertificationStatusCode, string DefinitionVersion);

public sealed record FilterContextData(IReadOnlyList<Region> Regions, IReadOnlyList<Market> Markets, IReadOnlyList<PropertySummary> Properties,
    IReadOnlyList<AcademicYear> AcademicYears, IReadOnlyList<AcademicTerm> AcademicTerms, Guid? DefaultAcademicYearId, Guid? DefaultAcademicTermId);
