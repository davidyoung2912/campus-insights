namespace CampusInsights.Api.Contracts;

// Exceptions, actions and notifications (Phase 7a). Public GUIDs and names only: no internal key appears in any of these shapes.

// ExceptionSummary and ActionSummary are shared with the dashboards (DashboardContracts.cs).

public sealed record ExceptionDetail(Guid ExceptionId, string ExceptionCode, string ExceptionTypeCode, string SeverityCode, string StatusCode, Guid? PropertyId, string? PropertyName,
    string? MetricCode, string Title, string? Description, decimal? EstimatedExposure, string? CurrencyCode, DateTime DetectedAtUtc, DateTime? ResolvedAtUtc,
    IReadOnlyList<string> EvidenceLinks, IReadOnlyList<ActionSummary> Actions,
    string? RuleCode = null, string? RuleName = null, DateOnly? PeriodMonthStartDate = null, decimal? ObservedValue = null, decimal? ThresholdValue = null, string? OwnerName = null);

/// <summary>A drafted action for a rule's exception. Nothing is created until a person saves it.</summary>
public sealed record ExceptionPlan(string Title, string Details, DateOnly DueDate, IReadOnlyList<string> Steps, string Watch, string? ReviewCode, Guid? OwnerUserId, string? OwnerName);

public sealed record ActionItem(Guid ActionId, string ActionCode, Guid? ExceptionId, Guid? PropertyId, string? PropertyName, Guid? AssignedToUserId, string? AssignedToName,
    Guid CreatedByUserId, string Title, string? Description, string PriorityCode, string StatusCode, DateOnly? DueDate, DateTime CreatedAtUtc, DateTime? CompletedAtUtc, bool IsOverdue,
    string? InitiativeCode = null, string? PlanGoal = null, decimal? ExpectedOutcomeAmount = null, decimal? ActualOutcomeAmount = null, string? OutcomeNote = null, Guid? ReportId = null, string? AnalysisAddress = null);

/// <summary>Open actions in scope (not completed or cancelled) and how many of them are past their due date on the as-of date.</summary>
public sealed record ActionCounts(int Open, int Overdue);

public sealed record ActionComment(Guid CommentId, Guid ActionId, string? AuthorName, string CommentText, DateTime CreatedAtUtc);

public sealed record Notification(Guid NotificationId, string TypeCode, string Title, string Summary, string? TargetRoute, Guid? RelatedEntityId, bool IsRead, DateTime CreatedAtUtc,
    DateTime? ReadAtUtc);

public sealed record ExceptionCreateRequest(string? ExceptionTypeCode, string? SeverityCode, Guid? PropertyId, Guid? ProjectId, string? MetricCode, string? Title, string? Description,
    decimal? EstimatedExposure, string? CurrencyCode);

/// <summary>A null field means "no change". <c>Note</c> is kept in the audit event, not on the exception.</summary>
public sealed record ExceptionUpdateRequest(string? StatusCode, string? Note);

/// <summary><c>InitiativeCode</c>, <c>PlanGoal</c> and <c>ExpectedOutcomeAmount</c> link the action to a business-plan initiative and the financial outcome it is expected to deliver (ACT-006). The amount is in the property's currency.</summary>
public sealed record ActionCreateRequest(string? Title, string? Description, string? PriorityCode, DateOnly? DueDate, Guid? AssignedToUserId, Guid? PropertyId, Guid? ProjectId, Guid? ExceptionId,
    string? InitiativeCode = null, string? PlanGoal = null, decimal? ExpectedOutcomeAmount = null, Guid? ReportId = null, string? AnalysisAddress = null);

/// <summary>A null field means "no change". A due date or assignee cannot be cleared in this release; reassign or set a new date.</summary>
/// <summary><c>ActualOutcomeAmount</c> and <c>OutcomeNote</c> record the realised result and are accepted only in the request that completes the action (ACT-007).</summary>
public sealed record ActionUpdateRequest(string? Title, string? Description, string? PriorityCode, string? StatusCode, DateOnly? DueDate, Guid? AssignedToUserId,
    string? InitiativeCode = null, string? PlanGoal = null, decimal? ExpectedOutcomeAmount = null, decimal? ActualOutcomeAmount = null, string? OutcomeNote = null);

public sealed record ActionCommentRequest(string? CommentText);

/// <summary>Someone an action at a property can be assigned to: an active user who can see that property. Public id and display name only.</summary>
public sealed record ActionAssignee(Guid UserId, string DisplayName);
