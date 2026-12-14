using CampusInsights.Api.Auth;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Hosting;
using CampusInsights.Api.Mycroft.Rules;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Services;

public interface IDemoResetService
{
    DemoResetStatusData Status();
    /// <summary>Checks every guard, then starts the rebuild in the background and returns at once; the status says how far it is.</summary>
    Task<DemoResetStatusData> StartAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct);
    /// <summary>Holds the one reset-at-a-time lock for the Mycroft-only reset. Throws a conflict when a reset is already running.</summary>
    IDisposable BeginExclusive();
}

/// <summary>
/// The in-app demonstration reset (Mycroft M7, docs/mycroft-plan.md section 9). The same scripts, in the same order, as db/reset-db.ps1 (both read db/reset-manifest.json), run on the API's own connection
/// string or <c>Demo:ResetConnectionString</c>. Guards, in order: <c>Demo:ResetEnabled</c>, a Campus Insights database (named CampusInsights or carrying the extended-property mark), the typed phrase, one reset at a time
/// and a cooldown. The permission is checked by the endpoint. While it runs the workers wait at the gate and every other route answers 503; the status is held in memory because the reset drops the tables that
/// could hold it. The audit trail is dropped too, so a "reset by" event is written to the new one at the end.
/// </summary>
public sealed class DemoResetService(IOptions<DemoOptions> options, IResetScripts scripts, IResetExecutor executor, DemoResetGate gate, DemoDate demoDate, IClock clock,
    IServiceScopeFactory scopes, IHostApplicationLifetime lifetime, ILogger<DemoResetService> log) : IDemoResetService
{
    private readonly object _sync = new();
    private bool _busy;
    private DateTime? _lastEndedUtc;
    private DemoResetStatusData _status = new("IDLE", false, false, 0, 0, null, null, null, null);

    private bool Enabled => options.Value.ResetEnabled;

    public DemoResetStatusData Status()
    {
        lock (_sync) return _status with { Enabled = Enabled, Maintenance = gate.Maintenance };
    }

    public IDisposable BeginExclusive()
    {
        lock (_sync)
        {
            if (_busy) throw ApiException.Conflict("A demonstration reset is already running.");
            _busy = true;
        }
        return new Release(this);
    }

    private void Free(DateTime? endedUtc = null)
    {
        lock (_sync)
        {
            _busy = false;
            if (endedUtc is not null) _lastEndedUtc = endedUtc;
        }
    }

    private sealed class Release(DemoResetService owner) : IDisposable
    {
        private int _done;
        public void Dispose() { if (Interlocked.Exchange(ref _done, 1) == 0) owner.Free(); }
    }

    public async Task<DemoResetStatusData> StartAsync(UserRecord user, string? confirm, Guid correlationId, CancellationToken ct)
    {
        ResetTarget target;
        try { target = Enabled ? await executor.InspectAsync(ct) : new ResetTarget("", false); }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "The demonstration reset could not inspect the database");
            throw ApiException.Conflict("The database could not be checked, so nothing was reset.");
        }
        if (DemoResetRules.Refusal(Enabled, target.DatabaseName, target.Marked, confirm, DemoResetRules.FullPhrase) is { } refusal)
            throw refusal.Kind == ResetRefusal.WrongPhrase
                ? ApiException.Invalid("The confirmation is not right.", new Dictionary<string, string[]> { ["confirm"] = [refusal.Message] })
                : ApiException.Conflict(refusal.Message);

        // Read every file before anything is dropped: a missing or sqlcmd-only script stops the reset while the data is still there.
        var plan = DemoResetRules.Plan(DemoResetRules.ParseManifest(scripts.Manifest()), options.Value.ResetIncludeRoles);
        var loaded = new List<(ResetStep Step, string Sql)>();
        foreach (var step in plan)
        {
            var sql = scripts.Script(step.File) ?? throw ApiException.Conflict($"The script {step.File} is not part of this build, so nothing was reset.");
            if (DemoResetRules.DirectiveIn(sql) is { } directive) throw ApiException.Conflict($"The script {step.File} uses a sqlcmd directive ({directive}) the in-app reset cannot run, so nothing was reset.");
            loaded.Add((step, sql));
        }

        var now = clock.UtcNow;
        lock (_sync)
        {
            if (_busy) throw ApiException.Conflict("A demonstration reset is already running.");
            var wait = DemoResetRules.CooldownRemaining(_lastEndedUtc, now);
            if (wait > 0) throw ApiException.RateLimited($"A reset just ended. Try again in {wait} seconds.");
            _busy = true;
            _status = new("RUNNING", Enabled, true, 0, loaded.Count, loaded[0].Step.File, now, null, null);
        }
        log.LogWarning("Demonstration reset started by {Subject} ({Steps} steps, correlation {Correlation})", user.ExternalSubject, loaded.Count, correlationId);
        var stopping = lifetime.ApplicationStopping;
        var started = Status();
        _ = Task.Run(() => RunAsync(user.ExternalSubject, loaded, now, correlationId, stopping), CancellationToken.None);
        return started;
    }

    private void Progress(int done, string? current)
    {
        lock (_sync) _status = _status with { StepsDone = done, CurrentStep = current };
    }

    private async Task RunAsync(string subject, IReadOnlyList<(ResetStep Step, string Sql)> steps, DateTime startedUtc, Guid correlationId, CancellationToken ct)
    {
        var current = steps[0].Step.File;
        var done = 0;
        try
        {
            await gate.BeginAsync(maintenance: true, TimeSpan.FromSeconds(DemoResetRules.DrainSeconds), ct);
            foreach (var (step, sql) in steps)
            {
                current = step.File;
                Progress(done, current);
                await executor.RunScriptAsync(step.File, sql, ct);
                done++;
                log.LogInformation("Demonstration reset: {File} done ({Done} of {Total})", step.File, done, steps.Count);
            }
            Progress(done, null);
            executor.ClearPools();
            demoDate.Set(null);
            var ended = clock.UtcNow;
            await FinishAsync(subject, startedUtc, ended, done, steps.Count, correlationId);
            lock (_sync) _status = _status with { State = "DONE", CompletedAtUtc = ended, CurrentStep = null };
            log.LogWarning("Demonstration reset finished in {Seconds:n1}s", (ended - startedUtc).TotalSeconds);
        }
        catch (Exception e)
        {
            var failure = $"The reset failed at {current}. Run db/reset-db.ps1 to recover.";
            log.LogError(e, "Demonstration reset failed at {File}", current);
            executor.ClearPools();
            lock (_sync) _status = _status with { State = "FAILED", CompletedAtUtc = clock.UtcNow, FailureText = failure, CurrentStep = current };
        }
        finally
        {
            gate.End();
            Free(clock.UtcNow);
        }
    }

    /// <summary>The new database's first records: the reset row, an audit event (the old trail went with the old data) and a fresh Mycroft baseline. A failure here is logged, not a failed reset.</summary>
    private async Task FinishAsync(string subject, DateTime startedUtc, DateTime endedUtc, int done, int total, Guid correlationId)
    {
        try
        {
            await using var scope = scopes.CreateAsyncScope();
            var sp = scope.ServiceProvider;
            await sp.GetRequiredService<IDemoResetStore>().RecordAsync("DONE", null, done, total, null, startedUtc, endedUtc, CancellationToken.None);
            await sp.GetRequiredService<IAuditLog>().WriteAsync(subject, "DEMO_RESET", "DEMONSTRATION", null, AuditOutcome.Success, new { steps = done, seconds = (int)(endedUtc - startedUtc).TotalSeconds, correlationId }, CancellationToken.None);
            await sp.GetRequiredService<IMycroftRuleStore>().SetRebaselineAtAsync(endedUtc, CancellationToken.None);
        }
        catch (Exception e) { log.LogError(e, "The demonstration reset finished, but its closing records could not be written"); }
    }
}
