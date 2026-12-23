using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>The money, document and move-in rows of one guarantor and one payer (by user key), for the Family tools (TA3). Nothing changes.</summary>
public sealed class FakeFamilyOwnStores : IFamilyMoneyStore, IFamilyWorkStore, IFamilyMoveInStore
{
    public long GuarantorKey { get; set; }
    public long PayerKey { get; set; }
    public long EmergencyKey { get; set; }
    /// <summary>A supporter and a delegate have a relationship but none of these tabs, so the services refuse them.</summary>
    public long SupporterKey { get; set; }
    public long DelegateKey { get; set; }

    private FamilyRelationshipRow? Relationship(long userKey) =>
        userKey == GuarantorKey ? new FamilyRelationshipRow { PublicId = Guid.NewGuid(), RelationshipCode = "GUARANTOR", PropertyName = "Harborstone" }
        : userKey == PayerKey ? new FamilyRelationshipRow { PublicId = Guid.NewGuid(), RelationshipCode = "PAYER", PropertyName = "Harborstone", PayerExpiryDate = new DateTime(2035, 12, 31) }
        : userKey == EmergencyKey ? new FamilyRelationshipRow { PublicId = Guid.NewGuid(), RelationshipCode = "EMERGENCY", PropertyName = "Harborstone" }
        : userKey == SupporterKey ? new FamilyRelationshipRow { PublicId = Guid.NewGuid(), RelationshipCode = "SUPPORTER", PropertyName = "Harborstone" }
        : userKey == DelegateKey ? new FamilyRelationshipRow { PublicId = Guid.NewGuid(), RelationshipCode = "DELEGATE", PropertyName = "Harborstone" }
        : null;

    Task<FamilyMoneyRows?> IFamilyMoneyStore.LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(Relationship(userKey) is { } r ? new FamilyMoneyRows(r, [new FamilyChargeRow { PublicId = Guid.NewGuid(), ChargeCode = "PARKING_PERMIT", Amount = 220m, DueDate = new DateTime(2026, 3, 10), StatusCode = "DUE" }]) : null);

    public Task<bool> PayAsync(long userKey, Guid relationshipId, Guid chargeId, string confirmationReference, string transactionReference, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);

    public Task<bool> DeclineAsync(long userKey, Guid relationshipId, Guid chargeId, string transactionReference, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);

    Task<FamilyWorkRows?> IFamilyWorkStore.LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(Relationship(userKey) is { } r ? new FamilyWorkRows(r,
            [new FamilyTaskRow { PublicId = Guid.NewGuid(), TaskCode = "GUARANTY_SIGN", DueDate = new DateTime(2026, 3, 9), StatusCode = "OPEN" }],
            [new FamilyDocumentRow { PublicId = Guid.NewGuid(), DocumentCode = "INSURANCE_PROOF", StatusCode = "SUBMITTED", ExpiryDate = new DateTime(2026, 12, 31) }]) : null);

    public Task<bool> SignAsync(long userKey, Guid? relationshipId, Guid documentId, string confirmationReference, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);

    public Task<bool> SubmitProofAsync(long userKey, Guid? relationshipId, Guid documentId, string referenceCode, DateOnly expiry, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);

    Task<FamilyMoveInRows?> IFamilyMoveInStore.LoadAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(Relationship(userKey) is { } r ? new FamilyMoveInRows(r,
            [new FamilyNoticeRow { PublicId = Guid.NewGuid(), KindCode = "EMERGENCY", Title = "Water off", Body = "Until noon.", PostedUtc = nowUtc }],
            [new FamilyChecklistRow { ItemCode = "SAVE_CONTACT", StatusCode = "OPEN" }], new Dictionary<string, bool>()) : null);

    public Task<bool> CompleteAsync(long userKey, Guid relationshipId, string itemCode, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);

    public Task<bool> SetPreferenceAsync(long userKey, Guid relationshipId, string category, bool enabled, DateTime nowUtc, CancellationToken ct) => Task.FromResult(false);
}
