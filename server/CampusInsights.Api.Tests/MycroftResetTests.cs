using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Hosting;
using CampusInsights.Api.Mycroft.Rules;
using CampusInsights.Api.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Tests;

/// <summary>The pure parts of the in-app reset (M7): the batch splitter, the manifest and its plan, the guards and the cooldown.</summary>
public class DemoResetRulesTests
{
    [Fact]
    public void A_line_that_is_only_GO_ends_a_batch_and_a_count_repeats_it()
    {
        var batches = DemoResetRules.SplitBatches("SELECT 1;\nGO\nSELECT 2;\ngo 3\nSELECT 3;");
        Assert.Equal(["SELECT 1;\n", "SELECT 2;\n", "SELECT 3;\n"], batches.Select(b => b.Text));
        Assert.Equal([1, 3, 1], batches.Select(b => b.Repeat));
    }

    [Fact]
    public void GO_inside_other_text_a_comment_or_a_longer_word_is_not_a_separator()
    {
        var script = "SELECT 'GO';\n-- GO\nGOTO done;\nSELECT 'a GO b';\n/* not a line of its own: GO */\nGO -- then a comment\nSELECT 2;";
        var batches = DemoResetRules.SplitBatches(script);
        Assert.Equal(2, batches.Count);
        Assert.Contains("GOTO done;", batches[0].Text);
        Assert.Contains("SELECT 'a GO b';", batches[0].Text);
    }

    [Fact]
    public void Windows_line_endings_a_byte_order_mark_and_empty_batches_are_handled()
    {
        var batches = DemoResetRules.SplitBatches((char)0xFEFF + "SELECT 1;\r\nGO\r\n\r\nGO\r\nSELECT 2;\r\nGO\r\n");
        Assert.Equal(2, batches.Count);
        Assert.StartsWith("SELECT 1;", batches[0].Text);
        Assert.DoesNotContain("\r", batches[0].Text);
    }

    [Theory]
    [InlineData(":r other.sql", true)]
    [InlineData("  :setvar X 1", true)]
    [InlineData(":on error exit", true)]
    [InlineData("SELECT 1; -- :r not a directive", false)]
    [InlineData("SELECT CASE WHEN 1=1 THEN 'a:r' END", false)]
    public void A_sqlcmd_only_directive_is_found_so_the_reset_can_refuse_before_dropping(string script, bool found) =>
        Assert.Equal(found, DemoResetRules.DirectiveIn(script) is not null);

    [Fact]
    public void The_plan_leaves_out_the_verify_step_and_the_roles_step_unless_asked()
    {
        var manifest = DemoResetRules.ParseManifest("""{"steps":[{"file":"00-drop-all.sql","kind":"drop"},{"file":"01-schema.sql","kind":"schema"},{"file":"02-verify.sql","kind":"verify"},{"file":"mycroft-capture-sim.sql","kind":"capture"},{"file":"03-roles.sql","kind":"roles"}]}""");
        Assert.Equal(["00-drop-all.sql", "01-schema.sql", "mycroft-capture-sim.sql"], DemoResetRules.Plan(manifest, includeRoles: false).Select(s => s.File));
        Assert.Equal(["00-drop-all.sql", "01-schema.sql", "mycroft-capture-sim.sql", "03-roles.sql"], DemoResetRules.Plan(manifest, includeRoles: true).Select(s => s.File));
    }

    [Theory]
    [InlineData(false, "CampusInsights", false, "RESET DEMONSTRATION", ResetRefusal.Disabled)]
    [InlineData(true, "Payroll", false, "RESET DEMONSTRATION", ResetRefusal.WrongDatabase)]
    [InlineData(true, "CampusInsights", false, "reset demonstration", ResetRefusal.WrongPhrase)]
    [InlineData(true, "CampusInsights", false, null, ResetRefusal.WrongPhrase)]
    [InlineData(true, "CampusInsights", false, "RESET MYCROFT", ResetRefusal.WrongPhrase)]
    [InlineData(false, "Payroll", false, "wrong", ResetRefusal.Disabled)] // the first unmet guard is the one reported
    public void Each_guard_refuses_in_the_documented_order(bool enabled, string database, bool marked, string? typed, string kind) =>
        Assert.Equal(kind, DemoResetRules.Refusal(enabled, database, marked, typed, DemoResetRules.FullPhrase)?.Kind);

    [Fact]
    public void A_marked_database_under_another_name_and_the_right_phrase_pass()
    {
        Assert.Null(DemoResetRules.Refusal(true, "db85994", marked: true, "  RESET DEMONSTRATION ", DemoResetRules.FullPhrase));
        Assert.Null(DemoResetRules.Refusal(true, "campusinsights", marked: false, "RESET DEMONSTRATION", DemoResetRules.FullPhrase));
    }

    [Fact]
    public void The_cooldown_counts_down_from_the_end_of_the_last_reset()
    {
        var now = new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(0, DemoResetRules.CooldownRemaining(null, now));
        Assert.Equal(DemoResetRules.CooldownSeconds, DemoResetRules.CooldownRemaining(now, now));
        Assert.Equal(DemoResetRules.CooldownSeconds - 20, DemoResetRules.CooldownRemaining(now.AddSeconds(-20), now));
        Assert.Equal(0, DemoResetRules.CooldownRemaining(now.AddSeconds(-DemoResetRules.CooldownSeconds), now));
    }

    [Fact]
    public void The_embedded_manifest_and_scripts_are_the_ones_in_db_and_none_needs_sqlcmd()
    {
        var scripts = new EmbeddedResetScripts();
        var manifest = DemoResetRules.ParseManifest(scripts.Manifest());
        Assert.Equal("00-drop-all.sql", manifest[0].File);
        Assert.Contains(manifest, s => s.File == "mycroft-capture-sim.sql");
        foreach (var step in DemoResetRules.Plan(manifest, includeRoles: true))
        {
            var sql = scripts.Script(step.File);
            Assert.True(sql is not null, step.File + " is in the manifest but not embedded");
            Assert.Null(DemoResetRules.DirectiveIn(sql!));
            Assert.NotEmpty(DemoResetRules.SplitBatches(sql!));
        }
    }
}

/// <summary>The gate that pauses the workers (M7): ticks drain, entering waits while closed, and the generation moves when a reset ends.</summary>
public class DemoResetGateTests
{
    [Fact]
    public async Task An_open_gate_lets_a_tick_in_at_once()
    {
        var gate = new DemoResetGate();
        using var tick = await gate.EnterAsync(CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(2));
        Assert.False(gate.Resetting);
    }

    [Fact]
    public async Task Closing_waits_for_the_tick_in_progress_then_a_new_tick_waits_for_the_gate_to_open()
    {
        var gate = new DemoResetGate();
        var tick = await gate.EnterAsync(CancellationToken.None);
        var begin = gate.BeginAsync(maintenance: true, TimeSpan.FromSeconds(5), CancellationToken.None);
        await Task.Delay(50);
        Assert.False(begin.IsCompleted); // a tick is still running
        Assert.True(gate.Maintenance);
        var waiting = gate.EnterAsync(CancellationToken.None);
        tick.Dispose();
        Assert.True(await begin.WaitAsync(TimeSpan.FromSeconds(2)));
        await Task.Delay(50);
        Assert.False(waiting.IsCompleted); // closed
        gate.End();
        using var entered = await waiting.WaitAsync(TimeSpan.FromSeconds(2));
        Assert.False(gate.Maintenance);
    }

    [Fact]
    public async Task A_tick_that_outlasts_the_drain_limit_is_not_waited_for_any_longer()
    {
        var gate = new DemoResetGate();
        using var stuck = await gate.EnterAsync(CancellationToken.None);
        Assert.True(await gate.BeginAsync(false, TimeSpan.FromMilliseconds(50), CancellationToken.None));
        Assert.True(gate.Resetting);
    }

    [Fact]
    public async Task Only_one_reset_holds_the_gate_and_each_end_moves_the_generation()
    {
        var gate = new DemoResetGate();
        Assert.True(await gate.BeginAsync(true, TimeSpan.Zero, CancellationToken.None));
        Assert.False(await gate.BeginAsync(false, TimeSpan.Zero, CancellationToken.None));
        var before = gate.Generation;
        gate.End();
        Assert.Equal(before + 1, gate.Generation);
        Assert.True(await gate.BeginAsync(false, TimeSpan.Zero, CancellationToken.None));
        gate.End();
    }

    [Fact]
    public async Task A_cancelled_wait_stops_a_worker_at_a_closed_gate()
    {
        var gate = new DemoResetGate();
        await gate.BeginAsync(true, TimeSpan.Zero, CancellationToken.None);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => gate.EnterAsync(cts.Token));
    }

    [Theory]
    [InlineData("/health/live", true)]
    [InlineData("/health/ready", true)]
    [InlineData("/api/v1/demo/status", true)]
    [InlineData("/api/v1/me", false)]
    [InlineData("/api/v1/auth/login", false)]
    [InlineData("/hubs/mycroft/negotiate", false)]
    public void Only_the_probes_and_the_status_answer_during_maintenance(string path, bool exempt) =>
        Assert.Equal(exempt, DemoMaintenanceMiddleware.IsExempt(new Microsoft.AspNetCore.Http.PathString(path)));
}

/// <summary>The runner against a fake executor (M7): steps in manifest order, guards before anything is dropped, a failure named by its file, and the status the screen reads. The real run is the user's.</summary>
public class DemoResetServiceTests
{
    private sealed class Executor : IResetExecutor
    {
        public List<string> Ran { get; } = [];
        public string FailOn { get; set; } = "";
        public ResetTarget Target { get; set; } = new("CampusInsights", false);
        public int Pools { get; private set; }
        public TaskCompletionSource? Hold { get; set; }
        public Task<ResetTarget> InspectAsync(CancellationToken ct) => Task.FromResult(Target);
        public async Task RunScriptAsync(string name, string script, CancellationToken ct)
        {
            Ran.Add(name);
            if (Hold is not null && name == "01-schema.sql") await Hold.Task;
            if (name == FailOn) throw new InvalidOperationException("boom: secret detail");
        }
        public void ClearPools() => Pools++;
    }

    private sealed class Scripts(Dictionary<string, string> files) : IResetScripts
    {
        public string Manifest() => """{"steps":[{"file":"00-drop-all.sql","kind":"drop"},{"file":"01-schema.sql","kind":"schema"},{"file":"seed/01.sql","kind":"seed"},{"file":"02-verify.sql","kind":"verify"},{"file":"03-roles.sql","kind":"roles"}]}""";
        public string? Script(string file) => files.GetValueOrDefault(file);
    }

    private sealed class ResetStore : IDemoResetStore
    {
        public List<string> Recorded { get; } = [];
        public Task RecordAsync(string statusCode, string? stepCode, int stepsDone, int stepsTotal, string? failureText, DateTime startedUtc, DateTime completedUtc, CancellationToken ct) { Recorded.Add($"{statusCode} {stepsDone}/{stepsTotal}"); return Task.CompletedTask; }
        public Task<MycroftStateCleared> ClearMycroftStateAsync(CancellationToken ct) => Task.FromResult(new MycroftStateCleared(0, 0));
    }

    private sealed class Audit : IAuditLog
    {
        public List<string> Events { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Events.Add(eventType + ":" + actorSubject); return Task.CompletedTask; }
    }

    private sealed class Lifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted => CancellationToken.None;
        public CancellationToken ApplicationStopping => CancellationToken.None;
        public CancellationToken ApplicationStopped => CancellationToken.None;
        public void StopApplication() { }
    }

    private static readonly Dictionary<string, string> Files = new()
    {
        ["00-drop-all.sql"] = "DROP TABLE x;", ["01-schema.sql"] = "CREATE TABLE x(a INT);", ["seed/01.sql"] = "INSERT x VALUES(1);", ["02-verify.sql"] = "SELECT 1;", ["03-roles.sql"] = "SELECT 2;",
    };

    private sealed record Rig(DemoResetService Service, Executor Executor, DemoResetGate Gate, ResetStore Store, Audit Audit, DemoDate Date);

    private static Rig Build(bool enabled = true, Dictionary<string, string>? files = null, Executor? executor = null)
    {
        var exec = executor ?? new Executor();
        var gate = new DemoResetGate();
        var store = new ResetStore();
        var audit = new Audit();
        var date = new DemoDate();
        date.Set(new DateOnly(2027, 3, 1));
        var services = new ServiceCollection();
        services.AddSingleton<IDemoResetStore>(store);
        services.AddSingleton<IAuditLog>(audit);
        services.AddSingleton<IMycroftRuleStore>(new RebaselineRecorder());
        var service = new DemoResetService(Options.Create(new DemoOptions { ResetEnabled = enabled }), new Scripts(files ?? Files), exec, gate, date, new TestClock(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc)),
            services.BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(), new Lifetime(), NullLogger<DemoResetService>.Instance);
        return new Rig(service, exec, gate, store, audit, date);
    }

    private static UserRecord Admin() => new() { PublicId = Guid.NewGuid(), ExternalSubject = "demo.dataadmin" };

    private static async Task<DemoResetStatusData> Settled(DemoResetService s)
    {
        for (var i = 0; i < 200; i++)
        {
            var st = s.Status();
            if (st.State is "DONE" or "FAILED") return st;
            await Task.Delay(20);
        }
        throw new TimeoutException("the reset never settled");
    }

    [Fact]
    public async Task A_reset_runs_the_manifest_in_order_without_the_verify_and_roles_steps_then_finishes_clean()
    {
        var rig = Build();
        var started = await rig.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None);
        Assert.Equal("RUNNING", started.State);
        var end = await Settled(rig.Service);
        Assert.Equal("DONE", end.State);
        Assert.Equal(["00-drop-all.sql", "01-schema.sql", "seed/01.sql"], rig.Executor.Ran);
        Assert.Equal((3, 3), (end.StepsDone, end.StepsTotal));
        await Task.Delay(100); // the gate is released in the runner's finally block, just after the status turns DONE
        Assert.False(rig.Gate.Resetting);
        Assert.Equal(1, rig.Gate.Generation);
        Assert.True(rig.Executor.Pools >= 1);
        Assert.Null(rig.Date.Value); // the time machine goes back to today
        Assert.Equal(["DONE 3/3"], rig.Store.Recorded);
        Assert.Equal(["DEMO_RESET:demo.dataadmin"], rig.Audit.Events); // written to the new audit trail, the old one is gone
    }

    [Fact]
    public async Task The_status_says_maintenance_while_the_steps_run_and_not_after()
    {
        var hold = new TaskCompletionSource();
        var rig = Build(executor: new Executor { Hold = hold });
        await rig.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None);
        await Task.Delay(200);
        var mid = rig.Service.Status();
        Assert.Equal("RUNNING", mid.State);
        Assert.True(mid.Maintenance);
        Assert.Equal("01-schema.sql", mid.CurrentStep);
        Assert.Equal(1, mid.StepsDone);
        hold.SetResult();
        await Settled(rig.Service);
        await Task.Delay(100);
        Assert.False(rig.Service.Status().Maintenance);
    }

    [Fact]
    public async Task A_failing_step_is_named_the_text_holds_no_detail_and_the_workers_and_requests_are_released()
    {
        var rig = Build(executor: new Executor { FailOn = "seed/01.sql" });
        await rig.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None);
        var end = await Settled(rig.Service);
        Assert.Equal("FAILED", end.State);
        Assert.Equal("seed/01.sql", end.CurrentStep);
        Assert.Contains("seed/01.sql", end.FailureText);
        Assert.Contains("db/reset-db.ps1", end.FailureText);
        Assert.DoesNotContain("secret detail", end.FailureText);
        await Task.Delay(100);
        Assert.False(rig.Gate.Resetting);
        Assert.Empty(rig.Store.Recorded);
    }

    [Fact]
    public async Task Every_guard_refuses_before_a_single_script_runs()
    {
        await Assert.ThrowsAsync<ApiException>(() => Build(enabled: false).Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None));
        var wrongDb = Build(executor: new Executor { Target = new ResetTarget("Payroll", false) });
        var e1 = await Assert.ThrowsAsync<ApiException>(() => wrongDb.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(409, e1.Status);
        var rig = Build();
        var e2 = await Assert.ThrowsAsync<ApiException>(() => rig.Service.StartAsync(Admin(), "reset", Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(400, e2.Status);
        Assert.Empty(rig.Executor.Ran);
        Assert.Equal("IDLE", rig.Service.Status().State);
    }

    [Fact]
    public async Task A_missing_or_sqlcmd_only_script_stops_the_reset_while_the_data_is_still_there()
    {
        var missing = new Dictionary<string, string>(Files); missing.Remove("seed/01.sql");
        var rig1 = Build(files: missing);
        await Assert.ThrowsAsync<ApiException>(() => rig1.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None));
        Assert.Empty(rig1.Executor.Ran);
        var directive = new Dictionary<string, string>(Files) { ["seed/01.sql"] = ":r other.sql" };
        var rig2 = Build(files: directive);
        await Assert.ThrowsAsync<ApiException>(() => rig2.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None));
        Assert.Empty(rig2.Executor.Ran);
    }

    [Fact]
    public async Task A_second_reset_is_refused_while_one_runs_and_again_during_the_cooldown()
    {
        var hold = new TaskCompletionSource();
        var rig = Build(executor: new Executor { Hold = hold });
        await rig.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None);
        var running = await Assert.ThrowsAsync<ApiException>(() => rig.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(409, running.Status);
        Assert.Throws<ApiException>(() => rig.Service.BeginExclusive()); // the Mycroft-only reset shares the lock
        hold.SetResult();
        await Settled(rig.Service);
        await Task.Delay(100);
        var cooling = await Assert.ThrowsAsync<ApiException>(() => rig.Service.StartAsync(Admin(), "RESET DEMONSTRATION", Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(429, cooling.Status);
    }

    [Fact]
    public void The_exclusive_lock_is_released_when_its_holder_is_done()
    {
        var rig = Build();
        using (rig.Service.BeginExclusive()) Assert.Throws<ApiException>(() => rig.Service.BeginExclusive());
        rig.Service.BeginExclusive().Dispose();
    }

    private sealed class RebaselineRecorder : IMycroftRuleStore
    {
        public Task SetRebaselineAtAsync(DateTime nowUtc, CancellationToken ct) => Task.CompletedTask;
        public Task<IReadOnlyList<RuleVersionInfo>> ActiveVersionsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<RuleDependency>> DependenciesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<string, string>> SettingsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<PendingEvent>> ClaimPendingEventsAsync(string holder, DateTime nowUtc, int max, CancellationToken ct) => throw new NotSupportedException();
        public Task CompleteEventsAsync(IReadOnlyList<long> processingKeys, string statusCode, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
        public Task ReleaseEventsAsync(IReadOnlyList<long> processingKeys, string error, CancellationToken ct) => throw new NotSupportedException();
        public Task<int> EnqueueAsync(IReadOnlyList<PlannedEvaluation> evaluations, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyDictionary<long, DateTime>> LastScanTimesAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlyList<QueueItem>> ClaimDueAsync(string holder, DateTime nowUtc, int max, CancellationToken ct) => throw new NotSupportedException();
        public Task CompleteQueueAsync(long queueKey, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
        public Task FailQueueAsync(long queueKey, string error, int maxAttempts, DateTime nowUtc, CancellationToken ct) => throw new NotSupportedException();
    }
}

/// <summary>The three routes (M7): the status is anonymous and says nothing but state and counts; both resets refuse the wrong role, and a switched-off server refuses before anything else.</summary>
public class DemoResetApiTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private async Task<HttpClient> As(string who)
    {
        var c = factory.CreateClient();
        var r = await c.PostAsJsonAsync("/api/v1/auth/login", new { identifier = who, password = ApiFactory.DemoPassword });
        var token = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data").GetProperty("accessToken").GetString()!;
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task The_status_is_open_to_anyone_and_idle_with_the_reset_switched_off()
    {
        var r = await factory.CreateClient().GetAsync("/api/v1/demo/status");
        Assert.Equal(HttpStatusCode.OK, r.StatusCode);
        var data = (await JsonDocument.ParseAsync(await r.Content.ReadAsStreamAsync())).RootElement.GetProperty("data");
        Assert.Equal("IDLE", data.GetProperty("state").GetString());
        Assert.False(data.GetProperty("enabled").GetBoolean());
        Assert.False(data.GetProperty("maintenance").GetBoolean());
        Assert.Equal(JsonValueKind.Null, data.GetProperty("currentStep").ValueKind);
    }

    [Theory]
    [InlineData("/api/v1/admin/demo/reset")]
    [InlineData("/api/v1/admin/mycroft/reset")]
    public async Task Only_the_data_administrator_may_reset_and_the_caller_must_be_signed_in(string path)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().PostAsJsonAsync(path, new { confirm = "x" })).StatusCode);
        foreach (var who in new[] { "demo.analyst", "demo.coo", "demo.cfo" })
            Assert.Equal(HttpStatusCode.Forbidden, (await (await As(who)).PostAsJsonAsync(path, new { confirm = "x" })).StatusCode);
    }

    [Fact]
    public async Task A_full_reset_on_a_server_with_the_flag_off_is_refused_with_a_conflict_and_changes_nothing()
    {
        var r = await (await As("demo.dataadmin")).PostAsJsonAsync("/api/v1/admin/demo/reset", new { confirm = "RESET DEMONSTRATION" });
        Assert.Equal(HttpStatusCode.Conflict, r.StatusCode);
        var again = await factory.CreateClient().GetAsync("/api/v1/demo/status");
        Assert.Contains("IDLE", await again.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_mycroft_reset_wants_the_typed_phrase()
    {
        var r = await (await As("demo.dataadmin")).PostAsJsonAsync("/api/v1/admin/mycroft/reset", new { confirm = "RESET DEMONSTRATION" });
        Assert.Equal(HttpStatusCode.BadRequest, r.StatusCode);
    }
}

/// <summary>The Mycroft-only reset (M7) against fakes: the open runs are recovered first, the workers stop while the state is cleared, a baseline is asked for after, and the guards come before any of it.</summary>
public class MycroftResetServiceTests
{
    private sealed class Reset : IDemoResetService
    {
        public int Held { get; private set; }
        public int Released { get; private set; }
        public DemoResetStatusData Status() => new("IDLE", false, false, 0, 0, null, null, null, null);
        public Task<DemoResetStatusData> StartAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct) => throw new NotSupportedException();
        public IDisposable BeginExclusive() { Held++; return new Hold(this); }
        private sealed class Hold(Reset owner) : IDisposable { public void Dispose() => owner.Released++; }
    }

    private sealed class Simulator(IReadOnlyList<SimulatorRunData> runs, bool refuse = false) : ISimulatorService
    {
        public List<Guid> Recovered { get; } = [];
        public Task<SimulatorOverview> OverviewAsync(CancellationToken ct) => Task.FromResult(new SimulatorOverview(true, [], runs, ""));
        public Task<SimulatorRunData> RunAsync(UserRecord user, SimulatorRunRequest request, Guid correlationId, CancellationToken ct) => throw new NotSupportedException();
        public Task<SimulatorRunData> RecoverAsync(UserRecord user, Guid runId, Guid correlationId, CancellationToken ct)
        {
            if (refuse) throw ApiException.Conflict("There is nothing left to recover for that run.");
            Recovered.Add(runId);
            return Task.FromResult(runs.Single(r => r.Id == runId));
        }
    }

    private sealed class Rebaseline : IRebaselineService
    {
        public int Calls { get; private set; }
        public Task<MycroftRebaselineResult> RebaselineAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct)
        {
            Calls++;
            Assert.Equal(RebaselineService.Confirmation, confirm);
            return Task.FromResult(new MycroftRebaselineResult(5));
        }
    }

    private sealed class Store(List<string> log, DemoResetGate gate) : IDemoResetStore
    {
        public Task RecordAsync(string statusCode, string? stepCode, int stepsDone, int stepsTotal, string? failureText, DateTime startedUtc, DateTime completedUtc, CancellationToken ct) => Task.CompletedTask;
        public Task<MycroftStateCleared> ClearMycroftStateAsync(CancellationToken ct)
        {
            log.Add(gate.Resetting ? "cleared while the gate was closed" : "cleared with the gate open");
            return Task.FromResult(new MycroftStateCleared(3, 40));
        }
    }

    private sealed class NoAudit : IAuditLog
    {
        public List<string> Events { get; } = [];
        public Task WriteAsync(string actorSubject, string eventType, string resourceType, Guid? resourcePublicId, string outcome, object? metadata, CancellationToken ct) { Events.Add(eventType); return Task.CompletedTask; }
    }

    private static SimulatorRunData Run(bool canRecover) => new(Guid.NewGuid(), "STALL_APPLICATIONS", "Stall applications", canRecover ? "APPLIED" : "REVERTED", "P-001", 3, null, DateTime.UtcNow, null, canRecover);

    private sealed record Rig(MycroftResetService Service, Reset Reset, Simulator Simulator, Rebaseline Rebaseline, List<string> Log, NoAudit Audit);

    private static Rig Build(IReadOnlyList<SimulatorRunData> runs, bool simulatorOn = true, bool refuseRecovery = false)
    {
        var gate = new DemoResetGate();
        var log = new List<string>();
        var reset = new Reset();
        var sim = new Simulator(runs, refuseRecovery);
        var rebaseline = new Rebaseline();
        var audit = new NoAudit();
        var options = Options.Create(new CampusInsights.Api.Mycroft.MycroftOptions { Simulator = new CampusInsights.Api.Mycroft.SimulatorOptions { Enabled = simulatorOn } });
        var service = new MycroftResetService(options, reset, gate, sim, new Store(log, gate), rebaseline, new FakeMycroftAdminStore(), new TestClock(new DateTime(2026, 12, 14, 12, 0, 0, DateTimeKind.Utc)), audit);
        return new Rig(service, reset, sim, rebaseline, log, audit);
    }

    private static UserRecord Admin() => new() { PublicId = Guid.NewGuid(), ExternalSubject = "demo.dataadmin" };

    [Fact]
    public async Task Open_runs_are_recovered_the_state_is_cleared_behind_the_closed_gate_and_a_baseline_is_asked_for()
    {
        var open = Run(true);
        var rig = Build([open, Run(false)]);
        var result = await rig.Service.ResetAsync(Admin(), "RESET MYCROFT", Guid.NewGuid(), CancellationToken.None);
        Assert.Equal([open.Id], rig.Simulator.Recovered);
        Assert.Equal(["cleared while the gate was closed"], rig.Log);
        Assert.Equal(1, rig.Rebaseline.Calls);
        Assert.Equal(new MycroftResetResult(1, 0, 3, 40, 5), result);
        Assert.Equal(["MYCROFT_STATE_RESET"], rig.Audit.Events);
        Assert.Equal((1, 1), (rig.Reset.Held, rig.Reset.Released));
    }

    [Fact]
    public async Task A_run_that_cannot_be_recovered_is_counted_not_fatal()
    {
        var rig = Build([Run(true)], refuseRecovery: true);
        var result = await rig.Service.ResetAsync(Admin(), "RESET MYCROFT", Guid.NewGuid(), CancellationToken.None);
        Assert.Equal((0, 1), (result.RunsRecovered, result.RunsNotRecovered));
        Assert.Equal(["cleared while the gate was closed"], rig.Log);
    }

    [Theory]
    [InlineData("RESET DEMONSTRATION")]
    [InlineData("reset mycroft")]
    [InlineData(null)]
    public async Task A_wrong_phrase_does_nothing(string? typed)
    {
        var rig = Build([Run(true)]);
        var e = await Assert.ThrowsAsync<ApiException>(() => rig.Service.ResetAsync(Admin(), typed, Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(400, e.Status);
        Assert.Empty(rig.Simulator.Recovered);
        Assert.Empty(rig.Log);
        Assert.Equal(0, rig.Reset.Held);
    }

    [Fact]
    public async Task With_the_simulator_switched_off_it_is_refused()
    {
        var rig = Build([Run(true)], simulatorOn: false);
        var e = await Assert.ThrowsAsync<ApiException>(() => rig.Service.ResetAsync(Admin(), "RESET MYCROFT", Guid.NewGuid(), CancellationToken.None));
        Assert.Equal(409, e.Status);
        Assert.Empty(rig.Log);
    }
}
