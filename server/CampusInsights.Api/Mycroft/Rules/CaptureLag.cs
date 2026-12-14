using System.Globalization;
using System.Text.Json;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>What the capture provider says about itself: the agent's state, how many changes wait, and how long the oldest of them has waited (null when none waits).</summary>
public sealed record CaptureHealthRow(string ProviderCode, string AgentState, long PendingChanges, double? LagSeconds, bool Verified);

/// <summary>
/// The DATA-003 parameters. <b>All values are untuned</b> (docs/kpi-fixtures.md section 50): seconds the oldest unread change has waited for each severity, and how many clear readings recover it. The demonstration's
/// agent ticks every 1.5 seconds, so these are short; production would use minutes.
/// </summary>
public sealed record CaptureLagParameters(IReadOnlyList<(string Severity, double Seconds)> LagSeconds, int RecoveryObservations)
{
    public const string EntityType = "CaptureAgent";
    public const string MetricCode = "CDC_CAPTURE_LAG_SECONDS";

    public static readonly IReadOnlyList<(string, double)> DefaultLagSeconds = [(SeverityLadder.Low, 10), (SeverityLadder.Moderate, 30), (SeverityLadder.High, 120), (SeverityLadder.Critical, 600)];
    public const int DefaultRecoveryObservations = 2;

    public static CaptureLagParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var ladder = root.ValueKind == JsonValueKind.Object && root.TryGetProperty("lagSeconds", out var g) ? g : default;
        return new(ParameterJson.Ladder(ladder, DefaultLagSeconds).Select(x => (x.Severity, x.Threshold)).ToList(), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", DefaultRecoveryObservations)));
    }
}

/// <summary>
/// DATA-003, capture lag or stall (plan Appendix A): Mycroft watching itself. A change that has waited unread past a rung is a finding. Waiting is read from the changes themselves: with nothing pending there is no
/// finding whatever the agent's state, so a quiet table is never mistaken for a stalled stream. The agent's state is said in the summary. Belongs to the platform, not a property. Pure.
/// </summary>
public static class CaptureLag
{
    public const string RuleCode = "DATA-003";

    public static IReadOnlyList<Observation> Observe(CaptureHealthRow? health, CaptureLagParameters p)
    {
        if (health is null || health.PendingChanges <= 0 || health.LagSeconds is not { } lag) return [];
        var severity = ParameterJson.SeverityFor(p.LagSeconds, lag);
        if (severity is null) return [];
        var threshold = p.LagSeconds.Where(r => r.Severity == severity).Select(r => r.Seconds).First();
        var state = health.AgentState.Replace('_', ' ').ToLowerInvariant();
        var pending = health.PendingChanges.ToString(CultureInfo.InvariantCulture);
        var evidence = new List<EvidenceItem>
        {
            new(CaptureLagParameters.MetricCode, 1, "Seconds the oldest unread change has waited", Math.Round((decimal)lag, 1), (decimal)threshold, null, health.PendingChanges, null, "SECONDS", health.ProviderCode,
                health.Verified ? "Read from the capture provider's own health." : "This provider has not been verified against a live instance."),
        };
        return [new Observation(RuleSignature.Of(RuleCode, CaptureLagParameters.EntityType, health.ProviderCode, "LAG"), CaptureLagParameters.EntityType, health.ProviderCode, health.ProviderCode, null, null, severity,
            $"Change capture is {Math.Round(lag).ToString("0", CultureInfo.InvariantCulture)} seconds behind",
            $"{pending} change(s) are waiting and the oldest has waited {Math.Round(lag).ToString("0", CultureInfo.InvariantCulture)} seconds; the capture agent is {state}. Findings built on those changes may be late until it catches up.",
            evidence)];
    }
}
