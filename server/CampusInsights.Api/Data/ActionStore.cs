using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using Dapper;

namespace CampusInsights.Api.Data;

public sealed class ExceptionRow
{
    public Guid ExceptionId { get; set; }
    public string ExceptionCode { get; set; } = "";
    public string ExceptionTypeCode { get; set; } = "";
    public string SeverityCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public string? MetricCode { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public decimal? EstimatedExposure { get; set; }
    public string? CurrencyCode { get; set; }
    public DateTime DetectedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public string? RuleCode { get; set; }
    public string? RuleName { get; set; }
    public DateOnly? PeriodMonthStartDate { get; set; }
    public decimal? ObservedValue { get; set; }
    public decimal? ThresholdValue { get; set; }
    public string? OwnerName { get; set; }
    public string? RuleKindCode { get; set; }
    public Guid? OwnerUserId { get; set; }
}

public sealed class ActionRow
{
    public Guid ActionId { get; set; }
    public string ActionCode { get; set; } = "";
    public Guid? ExceptionId { get; set; }
    public Guid? PropertyId { get; set; }
    public string? PropertyName { get; set; }
    public Guid? AssignedToUserId { get; set; }
    public string? AssignedToName { get; set; }
    public Guid CreatedByUserId { get; set; }
    public string Title { get; set; } = "";
    public string? Description { get; set; }
    public string PriorityCode { get; set; } = "";
    public string StatusCode { get; set; } = "";
    public DateOnly? DueDate { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? CompletedAtUtc { get; set; }
    public string? InitiativeCode { get; set; }
    public string? PlanGoal { get; set; }
    public decimal? ExpectedOutcomeAmount { get; set; }
    public decimal? ActualOutcomeAmount { get; set; }
    public string? OutcomeNote { get; set; }
    public Guid? ReportId { get; set; }
    public string? AnalysisAddress { get; set; }
}

public sealed class CommentRow
{
    public Guid CommentId { get; set; }
    public Guid ActionId { get; set; }
    public string? AuthorName { get; set; }
    public string CommentText { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; }
}

public sealed class AssigneeRow
{
    public Guid UserId { get; set; }
    public string DisplayName { get; set; } = "";
}

public sealed class NotificationRow
{
    public Guid NotificationId { get; set; }
    public string TypeCode { get; set; } = "";
    public string Title { get; set; } = "";
    public string Summary { get; set; } = "";
    public string? TargetRoute { get; set; }
    public Guid? RelatedEntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ReadAtUtc { get; set; }
}

public sealed record ExceptionFilter(Guid? RegionId, Guid? PropertyId, string? Status, string? Severity);
public sealed record ActionFilter(Guid? PropertyId, string? Status, string? Priority, bool AssignedToMe);
public sealed record NewException(string Code, string TypeCode, string Severity, Guid PropertyId, string? MetricCode, string Title, string? Description, decimal? Exposure);
public sealed record NewAction(string Code, string Title, string? Description, string Priority, DateOnly? DueDate, Guid? PropertyId, Guid? ExceptionId, Guid? AssigneeId,
    string? InitiativeCode = null, string? PlanGoal = null, decimal? ExpectedOutcomeAmount = null, Guid? ReportId = null, string? AnalysisAddress = null);
/// <summary>Null fields are left as they are. <c>ExpectedStatus</c> is the status the caller read: if it has moved since, nothing is written (a conflict).</summary>
public sealed record ActionChange(string ExpectedStatus, string? Title, string? Description, string? Priority, string? Status, DateOnly? DueDate, Guid? AssigneeId, DateTime? CompletedAtUtc, bool ClearCompleted,
    string? InitiativeCode = null, string? PlanGoal = null, decimal? ExpectedOutcomeAmount = null, decimal? ActualOutcomeAmount = null, string? OutcomeNote = null);

public enum WriteResult { Ok, NotFound, Conflict, InvalidAssignee, InvalidLink, ReportNotApproved }

/// <summary>
/// Exceptions, actions, comments and notifications. Every read joins <c>app.fnAllowedProperty</c>, so an out-of-scope row is never returned, and every write re-checks
/// scope in its own SQL (the service has already checked, this is the second lock). Public GUIDs are resolved to internal keys only in here.
/// </summary>
public interface IActionStore
{
    Task<(IReadOnlyList<ExceptionRow> Items, int Total)> ExceptionsAsync(long userKey, DateTime now, ExceptionFilter filter, int skip, int take, CancellationToken ct);
    Task<ExceptionRow?> ExceptionAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct);
    Task<Guid?> CreateExceptionAsync(long userKey, DateTime now, NewException e, CancellationToken ct);
    Task<bool> SetExceptionStatusAsync(long userKey, DateTime now, Guid exceptionId, string expectedStatus, string newStatus, DateTime? resolvedAtUtc, CancellationToken ct);

    Task<(IReadOnlyList<ActionRow> Items, int Total)> ActionsAsync(long userKey, DateTime now, ActionFilter filter, Guid? exceptionId, int skip, int take, CancellationToken ct);
    Task<ActionCounts> ActionCountsAsync(long userKey, DateTime now, DateOnly today, Guid? regionId, Guid? propertyId, CancellationToken ct);
    Task<ActionRow?> ActionAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct);
    Task<(WriteResult Result, Guid? ActionId)> CreateActionAsync(long userKey, DateTime now, NewAction a, CancellationToken ct);
    Task<WriteResult> UpdateActionAsync(long userKey, DateTime now, Guid actionId, ActionChange change, CancellationToken ct);
    Task<CommentRow?> AddCommentAsync(long userKey, DateTime now, Guid actionId, string text, CancellationToken ct);
    /// <summary>The action's notes, oldest first; null when the action is out of scope or does not exist.</summary>
    Task<IReadOnlyList<CommentRow>?> CommentsAsync(long userKey, DateTime now, Guid actionId, int take, CancellationToken ct);
    /// <summary>Active users who can see the property, by name; null when the property is out of the caller's scope.</summary>
    Task<IReadOnlyList<AssigneeRow>?> AssigneesAsync(long userKey, DateTime now, Guid propertyId, int take, CancellationToken ct);

    Task<(IReadOnlyList<NotificationRow> Items, int Total)> NotificationsAsync(long userKey, bool unreadOnly, int skip, int take, CancellationToken ct);
    Task<NotificationRow?> MarkNotificationReadAsync(long userKey, DateTime now, Guid notificationId, CancellationToken ct);
}

public sealed class DapperActionStore(IDbConnectionFactory db, ICommHub hub) : IActionStore
{
    // Internal keys read inside this class only; they are never returned from it.
    private sealed class ExceptionKeys { public long ExceptionKey { get; set; } public long PropertyKey { get; set; } }
    private sealed class ActionKeys
    {
        public long ActionItemKey { get; set; }
        public long PropertyKey { get; set; }
        public long? AssigneeKey { get; set; }
        public long CreatorKey { get; set; }
        public string Title { get; set; } = "";
    }

    private const string ExceptionFrom = """
        FROM app.Exception e
        JOIN dw.DimProperty p ON p.PropertyKey = e.PropertyKey
        JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
        JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
        LEFT JOIN ref.Currency cur ON cur.CurrencyId = e.CurrencyId
        LEFT JOIN ops.ExceptionRule rl ON rl.ExceptionRuleKey = e.ExceptionRuleKey
        LEFT JOIN app.ExceptionAssignment ea ON ea.ExceptionKey = e.ExceptionKey AND ea.EndedAtUtc IS NULL
        LEFT JOIN app.AppUser ow ON ow.AppUserKey = ea.OwnerUserKey
        """;

    private const string ExceptionColumns = """
        SELECT e.PublicId AS ExceptionId, e.ExceptionCode, e.ExceptionTypeCode, e.SeverityCode, e.StatusCode, p.PublicId AS PropertyId, p.PropertyName, e.MetricCode,
               e.Title, e.Description, e.EstimatedExposure, cur.CurrencyCode, e.DetectedAtUtc, e.ResolvedAtUtc,
               rl.RuleCode, rl.RuleName, e.PeriodMonthStartDate, e.ObservedValue, e.ThresholdValue, ow.DisplayName AS OwnerName,
               rl.RuleKindCode, ow.PublicId AS OwnerUserId
        """;

    private const string ActionFrom = """
        FROM app.ActionItem a
        JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
        JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
        JOIN app.AppUser cr ON cr.AppUserKey = a.CreatedByUserKey
        LEFT JOIN app.AppUser asg ON asg.AppUserKey = a.AssignedToUserKey
        LEFT JOIN app.Exception e ON e.ExceptionKey = a.ExceptionKey
        LEFT JOIN app.ActionReportLink arl ON arl.ActionItemKey = a.ActionItemKey
        LEFT JOIN app.ReportDefinition rl ON rl.ReportDefinitionKey = arl.ReportDefinitionKey
        """;

    private const string ActionColumns = """
        SELECT a.PublicId AS ActionId, a.ActionCode, e.PublicId AS ExceptionId, p.PublicId AS PropertyId, p.PropertyName, asg.PublicId AS AssignedToUserId,
               asg.DisplayName AS AssignedToName, cr.PublicId AS CreatedByUserId, a.Title, a.Description, a.PriorityCode, a.StatusCode, a.DueDate, a.CreatedAtUtc, a.CompletedAtUtc,
               a.InitiativeCode, a.PlanGoal, a.ExpectedOutcomeAmount, a.ActualOutcomeAmount, a.OutcomeNote, rl.PublicId AS ReportId, a.AnalysisAddress
        """;

    public async Task<(IReadOnlyList<ExceptionRow> Items, int Total)> ExceptionsAsync(long userKey, DateTime now, ExceptionFilter f, int skip, int take, CancellationToken ct)
    {
        const string where = """
            WHERE (@regionId IS NULL OR r.PublicId = @regionId) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
              AND (@status IS NULL OR e.StatusCode = @status) AND (@severity IS NULL OR e.SeverityCode = @severity)
            """;
        var args = new { userKey, now, regionId = f.RegionId, propertyId = f.PropertyId, status = f.Status, severity = f.Severity, skip, take };
        await using var c = await db.OpenAsync(ct);
        var items = (await c.QueryAsync<ExceptionRow>(new CommandDefinition($"""
            {ExceptionColumns} {ExceptionFrom} {where}
            ORDER BY CASE e.SeverityCode WHEN N'CRITICAL' THEN 0 WHEN N'HIGH' THEN 1 WHEN N'MEDIUM' THEN 2 ELSE 3 END, e.DetectedAtUtc DESC, e.ExceptionKey
            OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
            """, args, cancellationToken: ct))).ToList();
        var total = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) {ExceptionFrom} {where}", args, cancellationToken: ct));
        return (items, total);
    }

    public async Task<ExceptionRow?> ExceptionAsync(long userKey, DateTime now, Guid exceptionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ExceptionRow>(new CommandDefinition($"{ExceptionColumns} {ExceptionFrom} WHERE e.PublicId = @exceptionId", new { userKey, now, exceptionId }, cancellationToken: ct));
    }

    public async Task<Guid?> CreateExceptionAsync(long userKey, DateTime now, NewException n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // The property is looked up through the caller's scope: an unknown or out-of-scope property inserts nothing.
        return await c.QuerySingleOrDefaultAsync<Guid?>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.Exception(ExceptionCode, ExceptionTypeCode, SeverityCode, StatusCode, PropertyKey, MetricCode, Title, Description, EstimatedExposure, CurrencyId, DetectedAtUtc, IsSynthetic)
            OUTPUT inserted.PublicId INTO @out
            SELECT @code, @typeCode, @severity, N'OPEN', p.PropertyKey, @metricCode, @title, @description, @exposure, CASE WHEN @exposure IS NULL THEN NULL ELSE p.CurrencyId END, @now, 1
            FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
            WHERE p.PublicId = @propertyId;
            SELECT PublicId FROM @out;
            """, new { userKey, now, code = n.Code, typeCode = n.TypeCode, severity = n.Severity, propertyId = n.PropertyId, metricCode = n.MetricCode, title = n.Title, description = n.Description, exposure = n.Exposure },
            cancellationToken: ct));
    }

    public async Task<bool> SetExceptionStatusAsync(long userKey, DateTime now, Guid exceptionId, string expectedStatus, string newStatus, DateTime? resolvedAtUtc, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE e SET StatusCode = @newStatus, ResolvedAtUtc = @resolvedAtUtc
            FROM app.Exception e
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = e.PropertyKey
            WHERE e.PublicId = @exceptionId AND e.StatusCode = @expectedStatus
            """, new { userKey, now, exceptionId, expectedStatus, newStatus, resolvedAtUtc }, cancellationToken: ct));
        return rows == 1;
    }

    public async Task<(IReadOnlyList<ActionRow> Items, int Total)> ActionsAsync(long userKey, DateTime now, ActionFilter f, Guid? exceptionId, int skip, int take, CancellationToken ct)
    {
        const string where = """
            WHERE (@propertyId IS NULL OR p.PublicId = @propertyId) AND (@status IS NULL OR a.StatusCode = @status) AND (@priority IS NULL OR a.PriorityCode = @priority)
              AND (@assignedToMe = 0 OR a.AssignedToUserKey = @userKey) AND (@exceptionId IS NULL OR e.PublicId = @exceptionId)
            """;
        var args = new { userKey, now, propertyId = f.PropertyId, status = f.Status, priority = f.Priority, assignedToMe = f.AssignedToMe ? 1 : 0, exceptionId, skip, take };
        await using var c = await db.OpenAsync(ct);
        var items = (await c.QueryAsync<ActionRow>(new CommandDefinition($"""
            {ActionColumns} {ActionFrom} {where}
            ORDER BY CASE WHEN a.StatusCode IN (N'COMPLETED', N'CANCELLED') THEN 1 ELSE 0 END, CASE WHEN a.DueDate IS NULL THEN 1 ELSE 0 END, a.DueDate, a.ActionItemKey
            OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
            """, args, cancellationToken: ct))).ToList();
        var total = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) {ActionFrom} {where}", args, cancellationToken: ct));
        return (items, total);
    }

    public async Task<ActionCounts> ActionCountsAsync(long userKey, DateTime now, DateOnly today, Guid? regionId, Guid? propertyId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleAsync<ActionCounts>(new CommandDefinition("""
            SELECT COUNT(*) AS [Open], COUNT(CASE WHEN a.DueDate < @today THEN 1 END) AS Overdue
            FROM app.ActionItem a
            JOIN dw.DimProperty p ON p.PropertyKey = a.PropertyKey
            JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey
            JOIN dw.DimRegion r ON r.RegionKey = p.RegionKey
            WHERE a.StatusCode NOT IN (N'COMPLETED', N'CANCELLED')
              AND (@regionId IS NULL OR r.PublicId = @regionId) AND (@propertyId IS NULL OR p.PublicId = @propertyId)
            """, new { userKey, now, today, regionId, propertyId }, cancellationToken: ct));
    }

    public async Task<ActionRow?> ActionAsync(long userKey, DateTime now, Guid actionId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        return await c.QuerySingleOrDefaultAsync<ActionRow>(new CommandDefinition($"{ActionColumns} {ActionFrom} WHERE a.PublicId = @actionId", new { userKey, now, actionId }, cancellationToken: ct));
    }

    public async Task<(WriteResult Result, Guid? ActionId)> CreateActionAsync(long userKey, DateTime now, NewAction n, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);

        long? exceptionKey = null, propertyKey = null;
        if (n.ExceptionId is { } exceptionId)
        {
            var ex = await c.QuerySingleOrDefaultAsync<ExceptionKeys>(new CommandDefinition("""
                SELECT e.ExceptionKey, e.PropertyKey FROM app.Exception e JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = e.PropertyKey WHERE e.PublicId = @exceptionId
                """, new { userKey, now, exceptionId }, tx, cancellationToken: ct));
            if (ex is null) return (WriteResult.NotFound, null);
            (exceptionKey, propertyKey) = (ex.ExceptionKey, ex.PropertyKey);
        }
        if (n.PropertyId is { } propertyId)
        {
            var pk = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
                SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId
                """, new { userKey, now, propertyId }, tx, cancellationToken: ct));
            if (pk is null) return (WriteResult.NotFound, null);
            if (propertyKey is not null && propertyKey != pk) return (WriteResult.InvalidLink, null);
            propertyKey = pk;
        }
        if (propertyKey is null) return (WriteResult.InvalidLink, null);

        long? reportKey = null;
        if (n.ReportId is { } reportId)
        {
            // A follow-up action comes from a report the caller can see (their own, or one shared with them) and that may be used: an outside report only once approved.
            var rep = await c.QuerySingleOrDefaultAsync<(long Key, string Audience, string Status)?>(new CommandDefinition("""
                SELECT r.ReportDefinitionKey AS [Key], r.AudienceCode AS Audience, r.ApprovalStatusCode AS [Status] FROM app.ReportDefinition r
                WHERE r.PublicId = @reportId AND (r.AppUserKey = @userKey OR EXISTS(SELECT 1 FROM app.ReportRecipient rr WHERE rr.ReportDefinitionKey = r.ReportDefinitionKey AND rr.RecipientUserKey = @userKey AND rr.StatusCode = N'APPROVED'))
                """, new { reportId, userKey }, tx, cancellationToken: ct));
            if (rep is null) return (WriteResult.NotFound, null);
            if (!CampusInsights.Api.Domain.ReportApproval.MayExport(rep.Value.Audience, rep.Value.Status)) return (WriteResult.ReportNotApproved, null);
            reportKey = rep.Value.Key;
        }

        long? assigneeKey = null;
        if (n.AssigneeId is { } assigneeId)
        {
            assigneeKey = await ResolveAssigneeAsync(c, tx, assigneeId, propertyKey.Value, now, ct);
            if (assigneeKey is null) return (WriteResult.InvalidAssignee, null);
        }

        var id = await c.QuerySingleAsync<Guid>(new CommandDefinition("""
            DECLARE @out TABLE(PublicId UNIQUEIDENTIFIER);
            INSERT INTO app.ActionItem(ActionCode, ExceptionKey, PropertyKey, AssignedToUserKey, CreatedByUserKey, Title, Description, PriorityCode, StatusCode, DueDate, CreatedAtUtc,
                                       InitiativeCode, PlanGoal, ExpectedOutcomeAmount, AnalysisAddress)
            OUTPUT inserted.PublicId INTO @out
            VALUES(@code, @exceptionKey, @propertyKey, @assigneeKey, @userKey, @title, @description, @priority, N'OPEN', @dueDate, @now, @initiativeCode, @planGoal, @expectedOutcome, @analysisAddress);
            SELECT PublicId FROM @out;
            """, new { code = n.Code, exceptionKey, propertyKey, assigneeKey, userKey, title = n.Title, description = n.Description, priority = n.Priority, dueDate = n.DueDate, now,
                initiativeCode = n.InitiativeCode, planGoal = n.PlanGoal, expectedOutcome = n.ExpectedOutcomeAmount, analysisAddress = n.AnalysisAddress }, tx, cancellationToken: ct));

        if (reportKey is not null)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ActionReportLink(ActionItemKey, ReportDefinitionKey, LinkedAtUtc) SELECT a.ActionItemKey, @reportKey, @now FROM app.ActionItem a WHERE a.PublicId = @id", new { reportKey, now, id }, tx, cancellationToken: ct));
        if (assigneeKey is not null && assigneeKey != userKey) await NotifyAsync(c, tx, assigneeKey.Value, "ACTION_ASSIGNED", "An action was assigned to you", n.Title, id, propertyKey, now, ct);
        await tx.CommitAsync(ct);
        return (WriteResult.Ok, id);
    }

    public async Task<WriteResult> UpdateActionAsync(long userKey, DateTime now, Guid actionId, ActionChange ch, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);

        var current = await c.QuerySingleOrDefaultAsync<ActionKeys>(new CommandDefinition("""
            SELECT a.ActionItemKey, a.PropertyKey, a.AssignedToUserKey AS AssigneeKey, a.CreatedByUserKey AS CreatorKey, a.Title
            FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @actionId
            """, new { userKey, now, actionId }, tx, cancellationToken: ct));
        if (current is null) return WriteResult.NotFound;

        long? newAssignee = null;
        if (ch.AssigneeId is { } assigneeId)
        {
            newAssignee = await ResolveAssigneeAsync(c, tx, assigneeId, current.PropertyKey, now, ct);
            if (newAssignee is null) return WriteResult.InvalidAssignee;
        }

        var rows = await c.ExecuteAsync(new CommandDefinition("""
            UPDATE app.ActionItem SET
                Title = COALESCE(@title, Title), Description = COALESCE(@description, Description), PriorityCode = COALESCE(@priority, PriorityCode),
                StatusCode = COALESCE(@status, StatusCode), DueDate = COALESCE(@dueDate, DueDate), AssignedToUserKey = COALESCE(@newAssignee, AssignedToUserKey),
                CompletedAtUtc = CASE WHEN @clearCompleted = 1 THEN NULL WHEN @completedAt IS NOT NULL THEN @completedAt ELSE CompletedAtUtc END,
                InitiativeCode = COALESCE(@initiativeCode, InitiativeCode), PlanGoal = COALESCE(@planGoal, PlanGoal), ExpectedOutcomeAmount = COALESCE(@expectedOutcome, ExpectedOutcomeAmount),
                ActualOutcomeAmount = COALESCE(@actualOutcome, ActualOutcomeAmount), OutcomeNote = COALESCE(@outcomeNote, OutcomeNote)
            WHERE ActionItemKey = @key AND StatusCode = @expectedStatus
            """, new
            {
                key = current.ActionItemKey, expectedStatus = ch.ExpectedStatus, title = ch.Title, description = ch.Description, priority = ch.Priority, status = ch.Status,
                dueDate = ch.DueDate, newAssignee, clearCompleted = ch.ClearCompleted ? 1 : 0, completedAt = ch.CompletedAtUtc,
                initiativeCode = ch.InitiativeCode, planGoal = ch.PlanGoal, expectedOutcome = ch.ExpectedOutcomeAmount, actualOutcome = ch.ActualOutcomeAmount, outcomeNote = ch.OutcomeNote,
            }, tx, cancellationToken: ct));
        if (rows != 1) return WriteResult.Conflict;

        if (ch.Status is not null && ch.Status != ch.ExpectedStatus)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ActionActivity(ActionItemKey, AppUserKey, ActivityCode, Detail, CreatedAtUtc) VALUES(@key, @userKey, N'STATUS', @status, @now)",
                new { key = current.ActionItemKey, userKey, status = ch.Status, now }, tx, cancellationToken: ct));
        if (newAssignee is not null && newAssignee != current.AssigneeKey)
            await c.ExecuteAsync(new CommandDefinition("INSERT INTO app.ActionActivity(ActionItemKey, AppUserKey, ActivityCode, Detail, CreatedAtUtc) SELECT @key, @userKey, N'ASSIGNED', u.DisplayName, @now FROM app.AppUser u WHERE u.AppUserKey = @newAssignee",
                new { key = current.ActionItemKey, userKey, newAssignee, now }, tx, cancellationToken: ct));

        if (newAssignee is not null && newAssignee != current.AssigneeKey && newAssignee != userKey)
            await NotifyAsync(c, tx, newAssignee.Value, "ACTION_ASSIGNED", "An action was assigned to you", ch.Title ?? current.Title, actionId, current.PropertyKey, now, ct);
        await tx.CommitAsync(ct);
        return WriteResult.Ok;
    }

    public async Task<CommentRow?> AddCommentAsync(long userKey, DateTime now, Guid actionId, string text, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        await using var tx = await c.BeginTransactionAsync(ct);
        var action = await c.QuerySingleOrDefaultAsync<ActionKeys>(new CommandDefinition("""
            SELECT a.ActionItemKey, a.AssignedToUserKey AS AssigneeKey, a.CreatedByUserKey AS CreatorKey, a.PropertyKey, a.Title
            FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @actionId
            """, new { userKey, now, actionId }, tx, cancellationToken: ct));
        if (action is null) return null;

        var added = await ThreadSql.CommentAsync(c, tx, ThreadSubjects.Action, actionId, action.PropertyKey, userKey, text, now, ct);
        var row = await c.QuerySingleAsync<CommentRow>(new CommandDefinition("""
            SELECT @id AS CommentId, @actionId AS ActionId, u.DisplayName AS AuthorName, @text AS CommentText, @now AS CreatedAtUtc FROM app.AppUser u WHERE u.AppUserKey = @userKey
            """, new { id = added.Id, userKey, text, now, actionId }, tx, cancellationToken: ct));

        foreach (var other in new long?[] { action.AssigneeKey, action.CreatorKey }.Where(k => k is not null && k != userKey).Select(k => k!.Value).Distinct())
            await NotifyAsync(c, tx, other, "ACTION_COMMENT", "New comment on an action", action.Title, actionId, action.PropertyKey, now, ct);
        await tx.CommitAsync(ct);
        return row;
    }

    public async Task<IReadOnlyList<CommentRow>?> CommentsAsync(long userKey, DateTime now, Guid actionId, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var visible = await c.ExecuteScalarAsync<int>(new CommandDefinition("""
            SELECT COUNT(*) FROM app.ActionItem a JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = a.PropertyKey WHERE a.PublicId = @actionId
            """, new { userKey, now, actionId }, cancellationToken: ct));
        if (visible == 0) return null;
        return (await c.QueryAsync<CommentRow>(new CommandDefinition("""
            SELECT TOP (@take) m.PublicId AS CommentId, @actionId AS ActionId, u.DisplayName AS AuthorName,
              CASE WHEN m.WithdrawnAtUtc IS NULL THEN m.BodyText ELSE N'(withdrawn)' END AS CommentText, m.CreatedAtUtc
            FROM comm.Thread t
            JOIN comm.Message m ON m.ThreadKey = t.ThreadKey
            JOIN app.AppUser u ON u.AppUserKey = m.AuthorUserKey
            WHERE t.SubjectTypeCode = N'ACTION' AND t.SubjectPublicId = @actionId AND t.MarkText = N'' AND t.SideCode = N'INTERNAL'
            ORDER BY m.CreatedAtUtc, m.MessageKey
            """, new { actionId, take }, cancellationToken: ct))).ToList();
    }

    public async Task<IReadOnlyList<AssigneeRow>?> AssigneesAsync(long userKey, DateTime now, Guid propertyId, int take, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        var propertyKey = await c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT p.PropertyKey FROM dw.DimProperty p JOIN app.fnAllowedProperty(@userKey, @now) al ON al.PropertyKey = p.PropertyKey WHERE p.PublicId = @propertyId
            """, new { userKey, now, propertyId }, cancellationToken: ct));
        if (propertyKey is null) return null;
        return (await c.QueryAsync<AssigneeRow>(new CommandDefinition("""
            SELECT TOP (@take) u.PublicId AS UserId, u.DisplayName
            FROM app.AppUser u
            WHERE u.UserStatusCode = N'ACTIVE'
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)
            ORDER BY u.DisplayName, u.AppUserKey
            """, new { now, propertyKey, take }, cancellationToken: ct))).ToList();
    }

    public async Task<(IReadOnlyList<NotificationRow> Items, int Total)> NotificationsAsync(long userKey, bool unreadOnly, int skip, int take, CancellationToken ct)
    {
        const string where = "WHERE n.AppUserKey = @userKey AND (@unreadOnly = 0 OR n.IsRead = 0)";
        var args = new { userKey, unreadOnly = unreadOnly ? 1 : 0, skip, take };
        await using var c = await db.OpenAsync(ct);
        var items = (await c.QueryAsync<NotificationRow>(new CommandDefinition($"""
            SELECT n.PublicId AS NotificationId, n.NotificationTypeCode AS TypeCode, n.Title, n.Summary, n.TargetRoute, n.RelatedEntityPublicId AS RelatedEntityId, n.IsRead, n.CreatedAtUtc, n.ReadAtUtc
            FROM app.AppNotification n {where}
            ORDER BY n.CreatedAtUtc DESC, n.AppNotificationKey DESC
            OFFSET @skip ROWS FETCH NEXT @take ROWS ONLY
            """, args, cancellationToken: ct))).ToList();
        var total = await c.ExecuteScalarAsync<int>(new CommandDefinition($"SELECT COUNT(*) FROM app.AppNotification n {where}", args, cancellationToken: ct));
        return (items, total);
    }

    public async Task<NotificationRow?> MarkNotificationReadAsync(long userKey, DateTime now, Guid notificationId, CancellationToken ct)
    {
        await using var c = await db.OpenAsync(ct);
        // Only the owner's row matches, so someone else's notification is a plain "not found". Marking twice keeps the first read time.
        return await c.QuerySingleOrDefaultAsync<NotificationRow>(new CommandDefinition("""
            UPDATE app.AppNotification SET ReadAtUtc = CASE WHEN IsRead = 0 THEN @now ELSE ReadAtUtc END, IsRead = 1
            WHERE PublicId = @notificationId AND AppUserKey = @userKey;
            SELECT n.PublicId AS NotificationId, n.NotificationTypeCode AS TypeCode, n.Title, n.Summary, n.TargetRoute, n.RelatedEntityPublicId AS RelatedEntityId, n.IsRead, n.CreatedAtUtc, n.ReadAtUtc
            FROM app.AppNotification n WHERE n.PublicId = @notificationId AND n.AppUserKey = @userKey;
            """, new { userKey, now, notificationId }, cancellationToken: ct));
    }

    /// <summary>The assignee must be an active user who can themselves see the property, so an action never lands with someone who cannot open it.</summary>
    private static Task<long?> ResolveAssigneeAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction tx, Guid assigneeId, long propertyKey, DateTime now, CancellationToken ct)
        => c.QuerySingleOrDefaultAsync<long?>(new CommandDefinition("""
            SELECT u.AppUserKey FROM app.AppUser u
            WHERE u.PublicId = @assigneeId AND u.UserStatusCode = N'ACTIVE'
              AND EXISTS(SELECT 1 FROM app.fnAllowedProperty(u.AppUserKey, @now) al WHERE al.PropertyKey = @propertyKey)
            """, new { assigneeId, propertyKey, now }, tx, cancellationToken: ct));

    private Task NotifyAsync(System.Data.Common.DbConnection c, System.Data.Common.DbTransaction tx, long toUserKey, string type, string title, string summary, Guid actionId, long? propertyKey, DateTime now, CancellationToken ct)
        => hub.PublishAsync(c, tx, new CommMessage(type, [toUserKey], title, summary, now) { SubjectId = actionId, PropertyKey = propertyKey, Route = $"/work/actions/{actionId:D}" }, ct);
}
