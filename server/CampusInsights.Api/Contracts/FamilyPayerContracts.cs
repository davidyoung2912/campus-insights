namespace CampusInsights.Api.Contracts;

/// <summary>The payer's authority: the basis, what it covers and when it ends. State is ACTIVE, ENDED or UPCOMING; Record is null when none is recorded. No key.</summary>
public sealed record FamilyPayerAuthorityData(string? PropertyName, FamilyPayerAuthorityRecordData? Record, IReadOnlyList<string> Scope, string Note, DateOnly? AsOf = null);

public sealed record FamilyPayerAuthorityRecordData(string SourceReference, string Basis, DateOnly EffectiveDate, DateOnly ExpiryDate, string State, string StateLabel);

/// <summary>One payment of the person's own. Status is PENDING, SUCCEEDED, DECLINED, REVERSED or APPLIED as the source reports it.</summary>
public sealed record FamilyPaymentData(
    string TransactionReference, string ChargeTitle, string? StatementReference, decimal Amount, string Status, string StatusLabel, string? ReceiptReference, string? NextStep,
    DateTime CreatedAtUtc, DateTime UpdatedAtUtc);

public sealed record FamilyPaymentsData(string Currency, DateTime AsOfUtc, IReadOnlyList<FamilyPaymentData> Payments, string Note);

/// <summary>An autopay mandate. It holds no payment detail and nothing runs from it.</summary>
public sealed record FamilyAutopayData(decimal LimitAmount, DateOnly EndDate, DateTime StartedAtUtc, bool Lapsed);

public sealed record FamilyAutopayViewData(FamilyAutopayData? Mandate, bool CanSet, DateOnly? AuthorityEnds, decimal MaxLimit, string Note);

public sealed record SetFamilyAutopayRequest(decimal? LimitAmount, DateOnly? EndDate);

public sealed record FamilyReminderCategoryData(string Code, string Title, string Explanation, bool Enabled, string Channel, DateTime? ChangedAtUtc);

public sealed record FamilyRemindersData(IReadOnlyList<FamilyReminderCategoryData> Categories, IReadOnlyList<FamilyChannelData> Channels, IReadOnlyList<FamilyContactLogData> WouldSend, string Note);

public sealed record FamilyPayerCasesData(IReadOnlyList<FamilyCaseTopicData> Topics, IReadOnlyList<FamilyCaseData> Cases, IReadOnlyList<string> TransactionReferences, string Note);

public sealed record CreateFamilyPayerCaseRequest(string? TopicCode, string? Message, string? TransactionReference);

public sealed record FamilyBillingAnswersData(IReadOnlyList<FamilyAnswerData> Answers, string Note);
