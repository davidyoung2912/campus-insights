namespace CampusInsights.Api.Contracts;

// The roommate's workspace (LVP3). Members are numbered within the household; no member has an id of their own, and nothing of a lease, balance or message appears.
public sealed record HouseholdMemberData(int No, string Name, string Role, bool IsMe, string? Intro);
public sealed record HouseholdNoteData(string By, string Text, DateTime AtUtc);
public sealed record HouseholdTaskData(Guid Id, string Title, int? AssigneeNo, string? Assignee, DateOnly? Due, bool Done, bool Private, bool Mine, IReadOnlyList<HouseholdNoteData> Notes);
public sealed record HouseholdRequestData(Guid Id, string SharedBy, string Category, string Status, DateOnly Reported);
public sealed record HouseholdBookingData(Guid Id, string SharedBy, string Amenity, DateOnly Date, string Time, string? Reply);
public sealed record HouseholdArrivalData(string Name, bool IsMe, DateOnly? Date, string? When);
public sealed record HouseholdMyArrivalData(DateOnly? Date, string? Window, bool Shared);
public sealed record HouseholdObservationData(string AreaCode, string Area, string? Condition, string? Note, string? PhotoCode);
public sealed record HouseholdChoiceData(string Code, string Label);
public sealed record HouseholdGuideData(string Arrival, string Parking, string Loading, string Services, DateOnly ReviewedOn);
public sealed record HouseholdNoticeData(string Category, string Title, string Body, DateOnly Posted);
public sealed record HouseholdSharingData(bool Shared, string? Intro);
public sealed record HouseholdLogData(string Action, DateTime AtUtc);

/// <summary><c>State</c> is ACTIVE or LEFT. After leaving, every list is empty.</summary>
public sealed record HouseholdWorkspaceData(string State, string HomeLabel, string PropertyName, string Basis, DateOnly Since,
    IReadOnlyList<HouseholdMemberData> Members, IReadOnlyList<HouseholdTaskData> Tasks, IReadOnlyList<HouseholdRequestData> Requests, IReadOnlyList<HouseholdBookingData> Bookings,
    IReadOnlyList<HouseholdArrivalData> Arrivals, HouseholdMyArrivalData MyArrival, IReadOnlyList<HouseholdObservationData> Observations, HouseholdGuideData? Guide,
    IReadOnlyList<HouseholdNoticeData> Notices, HouseholdSharingData Sharing, IReadOnlyList<HouseholdLogData> Log,
    IReadOnlyList<HouseholdChoiceData> Windows, IReadOnlyList<HouseholdChoiceData> Photos, string Note);

public sealed record AddHouseholdTaskRequest(string? Title, int? AssigneeNo, DateOnly? Due, bool Private);
public sealed record AddHouseholdNoteRequest(string? Text);
public sealed record SaveHouseholdArrivalRequest(DateOnly? Date, string? Window, bool Shared);
public sealed record SaveHouseholdObservationRequest(string? Condition, string? Note, string? PhotoCode);
public sealed record ReplyHouseholdBookingRequest(bool Coming);
public sealed record SaveHouseholdCardRequest(bool Shared, string? Intro);
