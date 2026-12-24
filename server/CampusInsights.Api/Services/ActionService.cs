using System.Text.RegularExpressions;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Domain.DataScope;
using CampusInsights.Api.Endpoints;

namespace CampusInsights.Api.Services;

/// <summary>The two lists, for callers that must not be able to change anything.</summary>
public interface IWorkReader
{
    Task<PagedData<ExceptionSummary>> ListExceptionsAsync(UserRecord user, ExceptionFilter filter, string? cursor, int? pageSize, CancellationToken ct);
    Task<PagedData<ActionItem>> ListActionsAsync(UserRecord user, ActionFilter filter, string? cursor, int? pageSize, CancellationToken ct);
}

/// <summary>One exception or action, for callers that must not be able to change anything.</summary>
public interface IWorkItemReader
{
    Task<ExceptionDetail> GetExceptionAsync(UserRecord user, Guid exceptionId, CancellationToken ct);
    Task<ActionItem> GetActionAsync(UserRecord user, Guid actionId, CancellationToken ct);
    Task<IReadOnlyList<ActionComment>> ListCommentsAsync(UserRecord user, Guid actionId, CancellationToken ct);
}

public interface IActionService : IWorkReader, IWorkItemReader
{
    Task<ExceptionPlan> GetExceptionPlanAsync(UserRecord user, Guid exceptionId, CancellationToken ct);
    Task<ExceptionDetail> CreateExceptionAsync(UserRecord user, ExceptionCreateRequest request, CancellationToken ct);
    Task<ExceptionDetail> UpdateExceptionAsync(UserRecord user, Guid exceptionId, ExceptionUpdateRequest request, CancellationToken ct);

    Task<ActionItem> CreateActionAsync(UserRecord user, ActionCreateRequest request, CancellationToken ct);
    Task<ActionItem> UpdateActionAsync(UserRecord user, Guid actionId, ActionUpdateRequest request, CancellationToken ct);
    Task<ActionComment> AddCommentAsync(UserRecord user, Guid actionId, ActionCommentRequest request, CancellationToken ct);
    Task<IReadOnlyList<ActionAssignee>> ListAssigneesAsync(UserRecord user, Guid propertyId, CancellationToken ct);

    Task<ActionCounts> CountActionsAsync(UserRecord user, Guid? regionId, Guid? propertyId, CancellationToken ct);

    Task<PagedData<Notification>> ListNotificationsAsync(UserRecord user, bool unreadOnly, string? cursor, int? pageSize, CancellationToken ct);
    Task<Notification> MarkNotificationReadAsync(UserRecord user, Guid notificationId, CancellationToken ct);
}

/// <summary>
/// The rules for exceptions and actions: who can see what (scope, applied in the store), which moves are allowed (<see cref="Lifecycle"/>), and an audit event for every
/// state change. Anyone with ACTIONS.WRITE who can see the property may create, assign, update, comment and close; the endpoint checks the permission, the store checks the
/// scope. An assignee has to be able to see the property too. Nothing here sees an internal key except the caller's own user id, which it only hands to the store.
/// </summary>
public sealed partial class ActionService(IActionStore store, IAuditLog audit, IClock clock, IResponsibilityStore? responsibility = null, IBlockerStore? blockers = null) : IActionService
{
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 100;


    private static string NewCode(string prefix) => $"{prefix}-M-{Guid.NewGuid():N}"[..16].ToUpperInvariant();

    // ---- exceptions ----

    public async Task<PagedData<ExceptionSummary>> ListExceptionsAsync(UserRecord user, ExceptionFilter f, string? cursor, int? pageSize, CancellationToken ct)
    {
        var (size, skip) = Page(cursor, pageSize);
        var filter = f with { Status = Upper(f.Status, Lifecycle.ExceptionStatuses, "status"), Severity = Upper(f.Severity, Lifecycle.Levels, "severity") };
        var (rows, total) = await store.ExceptionsAsync(user.Id, clock.UtcNow, filter, skip, size, ct);
        return new PagedData<ExceptionSummary>(rows.Select(ToSummary).ToList(), PageOf(size, skip, total));
    }

    public async Task<ExceptionDetail> GetExceptionAsync(UserRecord user, Guid exceptionId, CancellationToken ct)
    {
        var row = await store.ExceptionAsync(user.Id, clock.UtcNow, exceptionId, ct) ?? throw ApiException.NotFound();
        return await DetailAsync(user, row, ct);
    }

    public async Task<ExceptionPlan> GetExceptionPlanAsync(UserRecord user, Guid exceptionId, CancellationToken ct)
    {
        var row = await store.ExceptionAsync(user.Id, clock.UtcNow, exceptionId, ct) ?? throw ApiException.NotFound();
        var plan = RulePlans.For(row.RuleKindCode) ?? throw ApiException.NotFound();
        var title = row.PropertyName is null ? plan.Title : $"{plan.Title}: {row.PropertyName}";
        return new ExceptionPlan(title, $"{row.Title}. Watch afterwards: {plan.Watch}.", Today().AddDays(plan.DueDays), plan.Steps, plan.Watch, plan.ReviewCode, row.OwnerUserId, row.OwnerName);
    }

    public async Task<ExceptionDetail> CreateExceptionAsync(UserRecord user, ExceptionCreateRequest r, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        if (r.ProjectId is not null) errors["projectId"] = ["Project exceptions are not supported yet."];
        if (r.PropertyId is null) errors["propertyId"] = ["A property is required."];
        var type = r.ExceptionTypeCode?.Trim().ToUpperInvariant();
        if (type is null || !Lifecycle.ExceptionTypes.Contains(type)) errors["exceptionTypeCode"] = [$"Use one of {string.Join(", ", Lifecycle.ExceptionTypes.Order())}."];
        var severity = r.SeverityCode?.Trim().ToUpperInvariant();
        if (severity is null || !Lifecycle.Levels.Contains(severity)) errors["severityCode"] = [$"Use one of {string.Join(", ", Lifecycle.Levels)}."];
        var title = r.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 180) errors["title"] = ["A title of 1 to 180 characters is required."];
        if (r.Description is { Length: > 1000 }) errors["description"] = ["At most 1000 characters."];
        var metric = string.IsNullOrWhiteSpace(r.MetricCode) ? null : r.MetricCode.Trim().ToUpperInvariant();
        if (metric is { Length: > 40 }) errors["metricCode"] = ["At most 40 characters."];
        if (r.EstimatedExposure is < 0 or > 1_000_000_000_000m) errors["estimatedExposure"] = ["Use an amount from 0 to 1,000,000,000,000."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        var now = clock.UtcNow;
        var id = await store.CreateExceptionAsync(user.Id, now, new NewException(NewCode("EXC"), type!, severity!, r.PropertyId!.Value, metric, title!, Clean(r.Description), r.EstimatedExposure), ct)
            ?? throw ApiException.NotFound("Property not found.");
        // Every open exception gets an owner when raised (RSP-03); a duty with nobody named leaves it unowned and shows as a gap.
        if (responsibility is not null) await responsibility.RouteUnownedAsync(now, ct);
        await audit.WriteAsync(user.ExternalSubject, "EXCEPTION_CREATED", "EXCEPTION", id, AuditOutcome.Success, new { severity, type, propertyId = r.PropertyId }, ct);
        return await GetExceptionAsync(user, id, ct);
    }

    public async Task<ExceptionDetail> UpdateExceptionAsync(UserRecord user, Guid exceptionId, ExceptionUpdateRequest r, CancellationToken ct)
    {
        var to = r.StatusCode?.Trim().ToUpperInvariant();
        if (to is null || !Lifecycle.ExceptionStatuses.Contains(to)) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["statusCode"] = [$"Use one of {string.Join(", ", Lifecycle.ExceptionStatuses)}."] });
        if (r.Note is { Length: > 500 }) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["note"] = ["At most 500 characters."] });

        var now = clock.UtcNow;
        var row = await store.ExceptionAsync(user.Id, now, exceptionId, ct) ?? throw ApiException.NotFound();
        if (row.StatusCode == to) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["statusCode"] = ["The exception already has this status."] });
        if (!Lifecycle.CanMoveException(row.StatusCode, to)) throw ApiException.Conflict($"An exception cannot move from {row.StatusCode} to {to}.");

        var resolvedAt = Lifecycle.ExceptionClosed(to) ? now : (DateTime?)null;
        if (!await store.SetExceptionStatusAsync(user.Id, now, exceptionId, row.StatusCode, to, resolvedAt, ct)) throw ApiException.Conflict("The exception changed while you were updating it. Reload and try again.");

        var reopened = Lifecycle.IsReopen(row.StatusCode, to);
        await audit.WriteAsync(user.ExternalSubject, reopened ? "EXCEPTION_REOPENED" : "EXCEPTION_STATUS_CHANGED", "EXCEPTION", exceptionId, AuditOutcome.Success,
            new { fromStatus = row.StatusCode, toStatus = to, note = Clean(r.Note) }, ct);
        return await GetExceptionAsync(user, exceptionId, ct);
    }

    // ---- actions ----

    public async Task<PagedData<ActionItem>> ListActionsAsync(UserRecord user, ActionFilter f, string? cursor, int? pageSize, CancellationToken ct)
    {
        var (size, skip) = Page(cursor, pageSize);
        var filter = f with { Status = Upper(f.Status, Lifecycle.ActionStatuses, "status"), Priority = Upper(f.Priority, Lifecycle.Levels, "severity") };
        var (rows, total) = await store.ActionsAsync(user.Id, clock.UtcNow, filter, null, skip, size, ct);
        var today = Today();
        return new PagedData<ActionItem>(rows.Select(r => ToItem(r, today)).ToList(), PageOf(size, skip, total));
    }

    public Task<ActionCounts> CountActionsAsync(UserRecord user, Guid? regionId, Guid? propertyId, CancellationToken ct)
        => store.ActionCountsAsync(user.Id, clock.UtcNow, Today(), regionId, propertyId, ct);

    public async Task<ActionItem> GetActionAsync(UserRecord user, Guid actionId, CancellationToken ct)
    {
        var row = await store.ActionAsync(user.Id, clock.UtcNow, actionId, ct) ?? throw ApiException.NotFound();
        return ToItem(row, Today());
    }

    public async Task<ActionItem> CreateActionAsync(UserRecord user, ActionCreateRequest r, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var title = r.Title?.Trim();
        if (string.IsNullOrEmpty(title) || title.Length > 180) errors["title"] = ["A title of 1 to 180 characters is required."];
        if (r.Description is { Length: > 1000 }) errors["description"] = ["At most 1000 characters."];
        var priority = r.PriorityCode?.Trim().ToUpperInvariant();
        if (priority is null || !Lifecycle.Levels.Contains(priority)) errors["priorityCode"] = [$"Use one of {string.Join(", ", Lifecycle.Levels)}."];
        if (r.DueDate is { } due && due < Today()) errors["dueDate"] = ["The due date cannot be in the past."];
        if (r.ProjectId is not null) errors["projectId"] = ["Project actions are not supported yet."];
        // A link back to a DataScope analysis: its arrangement only, checked as a saved one is. Opening it runs under the reader's own access.
        if (r.AnalysisAddress is not null && SavedRules.Read(r.AnalysisAddress) is null) errors["analysisAddress"] = ["That is not an analysis that can be linked."];
        if (r.PropertyId is null && r.ExceptionId is null) errors["propertyId"] = ["Give a property or an exception."];
        PlanLinkErrors(errors, r.InitiativeCode, r.PlanGoal, r.ExpectedOutcomeAmount);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        var (result, id) = await store.CreateActionAsync(user.Id, clock.UtcNow, new NewAction(NewCode("ACT"), title!, Clean(r.Description), priority!, r.DueDate, r.PropertyId, r.ExceptionId, r.AssignedToUserId,
            Clean(r.InitiativeCode)?.ToUpperInvariant(), Clean(r.PlanGoal), r.ExpectedOutcomeAmount, r.ReportId, r.AnalysisAddress), ct);
        Throw(result);
        await audit.WriteAsync(user.ExternalSubject, "ACTION_CREATED", "ACTION", id, AuditOutcome.Success, new { priority, assignedToUserId = r.AssignedToUserId, exceptionId = r.ExceptionId, propertyId = r.PropertyId }, ct);
        return await GetActionAsync(user, id!.Value, ct);
    }

    public async Task<ActionItem> UpdateActionAsync(UserRecord user, Guid actionId, ActionUpdateRequest r, CancellationToken ct)
    {
        var errors = new Dictionary<string, string[]>();
        var title = r.Title?.Trim();
        if (r.Title is not null && (title!.Length is 0 or > 180)) errors["title"] = ["A title of 1 to 180 characters is required."];
        if (r.Description is { Length: > 1000 }) errors["description"] = ["At most 1000 characters."];
        var priority = r.PriorityCode?.Trim().ToUpperInvariant();
        if (priority is not null && !Lifecycle.Levels.Contains(priority)) errors["priorityCode"] = [$"Use one of {string.Join(", ", Lifecycle.Levels)}."];
        var status = r.StatusCode?.Trim().ToUpperInvariant();
        if (status is not null && !Lifecycle.ActionStatuses.Contains(status)) errors["statusCode"] = [$"Use one of {string.Join(", ", Lifecycle.ActionStatuses)}."];
        if (r.DueDate is { } due && due < Today()) errors["dueDate"] = ["The due date cannot be in the past."];
        PlanLinkErrors(errors, r.InitiativeCode, r.PlanGoal, r.ExpectedOutcomeAmount);
        if (r.ActualOutcomeAmount is < -1_000_000_000_000m or > 1_000_000_000_000m) errors["actualOutcomeAmount"] = ["Use an amount within 1,000,000,000,000."];
        if (r.OutcomeNote is { Length: > 500 }) errors["outcomeNote"] = ["At most 500 characters."];
        if ((r.ActualOutcomeAmount is not null || r.OutcomeNote is not null) && status != Lifecycle.Completed) errors["statusCode"] = ["An outcome is recorded when the action is completed: set the status to COMPLETED in the same request."];
        if (title is null && r.Description is null && priority is null && status is null && r.DueDate is null && r.AssignedToUserId is null && r.InitiativeCode is null && r.PlanGoal is null && r.ExpectedOutcomeAmount is null)
            errors["body"] = ["Give at least one field to change."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);

        var now = clock.UtcNow;
        var row = await store.ActionAsync(user.Id, now, actionId, ct) ?? throw ApiException.NotFound();
        var statusChange = status is not null && status != row.StatusCode;
        if (statusChange && !Lifecycle.CanMoveAction(row.StatusCode, status!)) throw ApiException.Conflict($"An action cannot move from {row.StatusCode} to {status}.");
        // Closed work is read-only until it is reopened.
        if (Lifecycle.ActionClosed(row.StatusCode) && !(statusChange && status == Lifecycle.Open)) throw ApiException.Conflict("A closed action cannot be edited. Reopen it first.");

        // Blocked needs a reason (BLK-01): recording one is what marks the action blocked.
        if (statusChange && status == Lifecycle.Blocked && blockers is not null && !await blockers.HasOpenAsync(BlockerRules.ItemAction, actionId, ct))
            throw ApiException.Conflict("Say what the action is waiting on: add a blocker.");

        var completedAt = statusChange && status == Lifecycle.Completed ? now : (DateTime?)null;
        var clearCompleted = statusChange && row.StatusCode == Lifecycle.Completed;
        var assigneeChanged = r.AssignedToUserId is { } a && a != row.AssignedToUserId;
        var change = new ActionChange(row.StatusCode, title, r.Description is null ? null : Clean(r.Description), priority, statusChange ? status : null, r.DueDate,
            assigneeChanged ? r.AssignedToUserId : null, completedAt, clearCompleted,
            Clean(r.InitiativeCode)?.ToUpperInvariant(), r.PlanGoal is null ? null : Clean(r.PlanGoal), r.ExpectedOutcomeAmount, r.ActualOutcomeAmount, r.OutcomeNote is null ? null : Clean(r.OutcomeNote));

        Throw(await store.UpdateActionAsync(user.Id, now, actionId, change, ct));

        var type = statusChange && Lifecycle.IsReopen(row.StatusCode, status!) ? "ACTION_REOPENED" : statusChange ? "ACTION_STATUS_CHANGED" : assigneeChanged ? "ACTION_ASSIGNED" : "ACTION_UPDATED";
        var fields = new[] { title is null ? null : "title", r.Description is null ? null : "description", priority is null ? null : "priority", r.DueDate is null ? null : "dueDate" }.Where(x => x is not null);
        await audit.WriteAsync(user.ExternalSubject, type, "ACTION", actionId, AuditOutcome.Success,
            new { fromStatus = statusChange ? row.StatusCode : null, toStatus = statusChange ? status : null, assignedToUserId = assigneeChanged ? r.AssignedToUserId : null, fields }, ct);
        return await GetActionAsync(user, actionId, ct);
    }

    public async Task<ActionComment> AddCommentAsync(UserRecord user, Guid actionId, ActionCommentRequest r, CancellationToken ct)
    {
        var text = r.CommentText?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > 2000) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["commentText"] = ["A comment of 1 to 2000 characters is required."] });
        var row = await store.AddCommentAsync(user.Id, clock.UtcNow, actionId, text, ct) ?? throw ApiException.NotFound();
        // The text is not copied into the audit event; the audit row records that a comment was added and by whom.
        await audit.WriteAsync(user.ExternalSubject, "ACTION_COMMENTED", "ACTION", actionId, AuditOutcome.Success, new { commentId = row.CommentId, length = text.Length }, ct);
        return new ActionComment(row.CommentId, row.ActionId, row.AuthorName, row.CommentText, row.CreatedAtUtc);
    }

    // ---- notifications ----

    public const int MaxComments = 200;
    public const int MaxAssignees = 100;

    public async Task<IReadOnlyList<ActionComment>> ListCommentsAsync(UserRecord user, Guid actionId, CancellationToken ct)
    {
        var rows = await store.CommentsAsync(user.Id, clock.UtcNow, actionId, MaxComments, ct) ?? throw ApiException.NotFound();
        return rows.Select(r => new ActionComment(r.CommentId, r.ActionId, r.AuthorName, r.CommentText, r.CreatedAtUtc)).ToList();
    }

    public async Task<IReadOnlyList<ActionAssignee>> ListAssigneesAsync(UserRecord user, Guid propertyId, CancellationToken ct)
    {
        var rows = await store.AssigneesAsync(user.Id, clock.UtcNow, propertyId, MaxAssignees, ct) ?? throw ApiException.NotFound();
        return rows.Select(r => new ActionAssignee(r.UserId, r.DisplayName)).ToList();
    }

    public async Task<PagedData<Notification>> ListNotificationsAsync(UserRecord user, bool unreadOnly, string? cursor, int? pageSize, CancellationToken ct)
    {
        var (size, skip) = Page(cursor, pageSize);
        var (rows, total) = await store.NotificationsAsync(user.Id, unreadOnly, skip, size, ct);
        return new PagedData<Notification>(rows.Select(ToNotification).ToList(), PageOf(size, skip, total));
    }

    public async Task<Notification> MarkNotificationReadAsync(UserRecord user, Guid notificationId, CancellationToken ct)
        => ToNotification(await store.MarkNotificationReadAsync(user.Id, clock.UtcNow, notificationId, ct) ?? throw ApiException.NotFound());

    // ---- helpers ----

    private async Task<ExceptionDetail> DetailAsync(UserRecord user, ExceptionRow e, CancellationToken ct)
    {
        var (actions, _) = await store.ActionsAsync(user.Id, clock.UtcNow, new ActionFilter(null, null, null, false), e.ExceptionId, 0, MaxPageSize, ct);
        var today = Today();
        var evidence = e.PropertyId is { } p ? new[] { $"/performance/properties/{p}" } : Array.Empty<string>();
        return new ExceptionDetail(e.ExceptionId, e.ExceptionCode, e.ExceptionTypeCode, e.SeverityCode, e.StatusCode, e.PropertyId, e.PropertyName, e.MetricCode, e.Title, e.Description,
            e.EstimatedExposure, e.CurrencyCode, e.DetectedAtUtc, e.ResolvedAtUtc, evidence, actions.Select(a => ToSummary(a, today)).ToList(),
            e.RuleCode, e.RuleName, e.PeriodMonthStartDate, e.ObservedValue, e.ThresholdValue, e.OwnerName);
    }

    private static void PlanLinkErrors(Dictionary<string, string[]> errors, string? initiative, string? goal, decimal? expected)
    {
        if (initiative is not null && !InitiativePattern().IsMatch(initiative.Trim())) errors["initiativeCode"] = ["Use 1 to 60 letters, digits, hyphens or underscores."];
        if (goal is { Length: > 200 }) errors["planGoal"] = ["At most 200 characters."];
        if (expected is < -1_000_000_000_000m or > 1_000_000_000_000m) errors["expectedOutcomeAmount"] = ["Use an amount within 1,000,000,000,000."];
    }

    [GeneratedRegex("^[A-Za-z0-9_-]{1,60}$")]
    private static partial Regex InitiativePattern();

    private DateOnly Today() => clock.Today;

    private static (int Size, int Skip) Page(string? cursor, int? pageSize)
    {
        var size = pageSize ?? DefaultPageSize;
        if (size is < 1 or > MaxPageSize) throw ApiException.Invalid($"pageSize must be between 1 and {MaxPageSize}.");
        return (size, Paging.DecodeOffset(cursor));
    }

    private static PageInfo PageOf(int size, int skip, int total)
    {
        var hasMore = skip + size < total;
        return new PageInfo(size, hasMore, hasMore ? Paging.EncodeOffset(skip + size) : null, total);
    }

    private static string? Upper(string? value, IReadOnlySet<string> allowed, string name)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var v = value.Trim().ToUpperInvariant();
        return allowed.Contains(v) ? v : throw ApiException.Invalid($"The {name} value is not supported.");
    }

    private static string? Clean(string? s) => string.IsNullOrWhiteSpace(s) ? null : s.Trim();

    private static void Throw(WriteResult result)
    {
        switch (result)
        {
            case WriteResult.Ok: return;
            case WriteResult.NotFound: throw ApiException.NotFound();
            case WriteResult.Conflict: throw ApiException.Conflict("The action changed while you were updating it. Reload and try again.");
            case WriteResult.ReportNotApproved: throw ApiException.Conflict("That report is not approved yet, so actions cannot follow it up.");
            case WriteResult.InvalidAssignee: throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["assignedToUserId"] = ["That person cannot be assigned: they are not active or cannot see this property."] });
            default: throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["propertyId"] = ["The property does not match the exception, or none was given."] });
        }
    }

    private static ExceptionSummary ToSummary(ExceptionRow r) => new(r.ExceptionId, r.SeverityCode, r.StatusCode, r.Title, r.ExceptionCode, r.PropertyId, r.PropertyName, r.MetricCode, r.DetectedAtUtc,
        r.EstimatedExposure is { } x ? (double)x : null, r.CurrencyCode, r.OwnerName);

    private static ActionSummary ToSummary(ActionRow r, DateOnly today) => new(r.ActionId, r.Title, r.PriorityCode, r.StatusCode, r.DueDate, r.AssignedToName, r.PropertyId, r.PropertyName, Lifecycle.IsOverdue(r.StatusCode, r.DueDate, today));

    private static ActionItem ToItem(ActionRow r, DateOnly today) => new(r.ActionId, r.ActionCode, r.ExceptionId, r.PropertyId, r.PropertyName, r.AssignedToUserId, r.AssignedToName, r.CreatedByUserId, r.Title, r.Description,
        r.PriorityCode, r.StatusCode, r.DueDate, r.CreatedAtUtc, r.CompletedAtUtc, Lifecycle.IsOverdue(r.StatusCode, r.DueDate, today),
        r.InitiativeCode, r.PlanGoal, r.ExpectedOutcomeAmount, r.ActualOutcomeAmount, r.OutcomeNote, r.ReportId, r.AnalysisAddress);

    private static Notification ToNotification(NotificationRow r) => new(r.NotificationId, r.TypeCode, r.Title, r.Summary, r.TargetRoute, r.RelatedEntityId, r.IsRead, r.CreatedAtUtc, r.ReadAtUtc);
}
