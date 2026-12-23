using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Services;

public interface IAccessReviewReader
{
    Task<DelegationListData> ListAsync(UserRecord user, bool isAdmin, CancellationToken ct);
    Task<AccessReviewData> ReviewListAsync(UserRecord user, CancellationToken ct);
}

public interface IAccessAdminService : IAccessReviewReader
{
    Task<DelegationData> RequestAsync(UserRecord user, DelegationCreateRequest request, CancellationToken ct);
    Task<DelegationData> DecideAsync(UserRecord user, Guid id, bool approve, DelegationDecisionRequest? request, CancellationToken ct);
    Task<DelegationData> CancelAsync(UserRecord user, Guid id, CancellationToken ct);
    Task<DelegationData> RevokeAsync(UserRecord user, bool isAdmin, Guid id, CancellationToken ct);
    Task<PersonListData> PeopleAsync(UserRecord user, CancellationToken ct);
    Task<AccessReviewData> ReviewAsync(UserRecord user, AccessReviewRequest request, CancellationToken ct);
    Task<AccessDomainListData> DomainsAsync(CancellationToken ct);
}

/// <summary>
/// Access administration (Phase 16 part D): temporary delegation (IAM-004), access review (IAM-006) and access domains (IAM-005). Approval and review are done by someone other than the
/// person concerned, scope is checked in SQL, and every change is audited.
/// </summary>
public sealed class AccessAdminService(IAccessStore store, IAuditLog audit, IClock clock) : IAccessAdminService
{
    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    private DelegationData Map(DelegationRow r, UserRecord viewer, bool isAdmin)
    {
        var now = clock.UtcNow;
        var status = AccessRules.EffectiveStatus(r.StatusCode, r.ExpiresAtUtc, now);
        var canDecide = status == AccessRules.Requested && AccessRules.MayDecide(isAdmin, viewer.Id, r.RequesterKey, r.DelegateKey);
        var canRevoke = AccessRules.CanRevoke(status) && (isAdmin || viewer.Id == r.RequesterKey || viewer.Id == r.DeciderKey);
        return new DelegationData(r.DelegationId, r.RequestedByUserId, r.RequestedByName, r.DelegateUserId, r.DelegateName, r.ScopeType, r.ScopeId, r.ScopeName, r.ReasonText,
            r.RequestedAtUtc, r.ExpiresAtUtc, status, r.DecidedByName, r.DecidedAtUtc, r.DecisionNote, canDecide, canRevoke);
    }

    private async Task<DelegationData> ReloadAsync(UserRecord user, bool isAdmin, Guid id, CancellationToken ct) =>
        Map(await store.DelegationAsync(id, ct) ?? throw ApiException.NotFound(), user, isAdmin);

    public async Task<DelegationData> RequestAsync(UserRecord user, DelegationCreateRequest request, CancellationToken ct)
    {
        var problems = AccessRules.DelegationProblems(request.ScopeType, request.Reason, request.ExpiresAtUtc, clock.UtcNow);
        if (request.DelegateUserId is null) problems = new Dictionary<string, string>(problems) { ["delegateUserId"] = "Choose who receives the access." };
        if (request.ScopeId is null) problems = new Dictionary<string, string>(problems) { ["scopeId"] = "Choose a region or property." };
        if (problems.Count > 0) throw ApiException.Invalid(errors: problems.ToDictionary(p => p.Key, p => new[] { p.Value }));

        var (result, id) = await store.CreateDelegationAsync(user.Id, clock.UtcNow,
            new NewDelegation(request.DelegateUserId!.Value, request.ScopeType!, request.ScopeId!.Value, request.Reason!.Trim(), request.ExpiresAtUtc!.Value.ToUniversalTime()), ct);
        switch (result)
        {
            case AccessResult.InvalidDelegate: throw Bad("delegateUserId", "Choose an active colleague in your own access domain.");
            case AccessResult.InvalidScope: throw Bad("scopeId", "You can delegate only what you can see yourself.");
            case AccessResult.Conflict: throw ApiException.Conflict("That person already has, or has requested, temporary access to this.");
        }
        await audit.WriteAsync(user.ExternalSubject, "ACCESS_DELEGATION_REQUESTED", "ACCESS_DELEGATION", id, AuditOutcome.Success, new { request.ScopeType, expires = request.ExpiresAtUtc }, ct);
        return await ReloadAsync(user, false, id!.Value, ct);
    }

    public async Task<DelegationListData> ListAsync(UserRecord user, bool isAdmin, CancellationToken ct) =>
        new((await store.DelegationsAsync(user.Id, isAdmin, ct)).Select(r => Map(r, user, isAdmin)).ToList());

    public async Task<DelegationData> DecideAsync(UserRecord user, Guid id, bool approve, DelegationDecisionRequest? request, CancellationToken ct)
    {
        var note = request?.Note?.Trim();
        if (note is { Length: > AccessRules.MaxReasonLength }) throw Bad("note", $"Keep the note to {AccessRules.MaxReasonLength} characters.");
        var result = await store.DecideDelegationAsync(user.Id, user.ExternalSubject, clock.UtcNow, id, approve, string.IsNullOrEmpty(note) ? null : note, ct);
        switch (result)
        {
            case AccessResult.NotFound: throw ApiException.NotFound();
            case AccessResult.Conflict: throw ApiException.Conflict("That request has already been decided.");
            case AccessResult.Expired: throw ApiException.Conflict("That request has expired.");
            case AccessResult.SelfDecision: throw ApiException.Forbidden("You cannot decide on access that you requested or would receive.");
            case AccessResult.ScopeLost: throw ApiException.Conflict("The requester can no longer see what they asked to delegate.");
        }
        await audit.WriteAsync(user.ExternalSubject, approve ? "ACCESS_DELEGATION_APPROVED" : "ACCESS_DELEGATION_REJECTED", "ACCESS_DELEGATION", id, AuditOutcome.Success, null, ct);
        return await ReloadAsync(user, true, id, ct);
    }

    public async Task<DelegationData> CancelAsync(UserRecord user, Guid id, CancellationToken ct)
    {
        var result = await store.CancelDelegationAsync(user.Id, clock.UtcNow, id, ct);
        if (result == AccessResult.NotFound) throw ApiException.NotFound();
        if (result == AccessResult.Conflict) throw ApiException.Conflict("Only a request that is still waiting can be cancelled.");
        await audit.WriteAsync(user.ExternalSubject, "ACCESS_DELEGATION_CANCELLED", "ACCESS_DELEGATION", id, AuditOutcome.Success, null, ct);
        return await ReloadAsync(user, false, id, ct);
    }

    public async Task<DelegationData> RevokeAsync(UserRecord user, bool isAdmin, Guid id, CancellationToken ct)
    {
        var result = await store.RevokeDelegationAsync(user.Id, isAdmin, clock.UtcNow, id, ct);
        if (result == AccessResult.NotFound) throw ApiException.NotFound();
        if (result == AccessResult.Conflict) throw ApiException.Conflict("Only approved access that has not expired can be ended.");
        await audit.WriteAsync(user.ExternalSubject, "ACCESS_DELEGATION_REVOKED", "ACCESS_DELEGATION", id, AuditOutcome.Success, null, ct);
        return await ReloadAsync(user, isAdmin, id, ct);
    }

    public async Task<PersonListData> PeopleAsync(UserRecord user, CancellationToken ct) =>
        new((await store.PeopleAsync(user.Id, ct)).Select(p => new PersonData(p.UserId, p.DisplayName)).ToList());

    public async Task<AccessReviewData> ReviewListAsync(UserRecord user, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var items = (await store.ReviewItemsAsync(now, ct)).Select(r => new AccessReviewItem(r.GrantId, r.UserId, r.UserName, r.DomainCode, r.ScopeType, r.ScopeId, r.ScopeName, r.GrantType,
            r.EffectiveStartUtc, r.EffectiveEndUtc, r.GrantedBy, r.LastLoginAtUtc, r.LastReviewedAtUtc, r.LastDecision,
            AccessRules.ReviewFlags(r.EffectiveStartUtc, r.EffectiveEndUtc, r.LastLoginAtUtc, r.LastReviewedAtUtc, now), r.UserKey != user.Id)).ToList();
        // Flagged grants first, then the rest in the store's order.
        var ordered = items.OrderByDescending(i => i.Flags.Count > 0).ToList();
        return new AccessReviewData(ordered, items.Count(i => i.Flags.Count > 0), AccessRules.ReviewCycleDays, AccessRules.InactiveUserDays);
    }

    public async Task<AccessReviewData> ReviewAsync(UserRecord user, AccessReviewRequest request, CancellationToken ct)
    {
        if (request.GrantId is null) throw Bad("grantId", "Choose a grant.");
        var decision = request.Decision?.Trim().ToUpperInvariant();
        if (decision is null || !AccessRules.ReviewDecisions.Contains(decision)) throw Bad("decision", "Use CERTIFIED or REVOKED.");
        var note = request.Note?.Trim();
        if (note is { Length: > AccessRules.MaxReasonLength }) throw Bad("note", $"Keep the note to {AccessRules.MaxReasonLength} characters.");
        var result = await store.ReviewAsync(user.Id, clock.UtcNow, request.GrantId.Value, decision, string.IsNullOrEmpty(note) ? null : note, ct);
        switch (result)
        {
            case AccessResult.NotFound: throw ApiException.NotFound();
            case AccessResult.SelfDecision: throw ApiException.Forbidden("You cannot review your own access.");
            case AccessResult.Conflict: throw ApiException.Conflict("That grant has already ended.");
        }
        await audit.WriteAsync(user.ExternalSubject, "ACCESS_REVIEWED", "ACCESS_GRANT", request.GrantId, AuditOutcome.Success, new { decision }, ct);
        return await ReviewListAsync(user, ct);
    }

    public async Task<AccessDomainListData> DomainsAsync(CancellationToken ct) =>
        new((await store.DomainsAsync(ct)).Select(d => new AccessDomainData(d.DomainCode, Split(d.Permissions), Split(d.Roles), d.Users)).ToList());

    private static string[] Split(string s) => s.Length == 0 ? [] : s.Split(';');
}
