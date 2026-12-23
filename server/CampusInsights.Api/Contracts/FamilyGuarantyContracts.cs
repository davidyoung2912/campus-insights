namespace CampusInsights.Api.Contracts;

/// <summary>The current record of the matched obligation. No key.</summary>
public sealed record FamilyGuarantyRecordData(
    string SourceReference, string CoveredLabel, decimal? LimitAmount, DateOnly EffectiveDate, DateOnly EndDate, string State, string StateLabel, string Summary);

/// <summary>One dated record from the simulated source; earlier ones are kept.</summary>
public sealed record FamilyGuarantyChangeData(
    int Version, string KindLabel, DateTime RecordedUtc, string CoveredLabel, decimal? LimitAmount, DateOnly EffectiveDate, DateOnly EndDate, bool Current);

public sealed record FamilyGuarantyData(
    string Match, string MatchText, string? PropertyName, FamilyGuarantyRecordData? Record, IReadOnlyList<FamilyGuarantyChangeData> Changes, string Note, DateOnly? AsOf = null);

/// <summary>One thing the signed-in guarantor did, with its receipt where there is one.</summary>
public sealed record FamilyGuarantyHistoryItem(string Kind, string Label, DateTime OccurredAtUtc, string? ReceiptCode);

public sealed record FamilyGuarantyHistoryData(IReadOnlyList<FamilyGuarantyHistoryItem> Items, string Note);
