namespace CampusInsights.Api.Contracts;

// The community assistant's workspace (LVP5). No resident is named anywhere: events and check-ins are counts, and a concern is a routing record with no free text.
public sealed record AssistantChoiceData(string Code, string Label);
public sealed record AssistantAssignmentData(string Role, DateOnly Start, DateOnly End, int DaysLeft, bool OnDuty, IReadOnlyList<string> EndsWith);
public sealed record AssistantShiftData(Guid Id, DateOnly Date, string Time, string Role, bool Acknowledged, string? Request);
public sealed record AssistantCoverData(string Name, DateOnly Date, string Time, string Role);
public sealed record AssistantStepData(Guid Id, string Text, bool Done);
public sealed record AssistantDutyData(Guid Id, string Title, string Purpose, string Place, DateOnly Due, string DueTime, string Safety, string Escalation, bool EvidenceRequired, string State,
    bool Overdue, string? Blocked, IReadOnlyList<AssistantStepData> Steps);
public sealed record AssistantEventStepData(string Code, string Phase, string Label, bool Done, string? Exception);
public sealed record AssistantEventData(Guid Id, string Title, string Place, DateOnly Date, string Time, bool Today, int Going, int? Capacity, int Attended, string? Code, DateTime? CodeExpiresUtc,
    IReadOnlyList<AssistantEventStepData> Steps);
public sealed record AssistantAreaData(string Code, string Label, IReadOnlyList<AssistantChoiceData> Items);
public sealed record AssistantInspectionData(Guid Id, string Area, DateTime AtUtc, IReadOnlyList<string> Failed, string? Note, string? Photo, string? FiledReference);
public sealed record AssistantTemplateData(string Code, string Title, string Body);
public sealed record AssistantAnnouncementData(Guid Id, string Title, string Body, string Audience, string State, DateTime AtUtc);
public sealed record AssistantConcernCategoryData(string Code, string Label, string RouteTo);
public sealed record AssistantConcernData(Guid Id, string Category, string Place, string Urgency, bool Danger, string RouteTo, DateTime AtUtc);
public sealed record AssistantHandoffData(Guid Id, string Priority, string Text, string From, string? AcknowledgedBy, bool CanAcknowledge, DateTime AtUtc);
public sealed record AssistantTrainingData(string Course, string Version, DateOnly? Completed, DateOnly? Expires, string State, string? ValidatedBy, bool Certification);

public sealed record AssistantWorkspaceData(string PropertyName, string StaffName, AssistantAssignmentData Assignment, IReadOnlyList<AssistantShiftData> Shifts, IReadOnlyList<AssistantCoverData> Team,
    IReadOnlyList<AssistantDutyData> Duties, IReadOnlyList<AssistantEventData> Events, int ListVersion, IReadOnlyList<AssistantAreaData> Areas, IReadOnlyList<AssistantChoiceData> Photos,
    IReadOnlyList<AssistantInspectionData> Inspections, IReadOnlyList<AssistantTemplateData> Templates, IReadOnlyList<AssistantChoiceData> Audiences, IReadOnlyList<AssistantAnnouncementData> Announcements,
    IReadOnlyList<AssistantConcernCategoryData> ConcernCategories, IReadOnlyList<AssistantChoiceData> Places, IReadOnlyList<AssistantChoiceData> ConcernUrgencies, IReadOnlyList<AssistantConcernData> Concerns,
    IReadOnlyList<AssistantHandoffData> Handoffs, IReadOnlyList<AssistantTrainingData> Training, IReadOnlyList<AssistantChoiceData> ShiftRequestKinds, IReadOnlyList<AssistantChoiceData> Priorities, string Note);

public sealed record AssistantShiftRequestRequest(string? Kind, string? Note);
public sealed record CompleteAssistantDutyRequest(string? EvidenceReference);
public sealed record EscalateAssistantDutyRequest(string? Note);
public sealed record SetAssistantEventStepRequest(bool Done, string? Exception);
public sealed record AddAssistantInspectionRequest(string? Area, int ListVersion, IReadOnlyList<string>? Passed, IReadOnlyList<string>? Failed, string? Note, string? PhotoCode);
public sealed record AddAssistantAnnouncementRequest(string? Template, string? Audience);
public sealed record AddAssistantConcernRequest(string? Category, string? Place, string? Urgency, bool Danger);
public sealed record AddAssistantHandoffRequest(string? Priority, string? Text);

/// <summary>A resident's own event check-in with the code staff show at the event.</summary>
public sealed record EventCheckInRequest(string? Code);
public sealed record EventCheckInData(string Message);
