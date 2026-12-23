using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Endpoints;

namespace CampusInsights.Api.Services;

/// <summary>Who answers for a property, for callers that must not be able to change anything.</summary>
public interface IDutyReader
{
    Task<IReadOnlyList<DutyWho>> WhoAsync(UserRecord user, Guid propertyId, CancellationToken ct);
}

public interface IDutyOverviewReader
{
    Task<ResponsibilityOverview> OverviewAsync(UserRecord user, bool mayManage, CancellationToken ct);
}

public interface IResponsibilityService : IDutyReader, IDutyOverviewReader
{
    Task<IReadOnlyList<ActionAssignee>> PeopleAsync(UserRecord user, string? scopeType, Guid scopeId, CancellationToken ct);
    Task<ResponsibilityOverview> SetAsync(UserRecord user, ResponsibilitySetRequest request, CancellationToken ct);
    Task<ExceptionOwnership> OwnershipAsync(UserRecord user, Guid exceptionId, bool mayManage, bool mayWrite, CancellationToken ct);
    Task<ExceptionOwnership> AcknowledgeAsync(UserRecord user, Guid exceptionId, bool mayManage, bool mayWrite, CancellationToken ct);
    Task<ExceptionOwnership> AssignAsync(UserRecord user, Guid exceptionId, OwnershipAssignRequest request, bool mayManage, CancellationToken ct);
    Task<ExceptionOwnership> NotMineAsync(UserRecord user, Guid exceptionId, OwnershipReturnRequest request, bool mayManage, bool mayWrite, CancellationToken ct);
}

/// <summary>Who answers for what, and who owns each exception (collaboration C0). Responsibility never grants access: the store only chooses among people who already see the scope.</summary>
public sealed class ResponsibilityService(IResponsibilityStore store, IAuditLog audit, IClock clock) : IResponsibilityService
{
    public const int MaxPeople = 200;

    public async Task<ResponsibilityOverview> OverviewAsync(UserRecord user, bool mayManage, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var scopes = await store.ScopesAsync(user.Id, now, ct);
        var places = await store.PlacesAsync(user.Id, now, ct);
        var rows = await store.EntriesAsync(scopes.Select(s => s.ScopeId).ToList(), now, ct);
        var gaps = ResponsibilityRules.Gaps(
            places.Select(p => new DutyPlace(p.PropertyId, p.RegionId, p.OrganizationId)).ToList(),
            rows.Select(r => new DutyEntry(r.DutyCode, r.ScopeTypeCode, r.ScopeId, r.BackupUserId is not null)).ToList());
        var names = places.ToDictionary(p => p.PropertyId, p => p.PropertyName);
        return new ResponsibilityOverview(
            ResponsibilityRules.Duties.Select(d => new DutyInfo(d.Code, d.Label)).ToList(),
            scopes.Select(s => new DutyScope(s.ScopeTypeCode, s.ScopeId, s.ScopeName, mayManage && s.SeesAll)).ToList(),
            rows.Select(r => new DutyAssignment(r.DutyCode, r.ScopeTypeCode, r.ScopeId, r.PrimaryUserId, r.PrimaryName, r.BackupUserId, r.BackupName)).ToList(),
            gaps.Select(g => new DutyGapItem(g.PropertyId, names[g.PropertyId], g.DutyCode, g.NoPrimary)).ToList());
    }

    public async Task<IReadOnlyList<DutyWho>> WhoAsync(UserRecord user, Guid propertyId, CancellationToken ct)
    {
        var rows = await store.WhoAsync(user.Id, clock.UtcNow, propertyId, ct) ?? throw ApiException.NotFound();
        var byDuty = rows.ToLookup(r => r.DutyCode);
        static DutyPerson? Person(WhoRow? r) => r is null ? null : new DutyPerson(r.UserId, r.DisplayName, r.ScopeTypeCode);
        return ResponsibilityRules.Duties.Select(d =>
        {
            // The same person can stand in two places; they are named once.
            var line = byDuty[d.Code].OrderBy(r => r.CandidateRank).DistinctBy(r => r.UserId).ToList();
            return new DutyWho(d.Code, d.Label, Person(line.ElementAtOrDefault(0)), Person(line.ElementAtOrDefault(1)));
        }).ToList();
    }

    public async Task<IReadOnlyList<ActionAssignee>> PeopleAsync(UserRecord user, string? scopeType, Guid scopeId, CancellationToken ct)
    {
        var type = await ManagedScopeAsync(user, scopeType, scopeId, ct);
        return (await store.PeopleAsync(clock.UtcNow, type, scopeId, MaxPeople, ct)).Select(p => new ActionAssignee(p.UserId, p.DisplayName)).ToList();
    }

    public async Task<ResponsibilityOverview> SetAsync(UserRecord user, ResponsibilitySetRequest r, CancellationToken ct)
    {
        var duty = r.DutyCode?.Trim().ToUpperInvariant();
        var errors = new Dictionary<string, string[]>();
        if (!ResponsibilityRules.IsDuty(duty)) errors["dutyCode"] = ["Choose a duty."];
        if (r.ScopeId is null) errors["scopeId"] = ["Choose a place."];
        if (r.PrimaryUserId is null && r.BackupUserId is not null) errors["backupUserId"] = ["A backup needs a primary."];
        if (r.PrimaryUserId is not null && r.PrimaryUserId == r.BackupUserId) errors["backupUserId"] = ["The backup is a different person."];
        if (errors.Count > 0) throw ApiException.Invalid(errors: errors);
        var type = await ManagedScopeAsync(user, r.ScopeTypeCode, r.ScopeId!.Value, ct);
        if (!await store.SetAsync(user.Id, clock.UtcNow, type, r.ScopeId.Value, duty!, r.PrimaryUserId, r.BackupUserId, ct))
            throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["primaryUserId"] = ["Name someone who can already see all of this place."] });
        await audit.WriteAsync(user.ExternalSubject, "RESPONSIBILITY_CHANGED", "RESPONSIBILITY", r.ScopeId, AuditOutcome.Success,
            new { scopeType = type, duty, primaryUserId = r.PrimaryUserId, backupUserId = r.BackupUserId }, ct);
        return await OverviewAsync(user, true, ct);
    }

    public async Task<ExceptionOwnership> OwnershipAsync(UserRecord user, Guid exceptionId, bool mayManage, bool mayWrite, CancellationToken ct)
    {
        var o = await store.OwnershipAsync(user.Id, clock.UtcNow, exceptionId, ct) ?? throw ApiException.NotFound();
        var history = await store.HistoryAsync(exceptionId, ct);
        var canAssign = mayWrite && (o.OwnerUserId is null || o.IsMine || mayManage);
        return new ExceptionOwnership(exceptionId, o.DutyCode, ResponsibilityRules.Label(o.DutyCode), o.OwnerUserId, o.OwnerName, o.IsMine, canAssign, o.SourceCode, o.AssignedAtUtc, o.AcknowledgedAtUtc,
            o.NotMineCount, history.Select(h => new OwnershipHistoryItem(h.OwnerName, h.SourceCode, h.EndCode, h.ReasonText, h.AssignedAtUtc)).ToList());
    }

    public async Task<ExceptionOwnership> AcknowledgeAsync(UserRecord user, Guid exceptionId, bool mayManage, bool mayWrite, CancellationToken ct)
    {
        Throw(await store.AcknowledgeAsync(user.Id, clock.UtcNow, exceptionId, ct));
        await audit.WriteAsync(user.ExternalSubject, "EXCEPTION_OWNER_ACKNOWLEDGED", "EXCEPTION", exceptionId, AuditOutcome.Success, null, ct);
        return await OwnershipAsync(user, exceptionId, mayManage, mayWrite, ct);
    }

    public async Task<ExceptionOwnership> AssignAsync(UserRecord user, Guid exceptionId, OwnershipAssignRequest r, bool mayManage, CancellationToken ct)
    {
        if (r.UserId is not { } to) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["userId"] = ["Choose a person."] });
        // Taking an ownerless item or taking it for yourself needs no reason; passing it to someone else does.
        var reason = ResponsibilityRules.Reason(r.Reason);
        var current = await store.OwnershipAsync(user.Id, clock.UtcNow, exceptionId, ct) ?? throw ApiException.NotFound();
        if (current.OwnerUserId is not null && current.OwnerUserId != to && reason is null) throw ReasonNeeded();
        Throw(await store.AssignAsync(user.Id, clock.UtcNow, exceptionId, to, reason, mayManage, ct));
        await audit.WriteAsync(user.ExternalSubject, "EXCEPTION_OWNER_ASSIGNED", "EXCEPTION", exceptionId, AuditOutcome.Success, new { ownerUserId = to }, ct);
        return await OwnershipAsync(user, exceptionId, mayManage, true, ct);
    }

    public async Task<ExceptionOwnership> NotMineAsync(UserRecord user, Guid exceptionId, OwnershipReturnRequest r, bool mayManage, bool mayWrite, CancellationToken ct)
    {
        var reason = ResponsibilityRules.Reason(r.Reason) ?? throw ReasonNeeded();
        Throw(await store.NotMineAsync(user.Id, clock.UtcNow, exceptionId, reason, ct));
        // The reason stays with the assignment; the audit row does not copy it.
        await audit.WriteAsync(user.ExternalSubject, "EXCEPTION_OWNER_DECLINED", "EXCEPTION", exceptionId, AuditOutcome.Success, null, ct);
        return await OwnershipAsync(user, exceptionId, mayManage, mayWrite, ct);
    }

    private async Task<string> ManagedScopeAsync(UserRecord user, string? scopeType, Guid scopeId, CancellationToken ct)
    {
        var type = scopeType?.Trim().ToUpperInvariant() ?? "";
        if (!ResponsibilityRules.ScopeTypes.Contains(type)) throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["scopeTypeCode"] = ["Use PROPERTY, REGION or ORGANIZATION."] });
        var scope = (await store.ScopesAsync(user.Id, clock.UtcNow, ct)).FirstOrDefault(s => s.ScopeTypeCode == type && s.ScopeId == scopeId) ?? throw ApiException.NotFound();
        return scope.SeesAll ? type : throw ApiException.Forbidden();
    }

    private static ApiException ReasonNeeded() => ApiException.Invalid(errors: new Dictionary<string, string[]>
        { ["reason"] = [$"Give a reason of {ResponsibilityRules.MinReasonLength} to {ResponsibilityRules.MaxReasonLength} characters."] });

    private static void Throw(OwnershipResult result)
    {
        switch (result)
        {
            case OwnershipResult.Ok: return;
            case OwnershipResult.NotFound: throw ApiException.NotFound();
            case OwnershipResult.NotYours: throw ApiException.Conflict("Only the owner or a manager can do that. Reload to see who has it now.");
            case OwnershipResult.Closed: throw ApiException.Conflict("A closed exception keeps its owner. Reopen it first.");
            default: throw ApiException.Invalid(errors: new Dictionary<string, string[]> { ["userId"] = ["That person cannot own this: they are not active or cannot open it."] });
        }
    }
}
