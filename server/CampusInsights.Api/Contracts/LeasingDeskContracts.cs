namespace CampusInsights.Api.Contracts;

public sealed record DeskChoice(string Code, string Label);

/// <summary>A lead in a list. The queue rank is null when nothing is waiting; the reason says which rule put it there.</summary>
public sealed record DeskLeadSummary(
    Guid Id, Guid PropertyId, string PropertyName, string GivenName, DateTime FirstAtUtc, DateTime LastAtUtc, IReadOnlyList<string> Sources, string FollowUp, string? Term, string? Owner, bool Mine,
    string? NextStep, DateOnly? NextDueOn, string? ApplicationStage, string? ApplicationStageLabel, bool Contacted, int? QueueRank, string? QueueReason);
public sealed record DeskMatchData(Guid LeadId, Guid OtherLeadId, string Name, string OtherName, string PropertyName, string Why, string? Decision);
public sealed record DeskColleagueData(Guid Id, string Name, IReadOnlyList<Guid> PropertyIds);
public sealed record DeskInbox(IReadOnlyList<DeskLeadSummary> Leads, IReadOnlyList<DeskMatchData> Matches, IReadOnlyList<DeskColleagueData> Colleagues, IReadOnlyList<DeskChoice> OwnerReasons, int ResponseHours, string Note);

public sealed record DeskFact(string Label, string Value, bool Verified);
public sealed record DeskTimelineItem(DateTime AtUtc, string Kind, string Title, string? Detail, string Source);
public sealed record DeskLeadCard(
    DeskLeadSummary Lead, string EmailShown, string? Phone, IReadOnlyList<DeskFact> Facts, string ConsentText, IReadOnlyList<string> AllowedChannels, bool MarketingOptIn,
    IReadOnlyList<DeskTimelineItem> Timeline, int Version, IReadOnlyList<DeskChoice> Channels, IReadOnlyList<DeskChoice> Categories, IReadOnlyList<DeskChoice> NextSteps,
    IReadOnlyList<DeskChoice> Outcomes, DateOnly Today, DateOnly LatestDueOn, string Note);

public sealed record DeskOwnerRequest(string? Action, Guid? ColleagueId, string? Reason);
public sealed record DeskMatchRequest(Guid? OtherLeadId, string? Decision);
public sealed record DeskInteractionRequest(Guid? RequestId, string? Channel, string? Direction, string? Category, string? Note);
public sealed record DeskNextStepRequest(string? Code, DateOnly? DueOn, int Version);
public sealed record DeskStepDoneRequest(string? Outcome, int Version);

public sealed record DeskShareCard(
    Guid PropertyId, string PropertyName, string PlanCode, string PlanName, IReadOnlyList<DeskChoice> Plans, decimal? MonthlyRatePerBed, DateOnly? RateAsOf, string RateBasis, string TermLabel,
    string AvailabilityLabel, int? OpenBeds, DateOnly? AvailabilityAsOf, string ConfidenceLabel, IReadOnlyList<string> CostNotes, string Note);
public sealed record DeskShareRequest(Guid? RequestId, string? PlanCode, string? Channel);

public sealed record DeskTourRow(Guid Id, Guid LeadId, Guid PropertyId, string PropertyName, string GivenName, DateOnly SlotDate, string DayLabel, string TimeLabel, int PartySize, string? AccessNeed, string? HostName, string Status, string StatusLabel, bool CanChange);
public sealed record DeskBookable(Guid LeadId, Guid PropertyId, string PropertyName, string GivenName);
public sealed record DeskTourBoard(IReadOnlyList<DeskTourRow> Tours, IReadOnlyList<DeskBookable> Leads, string Note);
public sealed record DeskBookTourRequest(DateOnly? SlotDate, string? StartTime, int? PartySize);
public sealed record DeskTourChangeRequest(string? Action, DateOnly? SlotDate, string? StartTime);

public sealed record DeskEscalation(
    Guid Id, string Kind, Guid? LeadId, string PropertyName, string From, string TopicLabel, string? Note, string ContactChoice, string? ApprovedAnswer, DateTime CreatedAtUtc, bool Handled,
    string? Reply, bool KnowledgeGap, string? HandledBy, bool Overdue);
public sealed record DeskEscalationList(IReadOnlyList<DeskEscalation> Items, string Note);
public sealed record DeskHandleRequest(string? Reply, bool KnowledgeGap);

public sealed record DeskActivityItem(DateTime AtUtc, string What, string LeadName, string PropertyName, string State, string Reference);
public sealed record DeskActivity(IReadOnlyList<DeskActivityItem> Items, string Note);

public sealed record DeskMeasure(string Code, string Title, decimal? Value, string Unit, int Numerator, int Denominator, string Basis, bool SmallSample);
public sealed record DeskQualityData(IReadOnlyList<DeskMeasure> Measures, int Owned, int OverdueSteps, int WaitingReply, int WindowDays, string Note);
