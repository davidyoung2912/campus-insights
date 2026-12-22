namespace CampusInsights.Api.Contracts;

public sealed record TourDayChoice(string Code, string Label);
public sealed record TourDayDate(DateOnly Date, string Label, int Count);
public sealed record TourDaySlot(Guid PropertyId, string PropertyName, string StartTime, string TimeLabel, int Capacity, int Booked, string? HostName);
public sealed record TourDayOutcome(bool Attended, string? Shown, string? Questions, string? InterestLabel, string? ReasonLabel, bool FollowUpRequested, string? Impression);
public sealed record TourDayEvent(string Kind, string Label, string Resource, DateTime AtUtc);
public sealed record TourDayCredential(string Masked, string WindowText, string State, string StateLabel, IReadOnlyList<TourDayEvent> Events, string EventSummary);
public sealed record TourDayCheck(string Code, string Label, bool Passed, string Detail);
public sealed record TourDayMessage(string KindLabel, string Channel, DateTime AtUtc, string Delivery);

/// <summary>One booked tour. <c>Contact</c> is the least needed to greet and reach the visitor: a masked address, and the phone only when they chose phone.</summary>
public sealed record TourDayTour(
    Guid Id, Guid PropertyId, string PropertyName, string GivenName, string Contact, string FollowUp, DateOnly Date, string DayLabel, string TimeLabel, int PartySize, string? AccessNeed, string? HostName,
    string MeetingPoint, string Status, string StatusLabel, IReadOnlyList<string> Flags, DateTime? ArrivedAtUtc, int? ArrivedParty, bool WalkIn, bool CanCheckIn, bool CanRecord, TourDayOutcome? Outcome,
    TourDayCredential? Credential, IReadOnlyList<TourDayCheck> Eligibility, bool CanIssue, IReadOnlyList<TourDayMessage> Messages, IReadOnlyList<string> CanMessage, bool CanMove);

public sealed record TourDayStop(string Kind, string Name, string Points, bool NeedsLiveCheck, string? Closed, string? Alternative);
public sealed record TourDayReadiness(bool Passed, IReadOnlyList<string> Failed, string? SubstituteUnit, string? Note, string By, DateTime AtUtc);
public sealed record TourDayCloseout(int Attended, int NoShow, int Cancelled, int Moved, int Unrecorded, int OpenExceptions, int FollowUps, int CredentialsToCheck, string? ClosedBy, DateTime? ClosedAtUtc, string? Note, bool CanClose);
public sealed record TourDayProperty(
    Guid PropertyId, string Name, string? MeetingPoint, string? AccessText, string? EmergencyText, int? RouteVersion, DateOnly? ReviewedOn, bool SelfGuided, IReadOnlyList<TourDayStop> Stops,
    IReadOnlyList<string> Units, IReadOnlyList<string> Hosts, TourDayReadiness? Readiness, TourDayCloseout Closeout);
public sealed record TourDayException(Guid Id, Guid TourId, string GivenName, string PropertyName, DateOnly Date, string ReasonLabel, string? Note, string Owner, bool Mine, bool Open, string? Resolution, DateTime CreatedAtUtc);

public sealed record TourDay(
    DateOnly Date, string DayLabel, DateOnly Today, IReadOnlyList<TourDayDate> Dates, IReadOnlyList<TourDayTour> Tours, IReadOnlyList<TourDayTour> Missed, IReadOnlyList<TourDaySlot> Capacity,
    IReadOnlyList<TourDayProperty> Properties, IReadOnlyList<TourDayException> Exceptions, IReadOnlyList<TourDayChoice> ReadinessItems, IReadOnlyList<TourDayChoice> Interests,
    IReadOnlyList<TourDayChoice> NoShowReasons, IReadOnlyList<TourDayChoice> ExceptionReasons, IReadOnlyList<TourDayChoice> MessageKinds, string CredentialNote, string Note);

public sealed record TourCheckInRequest(string? Method, string? Value, int? PartySize);
public sealed record TourWalkInRequest(Guid? PropertyId, string? GivenName, string? Email, string? Phone, string? FollowUp, int? PartySize, bool Consent);
public sealed record TourHostRequest(string? HostName);
public sealed record TourOutcomeRequest(bool? Attended, string? Shown, string? Questions, string? Interest, string? Reason, bool FollowUpRequested, string? Impression);
public sealed record TourCredentialRequest(string? Action);
public sealed record TourReadinessRequest(Guid? PropertyId, DateOnly? Date, IReadOnlyList<string>? Failed, string? SubstituteUnit, string? Note);
public sealed record TourMessageRequest(string? Kind);
public sealed record TourMoveRequest(DateOnly? SlotDate, string? StartTime);
public sealed record TourExceptionRequest(string? Reason, string? Note);
public sealed record TourExceptionCloseRequest(string? Resolution);
public sealed record TourCloseoutRequest(Guid? PropertyId, DateOnly? Date, string? Note);

/// <summary>The prospect's own view of self-guided eligibility for their upcoming tours (LE01-09).</summary>
public sealed record SelfGuidedTour(string PropertyName, string DayLabel, string TimeLabel, IReadOnlyList<TourDayCheck> Checks, bool Eligible, string? Masked, string? CredentialStateLabel);
public sealed record SelfGuidedData(IReadOnlyList<SelfGuidedTour> Tours, IReadOnlyList<string> Steps, string Fallback, string Note);
