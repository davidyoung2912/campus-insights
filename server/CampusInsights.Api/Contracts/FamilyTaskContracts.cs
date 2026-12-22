namespace CampusInsights.Api.Contracts;

/// <summary>One task a family relationship is asked to do. The title and explanation are plain words from the rules; State is DONE, OVERDUE, DUE_SOON or OPEN. No key.</summary>
public sealed record FamilyTaskData(
    Guid Id, string Code, string Title, string Explanation, DateOnly DueDate, string State, int? DaysLeft, string? DocumentCode, DateTime? CompletedAtUtc);

/// <summary>A document the relationship is a party to: a status and a reference code, never the document. CanSign and CanProvideProof are decided by the server.</summary>
public sealed record FamilyDocumentData(
    Guid Id, string Code, string Title, string Explanation, string Status, string StatusLabel, string? ReferenceCode, DateOnly? ExpiryDate, bool CanSign, bool CanProvideProof,
    string? Requirement, string? ExpiryReminder, string? ReceiptCode, DateTime? SubmittedAtUtc);

public sealed record FamilyTasksData(
    string RelationshipCode, string RelationshipName, string? PropertyName, DateOnly AsOfDate, IReadOnlyList<FamilyTaskData> Tasks, IReadOnlyList<FamilyDocumentData> Documents, string Note);

public sealed record SubmitInsuranceProofRequest(string? ReferenceCode, DateOnly? ExpiryDate);

/// <summary>What the simulated signing page returns. The reference is a demonstration value; nothing was sent to a signing provider.</summary>
public sealed record FamilySignResult(Guid Id, string Status, string ConfirmationReference, bool Simulated);
