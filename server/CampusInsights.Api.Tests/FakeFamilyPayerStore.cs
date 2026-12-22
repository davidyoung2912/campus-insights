using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One authorized payer (by user key) with an authority, one declined payment and no autopay (FAM10).</summary>
public sealed class FakeFamilyPayerStore : IFamilyPayerStore
{
    public long PayerKey { get; set; }
    private PayerAutopayRow? _autopay;

    public Task<PayerContext?> ContextAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(userKey == PayerKey
        ? new PayerContext { RelationshipKey = 8101, ResidentProfileKey = 8002, PropertyName = "Harborstone" }
        : null);

    public Task<PayerMandateRow?> MandateAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<PayerMandateRow?>(new PayerMandateRow
    {
        SourceReference = "PAUTH-TEST-1", BasisCode = "LEASE_PAYER_AUTHORIZATION", EffectiveDate = new DateTime(2026, 1, 1), ExpiryDate = new DateTime(2035, 12, 31),
    });

    public Task<IReadOnlyList<PayerChargeRow>> ChargesAsync(long residentProfileKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<PayerChargeRow>>(
        [new PayerChargeRow { ChargeCode = "PARKING_PERMIT", Amount = 220m, DueDate = new DateTime(2026, 1, 10), StatusCode = "DUE" }]);

    public Task<IReadOnlyList<PayerPaymentRow>> PaymentsAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<PayerPaymentRow>>(
        [new PayerPaymentRow { ReferenceCode = "TXN-TEST01", ChargeCode = "PARKING_PERMIT", ChargeStatusCode = "DUE", Amount = 220m, StatusCode = "DECLINED", CreatedAtUtc = new DateTime(2026, 1, 2), UpdatedAtUtc = new DateTime(2026, 1, 2) }]);

    public Task<PayerAutopayRow?> AutopayAsync(long relationshipKey, CancellationToken ct) => Task.FromResult(_autopay);

    public Task SetAutopayAsync(long relationshipKey, decimal limit, DateOnly endDate, DateTime nowUtc, CancellationToken ct)
    {
        _autopay = new PayerAutopayRow { LimitAmount = limit, EndDate = endDate.ToDateTime(TimeOnly.MinValue), StartedAtUtc = nowUtc };
        return Task.CompletedTask;
    }

    public Task<bool> EndAutopayAsync(long relationshipKey, DateTime nowUtc, CancellationToken ct)
    {
        var had = _autopay is not null;
        _autopay = null;
        return Task.FromResult(had);
    }

    public Task<IReadOnlyList<PayerCaseRow>> CasesAsync(long relationshipKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<PayerCaseRow>>([]);

    public Task<bool> AddCaseAsync(long relationshipKey, string reference, string topicCode, string message, string? transactionReference, int maxOpen, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(true);
}
