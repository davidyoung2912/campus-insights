using System.Globalization;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>An open application and the moment it entered its current stage (the latest stage event for that stage). The key is internal; the business code addresses the application.</summary>
public sealed record ApplicationStageRow(string ApplicationCode, long PropertyKey, string StageCode, string StatusCode, DateTime? StageEnteredUtc);

/// <summary>
/// The LEAS-001 parameters. The seeded JSON is the starting value; every field has a default here so a missing or edited value never stops the rule. <b>All service levels are untuned</b>
/// (docs/kpi-fixtures.md section 47): the data has no real service level, so these are placeholders a leasing manager would set.
/// </summary>
public sealed record StageAgingParameters(IReadOnlyDictionary<string, double> StageSlaHours, IReadOnlyList<(string Severity, double Multiple)> Ladder, IReadOnlyList<string> TerminalStages,
    IReadOnlyList<string> ClosedStatuses, int RecoveryObservations)
{
    public const string EntityType = "Application";
    public const string MetricCode = "APPLICATION_STAGE_AGE_HOURS";

    /// <summary>Untuned starting values, used when the rule version names none.</summary>
    public static readonly IReadOnlyDictionary<string, double> DefaultSlaHours = new Dictionary<string, double>
    {
        ["APPLICATION_STARTED"] = 72, ["APPLICATION_SUBMITTED"] = 48, ["APPROVED"] = 48, ["LEASE_OFFERED"] = 72,
    };
    public static readonly IReadOnlyList<(string, double)> DefaultLadder = [(SeverityLadder.Moderate, 1), (SeverityLadder.High, 2), (SeverityLadder.Critical, 4)];
    public static readonly IReadOnlyList<string> DefaultTerminalStages = ["EXECUTED", "WITHDRAWN"];
    public static readonly IReadOnlyList<string> DefaultClosedStatuses = ["WITHDRAWN", "DECLINED", "DENIED", "CANCELLED", "EXECUTED"];
    public const int DefaultRecoveryObservations = 2;

    public static StageAgingParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var sla = new Dictionary<string, double>(DefaultSlaHours);
        if (root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("stageSlaHours", out var s) && s.ValueKind == System.Text.Json.JsonValueKind.Object)
        {
            sla = [];
            foreach (var p in s.EnumerateObject()) { var h = ParameterJson.Number(p.Value, 0); if (h > 0) sla[p.Name] = h; }
        }
        var ladder = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("severityAtMultipleOfSla", out var l) ? ParameterJson.Ladder(l, DefaultLadder) : ParameterJson.Ladder(default, DefaultLadder);
        return new(sla, ladder, ParameterJson.Strings(root, "terminalStages", DefaultTerminalStages), ParameterJson.Strings(root, "closedStatuses", DefaultClosedStatuses),
            Math.Max(1, ParameterJson.Int(root, "recoveryObservations", DefaultRecoveryObservations)));
    }
}

/// <summary>
/// LEAS-001, application stage ageing (plan Appendix A). An open application that has been in a stage longer than that stage's service level is a finding; the severity is how many
/// times over the service level it is. Elapsed time is hours against the clock's UTC time (plan 6.6). One finding per application and stage: an application that moves on recovers the
/// old finding and, if the next stage is also late, opens a new one. Pure.
/// </summary>
public static class StageAging
{
    public const string RuleCode = "LEAS-001";

    public static string StageLabel(string stageCode) => stageCode.Replace('_', ' ').ToLowerInvariant();

    public static string DurationText(double hours)
    {
        if (hours < 48) return $"{Math.Round(hours, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture)} hours";
        return $"{Math.Round(hours / 24, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture)} days";
    }

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<ApplicationStageRow> rows, StageAgingParameters p, DateTime nowUtc)
    {
        var found = new List<Observation>();
        foreach (var row in rows)
        {
            if (p.TerminalStages.Contains(row.StageCode) || p.ClosedStatuses.Contains(row.StatusCode)) continue;
            if (!p.StageSlaHours.TryGetValue(row.StageCode, out var sla) || sla <= 0) continue;
            if (row.StageEnteredUtc is not { } entered) continue; // no clock: nothing to age (never a guess)
            var age = (nowUtc - entered).TotalHours;
            if (age <= 0) continue;
            var multiple = age / sla;
            var severity = ParameterJson.SeverityFor(p.Ladder, multiple);
            if (severity is null) continue;

            var stage = StageLabel(row.StageCode);
            var evidence = new List<EvidenceItem>
            {
                new(StageAgingParameters.MetricCode, 1, $"Hours in {stage}", Round(age), (decimal)sla, null, null, null, "HOURS", row.StageCode, "The service level is a starting value, not a measured one."),
                new(null, null, "Times the service level", Round(multiple), 1m, null, Round(age), (decimal)sla, "RATIO", row.StageCode, null),
            };
            found.Add(new Observation(RuleSignature.Of(RuleCode, StageAgingParameters.EntityType, row.ApplicationCode, row.StageCode), StageAgingParameters.EntityType, row.ApplicationCode, row.ApplicationCode, null,
                row.PropertyKey, severity, $"Application {row.ApplicationCode} has waited {DurationText(age)} at {stage}",
                $"It entered {stage} {DurationText(age)} ago; the service level is {DurationText(sla)}, so it is {Round(multiple).ToString("0.#", CultureInfo.InvariantCulture)} times over.", evidence));
        }
        return found;
    }

    private static decimal Round(double v) => Math.Round((decimal)v, 2, MidpointRounding.AwayFromZero);
}
