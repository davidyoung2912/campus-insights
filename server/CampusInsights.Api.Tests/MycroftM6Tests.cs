using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Mycroft.Simulator;
using CampusInsights.Api.Services;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Tests;

/// <summary>M6: the four new rules (LEAS-004, FIN-001, DATA-001, DATA-003), hand-calculated in docs/kpi-fixtures.md section 50. Every threshold is an untuned starting value.</summary>
public class MycroftM6RuleTests
{
    private static readonly DateOnly Today = new(2026, 12, 14);
    private static readonly DateTime Now = new(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
    private static readonly Guid Pid = Guid.Parse("a0000000-0000-0000-0000-0000000000a1");

    // --- LEAS-004 ------------------------------------------------------------------------------------------------------------------------------------------------------

    /// <summary>Three weekly readings: last year's pace gave 200 net leased on a target of 100, this year's target is 100, so 200 expected. Net leased is the given figure, newest first.</summary>
    private static List<PaceSnapshotRow> Pace(params int[] netNewestFirst) =>
        netNewestFirst.Select((net, i) => new PaceSnapshotRow(Pid, "P-001", "Maple Court", 7, "FALL2027", Today.AddDays(-7 * i), 273 - 7 * i, 100, net, 200, 100, i + 1)).ToList();

    [Theory]
    [InlineData(191, null)]            // 9 beds behind: under the lowest rung
    [InlineData(190, "MODERATE")]      // exactly 10: a rung is reached at its value
    [InlineData(176, "MODERATE")]      // 24
    [InlineData(175, "HIGH")]          // 25
    [InlineData(150, "CRITICAL")]      // 50
    [InlineData(210, null)]            // ahead of last year's pace
    public void The_gap_to_last_years_pace_reaches_a_rung_at_its_value(int net, string? expected) =>
        Assert.Equal(expected, PaceShortfall.Observe(Pace(net, net, net), PaceShortfallParameters.Parse("{}")).SingleOrDefault()?.Severity);

    [Fact]
    public void One_bad_reading_is_never_a_finding_and_the_smallest_gap_sets_the_severity()
    {
        var p = PaceShortfallParameters.Parse("{}");
        Assert.Empty(PaceShortfall.Observe(Pace(150, 195, 195), p));            // only the newest is behind
        Assert.Empty(PaceShortfall.Observe(Pace(150, 150, 195), p));            // two of three
        var o = PaceShortfall.Observe(Pace(150, 170, 176), p).Single();         // gaps 50, 30, 24: the smallest (24) is moderate
        Assert.Equal("MODERATE", o.Severity);
        Assert.Equal(24m, o.Evidence[0].Actual);
        Assert.Equal(10m, o.Evidence[0].Threshold);
    }

    [Fact]
    public void No_previous_year_no_expectation_a_small_target_or_too_few_readings_give_no_finding()
    {
        var p = PaceShortfallParameters.Parse("{}");
        var noPrior = Pace(100, 100, 100).Select(r => r with { PriorNetLeasedBeds = null }).ToList();
        Assert.Empty(PaceShortfall.Observe(noPrior, p));
        var small = Pace(0, 0, 0).Select(r => r with { TargetBeds = 19 }).ToList();
        Assert.Empty(PaceShortfall.Observe(small, p));
        Assert.Empty(PaceShortfall.Observe(Pace(100, 100), p));
        Assert.Empty(PaceShortfall.Observe(Pace(100, 100, 100).Select(r => r with { PriorTargetBeds = 0 }).ToList(), p));
    }

    [Theory]
    [InlineData(200, 100, 100, 200)]
    [InlineData(150, 120, 100, 125)]   // 150 x 100 / 120 = 125
    [InlineData(101, 200, 100, 51)]    // 50.5 rounds away from zero
    public void Last_years_beds_are_scaled_to_this_years_target_to_a_whole_bed(int prior, int priorTarget, int target, int expected) =>
        Assert.Equal(expected, PaceShortfall.ExpectedBeds(prior, priorTarget, target));

    [Fact]
    public void A_property_and_term_is_one_finding_addressed_by_code_and_public_id()
    {
        var rows = Pace(150, 150, 150).Concat(Pace(150, 150, 150).Select(r => r with { PropertyCode = "P-002", PropertyName = "Oak Hall", PropertyKey = 8, PropertyPublicId = Guid.NewGuid() })).ToList();
        var found = PaceShortfall.Observe(rows, PaceShortfallParameters.Parse("{}"));
        Assert.Equal(2, found.Count);
        Assert.Equal("LEAS-004|LEASINGPACE|P-001|FALL2027", found[0].Signature);
        Assert.Equal(Pid, found[0].EntityPublicId);
        Assert.Equal(7, found[0].PropertyKey);
    }

    // --- FIN-001 -------------------------------------------------------------------------------------------------------------------------------------------------------

    private static ExpenseMonthRow Month(decimal budget, decimal actual, string? status = "CLOSED", int unmapped = 0) =>
        new(Pid, "P-001", "Maple Court", 7, "USD", budget, actual, unmapped, status);

    [Theory]
    [InlineData(500000, 525000, "MODERATE")]   // 5%, variance 25,000: both met
    [InlineData(500000, 550000, "HIGH")]       // 10%
    [InlineData(500000, 600000, "CRITICAL")]   // 20%
    [InlineData(500000, 524999, null)]         // 4.9998% and under materiality
    [InlineData(40000, 80000, null)]           // a budget under the 50,000 minimum is not trusted for a percent
    [InlineData(500000, 400000, null)]         // under budget
    public void Each_rung_is_reached_at_its_value(decimal budget, decimal actual, string? expected) =>
        Assert.Equal(expected, BudgetVariance.Observe([Month(budget, actual)], BudgetVarianceParameters.Parse("{}"), new DateOnly(2026, 12, 1)).SingleOrDefault()?.Severity);

    [Fact]
    public void An_open_month_and_unmapped_lines_are_said_on_the_evidence_never_left_out_silently()
    {
        var o = BudgetVariance.Observe([Month(500000, 600000, "OPEN", 2)], BudgetVarianceParameters.Parse("{}"), new DateOnly(2026, 12, 1)).Single();
        Assert.Contains("open, not closed", o.Evidence[0].Limitation);
        Assert.Contains("2 ledger line(s) have no approved account mapping", o.Evidence[0].Limitation);
        Assert.Equal(100000m, o.Evidence[0].Numerator);
        Assert.Equal(500000m, o.Evidence[0].Denominator);
        Assert.Equal(0.2m, o.Evidence[1].Actual);
        Assert.Equal("P-001|2026-12", o.EntityKey);
        Assert.Equal("FIN-001|EXPENSEMONTH|P-001|2026-12|OVER_BUDGET", o.Signature);
        Assert.Null(BudgetVariance.Observe([Month(500000, 600000, "CLOSED")], BudgetVarianceParameters.Parse("{}"), new DateOnly(2026, 12, 1)).Single().Evidence[0].Limitation);
    }

    // --- DATA-001 ------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData("CURRENT", -1, null)]
    [InlineData("STALE", 26, "HIGH")]
    [InlineData("STALE", 24, "HIGH")]
    [InlineData("STALE", 23, "MODERATE")]
    [InlineData("PARTIAL", 6, "MODERATE")]
    [InlineData("UNAVAILABLE", 72, "CRITICAL")]
    [InlineData("UNCERTIFIED", 0.5, "LOW")]
    public void A_dataset_that_is_not_current_is_a_finding_at_the_rung_its_lateness_reaches(string status, double hoursLate, string? expected)
    {
        var row = new DatasetFreshnessRow("FINANCIAL_ACTUALS", status, Now.AddDays(-2), Now.AddHours(-hoursLate));
        var o = DatasetFreshness.Observe([row], DatasetFreshnessParameters.Parse("{}"), Now).SingleOrDefault();
        Assert.Equal(expected, o?.Severity);
        if (o is not null) { Assert.Null(o.PropertyKey); Assert.Equal("DATA-001|DATASET|FINANCIAL_ACTUALS|STATUS", o.Signature); }
    }

    [Fact]
    public void A_dataset_marked_current_is_never_raised_for_being_overdue_and_one_with_no_expected_time_is_at_least_low()
    {
        Assert.Empty(DatasetFreshness.Observe([new DatasetFreshnessRow("LEASING", "CURRENT", Now.AddDays(-30), Now.AddDays(-20))], DatasetFreshnessParameters.Parse("{}"), Now));
        Assert.Equal("LOW", DatasetFreshness.Observe([new DatasetFreshnessRow("LEASING", "PARTIAL", Now.AddDays(-1), null)], DatasetFreshnessParameters.Parse("{}"), Now).Single().Severity);
    }

    // --- DATA-003 ------------------------------------------------------------------------------------------------------------------------------------------------------

    [Theory]
    [InlineData(5, 9.9, null)]
    [InlineData(5, 10, "LOW")]
    [InlineData(5, 30, "MODERATE")]
    [InlineData(5, 120, "HIGH")]
    [InlineData(5, 600, "CRITICAL")]
    [InlineData(0, 700, null)]   // nothing waits: a quiet table is not a stalled stream, whatever the agent says
    public void Lag_is_the_time_the_oldest_unread_change_has_waited(long pending, double lag, string? expected) =>
        Assert.Equal(expected, CaptureLag.Observe(new CaptureHealthRow("SIMULATED", "PAUSED", pending, lag, true), CaptureLagParameters.Parse("{}")).SingleOrDefault()?.Severity);

    [Fact]
    public void No_lag_reading_no_health_or_a_paused_agent_with_nothing_waiting_gives_no_finding()
    {
        var p = CaptureLagParameters.Parse("{}");
        Assert.Empty(CaptureLag.Observe(null, p));
        Assert.Empty(CaptureLag.Observe(new CaptureHealthRow("SIMULATED", "PAUSED", 4, null, true), p));
        Assert.Empty(CaptureLag.Observe(new CaptureHealthRow("SIMULATED", "PAUSED", 0, null, true), p));
        var o = CaptureLag.Observe(new CaptureHealthRow("SIMULATED", "PAUSED", 4, 45, true), p).Single();
        Assert.Contains("paused", o.Summary);
        Assert.Null(o.PropertyKey);
    }

    [Fact]
    public void A_bad_parameter_never_stops_a_rule()
    {
        Assert.Equal(3, PaceShortfallParameters.Parse("not json").Persistence);
        Assert.Equal(25000m, BudgetVarianceParameters.Parse("""{"materialityAmount":"lots"}""").MaterialityAmount);
        Assert.Equal(4, DatasetFreshnessParameters.Parse("[]").HoursPastExpected.Count);
        Assert.Equal(4, CaptureLagParameters.Parse("""{"lagSeconds":5}""").LagSeconds.Count);
    }
}

/// <summary>M6: the trust gate across scenarios 4 and 5, the platform finding that belongs to no property, and the baseline.</summary>
public class MycroftM6EngineTests
{
    private const string Policy = """{"policies":[{"roles":["FINANCE"],"class":"OWNER","minimumSeverity":"MODERATE","view":"FINANCE_VARIANCE"},{"roles":["EXECUTIVE"],"class":"ESCALATE","minimumSeverity":"CRITICAL","view":"EXECUTIVE_SUMMARY"}]}""";
    private const string Params = """{"recoveryObservations":2}""";

    private sealed class PlatformEvaluator : IRuleEvaluator
    {
        public string EvaluatorCode => "PLATFORM";
        public string EntityType => "Dataset";
        public string MetricCode => "DATASET_FRESHNESS_AGE";
        public string RequiredPermission => "MYCROFT.READ";
        public bool ScansOnSchedule => true;
        public bool PropertyScoped => false;
        public List<Observation> Breaches { get; } = [];
        public Task<IReadOnlyList<Observation>> EvaluateAsync(EvaluationRequest request, CancellationToken ct) => Task.FromResult<IReadOnlyList<Observation>>(Breaches.ToList());
    }

    private static Observation Expense(string severity = "HIGH") =>
        new("FIN-001|EXPENSEMONTH|P-001|2026-12|OVER_BUDGET", "ExpenseMonth", "P-001|2026-12", "P-001", null, 7, severity, "Operating expense is over budget", "It is.",
            [new EvidenceItem("BUDGET_VARIANCE", 1, "Over", 0.12m, 0.1m, null, 30000m, 250000m, "RATIO", "2026-12", null)]);

    [Fact]
    public async Task Scenario_4_then_5_qualifies_the_budget_finding_without_telling_anyone_again_and_recovery_restores_it()
    {
        var store = new FakeFindingStore { Baselined = true };
        store.MetricDatasets["BUDGET_VARIANCE"] = ["FINANCIAL_ACTUALS", "BUDGET_FORECAST"];
        store.Datasets["FINANCIAL_ACTUALS"] = "CURRENT";
        store.Datasets["BUDGET_FORECAST"] = "CURRENT";
        store.Candidates.AddRange([new AudienceCandidate(1, "FINANCE"), new AudienceCandidate(2, "EXECUTIVE")]);
        var evaluator = new FakeEvaluator("ExpenseMonth", "BUDGET_VARIANCE", "FINANCE.READ");
        var clock = new TestClock(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc));
        var engine = new FindingEngine(store, new EvaluatorRegistry([evaluator]), clock);
        var rule = new RuleVersionInfo(1, "FIN-001", "Actual versus budget variance", "FINANCE", 1, "FAKE", "BATCH_COMPLETE", "QUALIFY", Params, Policy);
        Task<EngineResult> Run() => engine.RunAsync(new QueueItem(1, 1, "ExpenseMonth", null, null, 1), rule, RuleSettings.Defaults, CancellationToken.None);

        evaluator.Breaches.Add(Expense("HIGH"));
        await Run();
        var f = store.Findings.Single();
        Assert.Equal(("ACTIVE", "HIGH"), (f.State, f.Severity));
        Assert.Equal(1, store.Notifications); // the finance owner; the executive hears only at critical

        store.Datasets["FINANCIAL_ACTUALS"] = "STALE"; // scenario 5
        var r = await Run();
        Assert.Equal(("QUALIFIED", 0, "QUALIFIED"), (f.State, r.Notified, r.Outcome));
        Assert.Contains("financial actuals", f.QualifiedReason);
        Assert.Equal(1, store.Notifications);
        Assert.Contains("ACTIVE>QUALIFIED:TRUST_QUALIFIED", f.History);

        await Run(); // a second reading on the same stale data changes nothing
        Assert.Equal("QUALIFIED", f.State);
        Assert.Equal(1, store.Notifications);

        store.Datasets["FINANCIAL_ACTUALS"] = "CURRENT"; // recover 5
        await Run();
        Assert.Equal("ACTIVE", f.State);
        Assert.Null(f.QualifiedReason);
        Assert.Equal(1, store.Notifications);

        evaluator.Breaches.Clear(); // recover 4: reversal posted, two clear readings
        Assert.Equal("RECOVERING", (await Run()).Outcome);
        Assert.Equal("RECOVERED", (await Run()).Outcome);
        Assert.Equal("RECOVERED", f.State);
    }

    [Fact]
    public async Task A_platform_finding_has_no_property_and_is_told_to_the_role_holders_with_the_permission()
    {
        var store = new FakeFindingStore { Baselined = true };
        store.Candidates.Add(new AudienceCandidate(5, "DATA_ADMIN"));
        var evaluator = new PlatformEvaluator();
        evaluator.Breaches.Add(new Observation("DATA-001|DATASET|FINANCIAL_ACTUALS|STATUS", "Dataset", "FINANCIAL_ACTUALS", "FINANCIAL_ACTUALS", null, null, "HIGH", "The dataset is late", "It is.", []));
        var engine = new FindingEngine(store, new EvaluatorRegistry([evaluator]), new TestClock(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc)));
        var rule = new RuleVersionInfo(2, "DATA-001", "Dataset freshness", "DATA", 1, "PLATFORM", "SCHEDULED", "SUPPRESS", Params,
            """{"policies":[{"roles":["DATA_ADMIN"],"class":"OWNER","minimumSeverity":"LOW","view":"DATA_OWNER"}]}""");
        var r = await engine.RunAsync(new QueueItem(1, 2, "Dataset", null, null, 1), rule, RuleSettings.Defaults, CancellationToken.None);
        Assert.Equal((1, 1), (r.Opened, r.Notified));
        Assert.Null(store.LastProperty);
        Assert.Equal(1, store.CandidateLookups);
        Assert.Contains("MYCROFT.READ", store.LastPermissions);
    }

    [Fact]
    public async Task A_property_rule_whose_observation_has_no_property_still_reaches_nobody()
    {
        var store = new FakeFindingStore { Baselined = true };
        store.Candidates.Add(new AudienceCandidate(1, "FINANCE"));
        var evaluator = new FakeEvaluator("ExpenseMonth", "BUDGET_VARIANCE", "FINANCE.READ");
        evaluator.Breaches.Add(Expense() with { PropertyKey = null });
        var engine = new FindingEngine(store, new EvaluatorRegistry([evaluator]), new TestClock(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc)));
        var rule = new RuleVersionInfo(1, "FIN-001", "Actual versus budget variance", "FINANCE", 1, "FAKE", "BATCH_COMPLETE", "QUALIFY", Params, Policy);
        var r = await engine.RunAsync(new QueueItem(1, 1, "ExpenseMonth", null, null, 1), rule, RuleSettings.Defaults, CancellationToken.None);
        Assert.Equal(0, r.Notified);
        Assert.Equal(0, store.CandidateLookups);
    }

    [Theory]
    [InlineData("ACTIVE", true)]
    [InlineData("REOPENED", true)]
    [InlineData("ACKNOWLEDGED", false)]   // a person has taken it on: it is not moved under them
    [InlineData("QUALIFIED", false)]
    public void Only_an_unattended_live_finding_is_qualified_when_its_data_stops_being_trusted(string state, bool changes)
    {
        var live = new LiveFinding(1, "sig", state, "HIGH", 0, 1);
        var trust = new TrustVerdict(false, "STALE", "Based on data that is not current.", ["FINANCIAL_ACTUALS"]);
        var d = FindingRules.Decide(live, false, "HIGH", trust, false, new FindingParameters(2, TimeSpan.FromHours(72), TrustGate.Qualify));
        Assert.Equal(changes, d.ReasonCode == "TRUST_QUALIFIED");
        Assert.False(d.Notify);
        // A rule that suppresses never qualifies a live finding; it holds back what it has not yet said.
        var s = FindingRules.Decide(live, false, "HIGH", trust, false, new FindingParameters(2, TimeSpan.FromHours(72), TrustGate.Suppress));
        Assert.Equal(FindingStep.None, s.Step);
    }
}

/// <summary>M6: the four new cards, the checks on a request for them, and what the service does for the two scenarios that change no fact table.</summary>
public class MycroftM6SimulatorTests
{
    [Fact]
    public void The_catalogue_has_six_cards_in_order_and_only_the_first_four_take_a_property()
    {
        Assert.Equal([1, 2, 3, 4, 5, 6], SimulatorCatalog.All.Select(s => s.Number).ToArray());
        Assert.Equal(["LEAS-001", "OPS-001", "LEAS-004", "FIN-001", "DATA-001", "DATA-003"], SimulatorCatalog.All.Select(s => s.RuleCode).ToArray());
        Assert.Equal([true, true, true, true, false, false], SimulatorCatalog.All.Select(s => s.TakesProperty).ToArray());
    }

    [Theory]
    [InlineData("SLIP_PACE", "P-001", null, null)]
    [InlineData("SLIP_PACE", null, null, "Choose a property from the list.")]
    [InlineData("EXPENSE_OVERRUN", "P-014", 1, null)]
    [InlineData("EXPENSE_OVERRUN", "P-001; DROP TABLE x", 1, "Choose a property from the list.")]
    [InlineData("STALE_FEED", null, null, null)]
    [InlineData("STALE_FEED", "anything", 9, null)]     // there is no property to choose: what is sent is ignored
    [InlineData("CAPTURE_STALL", null, null, null)]
    public void A_request_for_the_new_scenarios_is_checked_the_same_way(string scenario, string? property, int? count, string? problem)
    {
        var r = SimulatorRules.Check(scenario, property, count);
        Assert.Equal(problem, r.Problem);
        if (scenario is "STALE_FEED" or "CAPTURE_STALL") { Assert.Null(r.PropertyCode); Assert.Equal(1, r.Count); }
    }

    [Fact]
    public void The_cards_ask_the_real_rules_for_the_severity_they_name_and_the_dataset_is_the_one_the_budget_rule_depends_on()
    {
        foreach (var s in SimulatorCatalog.All)
            Assert.Equal(s.ExpectedSeverity, SimulatorCatalog.ObservedSeverity(s, new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc), new DateOnly(2026, 12, 14)));
        Assert.Equal("FINANCIAL_ACTUALS", SimulatorCatalog.FeedDataset);
        Assert.Equal(BudgetVarianceParameters.DefaultMaterialityAmount, SimulatorCatalog.ExpenseMateriality);
    }

    [Fact]
    public void The_effect_sentences_hold_codes_and_counts_only()
    {
        Assert.Contains("3 pace snapshot(s) at P-001 set 30 beds below", SimulatorRules.EffectText(SimulatorCatalog.Find("SLIP_PACE")!, "P-001", ["a", "b", "c"], false));
        Assert.Contains("SIM-000004-P-001 posted at P-001", SimulatorRules.EffectText(SimulatorCatalog.Find("EXPENSE_OVERRUN")!, "P-001", ["SIM-000004-P-001"], false));
        Assert.Contains("12% over budget", SimulatorRules.EffectText(SimulatorCatalog.Find("EXPENSE_OVERRUN")!, "P-001", ["x"], false));
        Assert.Equal("The FINANCIAL_ACTUALS dataset was marked stale.", SimulatorRules.EffectText(SimulatorCatalog.Find("STALE_FEED")!, "", ["FINANCIAL_ACTUALS"], false));
        Assert.Equal("The capture agent was resumed.", SimulatorRules.EffectText(SimulatorCatalog.Find("CAPTURE_STALL")!, "", ["AGENT"], true));
    }

    private sealed class FakeDataOps : IDataOpsService
    {
        public List<string> Calls { get; } = [];
        public bool RecoverRefuses { get; set; }
        public Task<DataOpsChangeData> ChangeAsync(UserRecord user, string datasetCode, DataOpsAction action, CancellationToken ct)
        {
            Calls.Add($"{action} {datasetCode}");
            if (action == DataOpsAction.Recover && RecoverRefuses) throw ApiException.Conflict("This dataset is already current. There is nothing to recover.");
            return Task.FromResult(new DataOpsChangeData(datasetCode, action == DataOpsAction.Recover ? "CURRENT" : "STALE", "ok"));
        }
        public Task<DataHealthData> HealthAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DatasetRefreshData>> DatasetsAsync(string? status, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<PipelineRunData>> RunsAsync(int? limit, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<DataQualityResultData>> QualityAsync(string? status, CancellationToken ct) => throw new NotSupportedException();
        public Task<MetricCertificationData> CertificationAsync(string metricCode, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class FakeCapture : IMycroftAdminService
    {
        public List<bool> Pauses { get; } = [];
        public Task<MycroftCaptureControlResult> SetCapturePausedAsync(UserRecord user, bool paused, Guid correlationId, CancellationToken ct) { Pauses.Add(paused); return Task.FromResult(new MycroftCaptureControlResult(paused ? "PAUSED" : "RUNNING")); }
        public Task<MycroftOverview> OverviewAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<MycroftSourceList> SourcesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<MycroftEventList> EventsAsync(string? sourceCode, string? categoryCode, int limit, CancellationToken ct) => throw new NotSupportedException();
        public Task<MycroftQuarantineList> QuarantineAsync(int limit, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class NullAudit : IAuditLog
    {
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) => Task.CompletedTask;
    }

    private static (SimulatorService Service, FakeSimulatorStore Store, FakeDataOps DataOps, FakeCapture Capture) Make()
    {
        var store = new FakeSimulatorStore();
        var dataOps = new FakeDataOps();
        var capture = new FakeCapture();
        var service = new SimulatorService(store, new FakeMycroftAdminStore(), Options.Create(new MycroftOptions()), new TestClock(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc)), new NullAudit(), dataOps, capture);
        return (service, store, dataOps, capture);
    }

    private static readonly UserRecord Admin = new() { PublicId = Guid.NewGuid(), ExternalSubject = "admin" };

    [Fact]
    public async Task Scenario_5_goes_through_the_data_operations_records_an_item_and_recovers_even_when_someone_reloaded_it_first()
    {
        var (service, store, dataOps, _) = Make();
        var run = await service.RunAsync(Admin, new SimulatorRunRequest("STALE_FEED", null, null), Guid.NewGuid(), default);
        Assert.Equal(["Stale FINANCIAL_ACTUALS"], dataOps.Calls);
        Assert.Equal(("APPLIED", true, "The FINANCIAL_ACTUALS dataset was marked stale."), (run.StatusCode, run.CanRecover, run.EffectText));
        Assert.Contains("item DATASET FINANCIAL_ACTUALS", store.Calls);

        dataOps.RecoverRefuses = true; // reloaded from the Data health page in the meantime: that is the recovery this run wanted
        var after = await service.RecoverAsync(Admin, run.Id, Guid.NewGuid(), default);
        Assert.Equal(("REVERTED", false), (after.StatusCode, after.CanRecover));
        Assert.Equal(["Stale FINANCIAL_ACTUALS", "Recover FINANCIAL_ACTUALS"], dataOps.Calls);
        Assert.Contains("marked recovered", store.Calls);
    }

    [Fact]
    public async Task Scenario_6_pauses_the_capture_agent_and_recovery_resumes_it()
    {
        var (service, store, _, capture) = Make();
        var run = await service.RunAsync(Admin, new SimulatorRunRequest("CAPTURE_STALL", null, null), Guid.NewGuid(), default);
        Assert.Equal([true], capture.Pauses);
        Assert.Contains("item CAPTURE AGENT", store.Calls);
        Assert.True(run.CanRecover);
        await service.RecoverAsync(Admin, run.Id, Guid.NewGuid(), default);
        Assert.Equal([true, false], capture.Pauses);
        Assert.Equal("The capture agent was resumed.", store.Runs.Single().EffectText);
    }

    [Fact]
    public async Task A_refused_pause_marks_the_run_failed_and_changes_nothing_more()
    {
        var (service, store, dataOps, _) = Make();
        var failing = new SimulatorService(store, new FakeMycroftAdminStore(), Options.Create(new MycroftOptions()), new TestClock(DateTime.UtcNow), new NullAudit(), dataOps, new RefusingCapture());
        await Assert.ThrowsAsync<ApiException>(() => failing.RunAsync(Admin, new SimulatorRunRequest("CAPTURE_STALL", null, null), Guid.NewGuid(), default));
        Assert.Equal("FAILED", store.Runs.Single().StatusCode);
        Assert.DoesNotContain(store.Calls, c => c.StartsWith("item "));
    }

    private sealed class RefusingCapture : IMycroftAdminService
    {
        public Task<MycroftCaptureControlResult> SetCapturePausedAsync(UserRecord user, bool paused, Guid correlationId, CancellationToken ct) => throw ApiException.Conflict("Pausing the capture agent is only possible with the simulated capture.");
        public Task<MycroftOverview> OverviewAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<MycroftSourceList> SourcesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<MycroftEventList> EventsAsync(string? sourceCode, string? categoryCode, int limit, CancellationToken ct) => throw new NotSupportedException();
        public Task<MycroftQuarantineList> QuarantineAsync(int limit, CancellationToken ct) => throw new NotSupportedException();
    }
}

/// <summary>M6 over the API: the new cards, a run of a property scenario, the capture scenario and the Re-baseline endpoint's permission and confirmation.</summary>
public class MycroftM6ApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Root = "/api/v1/admin/mycroft";

    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    private static async Task<JsonElement> Data(HttpResponseMessage r) => (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").Clone();

    [Fact]
    public async Task The_new_cards_say_whether_they_take_a_property_and_who_hears_from_their_own_policy()
    {
        var cards = (await Data(await (await As("demo.dataadmin")).GetAsync($"{Root}/simulator"))).GetProperty("scenarios");
        Assert.Equal(6, cards.GetArrayLength());
        var feed = cards.EnumerateArray().Single(c => c.GetProperty("code").GetString() == "STALE_FEED");
        Assert.False(feed.GetProperty("takesProperty").GetBoolean());
        Assert.Equal(0, feed.GetProperty("properties").GetArrayLength());
        Assert.Contains(feed.GetProperty("whoHears").EnumerateArray(), w => w.GetProperty("roleCode").GetString() == "DATA_ADMIN" && w.GetProperty("classCode").GetString() == "OWNER");
        Assert.True(cards.EnumerateArray().Single(c => c.GetProperty("code").GetString() == "SLIP_PACE").GetProperty("takesProperty").GetBoolean());
    }

    [Fact]
    public async Task A_pace_run_and_a_capture_run_are_applied_and_the_capture_run_pauses_then_resumes_the_agent()
    {
        factory.Simulator.Calls.Clear();
        factory.MycroftControl.Pauses.Clear();
        var http = await As("demo.dataadmin");
        var pace = await Data(await http.PostAsJsonAsync($"{Root}/simulator/runs", new { scenarioCode = "SLIP_PACE", propertyCode = "P-001" }));
        Assert.Equal("APPLIED", pace.GetProperty("statusCode").GetString());
        Assert.Contains("apply SLIP_PACE P-001 1", factory.Simulator.Calls);

        var stall = await Data(await http.PostAsJsonAsync($"{Root}/simulator/runs", new { scenarioCode = "CAPTURE_STALL" }));
        Assert.Equal([true], factory.MycroftControl.Pauses);
        Assert.True(stall.GetProperty("canRecover").GetBoolean());
        Assert.Equal(HttpStatusCode.OK, (await http.PostAsync($"{Root}/simulator/runs/{stall.GetProperty("id").GetGuid()}/recover", null)).StatusCode);
        Assert.Equal([true, false], factory.MycroftControl.Pauses);
    }

    [Theory]
    [InlineData("demo.dataadmin", "rebaseline please", HttpStatusCode.BadRequest)]
    [InlineData("demo.analyst", "REBASELINE", HttpStatusCode.Forbidden)]
    public async Task Re_baseline_needs_the_typed_word_and_the_administrator_permission(string who, string confirm, HttpStatusCode expected) =>
        Assert.Equal(expected, (await (await As(who)).PostAsJsonAsync($"{Root}/rebaseline", new { confirm })).StatusCode);

    [Fact]
    public async Task Re_baseline_is_closed_to_someone_not_signed_in() =>
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync($"{Root}/rebaseline", new { confirm = "REBASELINE" })).StatusCode);
}
