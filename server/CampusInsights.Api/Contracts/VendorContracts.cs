namespace CampusInsights.Api.Contracts;

/// <summary>A property the company is approved for. ApprovedUntil is empty when the approval has no end. No key.</summary>
public sealed record VendorCoverageData(string PropertyName, DateOnly? ApprovedUntil, bool Approved);

/// <summary>A compliance document: a reference code and an end date, never the document. State is VALID, ENDING_SOON, EXPIRED or MISSING.</summary>
public sealed record VendorDocumentData(string Code, string Title, string? ReferenceCode, DateOnly? ExpiryDate, string State, string StateLabel, bool Required);

/// <summary>One person on the company roster. A given name only, never a surname or contact. CanBeAssigned and BlockReason are decided by the server.</summary>
public sealed record VendorWorkerData(
    Guid Id, string GivenName, string RoleCode, string RoleName, string State, string StateLabel, DateOnly? ClearedUntil, bool CanBeAssigned, string? BlockReason, bool IsYou);

/// <summary>The signed-in vendor person's own company. Workers is empty for a role that sees only itself; Documents is empty except for the administrator; You is the person's own row.</summary>
public sealed record CrewCompanyData(
    string RoleCode, string RoleName, string CompanyName, string CompanyState, string CompanyStateLabel, bool CanBeAssigned, string? BlockReason,
    IReadOnlyList<string> Categories, IReadOnlyList<VendorCoverageData> Coverage, IReadOnlyList<VendorWorkerData> Workers, IReadOnlyList<VendorDocumentData> Documents,
    VendorWorkerData? You, DateOnly AsOfDate, string Note);

/// <summary>A company as the platform administrator sees it: every worker and document, and the state the rules work out.</summary>
public sealed record VendorAdminData(
    Guid Id, string Name, string StoredStatus, string State, string StateLabel, IReadOnlyList<string> Categories, IReadOnlyList<VendorCoverageData> Coverage,
    IReadOnlyList<VendorWorkerData> Workers, IReadOnlyList<VendorDocumentData> Documents);

public sealed record VendorDirectoryData(DateOnly AsOfDate, IReadOnlyList<VendorAdminData> Vendors);

/// <summary>Status is ACTIVE or SUSPENDED. EXPIRED follows from dates and cannot be set.</summary>
public sealed record SetVendorStatusRequest(string? Status);
