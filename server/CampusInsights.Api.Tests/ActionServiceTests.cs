using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class ActionServiceTests
{
    private static readonly Guid InScope = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private static readonly Guid OutOfScope = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000002");
    private static readonly Guid GoodAssignee = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000001");
    private static readonly Guid BadAssignee = Guid.Parse("bbbbbbbb-0000-0000-0000-000000000002");

    private sealed class FixedClock : IClock
    {
        public DateTime UtcNow => new(2026, 12, 6, 12, 0, 0, DateTimeKind.Utc);
    }

    private sealed class Audit : IAuditLog
    {
        public List<(string Type, string Resource, object? Metadata)> Events { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct)
        {
            Events.Add((eventType, resourceType, metadata));
            return Task.CompletedTask;
        }
    }

    /// <summary>Only the in-scope property exists for the caller; everything else is "not found", exactly as the SQL scope join behaves.</summary>
    private sealed class FakeStore : IActionStore
    {
        public Dictionary<Guid, ExceptionRow> Exceptions { get; } = [];
        public Dictionary<Guid, ActionRow> Actions { get; } = [];

        public Task<(IReadOnlyList<ExceptionRow> Items, int Total)> ExceptionsAsync(long userKey, DateTime now, ExceptionFilter f, int skip, int take, CancellationToken ct)
        {
            var all = Exceptions.Values.Where(e => e.PropertyId == InScope && (f.Status is null || e.StatusCode == f.Status)).ToList();
            return Task.FromResult<(IReadOnlyList<ExceptionRow>, int)>((all.Skip(skip).Take(take).ToList(), all.Count));
        }

        public Task<ExceptionRow?> ExceptionAsync(long userKey, DateTime now, Guid id, CancellationToken ct)
            => Task.FromResult(Exceptions.TryGetValue(id, out var e) && e.PropertyId == InScope ? e : null);

        public Task<Guid?> CreateExceptionAsync(long userKey, DateTime now, NewException n, CancellationToken ct)
        {
            if (n.PropertyId != InScope) return Task.FromResult<Guid?>(null);
            var id = Guid.NewGuid();
            Exceptions[id] = new ExceptionRow { ExceptionId = id, ExceptionCode = n.Code, ExceptionTypeCode = n.TypeCode, SeverityCode = n.Severity, StatusCode = "OPEN", PropertyId = n.PropertyId, Title = n.Title, DetectedAtUtc = now };
            return Task.FromResult<Guid?>(id);
        }

        public Task<bool> SetExceptionStatusAsync(long userKey, DateTime now, Guid id, string expected, string next, DateTime? resolvedAt, CancellationToken ct)
        {
            var e = Exceptions[id];
            if (e.StatusCode != expected) return Task.FromResult(false);
            e.StatusCode = next;
            e.ResolvedAtUtc = resolvedAt;
            return Task.FromResult(true);
        }

        public Task<(IReadOnlyList<ActionRow> Items, int Total)> ActionsAsync(long userKey, DateTime now, ActionFilter f, Guid? exceptionId, int skip, int take, CancellationToken ct)
        {
            var all = Actions.Values.Where(a => a.PropertyId == InScope && (exceptionId is null || a.ExceptionId == exceptionId)).ToList();
            return Task.FromResult<(IReadOnlyList<ActionRow>, int)>((all, all.Count));
        }

        public Task<ActionCounts> ActionCountsAsync(long userKey, DateTime now, DateOnly today, Guid? regionId, Guid? propertyId, CancellationToken ct)
        {
            var open = Actions.Values.Where(a => a.PropertyId == InScope && (propertyId is null || a.PropertyId == propertyId) && !Lifecycle.ActionClosed(a.StatusCode)).ToList();
            return Task.FromResult(new ActionCounts(open.Count, open.Count(a => Lifecycle.IsOverdue(a.StatusCode, a.DueDate, today))));
        }

        public Task<ActionRow?> ActionAsync(long userKey, DateTime now, Guid id, CancellationToken ct)
            => Task.FromResult(Actions.TryGetValue(id, out var a) && a.PropertyId == InScope ? a : null);

        public Task<(WriteResult Result, Guid? ActionId)> CreateActionAsync(long userKey, DateTime now, NewAction n, CancellationToken ct)
        {
            var property = n.PropertyId ?? (n.ExceptionId is { } x && Exceptions.TryGetValue(x, out var e) ? e.PropertyId : null);
            if (property != InScope) return Task.FromResult<(WriteResult, Guid?)>((property is null ? WriteResult.InvalidLink : WriteResult.NotFound, null));
            if (n.AssigneeId is { } who && who != GoodAssignee) return Task.FromResult<(WriteResult, Guid?)>((WriteResult.InvalidAssignee, null));
            var id = Guid.NewGuid();
            Actions[id] = new ActionRow { ActionId = id, ActionCode = n.Code, ExceptionId = n.ExceptionId, PropertyId = property, AssignedToUserId = n.AssigneeId, CreatedByUserId = Guid.NewGuid(), Title = n.Title, PriorityCode = n.Priority, StatusCode = "OPEN", DueDate = n.DueDate, CreatedAtUtc = now };
            return Task.FromResult<(WriteResult, Guid?)>((WriteResult.Ok, id));
        }

        public Task<WriteResult> UpdateActionAsync(long userKey, DateTime now, Guid id, ActionChange ch, CancellationToken ct)
        {
            if (!Actions.TryGetValue(id, out var a)) return Task.FromResult(WriteResult.NotFound);
            if (ch.AssigneeId is { } who && who != GoodAssignee) return Task.FromResult(WriteResult.InvalidAssignee);
            if (a.StatusCode != ch.ExpectedStatus) return Task.FromResult(WriteResult.Conflict);
            a.Title = ch.Title ?? a.Title;
            a.StatusCode = ch.Status ?? a.StatusCode;
            a.AssignedToUserId = ch.AssigneeId ?? a.AssignedToUserId;
            if (ch.CompletedAtUtc is { } c) a.CompletedAtUtc = c;
            if (ch.ClearCompleted) a.CompletedAtUtc = null;
            return Task.FromResult(WriteResult.Ok);
        }

        public List<CommentRow> Comments { get; } = [];

        public Task<CommentRow?> AddCommentAsync(long userKey, DateTime now, Guid id, string text, CancellationToken ct)
        {
            if (!(Actions.TryGetValue(id, out var a) && a.PropertyId == InScope)) return Task.FromResult<CommentRow?>(null);
            var row = new CommentRow { CommentId = Guid.NewGuid(), ActionId = id, CommentText = text, CreatedAtUtc = now };
            Comments.Add(row);
            return Task.FromResult<CommentRow?>(row);
        }

        public Task<IReadOnlyList<CommentRow>?> CommentsAsync(long userKey, DateTime now, Guid id, int take, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<CommentRow>?>(Actions.TryGetValue(id, out var a) && a.PropertyId == InScope ? Comments.Where(c => c.ActionId == id).Take(take).ToList() : null);

        public Task<IReadOnlyList<AssigneeRow>?> AssigneesAsync(long userKey, DateTime now, Guid propertyId, int take, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AssigneeRow>?>(propertyId == InScope ? [new AssigneeRow { UserId = Guid.NewGuid(), DisplayName = "Demo Manager" }] : null);

        public Task<(IReadOnlyList<NotificationRow> Items, int Total)> NotificationsAsync(long userKey, bool unreadOnly, int skip, int take, CancellationToken ct)
            => Task.FromResult<(IReadOnlyList<NotificationRow>, int)>(([], 0));

        public Task<NotificationRow?> MarkNotificationReadAsync(long userKey, DateTime now, Guid id, CancellationToken ct) => Task.FromResult<NotificationRow?>(null);
    }

    private static readonly UserRecord User = new() { Id = 7, PublicId = Guid.NewGuid(), ExternalSubject = "demo.regional.east", DisplayName = "Demo Regional Manager" };

    private readonly FakeStore _store = new();
    private readonly Audit _audit = new();
    private ActionService Service() => new(_store, _audit, new FixedClock());

    private static async Task<ApiException> Fails(Func<Task> act) => await Assert.ThrowsAsync<ApiException>(act);

    private static CancellationToken Ct => CancellationToken.None;

    private Task<CampusInsights.Api.Contracts.ExceptionDetail> NewException(string severity = "HIGH")
        => Service().CreateExceptionAsync(User, new(" leasing_pace ", severity, InScope, null, "lea-010", "  Pace below target ", null, 1000m, null), Ct);

    [Fact]
    public async Task Creating_an_exception_normalises_input_and_audits()
    {
        var e = await NewException();
        Assert.Equal("OPEN", e.StatusCode);
        Assert.Equal("LEASING_PACE", e.ExceptionTypeCode);
        Assert.Equal("Pace below target", e.Title);
        Assert.Contains(_audit.Events, x => x.Type == "EXCEPTION_CREATED");
    }

    [Fact]
    public async Task Invalid_exception_is_rejected_with_field_errors()
    {
        var ex = await Fails(() => Service().CreateExceptionAsync(User, new("bad type", "SEVERE", null, null, null, "", null, -1m, null), Ct));
        Assert.Equal(400, ex.Status);
        Assert.NotNull(ex.Errors);
        Assert.All(new[] { "exceptionTypeCode", "severityCode", "propertyId", "title", "estimatedExposure" }, k => Assert.Contains(k, ex.Errors!.Keys));
    }

    [Fact]
    public async Task An_out_of_scope_property_is_not_found()
    {
        var ex = await Fails(() => Service().CreateExceptionAsync(User, new("LEASING_PACE", "HIGH", OutOfScope, null, null, "x", null, null, null), Ct));
        Assert.Equal(404, ex.Status);
        Assert.DoesNotContain(_audit.Events, x => x.Type == "EXCEPTION_CREATED");
    }

    [Fact]
    public async Task Exception_lifecycle_resolves_then_reopens_with_audit()
    {
        var svc = Service();
        var created = await NewException();
        var resolved = await svc.UpdateExceptionAsync(User, created.ExceptionId, new("resolved", "Fixed"), Ct);
        Assert.Equal("RESOLVED", resolved.StatusCode);
        Assert.NotNull(resolved.ResolvedAtUtc);

        var reopened = await svc.UpdateExceptionAsync(User, created.ExceptionId, new("OPEN", null), Ct);
        Assert.Equal("OPEN", reopened.StatusCode);
        Assert.Null(reopened.ResolvedAtUtc);
        Assert.Equal(new[] { "EXCEPTION_CREATED", "EXCEPTION_STATUS_CHANGED", "EXCEPTION_REOPENED" }, _audit.Events.Select(e => e.Type));
    }

    [Fact]
    public async Task Exception_move_that_is_not_allowed_is_a_conflict_and_a_no_op_is_invalid()
    {
        var svc = Service();
        var created = await NewException();
        await svc.UpdateExceptionAsync(User, created.ExceptionId, new("DISMISSED", null), Ct);
        Assert.Equal(409, (await Fails(() => svc.UpdateExceptionAsync(User, created.ExceptionId, new("RESOLVED", null), Ct))).Status);
        Assert.Equal(400, (await Fails(() => svc.UpdateExceptionAsync(User, created.ExceptionId, new("DISMISSED", null), Ct))).Status);
        Assert.Equal(400, (await Fails(() => svc.UpdateExceptionAsync(User, created.ExceptionId, new("NOPE", null), Ct))).Status);
    }

    [Fact]
    public async Task Exception_outside_scope_cannot_be_read_or_changed()
    {
        var id = Guid.NewGuid();
        _store.Exceptions[id] = new ExceptionRow { ExceptionId = id, PropertyId = OutOfScope, StatusCode = "OPEN", SeverityCode = "HIGH", Title = "t" };
        Assert.Equal(404, (await Fails(() => Service().GetExceptionAsync(User, id, Ct))).Status);
        Assert.Equal(404, (await Fails(() => Service().UpdateExceptionAsync(User, id, new("RESOLVED", null), Ct))).Status);
    }

    [Fact]
    public async Task Action_from_an_exception_takes_its_property_and_audits_assignment()
    {
        var svc = Service();
        var e = await NewException();
        var a = await svc.CreateActionAsync(User, new("Call the leasing office", null, "high", new DateOnly(2026, 12, 10), GoodAssignee, null, null, e.ExceptionId), Ct);
        Assert.Equal(InScope, a.PropertyId);
        Assert.Equal(GoodAssignee, a.AssignedToUserId);
        Assert.Equal("HIGH", a.PriorityCode);
        Assert.Contains(_audit.Events, x => x.Type == "ACTION_CREATED");
        Assert.Single((await svc.GetExceptionAsync(User, e.ExceptionId, Ct)).Actions);
    }

    [Fact]
    public async Task Action_needs_a_property_or_exception_and_a_valid_assignee_and_a_future_due_date()
    {
        var svc = Service();
        var noLink = await Fails(() => svc.CreateActionAsync(User, new("t", null, "LOW", null, null, null, null, null), Ct));
        Assert.Contains("propertyId", noLink.Errors!.Keys);
        var past = await Fails(() => svc.CreateActionAsync(User, new("t", null, "LOW", new DateOnly(2026, 12, 5), null, InScope, null, null), Ct));
        Assert.Contains("dueDate", past.Errors!.Keys);
        var assignee = await Fails(() => svc.CreateActionAsync(User, new("t", null, "LOW", null, BadAssignee, InScope, null, null), Ct));
        Assert.Contains("assignedToUserId", assignee.Errors!.Keys);
        Assert.Equal(404, (await Fails(() => svc.CreateActionAsync(User, new("t", null, "LOW", null, null, OutOfScope, null, null), Ct))).Status);
    }

    [Fact]
    public async Task Action_completes_then_is_read_only_until_reopened()
    {
        var svc = Service();
        var a = await svc.CreateActionAsync(User, new("Fix it", null, "MEDIUM", null, null, InScope, null, null), Ct);
        var done = await svc.UpdateActionAsync(User, a.ActionId, new(null, null, null, "completed", null, null), Ct);
        Assert.Equal("COMPLETED", done.StatusCode);
        Assert.NotNull(done.CompletedAtUtc);

        Assert.Equal(409, (await Fails(() => svc.UpdateActionAsync(User, a.ActionId, new("Renamed", null, null, null, null, null), Ct))).Status);

        var reopened = await svc.UpdateActionAsync(User, a.ActionId, new(null, null, null, "OPEN", null, null), Ct);
        Assert.Equal("OPEN", reopened.StatusCode);
        Assert.Null(reopened.CompletedAtUtc);
        Assert.Equal(new[] { "ACTION_CREATED", "ACTION_STATUS_CHANGED", "ACTION_REOPENED" }, _audit.Events.Select(e => e.Type));
    }

    [Fact]
    public async Task Reassigning_to_someone_who_cannot_see_the_property_is_rejected_and_changes_nothing()
    {
        var svc = Service();
        var a = await svc.CreateActionAsync(User, new("Fix it", null, "MEDIUM", null, null, InScope, null, null), Ct);
        var ex = await Fails(() => svc.UpdateActionAsync(User, a.ActionId, new(null, null, null, null, null, BadAssignee), Ct));
        Assert.Contains("assignedToUserId", ex.Errors!.Keys);
        Assert.Null(_store.Actions[a.ActionId].AssignedToUserId);
        Assert.Single(_audit.Events);
    }

    [Fact]
    public async Task Update_needs_a_field_and_a_blocked_action_cannot_jump_to_completed()
    {
        var svc = Service();
        var a = await svc.CreateActionAsync(User, new("Fix it", null, "MEDIUM", null, null, InScope, null, null), Ct);
        Assert.Contains("body", (await Fails(() => svc.UpdateActionAsync(User, a.ActionId, new(null, null, null, null, null, null), Ct))).Errors!.Keys);
        await svc.UpdateActionAsync(User, a.ActionId, new(null, null, null, "BLOCKED", null, null), Ct);
        Assert.Equal(409, (await Fails(() => svc.UpdateActionAsync(User, a.ActionId, new(null, null, null, "COMPLETED", null, null), Ct))).Status);
    }

    [Fact]
    public async Task Comment_is_audited_without_its_text_and_out_of_scope_is_not_found()
    {
        var svc = Service();
        var a = await svc.CreateActionAsync(User, new("Fix it", null, "MEDIUM", null, null, InScope, null, null), Ct);
        var c = await svc.AddCommentAsync(User, a.ActionId, new("  Called the owner. "), Ct);
        Assert.Equal("Called the owner.", c.CommentText);
        var audited = _audit.Events.Single(e => e.Type == "ACTION_COMMENTED");
        Assert.DoesNotContain("Called", System.Text.Json.JsonSerializer.Serialize(audited.Metadata));
        Assert.Equal(400, (await Fails(() => svc.AddCommentAsync(User, a.ActionId, new(" "), Ct))).Status);
        Assert.Equal(404, (await Fails(() => svc.AddCommentAsync(User, Guid.NewGuid(), new("x"), Ct))).Status);
    }

    [Fact]
    public async Task An_exception_type_outside_the_vocabulary_is_refused_and_every_listed_type_is_accepted()
    {
        var bad = await Fails(() => Service().CreateExceptionAsync(User, new("MADE_UP_KIND", "HIGH", InScope, null, null, "x", null, null, null), Ct));
        Assert.Contains("exceptionTypeCode", bad.Errors!.Keys);
        foreach (var type in Lifecycle.ExceptionTypes)
            Assert.Equal(type, (await Service().CreateExceptionAsync(User, new(type, "LOW", InScope, null, null, "x", null, null, null), Ct)).ExceptionTypeCode);
    }

    [Fact]
    public async Task Notes_are_listed_for_an_action_in_scope_and_out_of_scope_is_not_found()
    {
        var svc = Service();
        var a = await svc.CreateActionAsync(User, new("Fix it", null, "MEDIUM", null, null, InScope, null, null), Ct);
        await svc.AddCommentAsync(User, a.ActionId, new("First note"), Ct);
        await svc.AddCommentAsync(User, a.ActionId, new("Second note"), Ct);
        var notes = await svc.ListCommentsAsync(User, a.ActionId, Ct);
        Assert.Equal(["First note", "Second note"], notes.Select(n => n.CommentText).ToArray());
        Assert.Equal(404, (await Fails(() => svc.ListCommentsAsync(User, Guid.NewGuid(), Ct))).Status);
    }

    [Fact]
    public async Task Assignees_are_listed_for_a_property_in_scope_only()
    {
        var svc = Service();
        Assert.Single(await svc.ListAssigneesAsync(User, InScope, Ct));
        Assert.Equal(404, (await Fails(() => svc.ListAssigneesAsync(User, Guid.NewGuid(), Ct))).Status);
    }

    [Fact]
    public async Task Counts_cover_open_actions_and_use_the_as_of_date_for_overdue()
    {
        void Add(string status, DateOnly due)
        {
            var id = Guid.NewGuid();
            _store.Actions[id] = new ActionRow { ActionId = id, PropertyId = InScope, Title = "A", PriorityCode = "LOW", StatusCode = status, DueDate = due, CreatedByUserId = Guid.NewGuid() };
        }
        Add("OPEN", new DateOnly(2026, 12, 1));
        Add("OPEN", new DateOnly(2026, 12, 6));
        Add("COMPLETED", new DateOnly(2026, 12, 1));
        Assert.Equal(new ActionCounts(2, 1), await Service().CountActionsAsync(User, null, null, Ct));
        Assert.Equal(new ActionCounts(0, 0), await Service().CountActionsAsync(User, null, OutOfScope, Ct));
    }

    [Fact]
    public async Task Overdue_is_reported_for_open_actions_past_their_due_date()
    {
        var id = Guid.NewGuid();
        _store.Actions[id] = new ActionRow { ActionId = id, PropertyId = InScope, Title = "Old", PriorityCode = "LOW", StatusCode = "OPEN", DueDate = new DateOnly(2026, 12, 1), CreatedByUserId = Guid.NewGuid() };
        Assert.True((await Service().GetActionAsync(User, id, Ct)).IsOverdue);
    }

    [Fact]
    public async Task Paging_and_filters_are_validated()
    {
        var svc = Service();
        Assert.Equal(400, (await Fails(() => svc.ListExceptionsAsync(User, new(null, null, "BOGUS", null), null, null, Ct))).Status);
        Assert.Equal(400, (await Fails(() => svc.ListActionsAsync(User, new(null, null, null, false), null, 0, Ct))).Status);
        Assert.Equal(400, (await Fails(() => svc.ListActionsAsync(User, new(null, null, null, false), "not-a-cursor!", null, Ct))).Status);
    }
}
