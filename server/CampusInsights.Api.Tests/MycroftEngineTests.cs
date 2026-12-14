using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Tests;

/// <summary>The finding engine over an in-memory store (M3): baseline, open, idempotent re-delivery, worsening, recovery with hysteresis, recurrence, the trust gate and single-entity scope (docs/kpi-fixtures.md section 47).</summary>
public class MycroftEngineTests
{
    private const string Params = """{"recoveryObservations":2}""";
    private const string Audience = """{"policies":[{"roles":["PROPERTY_MANAGER","LEASING_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}""";

    private sealed class Harness
    {
        public FakeFindingStore Store { get; } = new();
        public FakeEvaluator Evaluator { get; } = new();
        public TestClock Clock { get; } = new(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc));
        public FindingEngine Engine { get; }
        public RuleVersionInfo Rule { get; }
        public Harness(string trustPolicy = "QUALIFY", bool baselined = true)
        {
            Engine = new FindingEngine(Store, new EvaluatorRegistry([Evaluator]), Clock);
            Rule = new RuleVersionInfo(1, "LEAS-001", "Application stage aging", "LEASING", 1, "FAKE", "MICRO_BATCH", trustPolicy, Params, Audience);
            Store.Baselined = baselined;
            Store.Candidates.AddRange([new AudienceCandidate(1, "PROPERTY_MANAGER"), new AudienceCandidate(2, "REGIONAL_MANAGER"), new AudienceCandidate(3, "COO")]);
        }

        public Task<EngineResult> Run(string? entity = null) => Engine.RunAsync(new QueueItem(1, 1, "Application", entity, null, 1), Rule, RuleSettings.Defaults, CancellationToken.None);

        public static Observation Breach(string code, string severity = "MODERATE", long? property = 7, string stage = "APPLICATION_SUBMITTED") =>
            new($"LEAS-001|APPLICATION|{code}|{stage}", "Application", code, code, null, property, severity, $"Application {code} is late", "It has waited too long.",
                [new EvidenceItem("APPLICATION_STAGE_AGE_HOURS", 1, "Hours in stage", 60m, 48m, null, null, null, "HOURS", stage, null)]);
    }

    [Fact]
    public async Task The_first_run_of_a_rule_is_a_baseline_that_stores_what_is_there_and_tells_nobody()
    {
        var h = new Harness(baselined: false);
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "CRITICAL"));
        var r = await h.Run(entity: "APP-1"); // even a run scoped to one entity is a full scan the first time
        Assert.True(r.WasBaseline);
        Assert.Equal("BASELINED", r.Outcome);
        var f = Assert.Single(h.Store.Findings);
        Assert.Equal("BASELINED", f.State);
        Assert.Empty(f.Audience);
        Assert.Equal(0, h.Store.Notifications);
        Assert.Equal(0, h.Store.CandidateLookups);
        Assert.Null(h.Evaluator.Requests.Single());
        Assert.True(h.Store.Baselined);
        Assert.True(h.Store.Runs.Single().Baseline);
    }

    [Fact]
    public async Task A_new_breach_after_the_baseline_opens_one_finding_and_tells_the_owner_once()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        var r = await h.Run();
        Assert.Equal((1, 1, "OPENED"), (r.Opened, r.Notified, r.Outcome));
        var f = Assert.Single(h.Store.Findings);
        Assert.Equal(("ACTIVE", "MODERATE"), (f.State, f.Severity));
        Assert.Equal([1L], f.Audience.ToArray()); // the regional manager is told from HIGH, the COO from CRITICAL
        Assert.Single(f.Evidence);
        Assert.Contains("LEASING.READ", h.Store.LastPermissions); // the evidence's permission is part of who may be told
        Assert.Contains("MYCROFT.READ", h.Store.LastPermissions);
        Assert.Equal(7, h.Store.LastProperty);
    }

    [Fact]
    public async Task Delivering_the_same_reading_again_changes_nothing_and_tells_nobody()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        var again = await h.Run();
        Assert.Equal(("NO_CHANGE", 0, 0), (again.Outcome, again.Opened, again.Notified));
        Assert.Single(h.Store.Findings);
        Assert.Equal(1, h.Store.Notifications);
        Assert.Single(h.Store.Findings[0].Evidence); // a reconfirmation does not pile up evidence
    }

    [Fact]
    public async Task A_worse_reading_adds_evidence_and_tells_only_the_people_it_newly_reaches()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "MODERATE"));
        await h.Run();
        h.Evaluator.Breaches.Clear();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "HIGH"));
        var r = await h.Run();
        Assert.Equal(("WORSENED", 1), (r.Outcome, r.Notified));
        var f = h.Store.Findings.Single();
        Assert.Equal("HIGH", f.Severity);
        Assert.Equal([1L, 2L], f.Audience.Order().ToArray());
        Assert.Equal(2, f.Evidence.Count);
        h.Evaluator.Breaches.Clear();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "CRITICAL"));
        Assert.Equal(1, (await h.Run()).Notified); // only the COO is new
    }

    [Fact]
    public async Task A_condition_that_goes_away_recovers_after_the_number_of_clear_readings_the_rule_asks_for()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        h.Evaluator.Breaches.Clear();
        Assert.Equal("RECOVERING", (await h.Run()).Outcome);
        Assert.Equal(("MONITORING_RECOVERY", 1), (h.Store.Findings[0].State, h.Store.Findings[0].Clear));
        Assert.Equal("RECOVERED", (await h.Run()).Outcome);
        Assert.Equal("RECOVERED", h.Store.Findings[0].State);
        Assert.NotNull(h.Store.Findings[0].RecoveredAt);
    }

    [Fact]
    public async Task A_breach_between_two_clear_readings_starts_the_count_again()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        h.Evaluator.Breaches.Clear();
        await h.Run();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        Assert.Equal(("ACTIVE", 0), (h.Store.Findings[0].State, h.Store.Findings[0].Clear));
        h.Evaluator.Breaches.Clear();
        await h.Run();
        Assert.Equal("MONITORING_RECOVERY", h.Store.Findings[0].State); // one clear reading is not recovery
    }

    [Fact]
    public async Task A_return_inside_the_recurrence_window_reopens_and_links_and_outside_it_opens_fresh()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        h.Evaluator.Breaches.Clear();
        await h.Run(); await h.Run();
        h.Clock.Now = h.Clock.Now.AddHours(10);
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        var r = await h.Run();
        Assert.Equal(1, r.Opened);
        var second = h.Store.Findings[1];
        Assert.Equal(("REOPENED", 2, h.Store.Findings[0].Key), (second.State, second.Occurrence, second.Parent!.Value));

        // Recover again, then come back after the 72-hour window.
        h.Evaluator.Breaches.Clear();
        await h.Run(); await h.Run();
        h.Clock.Now = h.Clock.Now.AddHours(80);
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        var third = h.Store.Findings[2];
        Assert.Equal(("ACTIVE", 1), (third.State, third.Occurrence));
        Assert.Null(third.Parent);
    }

    [Fact]
    public async Task A_finding_built_on_stale_data_is_qualified_and_said_so_and_a_suppressing_rule_opens_nothing()
    {
        var h = new Harness();
        h.Store.Datasets["LEASING_FUNNEL"] = "STALE";
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        var f = h.Store.Findings.Single();
        Assert.Equal("QUALIFIED", f.State);
        Assert.Contains("late", f.QualifiedReason);
        Assert.Equal(1, h.Store.Notifications);

        // The data recovers: the same finding becomes active, and nobody is told twice.
        h.Store.Datasets["LEASING_FUNNEL"] = "CURRENT";
        var r = await h.Run();
        Assert.Equal(("ACTIVE", 0), (f.State, r.Notified));
        Assert.Null(f.QualifiedReason);

        var s = new Harness(trustPolicy: "SUPPRESS");
        s.Store.Datasets["LEASING_FUNNEL"] = "PARTIAL";
        s.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        Assert.Equal("SUPPRESSED", (await s.Run()).Outcome);
        Assert.Empty(s.Store.Findings);
    }

    [Fact]
    public async Task A_clear_reading_on_data_that_is_not_current_never_recovers_a_finding()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        await h.Run();
        h.Evaluator.Breaches.Clear();
        h.Store.Datasets["LEASING_FUNNEL"] = "STALE";
        Assert.Equal("INSUFFICIENT_DATA", (await h.Run()).Outcome);
        Assert.Equal(("ACTIVE", 0), (h.Store.Findings[0].State, h.Store.Findings[0].Clear));
    }

    [Fact]
    public async Task A_baselined_finding_that_worsens_is_the_first_to_notify()
    {
        var h = new Harness(baselined: false);
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "MODERATE"));
        await h.Run();
        Assert.Equal("BASELINED", h.Store.Findings[0].State);
        h.Evaluator.Breaches.Clear();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "HIGH"));
        var r = await h.Run();
        Assert.Equal(("ACTIVE", 2), (h.Store.Findings[0].State, r.Notified));
    }

    [Fact]
    public async Task A_run_for_one_entity_reads_clear_only_for_that_entity()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1"));
        h.Evaluator.Breaches.Add(Harness.Breach("APP-2"));
        await h.Run();
        Assert.Equal(2, h.Store.Findings.Count);
        h.Evaluator.Breaches.Clear(); // both are fine now, but only APP-1 is looked at
        await h.Run(entity: "APP-1");
        Assert.Equal("APP-1", h.Evaluator.Requests.Last());
        Assert.Equal("MONITORING_RECOVERY", h.Store.Findings.Single(f => f.Signature.Contains("APP-1")).State);
        Assert.Equal("ACTIVE", h.Store.Findings.Single(f => f.Signature.Contains("APP-2")).State);
    }

    [Fact]
    public async Task A_finding_nobody_is_in_scope_for_still_opens_but_reaches_nobody()
    {
        var h = new Harness();
        h.Store.Candidates.Clear();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "CRITICAL"));
        var r = await h.Run();
        Assert.Equal((1, 0), (r.Opened, r.Notified));
        Assert.Empty(h.Store.Findings[0].Audience);

        var noProperty = new Harness();
        noProperty.Evaluator.Breaches.Add(Harness.Breach("APP-1", "CRITICAL", property: null));
        await noProperty.Run();
        Assert.Equal(0, noProperty.Store.CandidateLookups); // with no property, scope cannot be checked, so nobody is chosen
        Assert.Empty(noProperty.Store.Findings[0].Audience);
    }

    [Fact]
    public async Task A_rule_whose_evaluator_is_not_built_fails_the_run()
    {
        var h = new Harness();
        var rule = h.Rule with { EvaluatorCode = "NOT_BUILT" };
        await Assert.ThrowsAsync<InvalidOperationException>(() => h.Engine.RunAsync(new QueueItem(1, 1, "Application", null, null, 1), rule, RuleSettings.Defaults, CancellationToken.None));
    }

    [Fact]
    public async Task Two_breaches_with_one_signature_make_one_finding_at_the_worse_severity()
    {
        var h = new Harness();
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "MODERATE"));
        h.Evaluator.Breaches.Add(Harness.Breach("APP-1", "HIGH"));
        await h.Run();
        Assert.Equal("HIGH", Assert.Single(h.Store.Findings).Severity);
    }
}
