namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 29).</summary>
public static class PricingParameters
{
    /// <summary>A rate this far above or below the surveyed average, in percent, counts as above or below the market.</summary>
    public const decimal MarketBandPercent = 5m;
    /// <summary>A rate change may move the rate by at most this much, in percent.</summary>
    public const decimal MaxChangePercent = 15m;
}

/// <summary>Pure rules for where a floor plan's rate sits. It describes what the numbers show and recommends no price.</summary>
public static class PricingPosition
{
    public const string AboveAndSlow = "ABOVE_AND_SLOW";
    public const string BelowAndFast = "BELOW_AND_FAST";
    public const string InLine = "IN_LINE";
    public const string Unknown = "UNKNOWN";

    /// <summary>A ratio of sums as a percentage to one decimal; null when there is nothing to divide by.</summary>
    public static decimal? Percent(decimal part, decimal whole) => whole > 0 ? Math.Round(100m * part / whole, 1, MidpointRounding.AwayFromZero) : null;

    /// <summary>How far the rate is above (positive) or below the surveyed average.</summary>
    public static decimal? Premium(decimal? rate, decimal? compAverage)
        => rate is { } r && compAverage is > 0 ? Math.Round(100m * (r - compAverage.Value) / compAverage.Value, 1, MidpointRounding.AwayFromZero) : null;

    /// <summary>Priced above the market and signing slower than the property as a whole, or priced below and signing faster; otherwise in line.</summary>
    public static string Position(decimal? premium, decimal? planSigned, decimal? propertySigned)
    {
        if (premium is not { } p || planSigned is not { } s || propertySigned is not { } a) return Unknown;
        if (p > PricingParameters.MarketBandPercent && s < a) return AboveAndSlow;
        if (p < -PricingParameters.MarketBandPercent && s > a) return BelowAndFast;
        return InLine;
    }

    public static bool WithinChangeLimit(decimal current, decimal proposed)
        => current > 0 && proposed > 0 && Math.Abs(proposed - current) <= current * PricingParameters.MaxChangePercent / 100m;
}
