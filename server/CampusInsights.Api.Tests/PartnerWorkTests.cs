using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class PartnerWorkTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 7);

    [Fact]
    public void The_agreement_version_names_code_start_end_and_status() =>
        Assert.Equal("P3-CEDAR, effective 2024-08-01 to 2029-07-31, active", PartnerRules.AgreementVersion("P3-CEDAR", new DateOnly(2024, 8, 1), new DateOnly(2029, 7, 31), "ACTIVE"));

    [Fact]
    public void An_open_agreement_has_no_end_in_its_version() => Assert.Equal("A, effective 2024-08-01, in negotiation", PartnerRules.AgreementVersion("A", new DateOnly(2024, 8, 1), null, "IN_NEGOTIATION"));

    [Fact]
    public void The_generator_cannot_approve_their_own_pack() { Assert.False(PartnerRules.MayApprovePack(1, 1)); Assert.True(PartnerRules.MayApprovePack(2, 1)); }

    [Fact]
    public void Issue_problems_name_the_field()
    {
        Assert.Empty(PartnerRules.IssueProblems("Evidence missing", "HIGH", Today, Today));
        Assert.Contains("title", PartnerRules.IssueProblems(" ", "HIGH", null, Today).Keys);
        Assert.Contains("severityCode", PartnerRules.IssueProblems("t", "URGENT", null, Today).Keys);
        Assert.Contains("dueDate", PartnerRules.IssueProblems("t", "LOW", Today.AddDays(-1), Today).Keys);
    }

    [Fact]
    public void Only_an_open_issue_past_its_due_date_is_overdue()
    {
        Assert.True(PartnerRules.IsOverdue("OPEN", Today.AddDays(-1), Today));
        Assert.False(PartnerRules.IsOverdue("OPEN", Today, Today));
        Assert.False(PartnerRules.IsOverdue("OPEN", null, Today));
        Assert.False(PartnerRules.IsOverdue("RESOLVED", Today.AddDays(-9), Today));
    }

    [Fact]
    public void Delivery_is_a_ratio_of_sums_per_currency_and_never_mixes_currencies()
    {
        var t = PartnerRules.DeliveryByCurrency([("USD", 1000m, 500m), ("USD", 3000m, 1500m), ("CAD", 200m, 200m)]);
        Assert.Equal(["CAD", "USD"], t.Select(x => x.Currency));
        Assert.Equal(1m, t[0].Ratio);
        Assert.Equal(4000m, t[1].Committed);
        Assert.Equal(0.5m, t[1].Ratio);
        Assert.Empty(PartnerRules.DeliveryByCurrency([]));
    }

    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }
    private sealed class Store : IPartnerWorkStore
    {
        public bool InScope { get; set; } = true;
        public PartnerResult Approve { get; set; } = PartnerResult.Ok;
        public PartnerResult Resolve { get; set; } = PartnerResult.Ok;
        public Task<IReadOnlyList<PackRowDb>?> PacksAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<PackRowDb>?>(!InScope ? null : [new PackRowDb { GeneratorKey = 1, StatusCode = "DRAFT", AgreementVersion = "v" }, new PackRowDb { GeneratorKey = 1, StatusCode = "APPROVED", AgreementVersion = "v" }]);
        public Task<Guid?> CreatePackAsync(long userKey, DateTime now, Guid agreementId, PackSnapshot s, CancellationToken ct) => Task.FromResult<Guid?>(Guid.NewGuid());
        public Task<PartnerResult> ApprovePackAsync(long userKey, DateTime now, Guid packId, CancellationToken ct) => Task.FromResult(Approve);
        public Task<IReadOnlyList<IssueRowDb>?> IssuesAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<IssueRowDb>?>(!InScope ? null : [new IssueRowDb { Title = "a", SeverityCode = "HIGH", StatusCode = "OPEN", DueDate = new DateTime(2026, 12, 1) }, new IssueRowDb { Title = "b", SeverityCode = "LOW", StatusCode = "RESOLVED", DueDate = new DateTime(2026, 12, 1) }]);
        public Task<Guid?> CreateIssueAsync(long userKey, DateTime now, Guid agreementId, string title, string severity, DateOnly? due, CancellationToken ct) => Task.FromResult<Guid?>(InScope ? Guid.NewGuid() : null);
        public Task<PartnerResult> ResolveIssueAsync(long userKey, DateTime now, Guid issueId, string? note, CancellationToken ct) => Task.FromResult(Resolve);
        public Task<IReadOnlyList<CommitmentRowDb>?> CommitmentsAsync(long userKey, DateTime now, Guid agreementId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<CommitmentRowDb>?>(!InScope ? null : [new CommitmentRowDb { CommitmentCode = "C1", CommittedAmount = 100m, DeliveredAmount = 25m, CurrencyCode = "USD", DueDate = new DateTime(2026, 12, 31) }]);
    }
    private static (PartnerWorkService Svc, Store Store, Audit Audit) Make() { var s = new Store(); var a = new Audit(); return (new PartnerWorkService(s, null!, a, new Clock()), s, a); }
    private static UserRecord User(long id = 2) => new() { Id = id, PublicId = Guid.NewGuid(), ExternalSubject = $"u{id}", DisplayName = $"U{id}" };

    [Fact]
    public async Task Only_a_draft_pack_that_someone_else_generated_can_be_approved_by_the_caller()
    {
        var (svc, _, _) = Make();
        var other = await svc.PacksAsync(User(2), Guid.NewGuid(), CancellationToken.None);
        Assert.True(other.Items[0].CanApprove);
        Assert.False(other.Items[1].CanApprove);
        Assert.False((await svc.PacksAsync(User(1), Guid.NewGuid(), CancellationToken.None)).Items[0].CanApprove);
    }

    [Theory]
    [InlineData(PartnerResult.NotFound, 404)]
    [InlineData(PartnerResult.Conflict, 409)]
    [InlineData(PartnerResult.SelfDecision, 403)]
    public async Task Pack_approval_refusals_become_errors_without_an_audit_event(PartnerResult r, int status)
    {
        var (svc, store, audit) = Make();
        store.Approve = r;
        var ex = await Assert.ThrowsAsync<ApiException>(() => svc.ApprovePackAsync(User(), Guid.NewGuid(), Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(status, ex.Status);
        Assert.Empty(audit.Types);
    }

    [Fact]
    public async Task An_agreement_outside_the_grant_is_not_found_for_every_read()
    {
        var (svc, store, _) = Make();
        store.InScope = false;
        foreach (var call in new Func<Task>[] { () => svc.PacksAsync(User(), Guid.NewGuid(), CancellationToken.None), () => svc.IssuesAsync(User(), Guid.NewGuid(), CancellationToken.None), () => svc.CommitmentsAsync(User(), Guid.NewGuid(), CancellationToken.None) })
            Assert.Equal(404, (await Assert.ThrowsAsync<ApiException>(call)).Status);
        Assert.Equal(404, (await Assert.ThrowsAsync<ApiException>(() => svc.CreateIssueAsync(User(), Guid.NewGuid(), new PartnerIssueRequest("t", "LOW", null), CancellationToken.None))).Status);
    }

    [Fact]
    public async Task Issues_are_validated_audited_and_flag_overdue_open_ones()
    {
        var (svc, _, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.CreateIssueAsync(User(), Guid.NewGuid(), new PartnerIssueRequest("", "LOW", null), CancellationToken.None));
        var list = await svc.CreateIssueAsync(User(), Guid.NewGuid(), new PartnerIssueRequest("Parking", "low", null), CancellationToken.None);
        Assert.Contains("PARTNER_ISSUE_RAISED", audit.Types);
        Assert.True(list.Items[0].IsOverdue);
        Assert.False(list.Items[1].IsOverdue);
    }

    [Fact]
    public async Task Resolving_needs_a_note_and_an_open_issue()
    {
        var (svc, store, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.ResolveIssueAsync(User(), Guid.NewGuid(), Guid.NewGuid(), new PartnerIssueResolveRequest(" "), CancellationToken.None));
        store.Resolve = PartnerResult.Conflict;
        Assert.Equal(409, (await Assert.ThrowsAsync<ApiException>(() => svc.ResolveIssueAsync(User(), Guid.NewGuid(), Guid.NewGuid(), new PartnerIssueResolveRequest("done"), CancellationToken.None))).Status);
        store.Resolve = PartnerResult.Ok;
        await svc.ResolveIssueAsync(User(), Guid.NewGuid(), Guid.NewGuid(), new PartnerIssueResolveRequest("Confirmed in writing"), CancellationToken.None);
        Assert.Contains("PARTNER_ISSUE_RESOLVED", audit.Types);
    }

    [Fact]
    public async Task Commitments_total_delivery_per_currency()
    {
        var (svc, _, _) = Make();
        var c = await svc.CommitmentsAsync(User(), Guid.NewGuid(), CancellationToken.None);
        Assert.Equal(0.25m, c.Totals[0].DeliveredRatio);
        Assert.Contains("never added", c.Basis);
    }
}
