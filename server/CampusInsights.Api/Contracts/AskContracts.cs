namespace CampusInsights.Api.Contracts;

public sealed record AskKindData(string Code, string Label, IReadOnlyList<AskChoiceData> Choices);
public sealed record AskChoiceData(string Code, string Label);
public sealed record AskData(string Label, string? Choice, string? Note, string Status, DateOnly AskedOn);
public sealed record ResidentAsksData(IReadOnlyList<AskKindData> Kinds, IReadOnlyList<AskData> Asks);
public sealed record CreateAskRequest(string? Kind, string? Choice, string? Note);
public sealed record CreateGroupEnquiryRequest(Guid PropertyId, string? Organisation, int Beds, DateOnly ArrivalDate);
public sealed record LeadLostRequest(string? Reason);
/// <summary>A technician records on a job that a unit was treated (TREATMENT) or needs something replaced (FURNITURE_ORDER).</summary>
public sealed record CreateCrewUnitRecordRequest(string? Kind, string? Note);
public sealed record LateOpeningData(string PropertyName, DateOnly PlannedOpenDate, int UnitsLate, int SignedBeds);
public sealed record ListingFeeData(string Label, decimal MonthlyAmount);
