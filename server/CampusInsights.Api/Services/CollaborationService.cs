using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

/// <summary>What waits for approval, read only.</summary>
public interface IApprovalReader
{
    Task<ApprovalInboxData> ApprovalsAsync(UserRecord user, CancellationToken ct);
}

public interface ICollaborationService : IApprovalReader
{
    Task<ActionCollaborationData> GetAsync(UserRecord user, Guid actionId, CancellationToken ct);
    Task<ActionCollaborationData> SetKindAsync(UserRecord user, Guid actionId, ActionKindRequest request, CancellationToken ct);
    Task<ActionCollaborationData> AddParticipantAsync(UserRecord user, Guid actionId, ParticipantRequest request, CancellationToken ct);
    Task<ActionCollaborationData> RemoveParticipantAsync(UserRecord user, Guid actionId, Guid personId, CancellationToken ct);
    Task<ActionCollaborationData> AddChecklistAsync(UserRecord user, Guid actionId, ChecklistCreateRequest request, CancellationToken ct);
    Task<ActionCollaborationData> SetChecklistAsync(UserRecord user, Guid actionId, Guid itemId, ChecklistUpdateRequest request, CancellationToken ct);
    Task<ActionCollaborationData> EscalateAsync(UserRecord user, Guid actionId, EscalateRequest request, CancellationToken ct);
    Task<ActionCollaborationData> MentionAsync(UserRecord user, Guid actionId, MentionRequest request, CancellationToken ct);
    Task<IReadOnlyList<ShareRecipientData>> ShareRecipientsAsync(UserRecord user, string? route, CancellationToken ct);
    Task<ShareResultData> ShareAsync(UserRecord user, ShareRequest request, CancellationToken ct);
}

/// <summary>Working an action together, sending a colleague a link and the approvals inbox. A share carries a route, never data, so the receiver sees only their own scope.</summary>
public sealed class CollaborationService(ICollaborationStore store, IReviewStore reviews, IAccessService access, IAuditLog audit, IClock clock) : ICollaborationService
{
    private DateTime Now => clock.UtcNow;

    public async Task<ActionCollaborationData> GetAsync(UserRecord user, Guid actionId, CancellationToken ct)
        => await store.GetAsync(user.Id, Now, actionId, ct) ?? throw ApiException.NotFound();

    public async Task<ActionCollaborationData> SetKindAsync(UserRecord user, Guid actionId, ActionKindRequest request, CancellationToken ct)
    {
        var kind = request.KindCode?.Trim().ToUpperInvariant();
        if (kind is null || !CollaborationRules.Kinds.Contains(kind)) throw Field("kindCode", "Choose a kind from the list.");
        return await Done(user, actionId, await store.SetKindAsync(user.Id, Now, actionId, kind, ct), "ACTION_KIND_SET", ct);
    }

    public async Task<ActionCollaborationData> AddParticipantAsync(UserRecord user, Guid actionId, ParticipantRequest request, CancellationToken ct)
    {
        var role = request.RoleCode?.Trim().ToUpperInvariant();
        if (request.UserId is not { } person) throw Field("userId", "Choose a person.");
        if (role is null || !CollaborationRules.ParticipantRoles.Contains(role)) throw Field("roleCode", "Choose helper or watcher.");
        return await Done(user, actionId, await store.AddParticipantAsync(user.Id, Now, actionId, person, role, ct), "ACTION_PARTICIPANT_ADDED", ct);
    }

    public async Task<ActionCollaborationData> RemoveParticipantAsync(UserRecord user, Guid actionId, Guid personId, CancellationToken ct)
        => await Done(user, actionId, await store.RemoveParticipantAsync(user.Id, Now, actionId, personId, ct), "ACTION_PARTICIPANT_REMOVED", ct);

    public async Task<ActionCollaborationData> AddChecklistAsync(UserRecord user, Guid actionId, ChecklistCreateRequest request, CancellationToken ct)
    {
        var text = request.Text?.Trim();
        if (string.IsNullOrEmpty(text) || text.Length > CollaborationRules.MaxChecklistText) throw Field("text", $"Enter up to {CollaborationRules.MaxChecklistText} characters.");
        return await Done(user, actionId, await store.AddChecklistAsync(user.Id, Now, actionId, text, CollaborationRules.MaxChecklistItems, ct), "ACTION_CHECKLIST_ADDED", ct);
    }

    public async Task<ActionCollaborationData> SetChecklistAsync(UserRecord user, Guid actionId, Guid itemId, ChecklistUpdateRequest request, CancellationToken ct)
    {
        if (request.IsDone is not { } done) throw Field("isDone", "Say whether it is done.");
        return await Done(user, actionId, await store.SetChecklistAsync(user.Id, Now, actionId, itemId, done, ct), "ACTION_CHECKLIST_SET", ct);
    }

    public async Task<ActionCollaborationData> EscalateAsync(UserRecord user, Guid actionId, EscalateRequest request, CancellationToken ct)
    {
        var reason = request.ReasonCode?.Trim().ToUpperInvariant();
        if (reason is null || !CollaborationRules.EscalationReasons.Contains(reason)) throw Field("reasonCode", "Choose a reason from the list.");
        var told = await store.EscalateAsync(user.Id, Now, actionId, CollaborationRules.EscalationRoles, CollaborationRules.ReasonText(reason), ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "ACTION_ESCALATED", "ACTION", actionId, AuditOutcome.Success, new { reason, told }, ct);
        return await GetAsync(user, actionId, ct);
    }

    public async Task<ActionCollaborationData> MentionAsync(UserRecord user, Guid actionId, MentionRequest request, CancellationToken ct)
    {
        var ids = request.UserIds?.Distinct().ToList() ?? [];
        if (ids.Count is 0 or > CollaborationRules.MaxMentions) throw Field("userIds", $"Mention from 1 to {CollaborationRules.MaxMentions} people.");
        return await Done(user, actionId, await store.MentionAsync(user.Id, Now, actionId, ids, ct), "ACTION_MENTIONED", ct);
    }

    public Task<IReadOnlyList<ShareRecipientData>> ShareRecipientsAsync(UserRecord user, string? route, CancellationToken ct)
    {
        if (route is not null && !CollaborationRules.IsShareLink(route)) throw Field("route", "That page cannot be sent.");
        return store.ShareRecipientsAsync(user.Id, Now, route is null ? null : CollaborationRules.PropertyIn(route), route is null ? null : CollaborationRules.PermissionFor(route), ct);
    }

    public async Task<ShareResultData> ShareAsync(UserRecord user, ShareRequest request, CancellationToken ct)
    {
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (request.UserId is not { } person) throw Field("userId", "Choose a person.");
        if (!CollaborationRules.IsShareLink(request.Route)) throw Field("route", "That page cannot be sent.");
        if (note is { Length: > CollaborationRules.MaxShareNote }) throw Field("note", $"Keep the note to {CollaborationRules.MaxShareNote} characters.");
        var name = await store.ShareAsync(user.Id, Now, person, request.Route!, note, ct) ?? throw ApiException.NotFound();
        await audit.WriteAsync(user.ExternalSubject, "PAGE_SHARED", "USER", person, AuditOutcome.Success, new { route = request.Route }, ct);
        return new ShareResultData(name);
    }

    public async Task<ApprovalInboxData> ApprovalsAsync(UserRecord user, CancellationToken ct)
    {
        var p = await access.PermissionsAsync(ct);
        var gates = p.Contains(PermissionCodes.FinanceRead) && p.Contains(PermissionCodes.OperationsRead) && p.Contains(PermissionCodes.ReportsApprove);
        var rows = await store.ApprovalsAsync(user.Id, Now, p.Contains(PermissionCodes.PricingApprove), p.Contains(PermissionCodes.CollectionsApprove), p.Contains(PermissionCodes.ReportsApprove), gates, ct);
        var waiting = (await reviews.WaitingAsync(user.Id, Now, ct)).Where(r => ReviewCatalog.AwaitsDecision(r.ReviewCode, r.KindCode, r.StatusCode, r.IsMine, p))
            .Select(r => new ApprovalItemData(r.KindCode, r.Title, string.Join(" · ", new[] { r.Place, r.Amount?.ToString("N0", CultureInfo.InvariantCulture) }.Where(x => !string.IsNullOrEmpty(x))),
                r.RequestedByName, r.RequestedDate.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), $"/reviews/{r.ReviewCode}"));
        ApprovalItemData[] items = [.. rows.Select(r => Timed(new ApprovalItemData(r.KindCode, r.Title, r.Detail, r.RequestedByName, r.RequestedAtUtc, r.Route), r.DueDate)), .. waiting.Select(i => Timed(i, null))];
        return new ApprovalInboxData([.. items.OrderBy(i => i.DueDate)]);
    }

    private ApprovalItemData Timed(ApprovalItemData item, DateTime? due)
    {
        var asked = DateOnly.FromDateTime(item.RequestedAtUtc);
        return item with
        {
            AgeDays = Math.Max(0, DateOnly.FromDateTime(Now).DayNumber - asked.DayNumber),
            DueDate = due is { } d ? DateOnly.FromDateTime(d) : asked.AddDays(ApprovalTiming.DueDays(item.KindCode)),
            Waiting = ApprovalTiming.Waiting(item.KindCode),
        };
    }

    private async Task<ActionCollaborationData> Done(UserRecord user, Guid actionId, ActionCollabResult result, string eventType, CancellationToken ct)
    {
        if (result == ActionCollabResult.NotFound) throw ApiException.NotFound();
        if (result == ActionCollabResult.InvalidPerson) throw Field("userId", "That person cannot see this property.");
        if (result == ActionCollabResult.Limit) throw ApiException.Conflict("The checklist is full.");
        await audit.WriteAsync(user.ExternalSubject, eventType, "ACTION", actionId, AuditOutcome.Success, null, ct);
        return await GetAsync(user, actionId, ct);
    }

    private static ApiException Field(string name, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [name] = [message] });
}
