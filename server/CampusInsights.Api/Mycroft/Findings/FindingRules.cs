using CampusInsights.Api.Mycroft.Rules;

namespace CampusInsights.Api.Mycroft.Findings;

public static class FindingStates
{
    public const string Active = "ACTIVE";
    public const string Acknowledged = "ACKNOWLEDGED";
    public const string InProgress = "IN_PROGRESS";
    public const string MonitoringRecovery = "MONITORING_RECOVERY";
    public const string Recovered = "RECOVERED";
    public const string Qualified = "QUALIFIED";
    public const string Baselined = "BASELINED";
    public const string Reopened = "REOPENED";
    public const string Escalated = "ESCALATED";

    /// <summary>States a finding can be in while it still counts (the filtered unique index on the dedupe signature covers these and more).</summary>
    public static readonly IReadOnlyList<string> Live = [Active, Acknowledged, InProgress, MonitoringRecovery, Qualified, Baselined, Reopened, Escalated];

    /// <summary>States whose finding a person can acknowledge, moving it to Acknowledged.</summary>
    public static readonly IReadOnlyList<string> Acknowledgeable = [Active, Reopened, Qualified];
}

/// <summary>An existing live finding as the lifecycle sees it.</summary>
public sealed record LiveFinding(long FindingKey, string Signature, string StateCode, string SeverityCode, int ClearObservations, int OccurrenceCount);

/// <summary>What the data-trust gate found for one metric's datasets (plan 6.5). <see cref="Reason"/> is a plain sentence shown on a qualified finding.</summary>
public sealed record TrustVerdict(bool Passes, string WorstStatus, string? Reason, IReadOnlyList<string> Datasets)
{
    public static readonly TrustVerdict Trusted = new(true, "CURRENT", null, []);
}

public sealed record DatasetState(string DatasetCode, string StatusCode);

/// <summary>
/// The trust gate (plan 6.5): a metric depends on datasets, and a finding built on data that is not CURRENT is either held back (the rule's trust policy SUPPRESS) or raised as Qualified with
/// the reason (QUALIFY). A dataset with no refresh record is UNAVAILABLE: never assumed fine. Pure.
/// </summary>
public static class TrustGate
{
    public const string Suppress = "SUPPRESS";
    public const string Qualify = "QUALIFY";

    private static readonly string[] Severity = ["CURRENT", "UNCERTIFIED", "STALE", "PARTIAL", "UNAVAILABLE"];

    public static TrustVerdict Evaluate(IReadOnlyList<string> datasets, IReadOnlyList<DatasetState> states)
    {
        if (datasets.Count == 0) return TrustVerdict.Trusted;
        var bad = new List<DatasetState>();
        foreach (var d in datasets)
        {
            var s = states.FirstOrDefault(x => x.DatasetCode == d)?.StatusCode ?? "UNAVAILABLE";
            if (s != "CURRENT") bad.Add(new DatasetState(d, s));
        }
        if (bad.Count == 0) return TrustVerdict.Trusted;
        var worst = bad.OrderByDescending(b => Array.IndexOf(Severity, b.StatusCode)).First().StatusCode;
        var names = string.Join(" and ", bad.Select(b => $"{b.DatasetCode.Replace('_', ' ').ToLowerInvariant()} ({StatusWord(b.StatusCode)})"));
        return new(false, worst, $"Based on data that is not current: {names}.", bad.Select(b => b.DatasetCode).ToList());
    }

    private static string StatusWord(string status) => status switch
    {
        "STALE" => "late", "PARTIAL" => "incomplete", "UNCERTIFIED" => "not certified", "UNAVAILABLE" => "unavailable", _ => status.ToLowerInvariant(),
    };
}

/// <summary>The rule version's lifecycle parameters for one evaluation.</summary>
public sealed record FindingParameters(int RecoveryObservations, TimeSpan RecurrenceWindow, string TrustPolicy);

public enum FindingStep
{
    /// <summary>Nothing is written to the finding (the run still records what happened).</summary>
    None,
    /// <summary>Only the last-evaluated time moves.</summary>
    Touch,
    /// <summary>A new finding.</summary>
    Open,
    /// <summary>A new finding that follows a recovered one inside the recurrence window, linked to it.</summary>
    Reopen,
    /// <summary>The existing finding changes state, severity or recovery count; history is written.</summary>
    Change,
}

/// <summary>
/// What to do with one finding after one reading. <see cref="Outcome"/> is the evaluation-run outcome code. <see cref="Notify"/> asks the store to tell people newly added to the
/// audience; people already in it are not told again (idempotent delivery).
/// </summary>
public sealed record FindingDecision(FindingStep Step, string StateCode, string SeverityCode, int ClearObservations, string ReasonCode, bool Notify, string Outcome, string? QualifiedReason = null);

/// <summary>
/// The finding lifecycle (plan 6.3, BP 10), pure. One reading in, one decision out:
/// <list type="bullet">
/// <item>A breach with no live finding opens one: Baselined in baseline mode (never notified), Qualified when the data is not trusted and the rule qualifies, Reopened when a recovered one is inside the recurrence window, otherwise Active. A suppressing rule on untrusted data opens nothing.</item>
/// <item>A worse breach raises the severity and notifies the people it newly reaches; a baselined finding that worsens becomes Active (only what begins or worsens after the baseline notifies); a lower or equal reading changes nothing a person would be told.</item>
/// <item>A live finding whose data stops being trusted becomes Qualified (a qualifying rule) with the reason, and is not announced again; it returns to Active when the data is trusted again.</item>
/// <item>A breach during recovery monitoring ends the monitoring; a Qualified finding whose data is trusted again becomes Active.</item>
/// <item>A clear reading counts towards recovery (hysteresis: the rule says how many) and is not counted on untrusted data, so stale data never recovers a finding.</item>
/// </list>
/// </summary>
public static class FindingRules
{
    public static FindingDecision Decide(LiveFinding? live, bool recentlyRecovered, string? observedSeverity, TrustVerdict trust, bool baselineRun, FindingParameters p)
    {
        if (observedSeverity is null) return Clear(live, trust, p);

        var suppress = !trust.Passes && p.TrustPolicy == TrustGate.Suppress;
        if (suppress) return new(FindingStep.None, live?.StateCode ?? "", live?.SeverityCode ?? observedSeverity, live?.ClearObservations ?? 0, "TRUST_SUPPRESSED", false, "SUPPRESSED");

        if (live is null)
        {
            if (baselineRun) return new(FindingStep.Open, FindingStates.Baselined, observedSeverity, 0, "BASELINE", false, "BASELINED");
            if (!trust.Passes) return new(recentlyRecovered ? FindingStep.Reopen : FindingStep.Open, FindingStates.Qualified, observedSeverity, 0, "TRUST_QUALIFIED", true, "QUALIFIED", trust.Reason);
            return recentlyRecovered
                ? new(FindingStep.Reopen, FindingStates.Reopened, observedSeverity, 0, "RECURRED", true, "OPENED")
                : new(FindingStep.Open, FindingStates.Active, observedSeverity, 0, "BREACH_DETECTED", true, "OPENED");
        }

        var worse = SeverityLadder.Rank(observedSeverity) > SeverityLadder.Rank(live.SeverityCode);
        var lower = SeverityLadder.Rank(observedSeverity) < SeverityLadder.Rank(live.SeverityCode);

        // The data under a live finding stopped being trusted (scenario 5): a rule that qualifies says so on the finding, without telling anyone again; it returns to Active when the data does.
        if (!trust.Passes && p.TrustPolicy == TrustGate.Qualify && !baselineRun && live.StateCode is FindingStates.Active or FindingStates.Reopened)
            return new(FindingStep.Change, FindingStates.Qualified, worse ? observedSeverity : live.SeverityCode, 0, "TRUST_QUALIFIED", worse, "QUALIFIED", trust.Reason);

        if (worse)
        {
            var state = live.StateCode switch
            {
                FindingStates.Baselined or FindingStates.MonitoringRecovery => trust.Passes ? FindingStates.Active : FindingStates.Qualified,
                FindingStates.Qualified when trust.Passes => FindingStates.Active,
                _ => live.StateCode,
            };
            return new(FindingStep.Change, state, observedSeverity, 0, "SEVERITY_RAISED", !baselineRun, "WORSENED");
        }

        if (live.StateCode == FindingStates.MonitoringRecovery)
            return new(FindingStep.Change, FindingStates.Active, lower ? observedSeverity : live.SeverityCode, 0, "BREACH_RETURNED", false, "NO_CHANGE");
        if (live.StateCode == FindingStates.Qualified && trust.Passes)
            return new(FindingStep.Change, FindingStates.Active, lower ? observedSeverity : live.SeverityCode, 0, "TRUST_RESTORED", false, "NO_CHANGE");
        if (lower) return new(FindingStep.Change, live.StateCode, observedSeverity, live.ClearObservations, "SEVERITY_LOWERED", false, "NO_CHANGE");
        return new(FindingStep.Touch, live.StateCode, live.SeverityCode, live.ClearObservations, "RECONFIRMED", false, "NO_CHANGE");
    }

    private static FindingDecision Clear(LiveFinding? live, TrustVerdict trust, FindingParameters p)
    {
        if (live is null) return new(FindingStep.None, "", "", 0, "NOTHING_TO_CLEAR", false, "NO_CHANGE");
        if (!trust.Passes) return new(FindingStep.None, live.StateCode, live.SeverityCode, live.ClearObservations, "CLEAR_ON_UNTRUSTED_DATA", false, "INSUFFICIENT_DATA");
        var clear = live.ClearObservations + 1;
        return clear >= Math.Max(1, p.RecoveryObservations)
            ? new(FindingStep.Change, FindingStates.Recovered, live.SeverityCode, clear, "CLEARED", false, "RECOVERED")
            : new(FindingStep.Change, FindingStates.MonitoringRecovery, live.SeverityCode, clear, "CLEAR_OBSERVED", false, "RECOVERING");
    }

    /// <summary>Which outcome stands for a run that touched several findings: the one a person would most want to know about.</summary>
    private static readonly string[] OutcomeOrder = ["ERROR", "OPENED", "WORSENED", "RECOVERED", "RECOVERING", "QUALIFIED", "SUPPRESSED", "INSUFFICIENT_DATA", "BASELINED", "NO_CHANGE"];

    public static string DominantOutcome(IEnumerable<string> outcomes)
    {
        var set = outcomes.ToHashSet();
        return OutcomeOrder.FirstOrDefault(set.Contains) ?? "NO_CHANGE";
    }
}
