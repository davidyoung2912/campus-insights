namespace CampusInsights.Api.Contracts;

/// <summary>One answer with its monthly rent today (null for moving out).</summary>
public sealed record RenewalOptionData(string Code, string Label, string Description, decimal? MonthlyRent);

public sealed record RenewalReasonData(string Code, string Label);

public sealed record RenewalDecisionData(string Answer, string AnswerLabel, decimal? MonthlyRent, string? Reason, DateOnly DecidedOn);

public sealed record RenewalOfferTermsData(DateOnly OfferedOn, DateOnly EarlyBy, int EarlyDaysLeft, DateOnly ClosesOn, int DaysLeft, decimal CurrentRent, decimal EarlyRent,
    decimal StandardRent, int TermMonths, DateOnly NewTermStarts);

/// <summary>Status is NONE (no offer), OPEN, DECIDED (answered, still open to change) or CLOSED.</summary>
public sealed record LivingRenewalData(string Status, RenewalOfferTermsData? Offer, IReadOnlyList<RenewalOptionData> Options, RenewalDecisionData? Decision, bool CanDecide,
    IReadOnlyList<RenewalReasonData> ExitReasons, string Wording, string WordingVersion, string Note);

public sealed record RenewalDecisionRequest(string Answer, string? Reason, bool Confirmed, string? WordingVersion);

public sealed record RenewalMemberData(string Name, bool IsMe, bool Answered);

public sealed record LivingRenewalGroupData(bool HasHousehold, IReadOnlyList<RenewalMemberData> People, int Answered, int Total, string Note);

public sealed record RenewalCountData(string Code, string Label, int Count);

/// <summary>What residents have said about renewing, as counts for the scope only: no resident, home or property is named.</summary>
public sealed record RenewalIntentionsData(int Total, IReadOnlyList<RenewalCountData> Answers, IReadOnlyList<RenewalCountData> ExitReasons, string Note);
