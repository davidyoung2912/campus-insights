namespace CampusInsights.Api.Contracts;

public sealed record FloorPlanPricing(string FloorPlanCode, string FloorPlanName, int Bedrooms, int TotalBeds, decimal? CurrentRate, decimal? NextRate, decimal? CompLow, decimal? CompAverage, decimal? CompHigh,
    decimal? PremiumPercent, decimal? LastYearLeasedPercent, decimal? NextYearSignedPercent, string PositionCode, DateOnly? SoldOutDate = null, decimal? ProjectedFillPercent = null);
public sealed record RateChangeData(Guid RateChangeId, string FloorPlanCode, string FloorPlanName, decimal CurrentRate, decimal ProposedRate, string ReasonCode, string StatusCode,
    string RequestedByName, DateTime RequestedAtUtc, string? DecidedByName, bool CanDecide, bool CanWithdraw);
public sealed record ConcessionData(Guid ConcessionId, string? FloorPlanName, string ProgramName, decimal AmountPerBed, int BedCap, int BedsUsed, DateOnly StartDate, DateOnly? EndDate, string StatusCode, bool OverCap);
public sealed record PricingData(Guid PropertyId, string PropertyName, string? CurrencyCode, string CurrentYearName, string NextYearName, decimal? PropertySignedPercent,
    IReadOnlyList<FloorPlanPricing> FloorPlans, IReadOnlyList<RateChangeData> RateChanges, IReadOnlyList<ConcessionData> Concessions, bool CanPropose, string Basis, IReadOnlyList<ChartWidget>? Charts = null);

public sealed record RateChangeRequest(Guid? PropertyId, string? FloorPlanCode, decimal? ProposedRate, string? ReasonCode);
public sealed record DecisionRequest(bool? Approve);
public sealed record ConcessionRequest(Guid? PropertyId, string? ProgramName, decimal? AmountPerBed, int? BedCap);
