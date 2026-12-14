namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>An accepted event waiting to be planned. The keys are internal.</summary>
public sealed record PendingEvent(long EventProcessingKey, long EventInboxKey, string SourceCode, string CategoryCode, string? OperationCode, string? ChangedColumns, string? EntityType,
    string? EntityCode, Guid? EntityPublicId, long? PropertyKey);

/// <summary>A rule version that depends on a source (and optionally one column of it), as registered in <c>mycroft.MonitorRuleDependency</c>.</summary>
public sealed record RuleDependency(long VersionKey, string SourceCode, string? ColumnName);

/// <summary>An active rule version with what the planner needs to know about its evaluator.</summary>
public sealed record PlannableRule(long VersionKey, string EntityType, bool ScansOnSchedule);

/// <summary>One evaluation the planner wants queued. A null <see cref="EntityKey"/> is a full scan.</summary>
public sealed record PlannedEvaluation(long VersionKey, string EntityType, string? EntityKey, long? PropertyKey, string GrainCode, string DedupeSignature, DateTime NotBeforeUtc);

public sealed record PlanResult(IReadOnlyList<PlannedEvaluation> Evaluations, IReadOnlyList<long> Planned, IReadOnlyList<long> Skipped);

/// <summary>
/// The dependency planner (plan 5.1, 6.1), pure. A row change queues only the rules that depend on that source and, for an update, on a column that changed, so an application-stage
/// change never wakes a finance rule. An event that names the entity the rule watches scopes the evaluation to that one entity; any other (a stage event carries no code) asks for a full
/// scan. Evaluations for the same rule and entity coalesce: the signature is rule version, entity type and entity key, so a burst of changes makes one queued evaluation.
/// </summary>
public static class PlannerRules
{
    public const string GrainEntity = "ENTITY";
    public const string GrainRule = "RULE";
    public const string SourceRowChanged = "SourceRowChanged";

    public static string Signature(long versionKey, string entityType, string? entityKey) => $"{versionKey}|{entityType}|{entityKey ?? "*"}";

    public static PlanResult Plan(IReadOnlyList<PendingEvent> events, IReadOnlyList<RuleDependency> dependencies, IReadOnlyList<PlannableRule> rules, DateTime nowUtc, TimeSpan coalesce)
    {
        var evaluations = new Dictionary<string, PlannedEvaluation>(StringComparer.Ordinal);
        var planned = new List<long>();
        var skipped = new List<long>();
        var notBefore = nowUtc + coalesce;

        foreach (var e in events)
        {
            if (e.CategoryCode != SourceRowChanged) { skipped.Add(e.EventProcessingKey); continue; }
            var changed = (e.ChangedColumns ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var versions = dependencies
                .Where(d => d.SourceCode == e.SourceCode && (d.ColumnName is null || e.OperationCode != "UPDATE" || changed.Contains(d.ColumnName, StringComparer.Ordinal)))
                .Select(d => d.VersionKey).Distinct().ToList();
            var any = false;
            foreach (var key in versions)
            {
                var rule = rules.FirstOrDefault(r => r.VersionKey == key);
                if (rule is null) continue; // a version that is not active is not evaluated
                any = true;
                var entityKey = e.EntityType == rule.EntityType ? (e.EntityCode ?? e.EntityPublicId?.ToString("D")) : null;
                var sig = Signature(key, rule.EntityType, entityKey);
                if (evaluations.ContainsKey(sig)) continue;
                evaluations[sig] = new PlannedEvaluation(key, rule.EntityType, entityKey, entityKey is null ? null : e.PropertyKey, entityKey is null ? GrainRule : GrainEntity, sig, notBefore);
            }
            (any ? planned : skipped).Add(e.EventProcessingKey);
        }

        // A full scan already queued for a rule makes its entity evaluations redundant.
        var scans = evaluations.Values.Where(v => v.EntityKey is null).Select(v => v.VersionKey).ToHashSet();
        var result = evaluations.Values.Where(v => v.EntityKey is null || !scans.Contains(v.VersionKey)).ToList();
        return new(result, planned, skipped);
    }

    /// <summary>
    /// The scheduled scans due (plan 6.2: ageing changes with time alone): a rule that scans on a schedule and has had no full scan queued for the interval, or never. A rule's first scan is
    /// also its baseline (plan 6.6), so it is queued at once.
    /// </summary>
    public static IReadOnlyList<PlannedEvaluation> DueScans(IReadOnlyList<PlannableRule> rules, IReadOnlyDictionary<long, DateTime> lastScan, DateTime nowUtc, TimeSpan interval)
    {
        var due = new List<PlannedEvaluation>();
        foreach (var r in rules)
        {
            var never = !lastScan.TryGetValue(r.VersionKey, out var last);
            if (!r.ScansOnSchedule && !never) continue;
            if (!never && nowUtc - last < interval) continue;
            due.Add(new PlannedEvaluation(r.VersionKey, r.EntityType, null, null, GrainRule, Signature(r.VersionKey, r.EntityType, null), nowUtc));
        }
        return due;
    }
}
