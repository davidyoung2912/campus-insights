using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Contracts;

// Governance and operations (Phase 16 part C). Codes, names and counts only: no internal key appears in any of these shapes.

public sealed record ServiceNoticeData(Guid NoticeId, string SeverityCode, string Title, string Body, string? RunbookCode, DateTime StartsAtUtc, DateTime? EndsAtUtc, DateTime? ResolvedAtUtc, bool IsActive);
public sealed record ServiceNoticeListData(IReadOnlyList<ServiceNoticeData> Items);
public sealed record ServiceNoticeCreateRequest(string? SeverityCode, string? Title, string? Body, string? RunbookCode, DateTime? StartsAtUtc, DateTime? EndsAtUtc);

public sealed record FreshnessClassData(string ClassCode, string ClassName, int MaxAgeHours);

/// <summary>A dataset with its owner, steward and custodian (GOV-001) and its freshness against the class limit or its own critical limit (OPS-002).</summary>
public sealed record DatasetGovernanceData(string DatasetCode, string SourceCode, string BusinessOwnerRoleCode, string DataStewardRoleCode, string TechnicalCustodianRoleCode,
    string FreshnessClassCode, int? CriticalStaleHours, DateTime LastRefreshAtUtc, string StatusCode, double AgeHours, int LimitHours, string LimitSource, bool IsOverdue);
public sealed record DataGovernanceData(IReadOnlyList<DatasetGovernanceData> Datasets, IReadOnlyList<FreshnessClassData> Classes, int OverdueCount);
public sealed record FreshnessClassUpdateRequest(string? ClassName, int? MaxAgeHours);
/// <summary>A null field means no change. <c>ClearCriticalStaleHours</c> removes the dataset's own limit so the class limit applies again.</summary>
public sealed record DatasetGovernanceUpdateRequest(string? FreshnessClassCode, int? CriticalStaleHours, bool? ClearCriticalStaleHours, string? BusinessOwnerRoleCode, string? DataStewardRoleCode, string? TechnicalCustodianRoleCode);

public sealed record CertificationCalendarItem(string MetricCode, string MetricName, string DomainCode, string CertificationStatusCode, string OwnerRoleCode, string StewardRoleCode,
    string CustodianRoleCode, DateOnly? LastReviewedOn, int ReviewCycleDays, DateOnly? NextReviewOn, int? DaysUntilDue, string ReviewStatusCode);
public sealed record CertificationCalendarData(IReadOnlyList<CertificationCalendarItem> Items, int Overdue, int DueSoon, int NeverReviewed);
/// <summary>A null field means no change.</summary>
public sealed record MetricGovernanceUpdateRequest(string? OwnerRoleCode, string? StewardRoleCode, string? CustodianRoleCode, int? ReviewCycleDays);

public sealed record AssumptionData(string AssumptionCode, string AreaCode, string Statement, string SourceDocument, string StatusCode, string OwnerRoleCode, DateOnly? ReviewedOn);
public sealed record AssumptionListData(IReadOnlyList<AssumptionData> Items, int Assumed, int Verified, int Retired);
public sealed record AssumptionUpdateRequest(string? StatusCode);

public sealed record GlossaryTermData(string Term, string Definition, string? MetricCode, IReadOnlyList<string> Synonyms);
public sealed record GlossaryData(IReadOnlyList<GlossaryTermData> Items);

public sealed record LineageItem(string MetricCode, string MetricName, string DomainCode, IReadOnlyList<string> Datasets, IReadOnlyList<string> SourceSystems,
    IReadOnlyList<string> WarehouseObjects, IReadOnlyList<string> SemanticObjects, bool Documented);
public sealed record LineageData(IReadOnlyList<LineageItem> Items, int Undocumented);

public sealed record SourceContractListData(IReadOnlyList<SourceContract> Items);

public sealed record MappingData(Guid MappingId, string MappingTypeCode, string SourceCode, string SourceValue, string TargetCode, DateOnly EffectiveStartDate, DateOnly? EffectiveEndDate,
    string ApprovalStatusCode, bool InEffect);
public sealed record MappingListData(DateOnly AsOfDate, IReadOnlyList<MappingData> Items);
public sealed record MappingCreateRequest(string? MappingTypeCode, string? SourceCode, string? SourceValue, string? TargetCode, DateOnly? EffectiveStartDate);
public sealed record MappingEndRequest(DateOnly? EffectiveEndDate);

/// <summary>Quality results rolled up. The pass rate is passed over results, a ratio of sums, and is null when there are no results.</summary>
public sealed record ScorecardRow(string Key, string Label, int Results, int Passed, int Warned, int Failed, double? PassRatePct);
/// <summary>Which warehouse domains have data within the coverage window for a property (a live completeness check, not a stored result).</summary>
public sealed record PropertyCoverageRow(Guid PropertyId, string PropertyName, DateOnly? LatestOccupancy, DateOnly? LatestPace, DateOnly? LatestFinance, DateOnly? LatestReceivable,
    int DomainsCovered, int DomainsExpected, string StatusCode);
public sealed record ScorecardData(DateOnly AsOfDate, int CoverageWindowDays, IReadOnlyList<ScorecardRow> ByDomain, IReadOnlyList<ScorecardRow> BySource, IReadOnlyList<ScorecardRow> ByPeriod,
    IReadOnlyList<PropertyCoverageRow> Properties);
