namespace CampusInsights.Api.Contracts;

// Access (Phase 16 part D): temporary delegation, access review and access domains. Public ids and names only.

public sealed record DelegationData(Guid DelegationId, Guid RequestedByUserId, string RequestedByName, Guid DelegateUserId, string DelegateName, string ScopeType, Guid ScopeId, string ScopeName,
    string Reason, DateTime RequestedAtUtc, DateTime ExpiresAtUtc, string StatusCode, string? DecidedByName, DateTime? DecidedAtUtc, string? DecisionNote, bool CanDecide, bool CanRevoke);
public sealed record DelegationListData(IReadOnlyList<DelegationData> Items);
public sealed record DelegationCreateRequest(Guid? DelegateUserId, string? ScopeType, Guid? ScopeId, string? Reason, DateTime? ExpiresAtUtc);
public sealed record DelegationDecisionRequest(string? Note);

public sealed record AccessReviewItem(Guid GrantId, Guid UserId, string UserName, string DomainCode, string ScopeType, Guid ScopeId, string ScopeName, string GrantType, DateTime EffectiveStartUtc,
    DateTime? EffectiveEndUtc, string GrantedBy, DateTime? LastLoginAtUtc, DateTime? LastReviewedAtUtc, string? LastDecision, IReadOnlyList<string> Flags, bool CanReview);
public sealed record AccessReviewData(IReadOnlyList<AccessReviewItem> Items, int Flagged, int ReviewCycleDays, int InactiveUserDays);
public sealed record AccessReviewRequest(Guid? GrantId, string? Decision, string? Note);

public sealed record AccessDomainData(string DomainCode, IReadOnlyList<string> Permissions, IReadOnlyList<string> Roles, int Users);
public sealed record AccessDomainListData(IReadOnlyList<AccessDomainData> Items);

public sealed record PersonData(Guid UserId, string DisplayName);
public sealed record PersonListData(IReadOnlyList<PersonData> Items);
