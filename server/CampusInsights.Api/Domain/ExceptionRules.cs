using System.Globalization;

namespace CampusInsights.Api.Domain;

/// <summary>What a rule observed for one property: two counts or sums, so the ratio is worked out once, here, as a ratio of sums. A null denominator means a plain count.</summary>
public sealed record RuleObservation(Guid PropertyId, string PropertyName, string? CurrencyCode, decimal Numerator, decimal? Denominator, decimal? Exposure);

/// <summary>A rule's configuration as the engine reads it.</summary>
public sealed record ExceptionRuleConfig(string RuleCode, string RuleName, string RuleKindCode, string ExceptionTypeCode, string? MetricCode, string? DatasetCode, string SeverityCode,
    decimal ThresholdValue, bool IsEnabled);

/// <summary>An exception a rule wants raised, before the store checks it is not already there.</summary>
public sealed record RaisedException(Guid PropertyId, string Title, string Description, decimal ObservedValue, decimal? Exposure, string? CurrencyCode);

/// <summary>
/// Pure rules for raising exceptions from thresholds (ACT-001, ACT-005). The kinds are a fixed list: a rule is a kind, a threshold and a severity, never free text or SQL.
/// A property with no value (no denominator, or a zero one) raises nothing: unknown is not a breach. Deduplication is the store's unique index on rule, property and month.
/// </summary>
public static class ExceptionRules
{
    public const string OccupancyBelow = "OCCUPANCY_BELOW";
    public const string PastDueAbove = "PAST_DUE_ABOVE";
    public const string OverdueWorkOrdersAbove = "OVERDUE_WORK_ORDERS_ABOVE";
    public const string DatasetStatusAtLeast = "DATASET_STATUS_AT_LEAST";
    public const string TurnsAtRiskAbove = "TURNS_AT_RISK_ABOVE";
    public const string PreventiveOverdueAbove = "PREVENTIVE_OVERDUE_ABOVE";
    public const string BrokenPromisesAbove = "BROKEN_PROMISES_ABOVE";

    public static readonly IReadOnlyList<string> Kinds = [OccupancyBelow, PastDueAbove, OverdueWorkOrdersAbove, DatasetStatusAtLeast, TurnsAtRiskAbove, PreventiveOverdueAbove, BrokenPromisesAbove];

    /// <summary>The first day of the month the as-of date falls in: the period an exception is about and the unit of deduplication.</summary>
    public static DateOnly PeriodOf(DateOnly asOf) => new(asOf.Year, asOf.Month, 1);

    /// <summary>The observed value: a percentage for the ratio kinds, a count for work orders, a status rank for a dataset. Null when there is nothing to compare.</summary>
    public static decimal? Value(string kind, RuleObservation o)
    {
        if (kind is OccupancyBelow or PastDueAbove)
            return o.Denominator is > 0 ? Math.Round(100m * o.Numerator / o.Denominator.Value, 2, MidpointRounding.AwayFromZero) : null;
        return o.Numerator;
    }

    /// <summary>True when the value breaches the threshold: below it for occupancy, at or above it for a dataset status, above it for the rest.</summary>
    public static bool Breaches(string kind, decimal value, decimal threshold) => kind switch
    {
        OccupancyBelow => value < threshold,
        DatasetStatusAtLeast => value >= threshold,
        _ => value > threshold,
    };

    public static bool IsKind(string? kind) => kind is not null && Kinds.Contains(kind, StringComparer.Ordinal);

    /// <summary>The exceptions a rule wants raised from its observations, one per breaching property.</summary>
    public static IReadOnlyList<RaisedException> Evaluate(ExceptionRuleConfig rule, IEnumerable<RuleObservation> observations)
    {
        var raised = new List<RaisedException>();
        if (!rule.IsEnabled || !IsKind(rule.RuleKindCode)) return raised;
        foreach (var o in observations)
        {
            if (Value(rule.RuleKindCode, o) is not { } value || !Breaches(rule.RuleKindCode, value, rule.ThresholdValue)) continue;
            raised.Add(new RaisedException(o.PropertyId, Title(rule, o.PropertyName), Description(rule, value), value, o.Exposure, o.Exposure is null ? null : o.CurrencyCode));
        }
        return raised;
    }

    public static string Title(ExceptionRuleConfig rule, string propertyName) => rule.RuleKindCode switch
    {
        OccupancyBelow => $"Occupancy below target at {propertyName}",
        PastDueAbove => $"Delinquent balance high at {propertyName}",
        OverdueWorkOrdersAbove => $"Work orders past target at {propertyName}",
        DatasetStatusAtLeast => $"Data feed {rule.DatasetCode} needs attention for {propertyName}",
        TurnsAtRiskAbove => $"Turns may miss move-in at {propertyName}",
        PreventiveOverdueAbove => $"Preventive visits overdue at {propertyName}",
        BrokenPromisesAbove => $"Payment promises broken at {propertyName}",
        _ => rule.RuleName,
    };

    public static string Description(ExceptionRuleConfig rule, decimal value)
    {
        var t = rule.ThresholdValue.ToString("0.##", CultureInfo.InvariantCulture);
        var v = value.ToString("0.##", CultureInfo.InvariantCulture);
        return rule.RuleKindCode switch
        {
            OccupancyBelow => $"Physical occupancy is {v} percent against a rule threshold of {t} percent ({rule.RuleCode}).",
            PastDueAbove => $"{v} percent of the open receivable balance is 31 or more days past due, above the rule threshold of {t} percent ({rule.RuleCode}).",
            OverdueWorkOrdersAbove => $"{v} open work orders are past their target days, above the rule threshold of {t} ({rule.RuleCode}).",
            DatasetStatusAtLeast => $"The {rule.DatasetCode} dataset is {DataOps.Statuses.FirstOrDefault(s => DataOps.Rank(s) == (int)value) ?? "not current"}. Dashboards that read it show the same status ({rule.RuleCode}).",
            TurnsAtRiskAbove => $"{v} unit turns are late or at risk of missing move-in, above the rule threshold of {t} ({rule.RuleCode}).",
            PreventiveOverdueAbove => $"{v} preventive visits are past their due date, above the rule threshold of {t} ({rule.RuleCode}).",
            BrokenPromisesAbove => $"{v} resident payment promises have passed unpaid, above the rule threshold of {t} ({rule.RuleCode}).",
            _ => rule.RuleName,
        };
    }

    /// <summary>Why a threshold change is refused, or null. Percent rules take 0 to 100, a count rule takes a whole number from 0, a dataset rule takes a status rank from 1 to 4.</summary>
    public static string? ThresholdProblem(string kind, decimal threshold) => kind switch
    {
        OccupancyBelow or PastDueAbove => threshold is < 0 or > 100 ? "Use a percentage from 0 to 100." : null,
        OverdueWorkOrdersAbove or TurnsAtRiskAbove or PreventiveOverdueAbove or BrokenPromisesAbove => threshold < 0 || threshold != decimal.Truncate(threshold) || threshold > 100_000 ? "Use a whole number from 0 to 100000." : null,
        DatasetStatusAtLeast => threshold is < 1 or > 4 || threshold != decimal.Truncate(threshold) ? "Use a status rank from 1 (uncertified) to 4 (unavailable)." : null,
        _ => "Unknown rule kind.",
    };
}
