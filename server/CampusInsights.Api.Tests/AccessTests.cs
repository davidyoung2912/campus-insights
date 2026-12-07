using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class AccessTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Roles_must_match_the_users_domain()
    {
        Assert.True(AccessRules.RoleAllowed("EMPLOYEE", "EMPLOYEE"));
        Assert.False(AccessRules.RoleAllowed("EMPLOYEE", "INVESTOR"));
        Assert.False(AccessRules.RoleAllowed("INVESTOR", "PLATFORM_ADMIN"));
        Assert.All(AccessRules.Domains, d => Assert.True(AccessRules.IsDomain(d)));
        Assert.False(AccessRules.IsDomain("OTHER"));
    }

    [Fact]
    public void Effective_permissions_are_the_role_permissions_the_domain_allows()
    {
        var domain = new HashSet<string> { "INVESTOR.READ", "REPORTS.EXPORT" };
        var result = AccessRules.EffectivePermissions(["REPORTS.EXPORT", "ADMIN.DATA", "INVESTOR.READ", "INVESTOR.READ"], domain);
        Assert.Equal(["INVESTOR.READ", "REPORTS.EXPORT"], result);
    }

    [Fact]
    public void A_good_request_has_no_problems()
    {
        Assert.Empty(AccessRules.DelegationProblems("PROPERTY", "Covering for planned leave", Now.AddDays(10), Now));
    }

    [Theory]
    [InlineData("SITE", "Covering for planned leave", 10, "scopeType")]
    [InlineData("REGION", "short", 10, "reason")]
    [InlineData("REGION", "Covering for planned leave", -1, "expiresAtUtc")]
    [InlineData("REGION", "Covering for planned leave", 31, "expiresAtUtc")]
    public void Bad_requests_name_the_field(string scope, string reason, int days, string field)
    {
        Assert.Contains(field, AccessRules.DelegationProblems(scope, reason, Now.AddDays(days), Now).Keys);
    }

    [Fact]
    public void Thirty_days_is_allowed_and_missing_expiry_is_refused()
    {
        Assert.Empty(AccessRules.DelegationProblems("REGION", "Covering for planned leave", Now.AddDays(30), Now));
        Assert.Contains("expiresAtUtc", AccessRules.DelegationProblems("REGION", "Covering for planned leave", null, Now).Keys);
    }

    [Theory]
    [InlineData("APPROVED", -1, "EXPIRED")]
    [InlineData("REQUESTED", -1, "EXPIRED")]
    [InlineData("APPROVED", 1, "APPROVED")]
    [InlineData("REVOKED", -1, "REVOKED")]
    [InlineData("REJECTED", -1, "REJECTED")]
    public void An_open_delegation_past_its_expiry_reads_expired(string status, int days, string expected) =>
        Assert.Equal(expected, AccessRules.EffectiveStatus(status, Now.AddDays(days), Now));

    [Fact]
    public void Only_an_admin_who_is_neither_party_decides()
    {
        Assert.True(AccessRules.MayDecide(true, 3, 1, 2));
        Assert.False(AccessRules.MayDecide(false, 3, 1, 2));
        Assert.False(AccessRules.MayDecide(true, 1, 1, 2));
        Assert.False(AccessRules.MayDecide(true, 2, 1, 2));
    }

    [Fact]
    public void Review_flags_find_stale_access()
    {
        Assert.Empty(AccessRules.ReviewFlags(Now.AddDays(-30), null, Now.AddDays(-1), null, Now));
        Assert.Equal(["NEVER_SIGNED_IN"], AccessRules.ReviewFlags(Now.AddDays(-30), null, null, null, Now));
        Assert.Contains("USER_INACTIVE", AccessRules.ReviewFlags(Now.AddDays(-30), null, Now.AddDays(-91), null, Now));
        Assert.DoesNotContain("USER_INACTIVE", AccessRules.ReviewFlags(Now.AddDays(-30), null, Now.AddDays(-90), null, Now));
        Assert.Contains("REVIEW_OVERDUE", AccessRules.ReviewFlags(Now.AddDays(-181), null, Now, null, Now));
        Assert.DoesNotContain("REVIEW_OVERDUE", AccessRules.ReviewFlags(Now.AddDays(-400), null, Now, Now.AddDays(-10), Now)); // a recent review resets the clock
        Assert.Contains("EXPIRING_SOON", AccessRules.ReviewFlags(Now.AddDays(-5), Now.AddDays(10), Now, null, Now));
        Assert.DoesNotContain("EXPIRING_SOON", AccessRules.ReviewFlags(Now.AddDays(-5), Now.AddDays(20), Now, null, Now));
    }

    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }

    private sealed class Store : IAccessStore
    {
        public AccessResult CreateResult { get; set; } = AccessResult.Ok;
        public AccessResult DecideResult { get; set; } = AccessResult.Ok;
        public AccessResult ReviewResult { get; set; } = AccessResult.Ok;
        public DelegationRow Row { get; } = new()
        {
            DelegationId = Guid.NewGuid(), RequestedByName = "A", DelegateName = "B", ScopeType = "PROPERTY", ScopeName = "Harborstone", ReasonText = "Covering for planned leave",
            RequestedAtUtc = Now, ExpiresAtUtc = Now.AddDays(5), StatusCode = "REQUESTED", RequesterKey = 1, DelegateKey = 2,
        };
        public Task<(AccessResult Result, Guid? Id)> CreateDelegationAsync(long requesterKey, DateTime now, NewDelegation d, CancellationToken ct) => Task.FromResult((CreateResult, CreateResult == AccessResult.Ok ? (Guid?)Row.DelegationId : null));
        public Task<IReadOnlyList<DelegationRow>> DelegationsAsync(long userKey, bool all, CancellationToken ct) => Task.FromResult<IReadOnlyList<DelegationRow>>([Row]);
        public Task<DelegationRow?> DelegationAsync(Guid id, CancellationToken ct) => Task.FromResult<DelegationRow?>(Row);
        public Task<AccessResult> DecideDelegationAsync(long deciderKey, string deciderSubject, DateTime now, Guid id, bool approve, string? note, CancellationToken ct) => Task.FromResult(DecideResult);
        public Task<AccessResult> CancelDelegationAsync(long requesterKey, DateTime now, Guid id, CancellationToken ct) => Task.FromResult(AccessResult.Ok);
        public Task<AccessResult> RevokeDelegationAsync(long userKey, bool isAdmin, DateTime now, Guid id, CancellationToken ct) => Task.FromResult(AccessResult.Ok);
        public Task<IReadOnlyList<ReviewRow>> ReviewItemsAsync(DateTime now, CancellationToken ct) => Task.FromResult<IReadOnlyList<ReviewRow>>([
            new() { GrantId = Guid.NewGuid(), UserName = "Quiet", UserKey = 5, EffectiveStartUtc = Now.AddDays(-300), LastLoginAtUtc = Now.AddDays(-200) },
            new() { GrantId = Guid.NewGuid(), UserName = "Active", UserKey = 6, EffectiveStartUtc = Now.AddDays(-10), LastLoginAtUtc = Now },
            new() { GrantId = Guid.NewGuid(), UserName = "Me", UserKey = 9, EffectiveStartUtc = Now.AddDays(-10), LastLoginAtUtc = Now }]);
        public Task<AccessResult> ReviewAsync(long reviewerKey, DateTime now, Guid grantId, string decision, string? note, CancellationToken ct) => Task.FromResult(ReviewResult);
        public Task<IReadOnlyList<DomainRow>> DomainsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<DomainRow>>([new() { DomainCode = "INVESTOR", Permissions = "INVESTOR.READ;REPORTS.EXPORT", Roles = "INVESTOR_REPORTING", Users = 1 }, new() { DomainCode = "UNIVERSITY_PARTNER" }]);
        public Task<IReadOnlyList<PersonRow>> PeopleAsync(long userKey, CancellationToken ct) => Task.FromResult<IReadOnlyList<PersonRow>>([]);
    }

    private static (AccessAdminService Svc, Store Store, Audit Audit) Make() { var s = new Store(); var a = new Audit(); return (new AccessAdminService(s, a, new Clock()), s, a); }
    private static UserRecord User(long id = 1) => new() { Id = id, PublicId = Guid.NewGuid(), ExternalSubject = $"u{id}", DisplayName = $"User {id}" };
    private static DelegationCreateRequest Request() => new(Guid.NewGuid(), "PROPERTY", Guid.NewGuid(), "Covering for planned leave", Now.AddDays(5));

    [Fact]
    public async Task A_request_is_validated_stored_and_audited()
    {
        var (svc, _, audit) = Make();
        var d = await svc.RequestAsync(User(1), Request(), CancellationToken.None);
        Assert.Equal("REQUESTED", d.StatusCode);
        Assert.Contains("ACCESS_DELEGATION_REQUESTED", audit.Types);
        var bad = await Assert.ThrowsAsync<ApiException>(() => svc.RequestAsync(User(1), Request() with { Reason = "no" }, CancellationToken.None));
        Assert.Equal(400, bad.Status);
    }

    [Theory]
    [InlineData(AccessResult.InvalidDelegate, 400)]
    [InlineData(AccessResult.InvalidScope, 400)]
    [InlineData(AccessResult.Conflict, 409)]
    public async Task Store_refusals_become_errors(AccessResult result, int status)
    {
        var (svc, store, audit) = Make();
        store.CreateResult = result;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.RequestAsync(User(1), Request(), CancellationToken.None));
        Assert.Equal(status, ex.Status);
        Assert.Empty(audit.Types);
    }

    [Theory]
    [InlineData(AccessResult.SelfDecision, 403)]
    [InlineData(AccessResult.Conflict, 409)]
    [InlineData(AccessResult.Expired, 409)]
    [InlineData(AccessResult.ScopeLost, 409)]
    [InlineData(AccessResult.NotFound, 404)]
    public async Task A_decision_the_store_refuses_is_not_audited(AccessResult result, int status)
    {
        var (svc, store, audit) = Make();
        store.DecideResult = result;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.DecideAsync(User(3), store.Row.DelegationId, true, null, CancellationToken.None));
        Assert.Equal(status, ex.Status);
        Assert.Empty(audit.Types);
    }

    [Fact]
    public async Task An_approval_is_audited_and_the_list_says_who_can_decide()
    {
        var (svc, store, audit) = Make();
        await svc.DecideAsync(User(3), store.Row.DelegationId, true, new DelegationDecisionRequest("ok"), CancellationToken.None);
        Assert.Contains("ACCESS_DELEGATION_APPROVED", audit.Types);
        Assert.True((await svc.ListAsync(User(3), true, CancellationToken.None)).Items[0].CanDecide);
        Assert.False((await svc.ListAsync(User(1), true, CancellationToken.None)).Items[0].CanDecide); // the requester
        Assert.False((await svc.ListAsync(User(3), false, CancellationToken.None)).Items[0].CanDecide); // not an admin
    }

    [Fact]
    public async Task The_review_lists_flagged_grants_first_and_will_not_let_you_review_your_own()
    {
        var (svc, _, _) = Make();
        var r = await svc.ReviewListAsync(User(9), CancellationToken.None);
        Assert.Equal(1, r.Flagged);
        Assert.Equal("Quiet", r.Items[0].UserName);
        Assert.True(r.Items[0].CanReview);
        Assert.False(r.Items.Single(i => i.UserName == "Me").CanReview);
    }

    [Fact]
    public async Task A_review_needs_a_valid_decision_and_is_audited()
    {
        var (svc, store, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.ReviewAsync(User(1), new AccessReviewRequest(Guid.NewGuid(), "MAYBE", null), CancellationToken.None));
        await Assert.ThrowsAsync<ApiException>(() => svc.ReviewAsync(User(1), new AccessReviewRequest(null, "CERTIFIED", null), CancellationToken.None));
        await svc.ReviewAsync(User(1), new AccessReviewRequest(Guid.NewGuid(), "certified", null), CancellationToken.None);
        Assert.Contains("ACCESS_REVIEWED", audit.Types);
        store.ReviewResult = AccessResult.SelfDecision;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.ReviewAsync(User(1), new AccessReviewRequest(Guid.NewGuid(), "REVOKED", null), CancellationToken.None));
        Assert.Equal(403, ex.Status);
    }

    [Fact]
    public async Task Domains_split_their_permission_and_role_lists()
    {
        var (svc, _, _) = Make();
        var d = await svc.DomainsAsync(CancellationToken.None);
        Assert.Equal(["INVESTOR.READ", "REPORTS.EXPORT"], d.Items[0].Permissions);
        Assert.Empty(d.Items[1].Roles);
    }
}
