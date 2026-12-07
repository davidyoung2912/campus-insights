namespace CampusInsights.Api.Metrics;

public enum UnavailableReason
{
    /// <summary>No source rows on or before the as-of date for any property in scope.</summary>
    NoData,
    /// <summary>The denominator is 0 (for example, every bed is offline): a ratio of nothing is unknown, not 0%.</summary>
    ZeroDenominator,
}

/// <summary>
/// One computed metric. <see cref="Value"/> is a count, or a ratio as a decimal (0.925 is 92.5%); it is null, with a reason, when the metric cannot be computed.
/// Numerator and denominator are kept so a screen can show the bridge and a test can check the ratio-of-sums.
/// </summary>
public sealed record MetricValue(string MetricCode, decimal? Value, decimal? Numerator = null, decimal? Denominator = null, UnavailableReason? Reason = null)
{
    public bool HasValue => Value.HasValue;

    public static MetricValue Count(string code, decimal value) => new(code, value);

    public static MetricValue Ratio(string code, decimal numerator, decimal denominator) =>
        denominator == 0
            ? new MetricValue(code, null, numerator, denominator, UnavailableReason.ZeroDenominator)
            : new MetricValue(code, numerator / denominator, numerator, denominator);

    public static MetricValue Unavailable(string code, UnavailableReason reason) => new(code, null, Reason: reason);
}
