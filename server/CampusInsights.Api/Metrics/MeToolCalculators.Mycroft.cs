using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Mycroft.Simulator;

namespace CampusInsights.Api.Metrics;

/// <summary>The Mycroft and Winston setup tools. Pure. They report what was recorded; none predicts what a monitor would have caught.</summary>
public static partial class ToolCalculators
{
    public static ToolResultData MycroftBacklog(MycroftOverview overview, IReadOnlyDictionary<string, decimal> inputs)
    {
        var rate = (int)inputs.GetValueOrDefault("rate", MeToolParameters.ClearRate);
        var waiting = overview.Capture.PendingChanges + overview.EventsAwaiting;
        return Work("myc-backlog",
        [
            Fact("changes", "Changes waiting to be captured", "COUNT", overview.Capture.PendingChanges),
            Fact("events", "Events waiting", "COUNT", overview.EventsAwaiting),
            Fact("quarantined", "Quarantined", "COUNT", overview.Quarantined),
            Fact("hours", "Hours to clear", "COUNT", Math.Round(waiting / (decimal)rate, 1)),
        ], [], $"Everything waiting over {N0(rate)} an hour, a rate you give. New arrivals are not counted. {N0(overview.EventsLastHour)} events arrived in the last hour.",
            waiting == 0 ? "Nothing is waiting." : null);
    }

    public static ToolResultData MycroftFailures(MycroftDeliveryData delivery)
    {
        var causes = delivery.Failures.GroupBy(f => (f.ChannelCode, Cause: f.FailureText ?? "No cause recorded")).OrderByDescending(g => g.Count()).ThenBy(g => g.Key.Cause, StringComparer.Ordinal).ToList();
        return Work("myc-failures",
        [
            Fact("failed", "Failures listed", "COUNT", delivery.Failures.Count),
            Fact("causes", "Different causes", "COUNT", causes.Count),
        ], Some(causes.Select(g => $"{Lower(g.Key.ChannelCode)}, {g.Key.Cause}: {g.Count()} ({string.Join(", ", g.Select(f => f.RuleCode).Distinct().Order(StringComparer.Ordinal))})").ToList()),
            $"The failures listed for the last {delivery.WindowHours} hours. Events are replayed from the delivery page.",
            causes.Count == 0 ? "No delivery failure is listed." : null);
    }

    public static ToolResultData NoisyRules(MycroftRuleList rules, MycroftAdminFindingList findings)
    {
        var rows = findings.Items.GroupBy(f => f.Finding.RuleCode).Select(g => (
            Code: g.Key,
            Name: rules.Items.FirstOrDefault(r => r.RuleCode == g.Key)?.RuleName ?? g.Key,
            Findings: g.Count(),
            Occurrences: g.Sum(f => f.Finding.OccurrenceCount),
            Told: g.Sum(f => f.DeliveredCount),
            Seen: g.Sum(f => f.AcknowledgedCount)))
            .OrderByDescending(r => r.Findings).ThenBy(r => r.Code, StringComparer.Ordinal).ToList();
        var told = rows.Sum(r => r.Told);
        return Work("myc-noisy",
        [
            Fact("rules", "Rules with findings", "COUNT", rows.Count),
            Fact("findings", "Findings read", "COUNT", findings.Items.Count),
            Fact("seen", "Acknowledged, of those told", "PERCENT", told == 0 ? null : rows.Sum(r => r.Seen) * 100m / told),
        ], Some(rows.Select(r => $"{r.Code} {r.Name}: {r.Findings} findings, {r.Occurrences} occurrences, {r.Seen} of {r.Told} acknowledged").ToList()),
            $"The newest {findings.Limit} findings at most, by monitor. A low acknowledgement count does not say a monitor is wrong.",
            rows.Count == 0 ? "No finding is recorded." : null);
    }

    /// <summary>The first evidence line with both figures decides. A finding at or above its threshold is taken to be raised by being high, else by being low.</summary>
    public static ToolResultData ThresholdWhatIf(IReadOnlyList<MycroftAdminFindingDetail> findings, IReadOnlyDictionary<string, decimal> inputs, ToolChooserData chooser)
    {
        var percent = inputs.GetValueOrDefault("percent", 0m);
        var read = findings.Select(f => (f.Finding, Line: f.Evidence.OrderBy(e => e.Sequence).FirstOrDefault(e => e is { Actual: not null, Threshold: not null })))
            .Where(x => x.Line is not null).ToList();
        var dropped = read.Where(x =>
        {
            var (actual, threshold) = (x.Line!.Actual!.Value, x.Line.Threshold!.Value);
            var moved = threshold + Math.Abs(threshold) * percent / 100m;
            return actual >= threshold ? actual < moved : actual > moved;
        }).ToList();
        return Work("myc-threshold",
        [
            Fact("read", "Findings with both figures", "COUNT", read.Count),
            Fact("kept", "Still raised", "COUNT", read.Count - dropped.Count),
            Fact("dropped", "No longer raised", "COUNT", dropped.Count),
        ], Some(dropped.Select(x => $"{x.Finding.Title}: {N1(x.Line!.Actual!.Value)} against {N1(x.Line.Threshold!.Value)}").ToList()),
            "Only the findings already recorded, set against a moved threshold. It is not a backtest: it cannot show what a looser threshold would have added.",
            read.Count == 0 ? "No recorded finding of this monitor holds an actual figure and a threshold." : null, chooser: chooser);
    }

    public static ToolResultData ChangedSettings(MycroftConfiguration configuration)
    {
        var changed = configuration.Items.Where(i => i.Source == SettingSources.Database).OrderBy(i => i.Code, StringComparer.Ordinal).ToList();
        return Work("myc-changed",
        [
            Fact("changed", "Changed here", "COUNT", changed.Count),
            Fact("switches", "Of those, stop switches", "COUNT", changed.Count(i => i.KillSwitch)),
        ], Some(changed.Select(i => $"{i.Title}: {i.Value}, otherwise {i.FileValue ?? i.DefaultValue}{(i.ChangedAtUtc is { } at ? $" (changed {Day(Date(at))})" : "")}").ToList()),
            "Settings held in the database. Clear one on the configuration page to return it to the file or the default.",
            changed.Count == 0 ? "No setting has been changed here." : null);
    }

    public static ToolResultData SimulatorWatch(SimulatorOverview overview)
    {
        var open = overview.Runs.Where(r => r.StatusCode is SimRunStatus.Applied or SimRunStatus.Running).OrderByDescending(r => r.StartedAtUtc).ToList();
        return Work("myc-watch",
        [
            Fact("open", "Runs in place", "COUNT", open.Count),
            Fact("recover", "Can be recovered", "COUNT", open.Count(r => r.CanRecover)),
        ], Some(open.Select(r => $"{r.ScenarioTitle}{(r.PropertyCode is null ? "" : $" at {r.PropertyCode}")}: {overview.Scenarios.FirstOrDefault(s => s.Code == r.ScenarioCode)?.WhatToWatch ?? r.EffectText ?? "see the simulator"}").ToList()),
            "Simulated changes that have not been put back. Recover one on the simulator page.", open.Count == 0 ? "No simulator run is in place." : null);
    }

    public static ToolResultData ShiftDigest(MycroftOverview overview, MycroftActivitySummary activity, DateTime now)
    {
        var found = string.Join(", ", activity.Findings.Where(f => f.Count > 0).Select(f => $"{f.Count} {Lower(f.SeverityCode)} {Lower(f.StateCode)}"));
        List<string> lines =
        [
            $"Mycroft at {Day(Date(now))} {now.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture)} UTC (simulated data)",
            $"Capture: {(overview.Enabled ? overview.Capture.AgentState : "switched off")}, {overview.Capture.PendingChanges} changes waiting.",
            $"Sources: {overview.SourcesActive} of {overview.SourcesTotal} active, {overview.SourcesNeedingAttention} needing attention.",
            $"Events: {overview.EventsLastHour} in the last hour, {overview.EventsAwaiting} waiting, {overview.Quarantined} quarantined, {overview.Gaps} gaps.",
            $"Findings: {(found.Length > 0 ? found : "none")}.",
            $"Deliveries failed: {activity.FailedDeliveries}.",
        ];
        return Work("myc-digest",
        [
            Fact("attention", "Sources needing attention", "COUNT", overview.SourcesNeedingAttention),
            Fact("failed", "Deliveries failed", "COUNT", activity.FailedDeliveries),
        ], [], "What the console shows now. Copy it; nothing is sent.", draft: Text(lines));
    }

    public static ToolResultData WinstonTime(WinstonBriefingAdmin briefing, IReadOnlyDictionary<string, decimal> inputs)
    {
        var minutes = inputs.GetValueOrDefault("minutes", MeToolParameters.MinutesEach);
        var confirmed = briefing.Outcomes.Where(o => o.OutcomeCode == ProposalOutcomes.Confirmed).Sum(o => o.Total);
        return Work("winston-time",
        [
            Fact("confirmed", "Proposals confirmed", "COUNT", confirmed),
            Fact("hours", "Hours, at your rate", "COUNT", Math.Round(confirmed * minutes / 60m, 1)),
        ], [], $"Confirmations in the last {briefing.WindowDays} days times {N0(minutes)} minutes, a figure you give. Nothing measures the time actually taken.");
    }

    public static ToolResultData WinstonLow(WinstonBriefingAdmin briefing)
    {
        var kinds = briefing.Outcomes.GroupBy(o => o.Title).Select(g => (
            Title: g.Key,
            Confirmed: g.Where(o => o.OutcomeCode == ProposalOutcomes.Confirmed).Sum(o => o.Total),
            Dismissed: g.Where(o => o.OutcomeCode == ProposalOutcomes.Dismissed).Sum(o => o.Total))).ToList();
        var low = kinds.Where(k => k.Confirmed + k.Dismissed >= MeToolParameters.ResolvedEnough && k.Dismissed > k.Confirmed)
            .OrderBy(k => k.Confirmed / (decimal)(k.Confirmed + k.Dismissed)).ThenBy(k => k.Title, StringComparer.Ordinal).ToList();
        var resolved = kinds.Sum(k => k.Confirmed + k.Dismissed);
        return Work("winston-low",
        [
            Fact("kinds", "Kinds resolved", "COUNT", kinds.Count(k => k.Confirmed + k.Dismissed > 0)),
            Fact("low", "Dismissed more than confirmed", "COUNT", low.Count),
            Fact("accepted", "Confirmed, of all resolved", "PERCENT", resolved == 0 ? null : kinds.Sum(k => k.Confirmed) * 100m / resolved),
        ], Some(low.Select(k => $"{k.Title}: {k.Confirmed} confirmed, {k.Dismissed} dismissed").ToList()),
            $"The last {briefing.WindowDays} days. A kind needs {MeToolParameters.ResolvedEnough} resolved proposals to be listed. Kinds are switched off on the configuration page.",
            low.Count == 0 ? "No kind with enough proposals is dismissed more than confirmed." : null);
    }
}
