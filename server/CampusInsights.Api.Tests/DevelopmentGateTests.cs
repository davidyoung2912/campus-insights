using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;
using CampusInsights.Api.Services;

namespace CampusInsights.Api.Tests;

public class DevelopmentGateTests
{
    private static readonly DateTime Now = new(2026, 12, 7, 9, 0, 0, DateTimeKind.Utc);
    private static IReadOnlyDictionary<string, string> S(params (string, string)[] x) => x.ToDictionary(a => a.Item1, a => a.Item2);

    [Fact]
    public void Gates_are_requested_in_order()
    {
        Assert.Equal(StageGates.RequestOutcome.Ok, StageGates.CanRequest("FEASIBILITY", S()));
        Assert.Equal(StageGates.RequestOutcome.OutOfOrder, StageGates.CanRequest("DESIGN_APPROVAL", S()));
        Assert.Equal(StageGates.RequestOutcome.OutOfOrder, StageGates.CanRequest("DESIGN_APPROVAL", S(("FEASIBILITY", "PENDING"))));
        Assert.Equal(StageGates.RequestOutcome.Ok, StageGates.CanRequest("DESIGN_APPROVAL", S(("FEASIBILITY", "APPROVED"))));
        Assert.Equal(StageGates.RequestOutcome.Unknown, StageGates.CanRequest("PARTY", S()));
    }

    [Fact]
    public void A_pending_or_approved_gate_cannot_be_requested_again_but_a_rejected_one_can()
    {
        Assert.Equal(StageGates.RequestOutcome.AlreadyOpen, StageGates.CanRequest("FEASIBILITY", S(("FEASIBILITY", "PENDING"))));
        Assert.Equal(StageGates.RequestOutcome.AlreadyOpen, StageGates.CanRequest("FEASIBILITY", S(("FEASIBILITY", "APPROVED"))));
        Assert.Equal(StageGates.RequestOutcome.Ok, StageGates.CanRequest("FEASIBILITY", S(("FEASIBILITY", "REJECTED"))));
    }

    [Fact]
    public void The_next_gate_follows_the_last_approved_and_waits_while_one_is_pending()
    {
        Assert.Equal("FEASIBILITY", StageGates.NextGate(S()));
        Assert.Equal("CONSTRUCTION_START", StageGates.NextGate(S(("FEASIBILITY", "APPROVED"), ("DESIGN_APPROVAL", "APPROVED"))));
        Assert.Null(StageGates.NextGate(S(("FEASIBILITY", "PENDING"))));
        Assert.Equal("FEASIBILITY", StageGates.NextGate(S(("FEASIBILITY", "REJECTED"))));
        Assert.Null(StageGates.NextGate(S(("FEASIBILITY", "APPROVED"), ("DESIGN_APPROVAL", "APPROVED"), ("CONSTRUCTION_START", "APPROVED"), ("COMPLETION", "APPROVED"))));
    }

    [Fact]
    public void Evidence_is_a_title_and_a_reference_code_never_a_link()
    {
        Assert.Empty(StageGates.EvidenceProblems("Signed contract", "DOC-CON-01"));
        Assert.Contains("title", StageGates.EvidenceProblems(" ", "DOC-1").Keys);
        Assert.Contains("referenceCode", StageGates.EvidenceProblems("t", "").Keys);
        Assert.Contains("referenceCode", StageGates.EvidenceProblems("t", "https://example.com/x").Keys);
        Assert.Contains("referenceCode", StageGates.EvidenceProblems("t", "C:\\files\\plan.pdf").Keys);
        Assert.Contains("referenceCode", StageGates.EvidenceProblems("t", "my files/plan").Keys);
    }

    [Fact]
    public void The_requester_cannot_decide() { Assert.False(StageGates.MayDecide(1, 1)); Assert.True(StageGates.MayDecide(2, 1)); }

    private static ProjectResult Project(string code, string status, decimal budget, decimal spent, decimal committed, DateOnly? baselineEnd, params MilestoneFact[] milestones)
    {
        var id = ProjectIds.GetValueOrDefault(code, Guid.NewGuid());
        ProjectIds[code] = id;
        var p = new ProjectFact(id, code, code, null, "", "", "RENOVATION", status, null, baselineEnd, budget, spent, committed, 0m, "USD");
        return DevelopmentCalculator.Project(p, milestones.Select(m => m with { ProjectId = id }), new DateOnly(2026, 12, 7));
    }
    private static readonly Dictionary<string, Guid> ProjectIds = [];
    private static MilestoneFact M(DateOnly baseline, DateOnly forecast, DateOnly? actual) => new(Guid.Empty, "M", "M", baseline, forecast, actual, "ON_TRACK", true);

    [Fact]
    public void A_completed_project_compares_budget_finish_and_noi()
    {
        var done = Project("DONE", "COMPLETE", 480000m, 455000m, 0m, new DateOnly(2025, 9, 30), M(new DateOnly(2025, 9, 30), new DateOnly(2025, 9, 30), new DateOnly(2025, 10, 14)));
        var c = DevelopmentComparison.Compare(done, [new BenefitFact(done.Project.ProjectId, 1000m, 1200m, new DateOnly(2026, 9, 30))]);
        Assert.True(c.IsComplete);
        Assert.Equal(new DateOnly(2025, 10, 14), c.ForecastFinish);
        Assert.Equal(14, c.FinishSlipDays);
        Assert.Equal(0.2m, c.NoiChangeRatio);
        Assert.Equal(-25000m, c.Result.CostVariance);
    }

    [Fact]
    public void Without_a_benefit_or_a_baseline_there_is_no_noi_change_and_without_milestones_no_finish()
    {
        var p = Project("NOBEN", "IN_PROGRESS", 100m, 10m, 20m, new DateOnly(2027, 1, 1));
        var none = DevelopmentComparison.Compare(p, []);
        Assert.Null(none.NoiChangeRatio);
        Assert.Null(none.ForecastFinish);
        Assert.Null(none.FinishSlipDays);
        Assert.Null(DevelopmentComparison.Compare(p, [new BenefitFact(p.Project.ProjectId, 0m, 50m, new DateOnly(2026, 9, 30))]).NoiChangeRatio);
    }

    [Fact]
    public void A_negative_baseline_noi_measures_change_against_its_absolute_value()
    {
        var p = Project("NEG", "COMPLETE", 100m, 10m, 0m, null);
        Assert.Equal(0.5m, DevelopmentComparison.Compare(p, [new BenefitFact(p.Project.ProjectId, -100m, -50m, new DateOnly(2026, 9, 30))]).NoiChangeRatio);
    }

    [Fact]
    public void Completed_projects_come_first_then_the_biggest_overrun_and_projects_without_a_ratio_last()
    {
        var a = Project("A", "IN_PROGRESS", 100m, 90m, 30m, null); // +20%
        var b = Project("B", "IN_PROGRESS", 100m, 90m, 60m, null); // +50%
        var c = Project("C", "IN_PROGRESS", 0m, 0m, 0m, null);     // no ratio
        var d = Project("D", "COMPLETE", 100m, 90m, 0m, null);
        Assert.Equal(["D", "B", "A", "C"], DevelopmentComparison.Compare([a, b, c, d], []).Select(x => x.Result.Project.ProjectCode));
    }

    private sealed class Clock : IClock { public DateTime UtcNow => Now; }
    private sealed class Audit : IAuditLog
    {
        public List<string> Types { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Types.Add(eventType); return Task.CompletedTask; }
    }
    private sealed class Store : IDevelopmentGateStore
    {
        public bool InScope { get; set; } = true;
        public GateResult Result { get; set; } = GateResult.Ok;
        public Guid Pending { get; } = Guid.NewGuid();
        public Task<int> CountAwaitingAsync(long userKey, DateTime now, CancellationToken ct) => Task.FromResult(0);
        public Task<IReadOnlyList<BenefitFact>> BenefitsAsync(long userKey, DateTime now, DateOnly asOf, CancellationToken ct) => Task.FromResult<IReadOnlyList<BenefitFact>>([]);
        public Task<(IReadOnlyList<GateRowDb> Gates, IReadOnlyList<GateEvidenceRowDb> Evidence)?> GatesAsync(long userKey, DateTime now, Guid projectId, CancellationToken ct) =>
            Task.FromResult<(IReadOnlyList<GateRowDb>, IReadOnlyList<GateEvidenceRowDb>)?>(!InScope ? null : ([
                new GateRowDb { GateId = Guid.NewGuid(), GateCode = "FEASIBILITY", StatusCode = "APPROVED", RequestedByName = "A", RequesterKey = 1 },
                new GateRowDb { GateId = Pending, GateCode = "DESIGN_APPROVAL", StatusCode = "PENDING", RequestedByName = "A", RequesterKey = 1 }],
                [new GateEvidenceRowDb { GateId = Pending, Title = "Design", ReferenceCode = "DOC-1", AddedByName = "A" }]));
        public Task<(GateResult Result, Guid? Id)> RequestAsync(long userKey, DateTime now, Guid projectId, string gateCode, CancellationToken ct) => Task.FromResult((Result, Result == GateResult.Ok ? (Guid?)Guid.NewGuid() : null));
        public Task<GateResult> AddEvidenceAsync(long userKey, DateTime now, Guid projectId, Guid gateId, string title, string reference, CancellationToken ct) => Task.FromResult(Result);
        public Task<GateResult> DecideAsync(long userKey, DateTime now, Guid projectId, Guid gateId, bool approve, string? note, CancellationToken ct) => Task.FromResult(Result);
    }
    private static (DevelopmentGateService Svc, Store Store, Audit Audit) Make() { var s = new Store(); var a = new Audit(); return (new DevelopmentGateService(s, a, new Clock()), s, a); }
    private static UserRecord User(long id) => new() { Id = id, PublicId = Guid.NewGuid(), ExternalSubject = $"u{id}", DisplayName = $"U{id}" };

    [Fact]
    public async Task The_gate_list_always_shows_every_gate_with_what_can_happen_next()
    {
        var (svc, _, _) = Make();
        var d = await svc.GatesAsync(User(2), Guid.NewGuid(), CancellationToken.None);
        Assert.Equal(["FEASIBILITY", "DESIGN_APPROVAL", "CONSTRUCTION_START", "COMPLETION"], d.Gates.Select(g => g.GateCode));
        Assert.Equal(["APPROVED", "PENDING", "NOT_REQUESTED", "NOT_REQUESTED"], d.Gates.Select(g => g.StatusCode));
        Assert.True(d.Gates[1].CanDecide);
        Assert.False((await svc.GatesAsync(User(1), Guid.NewGuid(), CancellationToken.None)).Gates[1].CanDecide); // the requester
        Assert.Single(d.Gates[1].Evidence);
        Assert.All(d.Gates, g => Assert.False(g.CanRequest)); // one is waiting, so nothing is next
    }

    [Fact]
    public async Task A_project_outside_the_grant_is_not_found()
    {
        var (svc, store, _) = Make();
        store.InScope = false;
        Assert.Equal(404, (await Assert.ThrowsAsync<ApiException>(() => svc.GatesAsync(User(1), Guid.NewGuid(), CancellationToken.None))).Status);
    }

    [Theory]
    [InlineData(GateResult.NotFound, 404)]
    [InlineData(GateResult.Conflict, 409)]
    [InlineData(GateResult.OutOfOrder, 409)]
    public async Task Request_refusals_become_errors_without_audit(GateResult r, int status)
    {
        var (svc, store, audit) = Make();
        store.Result = r;
        Assert.Equal(status, (await Assert.ThrowsAsync<ApiException>(() => svc.RequestAsync(User(1), Guid.NewGuid(), new GateRequestRequest("FEASIBILITY"), CancellationToken.None))).Status);
        Assert.Empty(audit.Types);
        Assert.Equal(400, (await Assert.ThrowsAsync<ApiException>(() => svc.RequestAsync(User(1), Guid.NewGuid(), new GateRequestRequest("NOPE"), CancellationToken.None))).Status);
    }

    [Theory]
    [InlineData(GateResult.SelfDecision, 403)]
    [InlineData(GateResult.NoEvidence, 409)]
    [InlineData(GateResult.Conflict, 409)]
    public async Task Decision_refusals_become_errors(GateResult r, int status)
    {
        var (svc, store, audit) = Make();
        store.Result = r;
        Assert.Equal(status, (await Assert.ThrowsAsync<ApiException>(() => svc.DecideAsync(User(2), Guid.NewGuid(), Guid.NewGuid(), true, new GateDecisionRequest(null), CancellationToken.None))).Status);
        Assert.Empty(audit.Types);
    }

    [Fact]
    public async Task Rejection_needs_a_reason_and_decisions_are_audited()
    {
        var (svc, _, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.DecideAsync(User(2), Guid.NewGuid(), Guid.NewGuid(), false, new GateDecisionRequest(" "), CancellationToken.None));
        await svc.DecideAsync(User(2), Guid.NewGuid(), Guid.NewGuid(), false, new GateDecisionRequest("Design incomplete"), CancellationToken.None);
        await svc.DecideAsync(User(2), Guid.NewGuid(), Guid.NewGuid(), true, new GateDecisionRequest(null), CancellationToken.None);
        Assert.Equal(["STAGE_GATE_REJECTED", "STAGE_GATE_APPROVED"], audit.Types);
    }

    [Fact]
    public async Task Evidence_is_validated_and_audited()
    {
        var (svc, _, audit) = Make();
        await Assert.ThrowsAsync<ApiException>(() => svc.AddEvidenceAsync(User(1), Guid.NewGuid(), Guid.NewGuid(), new GateEvidenceRequest("t", "https://x.example/y"), CancellationToken.None));
        await svc.AddEvidenceAsync(User(1), Guid.NewGuid(), Guid.NewGuid(), new GateEvidenceRequest("Design package", "DOC-DES-01"), CancellationToken.None);
        Assert.Equal(["STAGE_GATE_EVIDENCE_ADDED"], audit.Types);
    }
}
