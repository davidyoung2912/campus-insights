namespace CampusInsights.Api.Contracts;

/// <summary>One charge a family relationship may see. Amount is in dollars; State is PAID, OVERDUE, DUE_SOON or DUE; CanPay is decided by the server. No key.</summary>
public sealed record FamilyChargeData(
    Guid Id, string Code, string Title, string Explanation, decimal Amount, DateOnly DueDate, string State, int? DaysLeft, DateTime? PaidAtUtc, string? ConfirmationReference, bool CanPay);

public sealed record FamilyChargesData(
    string RelationshipCode, string RelationshipName, string? PropertyName, DateOnly AsOfDate, string Currency, decimal BalanceDue, IReadOnlyList<FamilyChargeData> Charges, string Note);

/// <summary>What the simulated payment page returns once the authority confirms. The reference is a demonstration value; nothing was sent to a payment provider.</summary>
public sealed record FamilyPayResult(Guid Id, string Status, string ConfirmationReference, decimal Amount, string Currency, bool Simulated);
