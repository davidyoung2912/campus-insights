using System.Globalization;

namespace CampusInsights.Api.Mycroft.Rules;

/// <summary>An open work order. The public id addresses it outside the server; the property key is internal.</summary>
public sealed record OpenWorkOrderRow(Guid PublicId, string WorkOrderCode, long PropertyKey, string PriorityCode, string StatusCode, DateOnly OpenedDate);

/// <summary>
/// The OPS-001 parameters: for each watched priority, how many days open reach each severity. <b>Untuned</b> starting values (docs/kpi-fixtures.md section 47). The data holds the day a work
/// order opened and no time, so the age is whole days and the rule says so.
/// </summary>
public sealed record WorkOrderAgingParameters(IReadOnlyList<string> Priorities, IReadOnlyDictionary<string, IReadOnlyList<(string Severity, double Days)>> OpenAgeDays,
    IReadOnlyList<string> OpenStatuses, int RecoveryObservations)
{
    public const string EntityType = "WorkOrder";
    public const string MetricCode = "WORK_ORDER_OPEN_AGE_DAYS";

    public static readonly IReadOnlyList<string> DefaultPriorities = ["CRITICAL", "HIGH"];
    public static readonly IReadOnlyList<string> DefaultOpenStatuses = ["OPEN", "IN_PROGRESS", "ON_HOLD"];
    public static readonly IReadOnlyList<(string, double)> DefaultCriticalLadder = [(SeverityLadder.Moderate, 1), (SeverityLadder.High, 2), (SeverityLadder.Critical, 4)];
    public static readonly IReadOnlyList<(string, double)> DefaultHighLadder = [(SeverityLadder.Moderate, 3), (SeverityLadder.High, 6), (SeverityLadder.Critical, 10)];
    public const int DefaultRecoveryObservations = 1;

    public static WorkOrderAgingParameters Parse(string json)
    {
        var root = ParameterJson.Root(json);
        var priorities = ParameterJson.Strings(root, "priorities", DefaultPriorities);
        var ladders = new Dictionary<string, IReadOnlyList<(string Severity, double Days)>>();
        var ages = root.ValueKind == System.Text.Json.JsonValueKind.Object && root.TryGetProperty("openAgeDays", out var a) ? a : default;
        foreach (var priority in priorities)
        {
            var fallback = priority == "CRITICAL" ? DefaultCriticalLadder : DefaultHighLadder;
            System.Text.Json.JsonElement element = default;
            if (ages.ValueKind == System.Text.Json.JsonValueKind.Object) ages.TryGetProperty(priority, out element);
            ladders[priority] = ParameterJson.Ladder(element, fallback).Select(x => (x.Severity, x.Threshold)).ToList();
        }
        return new(priorities, ladders, ParameterJson.Strings(root, "openStatuses", DefaultOpenStatuses), Math.Max(1, ParameterJson.Int(root, "recoveryObservations", DefaultRecoveryObservations)));
    }
}

/// <summary>
/// OPS-001, critical work order ageing (plan Appendix A). An open work order of a watched priority that has been open for the days a rung of the ladder names is a finding, and its
/// severity is the highest rung reached. One finding per work order: a rising priority or a longer wait changes its severity, a completed or cancelled order recovers it. Pure.
/// </summary>
public static class WorkOrderAging
{
    public const string RuleCode = "OPS-001";

    public static IReadOnlyList<Observation> Observe(IReadOnlyList<OpenWorkOrderRow> rows, WorkOrderAgingParameters p, DateOnly today)
    {
        var found = new List<Observation>();
        foreach (var row in rows)
        {
            if (!p.Priorities.Contains(row.PriorityCode) || !p.OpenStatuses.Contains(row.StatusCode)) continue;
            if (!p.OpenAgeDays.TryGetValue(row.PriorityCode, out var ladder)) continue;
            var days = today.DayNumber - row.OpenedDate.DayNumber;
            if (days < 0) continue;
            var severity = ParameterJson.SeverityFor(ladder, days);
            if (severity is null) continue;

            var threshold = ladder.Where(r => r.Severity == severity).Select(r => r.Days).First();
            var priority = row.PriorityCode.ToLowerInvariant();
            var id = row.PublicId.ToString("D");
            var evidence = new List<EvidenceItem>
            {
                new(WorkOrderAgingParameters.MetricCode, 1, $"Days open ({priority} priority)", days, (decimal)threshold, null, null, null, "DAYS", null, "The data holds the day a work order opened, not the time."),
            };
            var unit = days == 1 ? "day" : "days";
            found.Add(new Observation(RuleSignature.Of(RuleCode, WorkOrderAgingParameters.EntityType, id, "OPEN"), WorkOrderAgingParameters.EntityType, id, row.WorkOrderCode, row.PublicId, row.PropertyKey, severity,
                $"{Capitalise(priority)} work order {row.WorkOrderCode} has been open {days.ToString(CultureInfo.InvariantCulture)} {unit}",
                $"It is {row.StatusCode.Replace('_', ' ').ToLowerInvariant()} and has been open {days.ToString(CultureInfo.InvariantCulture)} {unit}; a {priority} order reaches {SeverityLadder.Label(severity).ToLowerInvariant()} at {threshold.ToString("0", CultureInfo.InvariantCulture)}.",
                evidence));
        }
        return found;
    }

    private static string Capitalise(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
