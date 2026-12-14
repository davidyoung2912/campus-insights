using System.Globalization;
using CampusInsights.Api.Auth;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Mycroft.Findings;

/// <summary>A queued evaluation as the evaluator stage claims it. The keys are internal.</summary>
public sealed record QueueItem(long QueueKey, long VersionKey, string EntityType, string? EntityKey, long? PropertyKey, int AttemptCount);

/// <summary>The runtime settings the rule stages read (<c>mycroft.Setting</c>), each with the demonstration's untuned default.</summary>
public sealed record RuleSettings(TimeSpan Coalesce, TimeSpan ScanInterval, TimeSpan RecurrenceWindow)
{
    public static readonly RuleSettings Defaults = new(TimeSpan.FromMilliseconds(2000), TimeSpan.FromMinutes(0.5), TimeSpan.FromHours(72));

    public static RuleSettings From(IReadOnlyDictionary<string, string> values)
    {
        double Num(string code, double fallback) => values.TryGetValue(code, out var v) && double.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && d >= 0 ? d : fallback;
        return new(TimeSpan.FromMilliseconds(Num("Planner.CoalesceMs", Defaults.Coalesce.TotalMilliseconds)), TimeSpan.FromMinutes(Math.Max(0.1, Num("Scheduler.AgingScanMinutes", Defaults.ScanInterval.TotalMinutes))),
            TimeSpan.FromHours(Num("Finding.RecurrenceWindowHours", Defaults.RecurrenceWindow.TotalHours)));
    }
}

/// <summary>
/// Everything one finding write needs (a change to an existing finding with an empty title and summary keeps the ones it has), built by the engine and applied by the store in one transaction: the finding (new or changed), one evidence set, one history row, the audience and
/// the bell items. The audience is already resolved; the store adds only people not yet in it and tells only them.
/// </summary>
public sealed record FindingChange(FindingStep Step, long? FindingKey, long? ParentFindingKey, long VersionKey, string Signature, string? FromStateCode, string StateCode, string SeverityCode,
    long? PropertyKey, string EntityType, string? EntityCode, Guid? EntityPublicId, string Title, string Summary, string? QualifiedReason, int ClearObservations, int OccurrenceCount, string ReasonCode,
    bool Worsened, IReadOnlyList<EvidenceItem> Evidence, string? DataStatus, long EvaluationRunKey, DateTime NowUtc, IReadOnlyList<AudienceMember> Audience, bool Notify);

public sealed record FindingApplied(Guid FindingId, long FindingKey, int Notified);

/// <summary>What the engine reads and writes about findings. One Dapper implementation, one in-memory fake for the tests.</summary>
public interface IMycroftFindingStore
{
    Task<IReadOnlyList<LiveFinding>> LiveInScopeAsync(string signaturePrefix, CancellationToken ct);
    /// <summary>The newest recovered finding with this signature that recovered at or after <paramref name="sinceUtc"/>, if any (the one a recurrence links to).</summary>
    Task<(long Key, int OccurrenceCount)?> RecentRecoveryAsync(string signature, DateTime sinceUtc, CancellationToken ct);
    Task<IReadOnlyList<DatasetState>> DatasetStatesAsync(string metricCode, CancellationToken ct);
    Task<IReadOnlyList<string>> MetricDatasetsAsync(string metricCode, CancellationToken ct);
    Task<bool> IsBaselinedAsync(long versionKey, CancellationToken ct);
    Task<long> BeginRunAsync(long versionKey, long? queueKey, DateTime startedUtc, bool isBaselineRun, CancellationToken ct);
    Task CompleteRunAsync(long runKey, string outcome, string? dataStatus, long? findingKey, DateTime completedUtc, int durationMs, string? error, CancellationToken ct);
    /// <summary>People who hold one of the roles today, are in scope for the property and hold every permission, one row per person and role. A null property (a platform finding) skips the scope check and nothing else.</summary>
    Task<IReadOnlyList<AudienceCandidate>> AudienceCandidatesAsync(long? propertyKey, IReadOnlyList<string> roles, IReadOnlyList<string> permissions, DateTime nowUtc, CancellationToken ct);
    Task<FindingApplied> ApplyAsync(FindingChange change, CancellationToken ct);
}

public sealed record EngineResult(string Outcome, int Opened, int Changed, int Recovered, int Notified, bool WasBaseline);

/// <summary>
/// Runs one queued evaluation (plan 5.1 Evaluator): reads the rule's evaluator, applies the data-trust gate, decides each finding with the pure lifecycle, resolves the audience through scope
/// and permission, and writes each change in one transaction with the run that caused it. A full scan also reads the absence of a breach as a clear reading for every live finding of the rule,
/// and a single-entity evaluation does so for that entity's findings only.
/// </summary>
public sealed class FindingEngine(IMycroftFindingStore store, EvaluatorRegistry evaluators, IClock clock)
{
    public async Task<EngineResult> RunAsync(QueueItem item, RuleVersionInfo rule, RuleSettings settings, CancellationToken ct)
    {
        var evaluator = evaluators.Find(rule.EvaluatorCode) ?? throw new InvalidOperationException($"No evaluator is registered for {rule.EvaluatorCode}.");
        var started = clock.UtcNow;
        var baseline = !await store.IsBaselinedAsync(rule.VersionKey, ct);
        var entityKey = baseline ? null : item.EntityKey; // the first evaluation of a rule is always a full scan: the baseline (plan 6.6)
        var runKey = await store.BeginRunAsync(rule.VersionKey, item.QueueKey, started, baseline, ct);
        var outcomes = new List<string>();
        long? touched = null;
        var touchedCount = 0;
        string? dataStatus = null;
        try
        {
            var observations = await evaluator.EvaluateAsync(new EvaluationRequest(rule, entityKey, started, clock.Today), ct);
            var datasets = await store.MetricDatasetsAsync(evaluator.MetricCode, ct);
            IReadOnlyList<DatasetState> states = datasets.Count == 0 ? [] : await store.DatasetStatesAsync(evaluator.MetricCode, ct);
            var trust = TrustGate.Evaluate(datasets, states);
            dataStatus = trust.WorstStatus;

            var parameters = new FindingParameters(RecoveryObservationsOf(rule), settings.RecurrenceWindow, rule.TrustPolicyCode);
            var live = (await store.LiveInScopeAsync(RuleSignature.Prefix(rule.RuleCode, evaluator.EntityType, entityKey), ct)).ToDictionary(l => l.Signature, StringComparer.Ordinal);
            var policy = AudienceRules.Parse(rule.AudiencePolicyJson);
            int opened = 0, changed = 0, recovered = 0, notified = 0;

            foreach (var obs in observations.GroupBy(o => o.Signature).Select(g => g.OrderByDescending(o => SeverityLadder.Rank(o.Severity)).First()))
            {
                live.TryGetValue(obs.Signature, out var existing);
                (long Key, int OccurrenceCount)? recent = null;
                if (existing is null && !baseline) recent = await store.RecentRecoveryAsync(obs.Signature, started - parameters.RecurrenceWindow, ct);
                var decision = FindingRules.Decide(existing, recent is not null, obs.Severity, trust, baseline, parameters);
                outcomes.Add(decision.Outcome);
                if (decision.Step is FindingStep.None) continue;

                IReadOnlyList<AudienceMember> audience = decision.Notify ? await ResolveAudienceAsync(policy, decision.SeverityCode, obs.PropertyKey, evaluator, started, ct) : [];
                var change = new FindingChange(decision.Step, existing?.FindingKey, recent?.Key, rule.VersionKey, obs.Signature, existing?.StateCode, decision.StateCode, decision.SeverityCode, obs.PropertyKey,
                    obs.EntityType, obs.EntityCode, obs.EntityPublicId, obs.Title, obs.Summary, decision.QualifiedReason, decision.ClearObservations,
                    existing?.OccurrenceCount ?? (recent is null ? 1 : recent.Value.OccurrenceCount + 1), decision.ReasonCode, decision.Outcome == "WORSENED",
                    decision.Step is FindingStep.Touch ? [] : obs.Evidence, trust.WorstStatus, runKey, started, audience, decision.Notify);
                var applied = await store.ApplyAsync(change, ct);
                touched = applied.FindingKey; touchedCount++;
                notified += applied.Notified;
                if (decision.Step is FindingStep.Open or FindingStep.Reopen) opened++; else changed++;
                live.Remove(obs.Signature);
            }

            // What is still live in scope and was not observed is a clear reading.
            var observed = observations.Select(o => o.Signature).ToHashSet(StringComparer.Ordinal);
            foreach (var gone in live.Values.Where(l => !observed.Contains(l.Signature)))
            {
                var decision = FindingRules.Decide(gone, false, null, trust, baseline, parameters);
                outcomes.Add(decision.Outcome);
                if (decision.Step is FindingStep.None) continue;
                var change = new FindingChange(decision.Step, gone.FindingKey, null, rule.VersionKey, gone.Signature, gone.StateCode, decision.StateCode, decision.SeverityCode, null,
                    evaluator.EntityType, null, null, "", "", null, decision.ClearObservations, gone.OccurrenceCount, decision.ReasonCode, false, [], trust.WorstStatus, runKey, started, [], false);
                var applied = await store.ApplyAsync(change, ct);
                touched = applied.FindingKey; touchedCount++; changed++;
                if (decision.StateCode == FindingStates.Recovered) recovered++;
            }

            var outcome = baseline ? "BASELINED" : FindingRules.DominantOutcome(outcomes);
            await store.CompleteRunAsync(runKey, outcome, dataStatus, touchedCount == 1 ? touched : null, clock.UtcNow, (int)(clock.UtcNow - started).TotalMilliseconds, null, ct);
            return new EngineResult(outcome, opened, changed, recovered, notified, baseline);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            await store.CompleteRunAsync(runKey, "ERROR", dataStatus, null, clock.UtcNow, (int)(clock.UtcNow - started).TotalMilliseconds, Trim(e.Message), CancellationToken.None);
            throw;
        }
    }

    private async Task<IReadOnlyList<AudienceMember>> ResolveAudienceAsync(IReadOnlyList<AudienceEntry> policy, string severity, long? propertyKey, IRuleEvaluator evaluator, DateTime now, CancellationToken ct)
    {
        // A property rule's finding with no property reaches nobody (scope cannot be checked); a platform rule's finding has none by design and reaches the role holders with the permission.
        if (propertyKey is null && evaluator.PropertyScoped) return [];
        var roles = AudienceRules.RolesFor(policy, severity);
        if (roles.Count == 0) return [];
        var candidates = await store.AudienceCandidatesAsync(propertyKey, roles, [evaluator.RequiredPermission, PermissionCodes.MycroftRead], now, ct);
        return AudienceRules.Resolve(policy, severity, candidates);
    }

    private static int RecoveryObservationsOf(RuleVersionInfo rule) =>
        ParameterJson.Int(ParameterJson.Root(rule.ParametersJson), "recoveryObservations", 1);

    private static string Trim(string s) => s.Length <= 300 ? s : s[..300];
}
