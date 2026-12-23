using CampusInsights.Api.Data;

namespace CampusInsights.Api.Tests;

/// <summary>One resident (by user key) and one family member with an access; enough to exercise who reaches which route (FAM6).</summary>
public sealed class FakeFamilySharingStore : IFamilySharingStore
{
    public long ResidentKey { get; set; }
    public long GranteeKey { get; set; }
    public long DelegateKey { get; set; }
    public Guid ShareId { get; } = Guid.NewGuid();
    public NewShareInvitation? Invited { get; private set; }

    public Task<ResidentShareContextRow?> ResidentAsync(long userKey, CancellationToken ct) =>
        Task.FromResult(userKey == ResidentKey ? new ResidentShareContextRow { MoveInOffsetDays = 20 } : null);

    public Task<ResidentShares> SharesAsync(long userKey, CancellationToken ct) => Task.FromResult(new ResidentShares(
        userKey == ResidentKey
            ? [new FamilyShareRow { PublicId = ShareId, RelationshipCode = "SUPPORTER", DisplayName = "Jordan", Email = "jordan@example.com", StatusCode = "ACTIVE", Topics = "MOVE_IN_STATUS" }]
            : [], [], [], []));

    public Task<bool> AssignTaskAsync(long userKey, Guid relationshipId, string taskCode, DateOnly dueDate, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(userKey == ResidentKey && relationshipId == ShareId);

    public Task<bool> WithdrawTaskAsync(long userKey, Guid taskId, CancellationToken ct) => Task.FromResult(false);

    public Task<Guid?> InviteAsync(long userKey, NewShareInvitation invitation, CancellationToken ct)
    {
        Invited = invitation;
        return Task.FromResult<Guid?>(Guid.NewGuid());
    }

    public Task<bool> UpdateAsync(long userKey, Guid relationshipId, IReadOnlyList<string> topics, string purpose, DateTime? endUtc, bool endsAtMoveIn, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(userKey == ResidentKey && relationshipId == ShareId);

    public Task<bool> RevokeAsync(long userKey, Guid relationshipId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(userKey == ResidentKey && relationshipId == ShareId);

    public Task<bool> WithdrawInvitationAsync(long userKey, Guid invitationId, CancellationToken ct) => Task.FromResult(false);

    public Task<FamilyScopeRow?> ScopeAsync(long userKey, Guid? relationshipId, DateOnly today, DateTime nowUtc, CancellationToken ct) =>
        Task.FromResult(userKey == GranteeKey
            ? new FamilyScopeRow { RelationshipCode = "SUPPORTER", SourceCode = "RESIDENT_INVITATION", StartUtc = nowUtc, Topics = "MOVE_IN_STATUS" }
            : userKey == DelegateKey
                ? new FamilyScopeRow { RelationshipCode = "DELEGATE", SourceCode = "RESIDENT_DELEGATION", StartUtc = nowUtc, Topics = "MOVE_IN_TASKS,MOVE_IN_PICKUP" }
                : null);

    public Task<bool> LeaveAsync(long userKey, Guid? relationshipId, DateTime nowUtc, CancellationToken ct) => Task.FromResult(userKey == GranteeKey);
}
