namespace CampusInsights.Api.Domain;

/// <summary>
/// How sure a statement in a recommendation is (Phase 27 C5). KNOWN: a figure the API calculated. INDICATED: a measured relationship that is consistent with an explanation but is not proof of
/// cause. POSSIBLE: a hypothesis to investigate, taken from a playbook. UNKNOWN: the data does not answer it. The label is set by code, never by the model.
/// </summary>
public static class EvidenceLabels
{
    public const string Known = "KNOWN";
    public const string Indicated = "INDICATED";
    public const string Possible = "POSSIBLE";
    public const string Unknown = "UNKNOWN";
    public static readonly IReadOnlyList<string> All = [Known, Indicated, Possible, Unknown];
}

/// <summary>The condition a playbook answers. A measure maps to one condition kind; only the pace gap has an evidence builder so far.</summary>
public static class ConditionKinds
{
    public const string PaceGap = "PACE_GAP";
    /// <summary>Phase 27 C8a: a stage of the leasing funnel converts below the scope's own rate. One kind per stage, so each has its own playbooks.</summary>
    public const string StageLeadToApplication = "STAGE_L2A";
    public const string StageApplicationToLease = "STAGE_A2L";
    /// <summary>Phase 27 C8b: a property has more late or at-risk turns than the scope's own share. Read from the turn board; no outcome check yet.</summary>
    public const string TurnReadiness = "TURN_READINESS";
    /// <summary>Phase 27 C8c: a property has a larger share of open work orders aged over 30 days than the scope's own. Read from the work-order backlog; no outcome check yet.</summary>
    public const string BacklogAge = "BACKLOG_AGE";
    /// <summary>Phase 27 C8d: a month's NOI is behind its approved budget. Read from the finance service; no outcome check yet.</summary>
    public const string NoiBehind = "NOI_BEHIND";
    /// <summary>Phase 27 C8e: a marketing channel costs more per lead than the scope and converts fewer prospects to leases. Read from the marketing service; no outcome check yet.</summary>
    public const string MarketingChannel = "MARKETING_CHANNEL";
    /// <summary>Phase 27 C8f: a vendor costs more per completed work order than the vendors as a whole and finishes fewer on time. Read from the procurement service; no outcome check yet.</summary>
    public const string VendorValue = "VENDOR_VALUE";

    /// <summary>CRW6c: a property sends more reviewed Campus Crew jobs back for rework than the scope's own share. Read from the crew review records; no outcome check.</summary>
    public const string CrewRework = "CREW_REWORK";

    public static string? ForMetric(string? metricCode) => metricCode switch
    {
        "LEA-010" or "LEA-011" or "LEA-012" => PaceGap,
        "LEA-004" => StageLeadToApplication,
        "LEA-005" => StageApplicationToLease,
        "OCC-010" => TurnReadiness,
        "MNT-002" => BacklogAge,
        "FIN-007" => NoiBehind,
        "MKT-002" => MarketingChannel,
        "EXP-010" => VendorValue,
        "CRW-004" => CrewRework,
        _ => null,
    };

    /// <summary>The permission a kind needs: leasing measures need LEASING.READ, the turn board and the work-order backlog OPERATIONS.READ, NOI against budget FINANCE.READ. Checked in the service, so one route serves every kind.</summary>
    public static string PermissionFor(string kind) => kind switch
    {
        TurnReadiness or BacklogAge or CrewRework => CampusInsights.Api.Auth.PermissionCodes.OperationsRead,
        NoiBehind or VendorValue => CampusInsights.Api.Auth.PermissionCodes.FinanceRead,
        _ => CampusInsights.Api.Auth.PermissionCodes.LeasingRead,
    };

    /// <summary>True when a measure of this kind can be re-measured after an action (C6). Only the pace gap has a measure; a stage conversion, the turn board and the work-order backlog have none yet, so no watch is offered or accepted.</summary>
    public static bool CanWatch([System.Diagnostics.CodeAnalysis.NotNullWhen(true)] string? kind) => kind == PaceGap;
}

/// <summary>When a playbook applies. ALWAYS, or only when the condition's own facts raise the trigger (for example a property whose target changed).</summary>
public static class PlaybookTriggers
{
    public const string Always = "ALWAYS";
    public const string NotLikeForLike = "NOT_LIKE_FOR_LIKE";
    public const string HasExcluded = "HAS_EXCLUDED";
    public static readonly IReadOnlyList<string> All = [Always, NotLikeForLike, HasExcluded];
}

/// <summary>One playbook row (<c>app.Playbook</c>): data, not code. A role is named, never a person.</summary>
public sealed record PlaybookDef(string PlaybookCode, string ConditionKind, string TriggerCode, string Title, string StepText, string OwnerRoleCode, string ExpectedMetricCode, int ReviewDays,
    string? HypothesisText, int SortOrder);

/// <summary>A statement with its label. <c>Route</c> is an in-app route built from public ids, or null.</summary>
public sealed record EvidenceLine(string Label, string Text, string? MetricCode = null, string? Route = null);

/// <summary>What the evidence builder found: the observation, how big it is, the evidence lines and the triggers the facts raised.</summary>
public sealed record ConditionFacts(string ConditionKind, string Observation, string SignificanceType, decimal? SignificanceValue, string SignificanceUnit, DateOnly AsOf,
    IReadOnlyList<EvidenceLine> Evidence, IReadOnlySet<string> Triggers, IReadOnlyList<string> Limitations);

/// <summary><c>PlaybookText</c> is the playbook's own words, set only when Winston reworded the step.</summary>
public sealed record RecommendedStep(string PlaybookCode, string Title, string StepText, string OwnerRoleCode, DateOnly DueDate, string DueReason, string ExpectedMetricCode, bool ApprovalRequired, string? PlaybookText = null);

public sealed record Hypothesis(string Label, string Text);

/// <summary>
/// The recommendation contract (design 6.3). <c>ExpectedOutcome</c> is always null: no supported model or approved rule estimates an improvement, so none is written. The recommendation is not stored;
/// a person drafts an action from a step and saves it (the action carries the evidence in its details).
/// </summary>
public sealed record Recommendation(string ConditionKind, string Observation, string SignificanceType, decimal? SignificanceValue, string SignificanceUnit, DateOnly AsOf,
    IReadOnlyList<EvidenceLine> Evidence, IReadOnlyList<Hypothesis> Hypotheses, IReadOnlyList<RecommendedStep> Steps, string? ExpectedOutcome, IReadOnlyList<string> Limitations, string Status, string Wording = RecommendationWording.Playbook);

/// <summary>
/// Chooses and words recommendations from playbooks. Pure: no clock, no data access. The code selects (condition kind, trigger, order, at most <see cref="MaxSteps"/>); Winston may reorder or reword the chosen steps (<see cref="RecommendationWording"/>) but cannot add one, and every label comes from here.
/// </summary>
public static class RecommendationRules
{
    public const int MaxSteps = 3;
    public const int MaxDetailsChars = 2000;
    public const string Ready = "READY_FOR_REVIEW";
    public const string NeedsData = "NEEDS_DATA";

    /// <summary>The unconfirmed-cause line that is always present: the data shows where a gap is, not why.</summary>
    public const string CauseUnknown = "Why the measure is where it is is not established by this data.";

    /// <summary>Phrases the design (6.4) rejects as too vague to be a step. A playbook containing one fails its test.</summary>
    public static readonly IReadOnlyList<string> VaguePhrases =
    [
        "look into this", "improve leasing", "review the property", "consider contacting the vendor", "start with the biggest mover",
    ];

    public const int MinStepChars = 60;

    /// <summary>What is wrong with a playbook's words, or an empty list. Used by the playbook test over the seed and the store's own rows.</summary>
    public static IReadOnlyList<string> Problems(PlaybookDef p)
    {
        var found = new List<string>();
        var all = $"{p.Title} {p.StepText} {p.HypothesisText}".ToLowerInvariant();
        foreach (var v in VaguePhrases) if (all.Contains(v, StringComparison.Ordinal)) found.Add($"{p.PlaybookCode}: says \"{v}\".");
        if (p.StepText.Trim().Length < MinStepChars) found.Add($"{p.PlaybookCode}: the step is shorter than {MinStepChars} characters, so it cannot name what to inspect.");
        if (!PlaybookTriggers.All.Contains(p.TriggerCode)) found.Add($"{p.PlaybookCode}: unknown trigger {p.TriggerCode}.");
        if (p.ReviewDays is < 1 or > 90) found.Add($"{p.PlaybookCode}: review days must be 1 to 90.");
        return found;
    }

    /// <summary>The playbooks that answer these facts: same condition kind, trigger ALWAYS or raised by the facts, in the playbook order, at most <see cref="MaxSteps"/>.</summary>
    public static IReadOnlyList<PlaybookDef> Select(IEnumerable<PlaybookDef> playbooks, ConditionFacts facts) =>
        playbooks.Where(p => p.ConditionKind == facts.ConditionKind && (p.TriggerCode == PlaybookTriggers.Always || facts.Triggers.Contains(p.TriggerCode)))
            .OrderBy(p => p.SortOrder).ThenBy(p => p.PlaybookCode, StringComparer.Ordinal).Take(MaxSteps).ToList();

    public static Recommendation Build(ConditionFacts facts, IEnumerable<PlaybookDef> playbooks)
    {
        var chosen = Select(playbooks, facts);
        var steps = chosen.Select(p =>
        {
            var due = facts.AsOf.AddDays(p.ReviewDays);
            return new RecommendedStep(p.PlaybookCode, p.Title, p.StepText, p.OwnerRoleCode, due, $"Re-measure {p.ExpectedMetricCode} on {due:yyyy-MM-dd}, {p.ReviewDays} days after the as-of date.", p.ExpectedMetricCode, true);
        }).ToList();
        var hypotheses = chosen.Where(p => !string.IsNullOrWhiteSpace(p.HypothesisText)).Select(p => new Hypothesis(EvidenceLabels.Possible, p.HypothesisText!.Trim())).ToList();
        hypotheses.Add(new Hypothesis(EvidenceLabels.Unknown, CauseUnknown));
        var limitations = new List<string>(facts.Limitations) { "These steps are investigations to confirm or rule out. They do not say what caused the figure and no improvement is promised." };
        return new Recommendation(facts.ConditionKind, facts.Observation, facts.SignificanceType, facts.SignificanceValue, facts.SignificanceUnit, facts.AsOf, facts.Evidence, hypotheses, steps, null, limitations,
            steps.Count > 0 ? Ready : NeedsData);
    }

    /// <summary>
    /// The details text of a drafted action: what was seen (the observation and the KNOWN and INDICATED lines), the step and what will be re-measured. The person edits it before saving.
    /// </summary>
    public static string ActionDetails(Recommendation r, RecommendedStep step)
    {
        var lines = new List<string> { $"Seen: {r.Observation}" };
        lines.AddRange(r.Evidence.Where(e => e.Label is EvidenceLabels.Known or EvidenceLabels.Indicated).Take(5).Select(e => $"- {e.Text}"));
        lines.Add($"To do: {step.StepText}");
        lines.Add($"Re-measure {step.ExpectedMetricCode} on {step.DueDate:yyyy-MM-dd}.");
        var text = string.Join('\n', lines);
        return text.Length > MaxDetailsChars ? text[..MaxDetailsChars] : text;
    }
}
