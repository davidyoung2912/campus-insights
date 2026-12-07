namespace CampusInsights.Api.Contracts;

// Property structure (Phase 16 part E): lifecycle, parties, sites, targets, contacts and documents of one property. Public ids only.

public sealed record LifecycleEntry(string StateCode, DateOnly EffectiveStartDate, DateOnly? EffectiveEndDate, string? Note, string RecordedBy, bool InEffect);
public sealed record PropertyParty(string RoleCode, string Name, string? RelationshipCode, decimal? OwnershipPercent, DateOnly EffectiveStartDate, DateOnly? EffectiveEndDate, bool InEffect, bool NameRestricted);
public sealed record PropertySiteData(string SiteName, string SiteTypeCode, int BedCount, decimal? DistanceToCampusKm);
public sealed record PropertyTargetData(Guid TargetId, string AcademicYearCode, string MetricCode, string MetricName, string Unit, decimal TargetValue, string StatusCode, string ProposedByName,
    DateTime ProposedAtUtc, string? DecidedByName, DateTime? DecidedAtUtc, string? DecisionNote, bool CanDecide);
public sealed record PropertyContactData(string RoleCode, string Name, string EmailAddress);
public sealed record PropertyDocumentData(string DocumentTypeCode, string Title, string ReferenceCode, DateOnly DocumentDate, DateOnly? ValidToDate, bool Expired);

public sealed record PropertyStructureData(Guid PropertyId, string PropertyCode, string PropertyName, DateOnly AsOfDate, string ConfigurationCode, int BedCapacity, bool SiteBedsReconcile,
    string? CurrentLifecycleState, IReadOnlyList<LifecycleEntry> Lifecycle, IReadOnlyList<PropertyParty> Parties, IReadOnlyList<PropertySiteData> Sites,
    IReadOnlyList<PropertyTargetData> Targets, IReadOnlyList<PropertyContactData> Contacts, IReadOnlyList<PropertyDocumentData> Documents);

public sealed record LifecycleChangeRequest(string? StateCode, DateOnly? EffectiveDate, string? Note);
public sealed record TargetProposalRequest(string? AcademicYearCode, string? MetricCode, decimal? TargetValue);
public sealed record TargetDecisionRequest(string? Note);
