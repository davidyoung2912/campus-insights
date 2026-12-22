namespace CampusInsights.Api.Contracts;

public sealed record FamilyMilestoneData(string Code, string Title, string State);

/// <summary>Move-in milestones, only when the resident shares them.</summary>
public sealed record FamilyProgressData(bool Shared, IReadOnlyList<FamilyMilestoneData> Milestones, string Note);

public sealed record FamilyAppointmentData(DateOnly Date, int StartMinute);

public sealed record FamilyArrivalData(string? PropertyName, IReadOnlyList<FamilyNoticeData> Notices, bool AppointmentShared, FamilyAppointmentData? Appointment, string Note);

/// <summary>A task the resident gave this person. State is DONE, OVERDUE, DUE_SOON or OPEN.</summary>
public sealed record FamilySupportTaskData(Guid Id, string Code, string Title, string Instruction, DateOnly DueDate, string State, bool Acknowledged, DateTime? CompletedAtUtc);

public sealed record FamilySupportTasksData(bool Shared, IReadOnlyList<FamilySupportTaskData> Tasks, string Note);

public sealed record FamilyContactCategoryData(string Code, string Title, string Explanation, bool Enabled, string Channel, DateTime? ChosenAtUtc);

public sealed record FamilyChannelData(string Code, string Label);

public sealed record FamilyContactLogData(string Text, string Channel);

/// <summary>The supporter's own choices, the building notices they subscribed to and what would be sent. Nothing is sent.</summary>
public sealed record FamilyContactData(
    IReadOnlyList<FamilyContactCategoryData> Categories, IReadOnlyList<FamilyChannelData> Channels, IReadOnlyList<FamilyNoticeData> Notices, IReadOnlyList<FamilyContactLogData> WouldSend, string Note);

public sealed record FamilyContactChangeRequest(bool? Enabled, string? Channel);

public sealed record FamilyCaseTopicData(string Code, string Label);

public sealed record FamilyCaseData(string Reference, string TopicLabel, string Message, string Status, string? Answer, DateTime CreatedAtUtc, DateTime? AnsweredAtUtc, string? TransactionReference = null);

public sealed record FamilyCasesData(IReadOnlyList<FamilyCaseTopicData> Topics, IReadOnlyList<FamilyCaseData> Cases, string Note);

public sealed record CreateFamilyCaseRequest(string? TopicCode, string? Message);

public sealed record FamilyAnswerData(string Code, string Question, string Answer, string Basis, bool Available);

public sealed record FamilyAnswersData(IReadOnlyList<FamilyAnswerData> Answers, string Note);

/// <summary>A task the resident may assign.</summary>
public sealed record FamilyTaskChoiceData(string Code, string Title, string Instruction);

/// <summary>A task the resident has assigned, on their Family access page.</summary>
public sealed record FamilyAssignedTaskData(Guid Id, Guid ShareId, string Title, DateOnly DueDate, string Status, bool Acknowledged);

public sealed record AssignFamilyTaskRequest(string? TaskCode, DateOnly? DueDate);
