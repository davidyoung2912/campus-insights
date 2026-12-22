using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One guarantor (by user key) with a matched obligation and one change to it (FAM9).</summary>
public sealed class FakeFamilyGuarantorStore : IFamilyGuarantorStore
{
    public long GuarantorKey { get; set; }

    public Task<GuarantorContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(userKey == GuarantorKey
        ? new GuarantorContext { RelationshipKey = 8001, ResidentProfileKey = 8002, PropertyName = "Harborstone" }
        : null);

    public Task<IReadOnlyList<GuarantyVersionRow>> VersionsAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct) => Task.FromResult<IReadOnlyList<GuarantyVersionRow>>(
        [Version(2, "CHANGE", 11400m), Version(1, "ORIGINAL", 12000m)]);

    public Task<IReadOnlyList<GuarantorActionRow>> HistoryAsync(long userKey, long relationshipKey, long residentProfileKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<GuarantorActionRow>>(
        [new GuarantorActionRow { Kind = "PROOF", Code = "INSURANCE_PROOF", PublicId = Guid.NewGuid(), OccurredAtUtc = DateTime.UtcNow }]);

    private static GuarantyVersionRow Version(int no, string kind, decimal limit) => new()
    {
        VersionNo = no, KindCode = kind, MatchCode = "MATCHED", SourceReference = "GTY-TEST-1", CoveredCode = "RENT_AND_FEES", LimitAmount = limit,
        EffectiveDate = new DateTime(2026, 1, 1), EndDate = new DateTime(2035, 12, 31), RecordedUtc = new DateTime(2026, 1, no),
    };
}
