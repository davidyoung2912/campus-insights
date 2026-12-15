namespace CampusInsights.Api.Contracts;

/// <summary>One data product an agreement permits and the actions allowed on it. Codes and plain titles; no key.</summary>
public sealed record ConnectEntitlementData(string ProductCode, string ProductTitle, IReadOnlyList<string> ActionCodes, IReadOnlyList<string> ActionTitles);

/// <summary>A capital project attached to an agreement, by its business code and name.</summary>
public sealed record ConnectProjectData(string Code, string Name);

/// <summary>
/// One agreement as a partner (or the platform administrator) sees it. Entitlements and projects are empty when access is not in force, so nothing is shown that the agreement
/// does not currently permit; Reason says why. StoredStatus is the hand-set status, State what the rules work out from dates.
/// </summary>
public sealed record ConnectAgreementData(
    Guid Id, string OrganizationName, string AgreementCode, string UniversityName, string PropertyName, string StoredStatus, string State, string StateLabel, bool InForce, string? Reason,
    string AggregationLevel, string AggregationLevelTitle, DateOnly? EndDate, DateOnly NextReviewDate, DateOnly? LastReviewedOn,
    IReadOnlyList<ConnectEntitlementData> Entitlements, IReadOnlyList<ConnectProjectData> Projects);

/// <summary>The signed-in partner person's own organization and its agreements, narrowed by their role. ExcludedData lists what is never shared.</summary>
public sealed record ConnectAgreementsData(
    string RoleCode, string RoleName, string OrganizationName, DateOnly AsOfDate, IReadOnlyList<ConnectAgreementData> Agreements, IReadOnlyList<string> ExcludedData, string Note);

/// <summary>Every partner agreement, for the platform administrator.</summary>
public sealed record ConnectAgreementDirectoryData(DateOnly AsOfDate, IReadOnlyList<ConnectAgreementData> Agreements);

/// <summary>Status is ACTIVE or SUSPENDED. ENDED and the review states follow from dates and cannot be set.</summary>
public sealed record SetConnectStatusRequest(string? Status);

/// <summary>A count a partner may see. Value is null (and Suppressed true) when the figure would describe too small a group.</summary>
public sealed record ConnectCountData(int? Value, bool Suppressed);

/// <summary>One building of the property: beds only, each count subject to small-number suppression.</summary>
public sealed record ConnectBuildingData(string Code, string Name, ConnectCountData RentableBeds, ConnectCountData LeasedBeds, ConnectCountData VacantBeds);

/// <summary>
/// The read-only property summary under one agreement (CON2): counts of beds at the level the agreement names, never a resident. LeasedOccupancy is leased beds over rentable beds
/// (a ratio of sums) and is null when suppressed. Buildings is empty unless the agreement shows one property at a time. SnapshotDate is the date of the operating snapshot behind the totals.
/// </summary>
public sealed record ConnectPropertySummaryData(
    Guid AgreementId, string AgreementCode, string PropertyName, string AggregationLevel, string AggregationLevelTitle, DateOnly AsOfDate, DateOnly? SnapshotDate,
    ConnectCountData RentableBeds, ConnectCountData LeasedBeds, ConnectCountData VacantBeds, decimal? LeasedOccupancy,
    IReadOnlyList<ConnectBuildingData> Buildings, int SmallNumberFloor, string SuppressionNote, string Basis);

/// <summary>One agreed measure with its definition, source note, and its value. Value is null when HiddenReason is SUPPRESSED (too small to show) or NO_DATA (no snapshot). RefreshedOn is the snapshot date.</summary>
public sealed record ConnectScorecardMeasureData(string Code, string Name, string Unit, string Definition, string Source, decimal? Value, string? HiddenReason, DateOnly? RefreshedOn);

/// <summary>The live scorecard under one agreement (CON3): the agreed measures with definitions, source notes and refresh dates. Totals only, never a resident.</summary>
public sealed record ConnectScorecardData(
    Guid AgreementId, string AgreementCode, string PropertyName, DateOnly AsOfDate, DateOnly? SnapshotDate, IReadOnlyList<ConnectScorecardMeasureData> Measures,
    int SmallNumberFloor, string SuppressionNote);

/// <summary>An approved reporting package: figures frozen when it was made. ApprovedOn is the date of approval; nobody's name is shown to a partner.</summary>
public sealed record ConnectPackageData(Guid Id, string Title, DateOnly AsOfDate, DateOnly? SnapshotDate, DateOnly? ApprovedOn, IReadOnlyList<ConnectScorecardMeasureData> Measures);

/// <summary>The approved packages under one agreement, newest first. Drafts, packages waiting for approval and sent-back ones are never listed.</summary>
public sealed record ConnectPackagesData(Guid AgreementId, string AgreementCode, DateOnly AsOfDate, IReadOnlyList<ConnectPackageData> Packages, int SmallNumberFloor, string Note);

/// <summary>One package as Campus staff see it, in any status. CreatedByYou lets the screen hide Approve and Reject from the author; the server enforces it.</summary>
public sealed record ConnectStaffPackageData(
    Guid Id, string Title, DateOnly AsOfDate, DateOnly? SnapshotDate, string Status, string StatusLabel, string CreatedByName, DateOnly CreatedOn, DateOnly? SubmittedOn,
    string? DecidedByName, DateOnly? DecidedOn, string? DecisionNote, bool CreatedByYou, bool CanSubmit, IReadOnlyList<ConnectScorecardMeasureData> Measures);

/// <summary>A partner agreement in the staff user's scope with its packages. CanCreate is false (and Reason says why) when access is not in force or reporting packages are not permitted.</summary>
public sealed record ConnectStaffAgreementData(
    Guid AgreementId, string OrganizationName, string AgreementCode, string PropertyName, string State, string StateLabel, bool CanCreate, string? Reason,
    IReadOnlyList<ConnectStaffPackageData> Packages);

public sealed record ConnectStaffPackagesData(DateOnly AsOfDate, IReadOnlyList<ConnectStaffAgreementData> Agreements, string Note);

public sealed record CreateConnectPackageRequest(Guid? AgreementId, string? Title);

/// <summary>An optional note on a decision, at most 200 plain characters. Staff see it; a partner never does.</summary>
public sealed record DecideConnectPackageRequest(string? Note);
