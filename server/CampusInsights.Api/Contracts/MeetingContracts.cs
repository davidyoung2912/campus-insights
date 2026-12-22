namespace CampusInsights.Api.Contracts;

public sealed record MeetingPerson(Guid Id, string Name, bool IsFacilitator);
public sealed record MeetingTopicData(Guid Id, string Title, string Source, string State, string? Route, int CarriedCount, string AddedByName);
public sealed record MeetingSuggestionData(string Source, Guid SubjectId, string Title, string Route);
public sealed record MeetingActionData(Guid Id, string Title, DateOnly? DueDate, string? OwnerName, bool Late);
public sealed record MeetingDetail(Guid PackId, string Title, DateOnly NextMeetingDate, bool IsOwner, bool CanRun, IReadOnlyList<MeetingPerson> Attendees,
    IReadOnlyList<MeetingTopicData> Topics, IReadOnlyList<MeetingSuggestionData> Suggestions, IReadOnlyList<MeetingActionData> Actions, IReadOnlyList<DecisionPerson> People);

public sealed record MeetingAttendeesRequest(IReadOnlyList<Guid>? AttendeeIds, Guid? FacilitatorId);
public sealed record MeetingTopicRequest(string? Title, string? Source, Guid? SubjectId, string? State);
public sealed record MeetingTopicStateRequest(string? State);
public sealed record MeetingTopicOrderRequest(IReadOnlyList<Guid>? TopicIds);
