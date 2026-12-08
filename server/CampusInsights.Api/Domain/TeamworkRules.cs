namespace CampusInsights.Api.Domain;

/// <summary>One measure the report builder offers. <c>Unit</c> PERCENT is a ratio grouped as a ratio of sums; the rest are sums.</summary>
public sealed record BuilderMeasure(string Code, string Label, string Unit, string Permission);

/// <summary>Pure rules for sharing, follows and the report builder (R8). Starting values are untuned and listed in docs/kpi-fixtures.md section 38.</summary>
public static class TeamworkRules
{
    public const int MaxReply = 1000;
    public const int MaxCollectionTitle = 120;
    public const int MaxCollectionItems = 30;
    public const int MaxDecisionTitle = 160;
    public const int MaxDecisionDetail = 1000;
    public const int MaxShares = 20;
    public const int MaxFollows = 40;

    /// <summary>An occupancy ratio has moved materially at one point.</summary>
    public const decimal MaterialRatioChange = 0.01m;
    /// <summary>A count has moved materially at this share of its last value, and by at least one.</summary>
    public const decimal MaterialCountShare = 0.10m;
    /// <summary>"Since your last visit" never reaches further back than this.</summary>
    public const int MaxSinceDays = 90;
    /// <summary>Wins look at actions completed in this many days.</summary>
    public const int WinDays = 60;

    public static readonly IReadOnlyList<string> FollowKinds = ["PROPERTY", "MEASURE", "ACTION"];
    /// <summary>The measures that can be followed: the ones that need no more than portfolio access.</summary>
    public static readonly IReadOnlyList<string> FollowMeasures = ["PHYSICAL_OCCUPANCY", "LEASED_OCCUPANCY", "OPEN_WORK_ORDERS"];

    public static bool IsMaterial(string measureCode, decimal? before, decimal? after)
    {
        if (before is not { } b || after is not { } a) return false;
        if (measureCode.EndsWith("_OCCUPANCY", StringComparison.Ordinal)) return Math.Abs(a - b) >= MaterialRatioChange;
        return Math.Abs(a - b) >= Math.Max(1m, Math.Abs(b) * MaterialCountShare);
    }

    /// <summary>Whether a change in an action's measure is the good direction. A flat value is not a win.</summary>
    public static bool Improved(string measureCode, decimal before, decimal after) =>
        measureCode is "RESIDENT_PAST_DUE" or "OPEN_WORK_ORDERS" ? after < before : after > before;

    public static readonly IReadOnlyList<BuilderMeasure> BuilderMeasures =
    [
        new("PHYSICAL_OCCUPANCY", "Physical occupancy", "PERCENT", "PORTFOLIO.READ"),
        new("LEASED_OCCUPANCY", "Leased occupancy", "PERCENT", "PORTFOLIO.READ"),
        new("RENTABLE_BEDS", "Rentable beds", "COUNT", "PORTFOLIO.READ"),
        new("AVAILABLE_BEDS", "Available beds", "COUNT", "PORTFOLIO.READ"),
        new("NOI", "Net operating income", "CURRENCY", "FINANCE.READ"),
        new("NOI_BUDGET_VARIANCE", "NOI against budget", "CURRENCY", "FINANCE.READ"),
    ];
    public static readonly IReadOnlyList<string> BuilderGroupings = ["PROPERTY", "REGION", "PORTFOLIO"];
    public static readonly IReadOnlyList<string> BuilderComparisons = ["NONE", "PRIOR_YEAR"];

    /// <summary>Roll up (numerator, denominator) pairs: a ratio of sums, or a sum when <paramref name="ratio"/> is false. Nothing to add is no value, never 0.</summary>
    public static decimal? RollUp(bool ratio, IEnumerable<(decimal? Numerator, decimal? Denominator)> parts)
    {
        var known = parts.Where(p => p.Numerator is not null && (!ratio || p.Denominator is not null)).ToList();
        if (known.Count == 0) return null;
        var top = known.Sum(p => p.Numerator!.Value);
        if (!ratio) return top;
        var bottom = known.Sum(p => p.Denominator!.Value);
        return bottom == 0 ? null : top / bottom;
    }
}
