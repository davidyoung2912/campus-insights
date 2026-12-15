namespace CampusInsights.Api.Contracts;

/// <summary>One funnel measure: a ratio of sums, or UNAVAILABLE with no value when there is nothing to divide.</summary>
public sealed record FunnelMeasureData(string Code, string Title, string Unit, decimal? Value, int Numerator, int Denominator, string Status, string Basis);

/// <summary>The measures for the whole scope (no property id) or for one property.</summary>
public sealed record FunnelScorecardData(Guid? PropertyId, string Name, int Leads, bool SmallSample, IReadOnlyList<FunnelMeasureData> Measures);

public sealed record ProspectFunnelData(DateOnly From, DateOnly To, int WindowDays, int ResponseHours, FunnelScorecardData Overall, IReadOnlyList<FunnelScorecardData> Properties, string Note);

/// <summary>A new lead waiting for a person. First name and follow-up choice only: no address or number is shown.</summary>
public sealed record FunnelLeadWorkData(Guid LeadId, Guid PropertyId, string PropertyName, string GivenName, DateTime CreatedAtUtc, string FollowUp, bool Overdue);

/// <summary>A booked tour whose day has come and whose outcome nobody has recorded.</summary>
public sealed record FunnelTourWorkData(Guid BookingId, Guid PropertyId, string PropertyName, string GivenName, DateOnly SlotDate, string TimeLabel);

/// <summary>A question a prospect sent, waiting for a person. First name, topic and the short plain-words note only: no address or number is shown.</summary>
public sealed record FunnelQuestionWorkData(Guid QuestionId, Guid PropertyId, string PropertyName, string GivenName, string Topic, string TopicLabel, string? Note, DateTime CreatedAtUtc, string FollowUp, bool Overdue);

public sealed record LeasingFunnelWorkData(IReadOnlyList<FunnelLeadWorkData> Leads, IReadOnlyList<FunnelTourWorkData> Tours, IReadOnlyList<FunnelQuestionWorkData> Questions, int LeadsWaiting, int ToursWaiting, int QuestionsWaiting, string Note);

public sealed record RecordTourOutcomeRequest(string? Outcome);
