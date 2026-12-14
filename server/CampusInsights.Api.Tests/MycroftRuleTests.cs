using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Tests;

/// <summary>
/// Mycroft rules and findings (M3), against the hand-calculated cases in docs/kpi-fixtures.md section 47: stage ageing (LEAS-001), work order ageing (OPS-001), the finding lifecycle, the trust gate,
/// audience resolution, the planner, and the engine over an in-memory store. All thresholds are the seeded untuned starting values.
/// </summary>
public class MycroftRuleTests
{
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateOnly Today = new(2026, 12, 14);

    // The seeded parameters of LEAS-001 and OPS-001 (db/seed/13-mycroft.sql).
    private const string StageJson = """{"untuned":true,"stageSlaHours":{"APPLICATION_STARTED":72,"APPLICATION_SUBMITTED":48,"APPROVED":48,"LEASE_OFFERED":72},"severityAtMultipleOfSla":{"MODERATE":1,"HIGH":2,"CRITICAL":4},"recoveryObservations":2,"terminalStages":["EXECUTED","WITHDRAWN"],"closedStatuses":["WITHDRAWN","DECLINED","DENIED","CANCELLED","EXECUTED"]}""";
    private const string WorkOrderJson = """{"untuned":true,"priorities":["CRITICAL","HIGH"],"openAgeDays":{"CRITICAL":{"MODERATE":1,"HIGH":2,"CRITICAL":4},"HIGH":{"MODERATE":3,"HIGH":6,"CRITICAL":10}},"openStatuses":["OPEN","IN_PROGRESS","ON_HOLD"],"recoveryObservations":1}""";
    private const string Audience = """{"policies":[{"roles":["PROPERTY_MANAGER","LEASING_MANAGER"],"class":"OWNER","minimumSeverity":"MODERATE","view":"PROPERTY_ACTION"},{"roles":["REGIONAL_MANAGER"],"class":"INFORM","minimumSeverity":"HIGH","view":"REGION_ROLLUP"},{"roles":["COO"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}""";

    private static readonly StageAgingParameters Stage = StageAgingParameters.Parse(StageJson);

    private static ApplicationStageRow App(string code, string stage, double hoursAgo, string status = "IN_PROGRESS", long property = 7) =>
        new(code, property, stage, status, Now.AddHours(-hoursAgo));

    private static string? StageSeverity(ApplicationStageRow row) => StageAging.Observe([row], Stage, Now).SingleOrDefault()?.Severity;

    // ---- LEAS-001 ----

    [Theory]
    [InlineData(47.9, null)]
    [InlineData(48.0, "MODERATE")]
    [InlineData(95.9, "MODERATE")]
    [InlineData(96.0, "HIGH")]
    [InlineData(191.9, "HIGH")]
    [InlineData(192.0, "CRITICAL")]
    public void A_submitted_application_ages_against_a_48_hour_service_level(double hours, string? expected) =>
        Assert.Equal(expected, StageSeverity(App("APP-1", "APPLICATION_SUBMITTED", hours)));

    [Fact]
    public void Each_stage_has_its_own_service_level()
    {
        Assert.Null(StageSeverity(App("APP-1", "APPLICATION_STARTED", 71)));
        Assert.Equal("MODERATE", StageSeverity(App("APP-1", "APPLICATION_STARTED", 72)));
        Assert.Equal("CRITICAL", StageSeverity(App("APP-1", "LEASE_OFFERED", 288)));
    }

    [Fact]
    public void A_finished_withdrawn_or_unclocked_application_does_not_age()
    {
        Assert.Null(StageSeverity(App("APP-1", "EXECUTED", 900)));
        Assert.Null(StageSeverity(App("APP-1", "APPLICATION_SUBMITTED", 900, status: "WITHDRAWN")));
        Assert.Null(StageSeverity(App("APP-1", "APPLICATION_SUBMITTED", 900, status: "DECLINED")));
        Assert.Null(StageSeverity(App("APP-1", "NO_SUCH_STAGE", 900)));
        Assert.Null(StageSeverity(new ApplicationStageRow("APP-1", 7, "APPLICATION_SUBMITTED", "IN_PROGRESS", null))); // no clock: never a guess
        Assert.Null(StageSeverity(App("APP-1", "APPLICATION_SUBMITTED", -5)));                                         // a stage that starts in the future
    }

    [Fact]
    public void A_stage_finding_carries_the_hours_the_service_level_and_the_ratio_they_make()
    {
        var o = StageAging.Observe([App("APP-9", "APPLICATION_SUBMITTED", 96)], Stage, Now).Single();
        Assert.Equal("LEAS-001|APPLICATION|APP-9|APPLICATION_SUBMITTED", o.Signature);
        Assert.Equal("APP-9", o.EntityKey);
        Assert.Equal(7, o.PropertyKey);
        Assert.Equal(96m, o.Evidence[0].Actual);
        Assert.Equal(48m, o.Evidence[0].Threshold);
        Assert.Equal(2m, o.Evidence[1].Actual);
        Assert.Equal(96m, o.Evidence[1].Numerator);
        Assert.Equal(48m, o.Evidence[1].Denominator);
        Assert.Contains("4 days", o.Title);
    }

    [Fact]
    public void An_application_that_moves_on_is_a_different_condition()
    {
        var a = StageAging.Observe([App("APP-1", "APPLICATION_SUBMITTED", 100)], Stage, Now).Single().Signature;
        var b = StageAging.Observe([App("APP-1", "APPROVED", 100)], Stage, Now).Single().Signature;
        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Missing_or_broken_parameters_fall_back_to_the_starting_values()
    {
        var p = StageAgingParameters.Parse("not json");
        Assert.Equal(48, p.StageSlaHours["APPLICATION_SUBMITTED"]);
        Assert.Equal(2, p.RecoveryObservations);
        Assert.Contains("WITHDRAWN", p.ClosedStatuses);
        Assert.Equal(SeverityLadder.Critical, p.Ladder[0].Severity);
    }

    // ---- OPS-001 ----

    private static readonly WorkOrderAgingParameters WoParams = WorkOrderAgingParameters.Parse(WorkOrderJson);

    private static OpenWorkOrderRow Wo(string priority, int daysOpen, string status = "OPEN") =>
        new(Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"), "WO-1", 7, priority, status, Today.AddDays(-daysOpen));

    private static string? WoSeverity(OpenWorkOrderRow row) => WorkOrderAging.Observe([row], WoParams, Today).SingleOrDefault()?.Severity;

    [Theory]
    [InlineData("CRITICAL", 0, null)]
    [InlineData("CRITICAL", 1, "MODERATE")]
    [InlineData("CRITICAL", 2, "HIGH")]
    [InlineData("CRITICAL", 3, "HIGH")]
    [InlineData("CRITICAL", 4, "CRITICAL")]
    [InlineData("HIGH", 2, null)]
    [InlineData("HIGH", 3, "MODERATE")]
    [InlineData("HIGH", 6, "HIGH")]
    [InlineData("HIGH", 10, "CRITICAL")]
    [InlineData("MEDIUM", 40, null)]
    [InlineData("LOW", 40, null)]
    public void A_work_order_ages_by_priority(string priority, int days, string? expected) => Assert.Equal(expected, WoSeverity(Wo(priority, days)));

    [Fact]
    public void A_finished_or_future_work_order_does_not_age()
    {
        Assert.Null(WoSeverity(Wo("CRITICAL", 9, "COMPLETED")));
        Assert.Null(WoSeverity(Wo("CRITICAL", 9, "CANCELLED")));
        Assert.Null(WoSeverity(Wo("CRITICAL", -2)));
        Assert.Equal("CRITICAL", WoSeverity(Wo("CRITICAL", 9, "ON_HOLD")));
    }

    [Fact]
    public void A_work_order_finding_is_addressed_by_public_id_and_says_the_age_is_by_the_day()
    {
        var o = WorkOrderAging.Observe([Wo("CRITICAL", 5)], WoParams, Today).Single();
        Assert.Equal("OPS-001|WORKORDER|aaaaaaaa-0000-0000-0000-000000000001|OPEN", o.Signature);
        Assert.Equal(o.EntityPublicId.ToString(), o.EntityKey);
        Assert.Equal("WO-1", o.EntityCode);
        Assert.Equal(5m, o.Evidence[0].Actual);
        Assert.Equal(4m, o.Evidence[0].Threshold);
        Assert.Contains("day", o.Evidence[0].Limitation);
    }

    [Fact]
    public void A_rising_priority_changes_the_severity_of_the_same_finding()
    {
        var high = WorkOrderAging.Observe([Wo("HIGH", 3)], WoParams, Today).Single();
        var critical = WorkOrderAging.Observe([Wo("CRITICAL", 3)], WoParams, Today).Single();
        Assert.Equal(high.Signature, critical.Signature);
        Assert.Equal("MODERATE", high.Severity);
        Assert.Equal("HIGH", critical.Severity);
    }

    // ---- the trust gate ----

    [Fact]
    public void The_trust_gate_passes_only_current_data_and_never_assumes_a_missing_dataset()
    {
        Assert.True(TrustGate.Evaluate([], []).Passes);
        Assert.True(TrustGate.Evaluate(["A"], [new("A", "CURRENT")]).Passes);
        var stale = TrustGate.Evaluate(["A"], [new("A", "STALE")]);
        Assert.False(stale.Passes);
        Assert.Equal("STALE", stale.WorstStatus);
        Assert.Contains("late", stale.Reason);
        var missing = TrustGate.Evaluate(["A"], []);
        Assert.False(missing.Passes);
        Assert.Equal("UNAVAILABLE", missing.WorstStatus);
        var worst = TrustGate.Evaluate(["A", "B", "C"], [new("A", "CURRENT"), new("B", "STALE"), new("C", "PARTIAL")]);
        Assert.Equal("PARTIAL", worst.WorstStatus);
        Assert.Equal(["B", "C"], worst.Datasets);
    }

    // ---- the finding lifecycle ----

    private static readonly FindingParameters Rule2 = new(2, TimeSpan.FromHours(72), TrustGate.Qualify);
    private static readonly FindingParameters Suppressing = new(2, TimeSpan.FromHours(72), TrustGate.Suppress);
    private static readonly TrustVerdict Stale = new(false, "STALE", "Based on data that is not current: leasing funnel (late).", ["LEASING_FUNNEL"]);

    private static LiveFinding Live(string state = "ACTIVE", string severity = "MODERATE", int clear = 0) => new(1, "sig", state, severity, clear, 1);

    [Fact]
    public void A_breach_with_no_finding_opens_one_and_tells_the_audience()
    {
        var d = FindingRules.Decide(null, false, "HIGH", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal((FindingStep.Open, "ACTIVE", "HIGH", true, "OPENED"), (d.Step, d.StateCode, d.SeverityCode, d.Notify, d.Outcome));
    }

    [Fact]
    public void In_baseline_mode_an_existing_condition_is_stored_and_never_told()
    {
        var d = FindingRules.Decide(null, false, "CRITICAL", TrustVerdict.Trusted, true, Rule2);
        Assert.Equal((FindingStep.Open, "BASELINED", false, "BASELINED"), (d.Step, d.StateCode, d.Notify, d.Outcome));
    }

    [Fact]
    public void A_breach_on_data_that_is_not_current_is_qualified_or_held_back_by_the_rules_policy()
    {
        var q = FindingRules.Decide(null, false, "HIGH", Stale, false, Rule2);
        Assert.Equal(("QUALIFIED", true), (q.StateCode, q.Notify));
        Assert.Contains("late", q.QualifiedReason);
        var s = FindingRules.Decide(null, false, "HIGH", Stale, false, Suppressing);
        Assert.Equal((FindingStep.None, "SUPPRESSED"), (s.Step, s.Outcome));
    }

    [Fact]
    public void A_breach_soon_after_recovery_reopens_and_links()
    {
        var d = FindingRules.Decide(null, true, "MODERATE", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal((FindingStep.Reopen, "REOPENED", true), (d.Step, d.StateCode, d.Notify));
    }

    [Fact]
    public void A_worse_reading_raises_the_severity_and_a_baselined_finding_that_worsens_becomes_active()
    {
        var w = FindingRules.Decide(Live("ACTIVE", "MODERATE"), false, "HIGH", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal((FindingStep.Change, "ACTIVE", "HIGH", true, "WORSENED"), (w.Step, w.StateCode, w.SeverityCode, w.Notify, w.Outcome));
        var b = FindingRules.Decide(Live("BASELINED", "MODERATE"), false, "HIGH", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal(("ACTIVE", true), (b.StateCode, b.Notify));
        var acknowledged = FindingRules.Decide(Live("ACKNOWLEDGED", "MODERATE"), false, "CRITICAL", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal("ACKNOWLEDGED", acknowledged.StateCode); // a person's acknowledgement is not undone by a worse reading
    }

    [Fact]
    public void An_equal_reading_changes_nothing_and_a_lower_one_changes_the_severity_quietly()
    {
        var same = FindingRules.Decide(Live(), false, "MODERATE", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal((FindingStep.Touch, false), (same.Step, same.Notify));
        var lower = FindingRules.Decide(Live("ACTIVE", "HIGH"), false, "MODERATE", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal((FindingStep.Change, "MODERATE", false), (lower.Step, lower.SeverityCode, lower.Notify));
    }

    [Fact]
    public void A_breach_during_recovery_monitoring_ends_the_monitoring_and_a_qualified_finding_on_trusted_data_becomes_active()
    {
        var m = FindingRules.Decide(Live("MONITORING_RECOVERY", "MODERATE", 1), false, "MODERATE", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal(("ACTIVE", 0, "BREACH_RETURNED"), (m.StateCode, m.ClearObservations, m.ReasonCode));
        var q = FindingRules.Decide(Live("QUALIFIED"), false, "MODERATE", TrustVerdict.Trusted, false, Rule2);
        Assert.Equal(("ACTIVE", "TRUST_RESTORED"), (q.StateCode, q.ReasonCode));
        var stillStale = FindingRules.Decide(Live("QUALIFIED"), false, "MODERATE", Stale, false, Rule2);
        Assert.Equal(FindingStep.Touch, stillStale.Step);
    }

    [Fact]
    public void Recovery_needs_the_rules_number_of_clear_readings_and_stale_data_never_counts()
    {
        var first = FindingRules.Decide(Live(), false, null, TrustVerdict.Trusted, false, Rule2);
        Assert.Equal(("MONITORING_RECOVERY", 1, "RECOVERING"), (first.StateCode, first.ClearObservations, first.Outcome));
        var second = FindingRules.Decide(Live("MONITORING_RECOVERY", "MODERATE", 1), false, null, TrustVerdict.Trusted, false, Rule2);
        Assert.Equal(("RECOVERED", 2, "RECOVERED"), (second.StateCode, second.ClearObservations, second.Outcome));
        var once = FindingRules.Decide(Live(), false, null, TrustVerdict.Trusted, false, new FindingParameters(1, TimeSpan.FromHours(72), TrustGate.Qualify));
        Assert.Equal("RECOVERED", once.StateCode);
        var untrusted = FindingRules.Decide(Live("MONITORING_RECOVERY", "MODERATE", 1), false, null, Stale, false, Rule2);
        Assert.Equal((FindingStep.None, "INSUFFICIENT_DATA"), (untrusted.Step, untrusted.Outcome));
        Assert.Equal(FindingStep.None, FindingRules.Decide(null, false, null, TrustVerdict.Trusted, false, Rule2).Step);
    }

    [Fact]
    public void A_run_that_touched_several_findings_reports_the_outcome_a_person_most_wants_to_know()
    {
        Assert.Equal("OPENED", FindingRules.DominantOutcome(["NO_CHANGE", "RECOVERED", "OPENED"]));
        Assert.Equal("RECOVERED", FindingRules.DominantOutcome(["NO_CHANGE", "RECOVERING", "RECOVERED"]));
        Assert.Equal("NO_CHANGE", FindingRules.DominantOutcome([]));
    }

    // ---- audience ----

    [Fact]
    public void The_audience_policy_picks_roles_by_severity_and_the_strongest_class_wins()
    {
        var policy = AudienceRules.Parse(Audience);
        Assert.Equal(["PROPERTY_MANAGER", "LEASING_MANAGER"], AudienceRules.RolesFor(policy, "MODERATE"));
        Assert.Equal(["PROPERTY_MANAGER", "LEASING_MANAGER", "REGIONAL_MANAGER"], AudienceRules.RolesFor(policy, "HIGH"));
        Assert.Equal(4, AudienceRules.RolesFor(policy, "CRITICAL").Count);
        Assert.Empty(AudienceRules.RolesFor(policy, "LOW"));

        var candidates = new List<AudienceCandidate> { new(1, "PROPERTY_MANAGER"), new(2, "REGIONAL_MANAGER"), new(3, "COO"), new(1, "REGIONAL_MANAGER"), new(9, "FACILITIES") };
        var members = AudienceRules.Resolve(policy, "CRITICAL", candidates);
        Assert.Equal([1L, 3L, 2L], members.Select(m => m.UserKey).ToArray());
        Assert.Equal("OWNER", members.Single(m => m.UserKey == 1).ClassCode); // the owner class beats inform
        Assert.Equal("ESCALATE", members.Single(m => m.UserKey == 3).ClassCode);
        Assert.DoesNotContain(members, m => m.UserKey == 9); // a role the policy does not name gets nothing
    }

    [Fact]
    public void A_malformed_audience_line_addresses_nobody()
    {
        Assert.Empty(AudienceRules.Parse("not json"));
        Assert.Empty(AudienceRules.Parse("""{"policies":[{"roles":[],"class":"OWNER","minimumSeverity":"LOW"},{"roles":["COO"],"class":"BOSS","minimumSeverity":"LOW"},{"roles":["COO"],"class":"OWNER","minimumSeverity":"HUGE"}]}"""));
    }

    // ---- the planner ----

    private static readonly PlannableRule[] Rules = [new(10, "Application", true), new(20, "WorkOrder", true)];
    private static readonly RuleDependency[] Deps =
    [
        new(10, "FactApplication", "CurrentStageCode"), new(10, "FactApplication", "ApplicationStatusCode"), new(10, "ApplicationStageEvent", null),
        new(20, "WorkOrder", "PriorityCode"), new(20, "WorkOrder", "StatusCode"),
    ];

    private static PendingEvent Ev(long key, string source, string op, string? changed, string? entityType, string? code, Guid? publicId = null) =>
        new(key, key + 1000, source, "SourceRowChanged", op, changed, entityType, code, publicId, 7);

    [Fact]
    public void A_change_queues_only_the_rules_that_depend_on_the_changed_column()
    {
        var plan = PlannerRules.Plan([Ev(1, "FactApplication", "UPDATE", "CurrentStageCode", "Application", "APP-1"), Ev(2, "FactApplication", "UPDATE", "DecisionDateKey", "Application", "APP-2"),
            Ev(3, "WorkOrder", "UPDATE", "StatusCode", "WorkOrder", null, Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001"))], Deps, Rules, Now, TimeSpan.FromSeconds(2));
        Assert.Equal([1L, 3L], plan.Planned);
        Assert.Equal([2L], plan.Skipped);
        Assert.Equal(2, plan.Evaluations.Count);
        Assert.Equal("APP-1", plan.Evaluations.Single(e => e.VersionKey == 10).EntityKey);
        Assert.Equal("aaaaaaaa-0000-0000-0000-000000000001", plan.Evaluations.Single(e => e.VersionKey == 20).EntityKey);
        Assert.All(plan.Evaluations, e => Assert.Equal(Now.AddSeconds(2), e.NotBeforeUtc));
    }

    [Fact]
    public void An_insert_or_delete_wakes_every_dependent_rule_and_an_event_with_no_entity_asks_for_a_full_scan()
    {
        var plan = PlannerRules.Plan([Ev(1, "WorkOrder", "INSERT", null, "WorkOrder", null, Guid.NewGuid()), Ev(2, "ApplicationStageEvent", "INSERT", null, "Application", null)], Deps, Rules, Now, TimeSpan.Zero);
        Assert.Equal([1L, 2L], plan.Planned);
        Assert.Equal(PlannerRules.GrainRule, plan.Evaluations.Single(e => e.VersionKey == 10).GrainCode);
        Assert.Null(plan.Evaluations.Single(e => e.VersionKey == 10).EntityKey);
        Assert.Equal(PlannerRules.GrainEntity, plan.Evaluations.Single(e => e.VersionKey == 20).GrainCode);
    }

    [Fact]
    public void A_burst_of_changes_to_one_entity_is_one_evaluation_and_a_full_scan_absorbs_the_entity_ones()
    {
        var burst = Enumerable.Range(1, 50).Select(i => Ev(i, "FactApplication", "UPDATE", "CurrentStageCode", "Application", "APP-1")).ToList();
        Assert.Single(PlannerRules.Plan(burst, Deps, Rules, Now, TimeSpan.FromSeconds(2)).Evaluations);
        burst.Add(Ev(99, "ApplicationStageEvent", "INSERT", null, "Application", null));
        var plan = PlannerRules.Plan(burst, Deps, Rules, Now, TimeSpan.FromSeconds(2));
        Assert.Single(plan.Evaluations);
        Assert.Null(plan.Evaluations[0].EntityKey);
        Assert.Equal(51, plan.Planned.Count);
    }

    [Fact]
    public void An_event_that_is_not_a_row_change_or_names_an_unwatched_source_is_skipped_and_an_inactive_version_is_ignored()
    {
        var other = new PendingEvent(5, 1005, "", "MycroftOperationalStateChanged", null, null, null, null, null, null);
        var plan = PlannerRules.Plan([other, Ev(6, "BudgetLine", "UPDATE", "Amount", "BudgetLine", null), Ev(7, "WorkOrder", "UPDATE", "StatusCode", "WorkOrder", null, Guid.NewGuid())], Deps, [new(10, "Application", true)], Now, TimeSpan.Zero);
        Assert.Equal([5L, 6L, 7L], plan.Skipped.Order().ToArray());
        Assert.Empty(plan.Evaluations);
    }

    [Fact]
    public void A_scheduled_scan_is_due_on_the_interval_and_a_new_rules_first_scan_is_due_at_once()
    {
        var interval = TimeSpan.FromSeconds(30);
        var last = new Dictionary<long, DateTime> { [10] = Now.AddSeconds(-10), [20] = Now.AddSeconds(-31) };
        var due = PlannerRules.DueScans(Rules, last, Now, interval);
        Assert.Equal([20L], due.Select(d => d.VersionKey).ToArray());
        Assert.Contains(PlannerRules.DueScans([new(30, "Application", false)], new Dictionary<long, DateTime>(), Now, interval), d => d.VersionKey == 30);
        Assert.Empty(PlannerRules.DueScans([new(30, "Application", false)], new Dictionary<long, DateTime> { [30] = Now.AddDays(-1) }, Now, interval)); // a rule that does not age waits for a change
    }

    [Fact]
    public void Runtime_settings_fall_back_to_the_starting_values_when_missing_or_wrong()
    {
        var s = RuleSettings.From(new Dictionary<string, string> { ["Planner.CoalesceMs"] = "500", ["Scheduler.AgingScanMinutes"] = "bad" });
        Assert.Equal(TimeSpan.FromMilliseconds(500), s.Coalesce);
        Assert.Equal(RuleSettings.Defaults.ScanInterval, s.ScanInterval);
        Assert.Equal(TimeSpan.FromHours(72), s.RecurrenceWindow);
    }
}
