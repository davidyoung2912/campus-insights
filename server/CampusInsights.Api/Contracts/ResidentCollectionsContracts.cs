namespace CampusInsights.Api.Contracts;

public sealed record ResidentAgingBucket(string BucketCode, decimal Amount, int Accounts);
public sealed record RollRateData(string FromBucketCode, string ToBucketCode, int Accounts);
public sealed record CollectionCurvePoint(DateOnly DueDate, decimal Billed, decimal? ByDay5Percent, decimal? ByDay30Percent, decimal? ToDatePercent);
public sealed record CollectionAccountData(Guid AccountId, string AccountCode, string UnitCode, bool HasGuarantor, decimal PastDue, int OldestDays, string? StageCode, DateOnly? PromiseDate, decimal? PromiseAmount,
    bool PromiseBroken, decimal? PendingWriteOff);
public sealed record WriteOffData(Guid WriteOffId, string AccountCode, decimal Amount, string ReasonCode, string RequestedByName, DateTime RequestedAtUtc, bool CanDecide);
public sealed record ResidentCollectionsData(Guid PropertyId, string PropertyName, string? CurrencyCode, DateOnly AsOfDate, decimal OpenBalance, decimal PastDue, int AccountsPastDue, int AccountCount, int BrokenPromises,
    IReadOnlyList<ResidentAgingBucket> Aging, IReadOnlyList<RollRateData> RollRates, IReadOnlyList<CollectionCurvePoint> Curve, IReadOnlyList<CollectionAccountData> Worklist, int WorklistTotal,
    IReadOnlyList<WriteOffData> WriteOffs, string Basis, IReadOnlyList<ChartWidget>? Charts = null);

public sealed record CollectionCaseRequest(string? StageCode, DateOnly? PromiseDate, decimal? PromiseAmount);
public sealed record WriteOffRequestBody(decimal? Amount, string? ReasonCode);
