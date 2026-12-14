using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Findings;
using CampusInsights.Api.Mycroft.Hosting;
using Microsoft.Extensions.Options;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>
/// The planner stage (plan 5.1): turns accepted events into queued evaluations (only the rules that depend on what changed, coalesced), and queues the scheduled scans that age-based rules need
/// and a rule's first scan (its baseline). It never evaluates anything.
/// </summary>
public sealed class PlannerWorker(IServiceScopeFactory scopes, IOptions<MycroftOptions> options, ILogger<PlannerWorker> log) : StageWorker("Planner", scopes, options, log)
{
    public const int BatchSize = 200;
    private readonly string _holder = $"planner:{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";
    protected override TimeSpan PollInterval => TimeSpan.FromMilliseconds(Math.Max(250, Options.Value.Rules.PlannerPollMs));

    protected override async Task TickAsync(IServiceProvider services, CancellationToken ct)
    {
        var store = services.GetRequiredService<IMycroftRuleStore>();
        var evaluators = services.GetRequiredService<EvaluatorRegistry>();
        var now = services.GetRequiredService<IClock>().UtcNow;
        var settings = RuleSettings.From(await store.SettingsAsync(ct));
        var plannable = (await store.ActiveVersionsAsync(ct))
            .Select(v => (Version: v, Evaluator: evaluators.Find(v.EvaluatorCode)))
            .Where(x => x.Evaluator is not null)
            .Select(x => new PlannableRule(x.Version.VersionKey, x.Evaluator!.EntityType, x.Evaluator.ScansOnSchedule)).ToList();

        var events = await store.ClaimPendingEventsAsync(_holder, now, BatchSize, ct);
        if (events.Count > 0)
        {
            var plan = PlannerRules.Plan(events, await store.DependenciesAsync(ct), plannable, now, settings.Coalesce);
            try
            {
                var queued = await store.EnqueueAsync(plan.Evaluations, now, ct);
                await store.CompleteEventsAsync(plan.Planned, "PLANNED", now, ct);
                await store.CompleteEventsAsync(plan.Skipped, "SKIPPED", now, ct);
                if (queued > 0) Log.LogInformation("Planner: {Events} events queued {Queued} evaluations", events.Count, queued);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                await store.ReleaseEventsAsync(events.Select(x => x.EventProcessingKey).ToList(), e.Message, CancellationToken.None);
                throw;
            }
        }

        var due = PlannerRules.DueScans(plannable, await store.LastScanTimesAsync(ct), now, settings.ScanInterval);
        if (due.Count > 0) await store.EnqueueAsync(due, now, ct);
    }
}

/// <summary>
/// The evaluator stage (plan 5.1): claims queued evaluations that are due and runs each through the finding engine. One that fails is retried a few times, then set aside as poison, and never
/// blocks the others; the stage's heartbeat shows the last failure.
/// </summary>
public sealed class EvaluatorWorker(IServiceScopeFactory scopes, IOptions<MycroftOptions> options, ILogger<EvaluatorWorker> log) : StageWorker("Evaluator", scopes, options, log)
{
    public const int BatchSize = 20;
    public const int MaxAttempts = 3;
    private readonly string _holder = $"evaluator:{Environment.MachineName}:{Environment.ProcessId}:{Guid.NewGuid():N}";
    protected override TimeSpan PollInterval => TimeSpan.FromMilliseconds(Math.Max(250, Options.Value.Rules.EvaluatorPollMs));

    protected override async Task TickAsync(IServiceProvider services, CancellationToken ct)
    {
        var store = services.GetRequiredService<IMycroftRuleStore>();
        var clock = services.GetRequiredService<IClock>();
        var items = await store.ClaimDueAsync(_holder, clock.UtcNow, BatchSize, ct);
        if (items.Count == 0) return;
        var settings = RuleSettings.From(await store.SettingsAsync(ct));
        var versions = (await store.ActiveVersionsAsync(ct)).ToDictionary(v => v.VersionKey);
        var engine = services.GetRequiredService<FindingEngine>();
        string? firstError = null;
        foreach (var item in items)
        {
            if (!versions.TryGetValue(item.VersionKey, out var version)) { await store.CompleteQueueAsync(item.QueueKey, clock.UtcNow, ct); continue; } // no longer active
            try
            {
                var r = await engine.RunAsync(item, version, settings, ct);
                await store.CompleteQueueAsync(item.QueueKey, clock.UtcNow, ct);
                if (r.Opened + r.Changed > 0 || r.WasBaseline) Log.LogInformation("Evaluator: {Rule} {Outcome} (baseline {Baseline}): {Opened} opened, {Changed} changed, {Recovered} recovered, {Notified} told", version.RuleCode, r.Outcome, r.WasBaseline, r.Opened, r.Changed, r.Recovered, r.Notified);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Log.LogError(e, "Evaluation of {Rule} failed (attempt {Attempt})", version.RuleCode, item.AttemptCount);
                await store.FailQueueAsync(item.QueueKey, e.Message, MaxAttempts, clock.UtcNow, CancellationToken.None);
                firstError ??= $"{version.RuleCode}: {e.GetType().Name}: {e.Message}";
            }
        }
        if (firstError is not null) throw new InvalidOperationException(firstError);
    }
}
