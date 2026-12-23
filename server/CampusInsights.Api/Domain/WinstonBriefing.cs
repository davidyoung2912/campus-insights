using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Domain;

/// <summary>
/// The briefing on Home (Winston everywhere, X4). Rules, not a model: each item is one sentence from data the person can already see, with the rule that raised it, so nothing here
/// claims a cause. Starting values are named constants and UNTUNED.
/// </summary>
public static class WinstonBriefingParameters
{
    /// <summary>The most the server returns. The client hides what the person snoozed or muted and Home shows only the first few, so this is above what is seen at once.</summary>
    public const int MaxItems = 12;
    /// <summary>Actions due within this many days (after today) are "due soon".</summary>
    public const int DueSoonDays = 3;
    /// <summary>How many open exceptions of each of the two top severities get their own item.</summary>
    public const int ExceptionItemsPerSeverity = 2;
    public const int MaxTitleChars = 80;
    /// <summary>Approvals, stale data and grants are summarised in one item each, however many records are behind them.</summary>
    public const int SummaryItemsPerSource = 1;
    /// <summary>Leasing pace this many points or more behind the same point last year is worth saying; at the second figure it is HIGH.</summary>
    public const decimal PaceBehindPoints = 1.0m;
    public const decimal PaceBehindHighPoints = 5.0m;
    /// <summary>NOI under budget by this share of budget or more is worth saying; at the second figure it is HIGH.</summary>
    public const decimal NoiShortfallRatio = 0.01m;
    public const decimal NoiShortfallHighRatio = 0.05m;
    /// <summary>Mycroft findings that get their own item: the most serious open ones addressed to the person, at HIGH or above and not yet picked up.</summary>
    public const int FindingItems = 2;
    /// <summary>A field check this recent with something flagged is worth saying.</summary>
    public const int FieldCheckDays = 7;
    public static readonly IReadOnlyList<string> FindingSeverities = ["CRITICAL", "HIGH"];
    public static readonly IReadOnlyList<string> FindingStates = ["ACTIVE", "REOPENED", "ESCALATED"];
}

/// <summary>
/// Counts and figures the person is allowed to know about, read by the service under their own permissions. A null value means the person does not hold the permission, so the source is skipped (and
/// never reads as zero). Nothing here names a record: the item opens the screen that lists them.
/// </summary>
public sealed record BriefingSignals(int? ReportsAwaitingApproval = null, int? DelegationsAwaitingDecision = null, int? DatasetsNeedingAttention = null, string? WorstDatasetStatus = null, int? GrantsExpiringSoon = null, int? GrantsReviewOverdue = null,
    decimal? PaceDeltaPoints = null, int? PaceMatchedProperties = null, decimal? NoiVariance = null, decimal? NoiBudget = null, string? Currency = null, string? NoiThroughMonth = null,
    BehindSignal? Behind = null, int? PartnerOverdue = null, int? PartnerDueSoon = null, int? LegalOverdue = null, int? LegalDueSoon = null, int? MilestonesOverdue = null, int? GatesAwaitingDecision = null,
    int? WorkOrdersOverdue = null, int? VehiclesWithoutSnapshot = null, IReadOnlyList<BriefingFinding>? Findings = null,
    int? BoardAtRisk = null, int? FieldChecksFlagged = null);

/// <summary>A live Mycroft finding addressed to the person (M5): its public id, severity code and its own title. Nothing else about it reaches the briefing.</summary>
public sealed record BriefingFinding(Guid Id, string Severity, string Title, string? PropertyName);

/// <summary>The scorecard measures that stand BEHIND their yardstick: how many, and the first of them as the scorecard lists it, in the yardstick's own words.</summary>
public sealed record BehindSignal(int Count, string MetricCode, string Title, string Words);

public static class BriefingKinds
{
    public const string CreateAction = "CREATE_ACTION";
}

/// <summary>An item of the briefing. <c>Code</c> is stable while the situation is the same (so a dismissal holds) and changes when it changes (so it comes back). Ids are public GUIDs.</summary>
public sealed record BriefingItem(string Code, string Severity, string Text, string Rule, string? Route, string? Proposal = null, Guid? ExceptionId = null, Guid? PropertyId = null, string? Subject = null);

public static class WinstonBriefingRules
{
    private static string Short(string s)
    {
        var clean = new string(s.Where(c => !char.IsControl(c)).ToArray()).Trim();
        return clean.Length > WinstonBriefingParameters.MaxTitleChars ? clean[..WinstonBriefingParameters.MaxTitleChars] + "…" : clean;
    }

    /// <summary>
    /// Critical then high exceptions, overdue actions, then actions due soon, at most <see cref="WinstonBriefingParameters.MaxItems"/>. <paramref name="critical"/> and <paramref name="high"/> are the
    /// person's open exceptions of that severity, already scoped; <paramref name="myActions"/> are the actions assigned to them. A finished action never counts.
    /// </summary>
    public static IReadOnlyList<BriefingItem> Build(IReadOnlyList<ExceptionSummary> critical, IReadOnlyList<ExceptionSummary> high, IReadOnlyList<ActionItem> myActions, DateOnly today, bool canCreateAction, BriefingSignals? signals = null)
    {
        var items = new List<BriefingItem>();
        string? Proposal() => canCreateAction ? BriefingKinds.CreateAction : null;

        BriefingItem Exception(ExceptionSummary e, string label, string rule) =>
            new($"EXCEPTION:{e.ExceptionId}", label == "Critical" ? "CRITICAL" : "HIGH", $"{label}: {Short(e.Title)}{(e.PropertyName is null ? "" : $" at {Short(e.PropertyName)}")}.", rule,
                $"/work/exceptions/{e.ExceptionId}", Proposal(), e.ExceptionId, e.PropertyId, Short(e.Title));

        items.AddRange(critical.Take(WinstonBriefingParameters.ExceptionItemsPerSeverity).Select(e => Exception(e, "Critical", "An open exception rated CRITICAL in your scope.")));
        items.AddRange(high.Take(WinstonBriefingParameters.ExceptionItemsPerSeverity).Select(e => Exception(e, "High", "An open exception rated HIGH in your scope.")));

        var live = myActions.Where(a => a.StatusCode is not (Lifecycle.Completed or Lifecycle.Cancelled)).ToList();
        var overdue = live.Where(a => a.DueDate is { } d && d < today).OrderBy(a => a.DueDate).ToList();
        if (overdue.Count > 0)
        {
            var oldest = overdue[0];
            items.Add(new BriefingItem($"ACTIONS_OVERDUE:{overdue.Count}", "HIGH",
                overdue.Count == 1 ? $"One of your actions is overdue: \"{Short(oldest.Title)}\", due {oldest.DueDate:yyyy-MM-dd}." : $"{overdue.Count} of your actions are overdue; the oldest is \"{Short(oldest.Title)}\", due {oldest.DueDate:yyyy-MM-dd}.",
                "An action assigned to you with a due date before today that is not completed.", overdue.Count == 1 ? $"/work/actions/{oldest.ActionId}" : "/work?tab=actions&view=mine"));
        }
        var soon = live.Where(a => a.DueDate is { } d && d >= today && d <= today.AddDays(WinstonBriefingParameters.DueSoonDays)).OrderBy(a => a.DueDate).ToList();
        if (soon.Count > 0)
            items.Add(new BriefingItem($"ACTIONS_DUE_SOON:{soon.Count}", "MEDIUM",
                soon.Count == 1 ? $"One of your actions is due by {soon[0].DueDate:yyyy-MM-dd}: \"{Short(soon[0].Title)}\"." : $"{soon.Count} of your actions are due within {WinstonBriefingParameters.DueSoonDays} days; the first is \"{Short(soon[0].Title)}\".",
                $"An action assigned to you due within {WinstonBriefingParameters.DueSoonDays} days.", soon.Count == 1 ? $"/work/actions/{soon[0].ActionId}" : "/work?tab=actions&view=mine"));

        if (signals is not null) items.AddRange(FromSignals(signals));

        // Severity first (critical, high, then the rest); within a severity the order above is kept, so a stable sort.
        static int Rank(string severity) => severity switch { "CRITICAL" => 0, "HIGH" => 1, _ => 2 };
        return items.Select((item, index) => (item, index)).OrderBy(x => Rank(x.item.Severity)).ThenBy(x => x.index).Select(x => x.item).Take(WinstonBriefingParameters.MaxItems).ToList();
    }

    /// <summary>The scorecard's own answer, so an alert and the scorecard cannot disagree: the standing and the sentence come from the yardstick.</summary>
    public static BehindSignal? Behind(IReadOnlyList<KpiCard> cards)
    {
        var behind = cards.Where(c => c.Metric.Yardstick?.StatusCode == Metrics.YardstickStatuses.Behind).ToList();
        return behind.Count == 0 ? null : new BehindSignal(behind.Count, behind[0].Metric.Code, behind[0].Title, behind[0].Metric.Yardstick!.Text);
    }

    /// <summary>One sentence for a count: nothing when there is nothing (or the source was not read). The code carries the count, so a dismissal ends when it changes.</summary>
    private static void Count(List<BriefingItem> items, int? count, string kind, string severity, string one, string many, string rule, string route)
    {
        if (count is > 0 and var n) items.Add(new BriefingItem($"{kind}:{n}", severity, n == 1 ? one : $"{n} {many}", rule, route));
    }

    /// <summary>The persona signals: measures behind, obligations, project milestones and gates, work orders and ownership snapshots.</summary>
    private static IEnumerable<BriefingItem> FromPersona(BriefingSignals s)
    {
        var items = new List<BriefingItem>();
        if (s.Behind is { Count: > 0 } b)
            items.Add(new BriefingItem($"MEASURES_BEHIND:{b.Count}:{b.MetricCode}", "MEDIUM",
                b.Count == 1 ? $"{Short(b.Title)} is behind: {b.Words}." : $"{b.Count} measures on your scorecard are behind; the first is {Short(b.Title)}: {b.Words}.",
                "A measure on your role's scorecard that stands behind its yardstick today, across your whole scope.", $"/kpi/{b.MetricCode}", Subject: Short(b.Title)));
        Count(items, s.PartnerOverdue, "PARTNER_OVERDUE", "HIGH", "One partnership obligation is overdue.", "partnership obligations are overdue.", "An obligation in your agreements past its due date and not complete with its evidence.", "/partnerships");
        Count(items, s.LegalOverdue, "LEGAL_OVERDUE", "HIGH", "One legal obligation is overdue.", "legal obligations are overdue.", "An obligation in your register past its due date and not complete.", "/legal");
        Count(items, s.PartnerDueSoon, "PARTNER_DUE", "MEDIUM", "One partnership obligation is due soon.", "partnership obligations are due soon.", "An open obligation in your agreements inside the due-soon window.", "/partnerships");
        Count(items, s.LegalDueSoon, "LEGAL_DUE", "MEDIUM", "One legal obligation is due soon.", "legal obligations are due soon.", "An open obligation in your register inside the due-soon window.", "/legal");
        Count(items, s.MilestonesOverdue, "MILESTONES_OVERDUE", "HIGH", "One project milestone is overdue.", "project milestones are overdue.", "An open milestone on your projects past its forecast date.", "/development");
        Count(items, s.GatesAwaitingDecision, "GATES_WAITING", "MEDIUM", "One stage gate is waiting for your approval.", "stage gates are waiting for your approval.", "A pending gate on your projects that someone else requested.", "/development");
        Count(items, s.WorkOrdersOverdue, "WORK_ORDERS_OVERDUE", "MEDIUM", "One work order is past its target days.", "work orders are past their target days.", "An open work order older than the target days for its priority.", "/facilities#sect-facilities-backlog");
        Count(items, s.BoardAtRisk, "BOARD_AT_RISK", "HIGH", "One amount on the opportunity board is at risk if a date is missed.", "amounts on the opportunity board are at risk if a date is missed.", "A deposit near or past its deadline, or an energy limit that carries a penalty.", "/reviews/opportunities");
        Count(items, s.FieldChecksFlagged, "FIELD_CHECKS_FLAGGED", "MEDIUM", "One recent field check needs attention.", "recent field checks need attention.", $"A check from the last {WinstonBriefingParameters.FieldCheckDays} days with an item worn, damaged, missing or showing signs.", "/work/field");
        Count(items, s.VehiclesWithoutSnapshot, "VEHICLES_NO_SNAPSHOT", "MEDIUM", "One ownership vehicle has no reported position.", "ownership vehicles have no reported position.", "A vehicle in your scope with no snapshot on or before today.", "/investor");
        return items;
    }

    /// <summary>Approvals waiting, data that needs attention and grants to review: one sentence each, with the rule that raised it and the screen that lists the records.</summary>
    public static IReadOnlyList<BriefingItem> FromSignals(BriefingSignals s)
    {
        var items = new List<BriefingItem>();
        var invariant = System.Globalization.CultureInfo.InvariantCulture;
        // A Mycroft finding addressed to the person: one sentence from the finding's own title, opening its screen. The code carries the severity, so a dismissal ends when it worsens.
        foreach (var f in (s.Findings ?? []).Take(WinstonBriefingParameters.FindingItems))
            items.Add(new BriefingItem($"FINDING:{f.Id}:{f.Severity}", f.Severity == "CRITICAL" ? "CRITICAL" : f.Severity == "HIGH" ? "HIGH" : "MEDIUM",
                $"Mycroft found: {Short(f.Title)}{(f.PropertyName is { Length: > 0 } p && !f.Title.Contains(p, StringComparison.OrdinalIgnoreCase) ? $" at {Short(p)}" : "")}.",
                "A live Mycroft finding addressed to you, inside your scope, rated HIGH or CRITICAL and not yet picked up.", $"/findings/{f.Id}", Subject: Short(f.Title)));
        if (s.PaceDeltaPoints is { } delta && delta <= -WinstonBriefingParameters.PaceBehindPoints && s.PaceMatchedProperties is > 0 and var matched)
        {
            var behind = (-delta).ToString("0.0", invariant);
            items.Add(new BriefingItem($"PACE_BEHIND:{behind}", -delta >= WinstonBriefingParameters.PaceBehindHighPoints ? "HIGH" : "MEDIUM",
                $"Leasing pace is {behind} points behind the same point last year, across {matched} matched {(matched == 1 ? "property" : "properties")}.",
                $"Pace at least {WinstonBriefingParameters.PaceBehindPoints.ToString("0.0", invariant)} points behind last year for the properties that have both years.", "/performance#sect-leasing-pace"));
        }
        if (s.NoiVariance is { } variance && variance < 0 && s.NoiBudget is { } budget && budget != 0 && -variance / Math.Abs(budget) >= WinstonBriefingParameters.NoiShortfallRatio)
        {
            var ratio = -variance / Math.Abs(budget);
            items.Add(new BriefingItem($"NOI_UNDER_BUDGET:{s.NoiThroughMonth}", ratio >= WinstonBriefingParameters.NoiShortfallHighRatio ? "HIGH" : "MEDIUM",
                $"Net operating income is {(-variance).ToString("#,##0", invariant)} {s.Currency} ({(ratio * 100m).ToString("0.0", invariant)}%) below budget for the year to {s.NoiThroughMonth}.",
                $"NOI at least {(WinstonBriefingParameters.NoiShortfallRatio * 100m).ToString("0", invariant)}% under budget for the year to the last complete month.", "/finance#sect-finance-variance"));
        }
        if (s.DatasetsNeedingAttention is > 0 and var datasets)
        {
            var status = (s.WorstDatasetStatus ?? "STALE").ToUpperInvariant();
            items.Add(new BriefingItem($"DATA_ATTENTION:{datasets}:{status}", "HIGH",
                datasets == 1 ? $"One dataset is {status.ToLowerInvariant()}, so the dashboards that read it carry a warning." : $"{datasets} datasets need attention; the worst is {status.ToLowerInvariant()}, and the dashboards that read them carry a warning.",
                "A dataset whose refresh status is not current.", "/me/data-health#sect-data-health-datasets"));
        }
        if (s.ReportsAwaitingApproval is > 0 and var reports)
            items.Add(new BriefingItem($"APPROVALS_REPORTS:{reports}", "MEDIUM",
                reports == 1 ? "One report is waiting for approval." : $"{reports} reports are waiting for approval.", "A report waiting for approval that someone else wrote.", "/me/reports#sect-reports-approvals"));
        if (s.DelegationsAwaitingDecision is > 0 and var delegations)
            items.Add(new BriefingItem($"APPROVALS_ACCESS:{delegations}", "MEDIUM",
                delegations == 1 ? "One access delegation is waiting for your decision." : $"{delegations} access delegations are waiting for your decision.", "A temporary access request you can decide (not your own, and not for you).", "/me/access#sect-access-review"));
        if (s.GrantsExpiringSoon is > 0 and var expiring)
            items.Add(new BriefingItem($"GRANTS_EXPIRING:{expiring}", "MEDIUM",
                expiring == 1 ? "One access grant ends soon." : $"{expiring} access grants end soon.", "A grant whose end date falls within the access review's expiry window.", "/me/access#sect-access-review"));
        if (s.GrantsReviewOverdue is > 0 and var overdue)
            items.Add(new BriefingItem($"GRANTS_REVIEW:{overdue}", "MEDIUM",
                overdue == 1 ? "One access grant is past its review date." : $"{overdue} access grants are past their review date.", "A grant not reviewed within the review cycle.", "/me/access#sect-access-review"));
        items.AddRange(FromPersona(s));
        return items;
    }
}
