using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IFamilySharingService
{
    Task<FamilySharingData> ResidentViewAsync(UserRecord user, CancellationToken ct);
    Task<CreatedFamilyInvitation> InviteAsync(UserRecord user, CreateFamilyShareRequest request, CancellationToken ct);
    Task<FamilySharingData> UpdateAsync(UserRecord user, Guid relationshipId, UpdateFamilyShareRequest request, CancellationToken ct);
    Task<FamilySharingData> RevokeAsync(UserRecord user, Guid relationshipId, CancellationToken ct);
    Task<FamilySharingData> WithdrawAsync(UserRecord user, Guid invitationId, CancellationToken ct);
    Task<FamilySharingData> AssignTaskAsync(UserRecord user, Guid relationshipId, AssignFamilyTaskRequest request, CancellationToken ct);
    Task<FamilySharingData> WithdrawTaskAsync(UserRecord user, Guid taskId, CancellationToken ct);
    Task<FamilyScopeData> ScopeAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
    Task LeaveAsync(UserRecord user, Guid? relationshipId, CancellationToken ct);
}

/// <summary>
/// FAM6. The resident decides who helps, what they see and until when; a supporter or delegate reads only their own access. The rules are in <see cref="FamilySharingRules"/>, and the
/// store repeats the ownership test in every statement. Each change is audited with no address, token or internal key in the record.
/// </summary>
public sealed class FamilySharingService(IFamilySharingStore store, IAuditLog audit, IClock clock) : IFamilySharingService
{
    private const string ResidentNote =
        "Nothing is shared until you choose it here. Invitations are not sent: you get the link to pass on yourself, and the code it asks for is shown on the page. You can stop any access at once.";
    private const string ScopeNote = "The resident chose this and can change or stop it at any time. Being family gives no access by itself.";

    public async Task<FamilySharingData> ResidentViewAsync(UserRecord user, CancellationToken ct)
    {
        var moveIn = await MoveInAsync(user, ct);
        var shares = await store.SharesAsync(user.Id, ct);
        var now = clock.UtcNow;
        var today = clock.Today;
        var people = shares.Invitations.Select(i => Share(i, "INVITATION", i.Email, "PENDING"))
            .Concat(shares.Relationships.Select(r => Share(r, "RELATIONSHIP", r.DisplayName ?? r.Email,
                FamilySharingRules.Status(r.StatusCode, r.EndUtc, r.EndsAtMoveIn, moveIn, today, now))))
            .ToList();
        var log = shares.Log.Select(l => new FamilyAccessEntryData(l.DisplayName, Name(l.RelationshipCode),
            FamilySharingRules.Topics.FirstOrDefault(t => t.Code == l.WhatCode)?.Label ?? "Looked at what is shared with them", l.OccurredAtUtc)).ToList();
        return new FamilySharingData(people, FamilySharingRules.Topics.Select(Topic).ToList(), log, DateOnly.FromDateTime(now), moveIn,
            FamilySharingRules.SupporterMaxDays, FamilySharingRules.DelegateMaxDays, ResidentNote,
            FamilySupporterRules.TaskChoices.Select(t => new FamilyTaskChoiceData(t.Code, t.Title, t.Instruction)).ToList(),
            shares.Tasks.Select(t => new FamilyAssignedTaskData(t.PublicId, t.ShareId, FamilySupporterRules.FindTask(t.TaskCode)?.Title ?? t.TaskCode,
                DateOnly.FromDateTime(t.DueDate), t.StatusCode, t.AcknowledgedAtUtc is not null)).ToList(),
            today, FamilySupporterRules.MaxTaskDays);
    }

    public async Task<FamilySharingData> AssignTaskAsync(UserRecord user, Guid relationshipId, AssignFamilyTaskRequest request, CancellationToken ct)
    {
        var errors = FamilySupporterRules.CheckAssign(request.TaskCode, request.DueDate, clock.Today);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        if (!await store.AssignTaskAsync(user.Id, relationshipId, request.TaskCode!, request.DueDate!.Value, clock.UtcNow, ct))
            throw ApiException.Conflict("That task could not be given. Check that tasks are shared with this person and that they do not already have it.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_TASK_ASSIGNED", "Relationship", relationshipId, AuditOutcome.Success, new { task = request.TaskCode }, ct);
        return await ResidentViewAsync(user, ct);
    }

    public async Task<FamilySharingData> WithdrawTaskAsync(UserRecord user, Guid taskId, CancellationToken ct)
    {
        if (!await store.WithdrawTaskAsync(user.Id, taskId, ct)) throw ApiException.NotFound("There is no such task to take back.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_TASK_WITHDRAWN", "FamilyShareTask", taskId, AuditOutcome.Success, null, ct);
        return await ResidentViewAsync(user, ct);
    }

    public async Task<CreatedFamilyInvitation> InviteAsync(UserRecord user, CreateFamilyShareRequest request, CancellationToken ct)
    {
        var moveIn = await MoveInAsync(user, ct);
        var now = clock.UtcNow;
        var errors = new Dictionary<string, string[]>(FamilySharingRules.Check(
            request.RelationshipCode, request.Topics, request.Purpose, request.LastDay, request.EndsAtMoveIn, DateOnly.FromDateTime(now), clock.Today, moveIn));
        if (!FamilyInvitationRules.LooksLikeEmail(request.Email?.Trim())) errors["email"] = ["Enter their email address."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var token = FamilyInvitationRules.NewToken();
        var accessEnd = FamilySharingRules.EndUtcFor(request.LastDay);
        var expires = FamilyInvitationRules.ExpiryFrom(now);
        if (accessEnd is { } end && end < expires) expires = end;
        var made = await store.InviteAsync(user.Id, new NewShareInvitation(request.RelationshipCode!, request.Email!.Trim().ToLowerInvariant(),
            string.Join(',', request.Topics!.Distinct(StringComparer.Ordinal)), request.Purpose!.Trim(), accessEnd, request.EndsAtMoveIn, FamilyInvitationRules.HashToken(token), expires), ct)
            ?? throw ApiException.Conflict("An invitation to this address is already open. Withdraw it first.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_SHARE_INVITED", "Invitation", made, AuditOutcome.Success,
            new { relationship = request.RelationshipCode, topics = request.Topics!.Count }, ct);
        return new CreatedFamilyInvitation(made, token, "/family/invite/" + token, expires);
    }

    public async Task<FamilySharingData> UpdateAsync(UserRecord user, Guid relationshipId, UpdateFamilyShareRequest request, CancellationToken ct)
    {
        var moveIn = await MoveInAsync(user, ct);
        var current = (await store.SharesAsync(user.Id, ct)).Relationships.FirstOrDefault(r => r.PublicId == relationshipId) ?? throw ApiException.NotFound();
        var now = clock.UtcNow;
        var errors = FamilySharingRules.Check(
            current.RelationshipCode, request.Topics, request.Purpose, request.LastDay, request.EndsAtMoveIn, DateOnly.FromDateTime(now), clock.Today, moveIn);
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var topics = request.Topics!.Distinct(StringComparer.Ordinal).ToList();
        if (!await store.UpdateAsync(user.Id, relationshipId, topics, request.Purpose!.Trim(), FamilySharingRules.EndUtcFor(request.LastDay), request.EndsAtMoveIn, now, ct))
            throw ApiException.Conflict("This access has already ended. Invite them again if you still want to share.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_SHARE_CHANGED", "Relationship", relationshipId, AuditOutcome.Success, new { topics = topics.Count }, ct);
        return await ResidentViewAsync(user, ct);
    }

    public async Task<FamilySharingData> RevokeAsync(UserRecord user, Guid relationshipId, CancellationToken ct)
    {
        if (!await store.RevokeAsync(user.Id, relationshipId, clock.UtcNow, ct)) throw ApiException.NotFound("There is no open access to stop.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_SHARE_REVOKED", "Relationship", relationshipId, AuditOutcome.Success, null, ct);
        return await ResidentViewAsync(user, ct);
    }

    public async Task<FamilySharingData> WithdrawAsync(UserRecord user, Guid invitationId, CancellationToken ct)
    {
        if (!await store.WithdrawInvitationAsync(user.Id, invitationId, ct)) throw ApiException.NotFound("There is no open invitation to withdraw.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_SHARE_WITHDRAWN", "Invitation", invitationId, AuditOutcome.Success, null, ct);
        return await ResidentViewAsync(user, ct);
    }

    public async Task<FamilyScopeData> ScopeAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        var row = await store.ScopeAsync(user.Id, relationshipId, clock.Today, clock.UtcNow, ct)
            ?? throw ApiException.Forbidden("You have no open access from a resident.");
        var granted = (row.Topics ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        var possible = FamilySharingRules.TopicsFor(row.RelationshipCode);
        var source = row.SourceCode == "RESIDENT_DELEGATION" ? "Delegated by the resident" : "Invited by the resident";
        return new FamilyScopeData(row.RelationshipCode, Name(row.RelationshipCode), row.PropertyName, row.PurposeText, source, row.StartUtc,
            FamilySharingRules.LastDayFor(row.EndUtc), row.EndsAtMoveIn,
            possible.Where(t => granted.Contains(t.Code)).Select(Topic).ToList(), possible.Where(t => !granted.Contains(t.Code)).Select(Topic).ToList(),
            FamilyInvitationRules.WillNotSee(), ScopeNote);
    }

    public async Task LeaveAsync(UserRecord user, Guid? relationshipId, CancellationToken ct)
    {
        if (!await store.LeaveAsync(user.Id, relationshipId, clock.UtcNow, ct)) throw ApiException.NotFound("You have no open access to end.");
        await audit.WriteAsync(user.ExternalSubject, "FAMILY_SHARE_LEFT", "Relationship", relationshipId, AuditOutcome.Success, null, ct);
    }

    private async Task<DateOnly> MoveInAsync(UserRecord user, CancellationToken ct)
    {
        var row = await store.ResidentAsync(user.Id, ct) ?? throw ApiException.NotFound("No resident record was found.");
        return row.MoveInDate is { } d ? DateOnly.FromDateTime(d) : clock.Today.AddDays(row.MoveInOffsetDays ?? 0);
    }

    private static string Name(string code) => ConstituentCatalog.Find("family", code)?.Name ?? code;

    private static FamilyShareTopicData Topic(FamilySharingRules.Topic t) => new(t.Code, t.Label, t.Explanation, t.Roles);

    private static FamilyShareData Share(FamilyShareRow r, string kind, string person, string status) => new(
        r.PublicId, kind, r.RelationshipCode, Name(r.RelationshipCode), person, r.PurposeText, status,
        (r.Topics ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries), r.SinceUtc, FamilySharingRules.LastDayFor(r.EndUtc), r.EndsAtMoveIn);
}
