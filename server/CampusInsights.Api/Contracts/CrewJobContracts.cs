namespace CampusInsights.Api.Contracts;

/// <summary>One clarification on a job. Side is VENDOR or PROPERTY. The sender is a given name only; the note is short and holds no contact.</summary>
public sealed record CrewJobMessageData(string Side, string SenderGivenName, string Topic, string TopicTitle, string? Note, DateTime SentAtUtc);

/// <summary>
/// One job: the offer of a work order to the company. Place is the property and unit code, never a resident. State is OFFERED, ACCEPTED, DECLINED or EXPIRED, worked out on read.
/// Every can-flag is decided by the server and, when false, says why in the matching block text. FieldState is the visit on site (NOT_STARTED, ARRIVED, BLOCKED or COMPLETED, CRW3); CanWork says this person works it.
/// </summary>
public sealed record CrewJobData(
    Guid Id, string WorkOrderCode, string PropertyName, string? UnitCode, string CategoryCode, string CategoryTitle, string PriorityCode, string Summary,
    DateOnly WindowDate, string WindowCode, string WindowLabel, DateOnly OfferedUntil, string State, string StateLabel, string? DeclineReasonCode, string? DeclineReason,
    Guid? AssignedToId, string? AssignedTo, bool AssignedToYou, bool PropertyApproved,
    bool CanAccept, string? AcceptBlock, bool CanDecline, bool CanAssign, string? AssignBlock, bool CanAsk, string? AskBlock,
    string FieldState, string FieldLabel, bool CanWork, IReadOnlyList<CrewJobMessageData> Messages, string? ReplyNote = null);

public sealed record CrewChoiceData(string Code, string Title);

public sealed record CrewAssignableWorkerData(Guid Id, string GivenName, string RoleName);

/// <summary>The signed-in vendor person's work queue. Jobs a person may not see are never sent. AssignableWorkers is empty unless the role may assign.</summary>
public sealed record CrewJobsData(
    string RoleCode, string RoleName, DateOnly AsOfDate, int WaitingCount, int AcceptedCount, int EndedCount, bool CanBeOffered, string? BlockReason,
    IReadOnlyList<CrewJobData> Jobs, IReadOnlyList<CrewChoiceData> DeclineReasons, IReadOnlyList<CrewChoiceData> Questions, IReadOnlyList<CrewAssignableWorkerData> AssignableWorkers,
    int MaxNoteLength, string Note);

/// <summary>ReasonCode is one of the fixed decline reasons.</summary>
public sealed record DeclineCrewJobRequest(string? ReasonCode);

/// <summary>WorkerId is a worker's public id from the same company.</summary>
public sealed record AssignCrewJobRequest(Guid? WorkerId);

/// <summary>Topic is a fixed question topic; Note is optional (required for OTHER), short, and holds no email address or phone number.</summary>
public sealed record AskCrewJobRequest(string? Topic, string? Note);
