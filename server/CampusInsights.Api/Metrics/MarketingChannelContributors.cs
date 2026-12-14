namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the channel-value read (Phase 27 C8e). <b>Untuned</b> (docs/kpi-fixtures.md section 28k): a channel with fewer prospects than this is left out of the comparison,
/// because a conversion rate over a handful of people says nothing.
/// </summary>
public static class MarketingChannelDefaults
{
    public const int MinimumProspects = 30;
    /// <summary>The most channels named as contributors.</summary>
    public const int MaxContributors = 3;
    public const string Basis = "Each channel is compared with the scope's own cost per lead and lead-to-lease rate (ratios of sums over the channels counted). First-source attribution: a prospect belongs to the channel it was first recorded with, and recent applications have had little time to become leases, so a channel's lease rate can still rise.";
}

/// <summary>One channel over the period, reduced to totals. No prospect, applicant or property is carried.</summary>
public sealed record ChannelCase(string Code, string Name, string Group, decimal Spend, int Prospects, int Applications, int Leases);

/// <summary>
/// A channel that costs more per lead than the scope and converts fewer prospects to leases. <c>ExcessSpend</c> is the spend above what the scope's cost per lead would give the same number
/// of prospects; <c>LeaseShortfall</c> is the leases the scope's rate would give less the leases it has. Both are measured differences from the scope, not causes.
/// </summary>
public sealed record ChannelContributor(string Code, string Name, string Group, decimal Spend, int Prospects, int Leases, decimal CostPerLead, decimal Conversion, decimal ExcessSpend, decimal LeaseShortfall);

/// <summary>
/// <c>ScopeCostPerLead</c> and <c>ScopeConversion</c> are ratios of sums over the counted channels (never averages of rates). <c>Excluded</c> names channels with spend or prospects but too few
/// prospects to compare (unknown, never zero).
/// </summary>
public sealed record ChannelValueResult(decimal? ScopeCostPerLead, decimal? ScopeConversion, decimal Spend, int Prospects, int Leases, int Counted, IReadOnlyList<ChannelContributor> Contributors, IReadOnlyList<string> Excluded)
{
    /// <summary>Excess spend of every counted channel added up: zero up to rounding, because each is measured against the same ratio of sums.</summary>
    public decimal Unexplained { get; init; }
}

/// <summary>Finds the channels that cost more per lead and convert less than the scope's own rates. Pure.</summary>
public static class MarketingChannelCalculator
{
    public static ChannelValueResult Calculate(IEnumerable<ChannelCase> cases, int minimumProspects = MarketingChannelDefaults.MinimumProspects)
    {
        var all = cases.Where(c => c.Spend > 0m || c.Prospects > 0).ToList();
        var excluded = all.Where(c => c.Spend <= 0m || c.Prospects < minimumProspects).Select(c => c.Name).Order(StringComparer.Ordinal).ToList();
        var counted = all.Where(c => c.Spend > 0m && c.Prospects >= minimumProspects).ToList();
        if (counted.Count == 0) return new ChannelValueResult(null, null, 0m, 0, 0, 0, [], excluded);

        var spend = counted.Sum(c => c.Spend);
        int prospects = counted.Sum(c => c.Prospects), leases = counted.Sum(c => c.Leases);
        var scopeCost = spend / prospects;
        var scopeConversion = (decimal)leases / prospects;
        var list = counted.Select(c => new ChannelContributor(c.Code, c.Name, c.Group, c.Spend, c.Prospects, c.Leases, c.Spend / c.Prospects, (decimal)c.Leases / c.Prospects,
            c.Spend - c.Prospects * scopeCost, c.Prospects * scopeConversion - c.Leases)).ToList();
        var worse = list.Where(c => c.CostPerLead > scopeCost && c.Conversion < scopeConversion).OrderByDescending(c => c.ExcessSpend).ThenBy(c => c.Code, StringComparer.Ordinal).ToList();
        return new ChannelValueResult(scopeCost, scopeConversion, spend, prospects, leases, counted.Count, worse, excluded) { Unexplained = Math.Round(list.Sum(c => c.ExcessSpend), 8) };
    }
}
