namespace CampusInsights.Api.Metrics;

/// <summary>The two funnel stages whose conversion is compared across properties (Phase 27 C8a).</summary>
public static class ConversionStages
{
    public const string LeadToApplication = "LEAD_TO_APPLICATION";
    public const string ApplicationToLease = "APPLICATION_TO_LEASE";
    public static readonly IReadOnlyList<string> All = [LeadToApplication, ApplicationToLease];

    public static string Words(string stage) => stage == LeadToApplication ? "lead to application" : "application to lease";
    public static string MetricCode(string stage) => stage == LeadToApplication ? MetricRegistry.LeadToApplication : MetricRegistry.ApplicationToLease;
    public static string? ForMetric(string? code) => code == MetricRegistry.LeadToApplication ? LeadToApplication : code == MetricRegistry.ApplicationToLease ? ApplicationToLease : null;
}

/// <summary>
/// Starting values for the stage-conversion read. <b>Untuned</b> (docs/kpi-fixtures.md section 28g): a property with fewer cases than this past the stage's window is left out
/// of the comparison, because a rate over a handful of cases says nothing; the same number is the monitor's floor.
/// </summary>
public static class StageConversionDefaults
{
    public const int MinimumEligible = 30;
    /// <summary>The most properties named as contributors.</summary>
    public const int MaxContributors = 3;
}

/// <summary>
/// One property's part of a stage's conversion shortfall. <c>ShortfallCases</c> is how many fewer cases converted than the scope's rate would give the same number of eligible cases
/// (<c>eligible x scope rate - converted</c>); it is a measured difference from the scope, not a cause.
/// </summary>
public sealed record StageConversionContributor(Guid PropertyId, string PropertyCode, string PropertyName, int Eligible, int Converted, decimal Rate, decimal ShortfallCases);

/// <summary>
/// <c>ScopeRate</c> is a ratio of sums over every counted property (never an average of rates). <c>Contributors</c> are the counted properties below it, most cases short first.
/// <c>Excluded</c> lists properties with too few cases past the window (unknown, never zero).
/// </summary>
public sealed record StageConversionResult(string Stage, decimal? ScopeRate, long Eligible, long Converted, int Counted, IReadOnlyList<StageConversionContributor> Contributors, IReadOnlyList<string> Excluded)
{
    /// <summary>Shortfalls of the properties below the scope rate less the surplus of those above it: zero up to rounding, because every property is measured against the same ratio of sums.</summary>
    public decimal Unexplained { get; init; }
}

/// <summary>Splits a stage's conversion by property against the scope's own rate. Pure.</summary>
public static class StageConversionCalculator
{
    public static (int Eligible, int Converted) Counts(FunnelRow r, string stage) =>
        stage == ConversionStages.LeadToApplication ? (r.EligibleProspects, r.ProspectsWithApplication) : (r.EligibleApplications, r.ApplicationsWithLease);

    public static StageConversionResult Calculate(IEnumerable<FunnelRow> rows, string stage, int minimumEligible = StageConversionDefaults.MinimumEligible)
    {
        var all = rows.Select(r => (Row: r, Counts(r, stage).Eligible, Counts(r, stage).Converted)).ToList();
        var excluded = all.Where(x => x.Eligible < minimumEligible).Select(x => x.Row.PropertyCode).Order(StringComparer.Ordinal).ToList();
        var counted = all.Where(x => x.Eligible >= minimumEligible).ToList();
        long eligible = counted.Sum(x => (long)x.Eligible), converted = counted.Sum(x => (long)x.Converted);
        if (counted.Count == 0 || eligible <= 0) return new StageConversionResult(stage, null, eligible, converted, counted.Count, [], excluded);

        var scope = (decimal)converted / eligible;
        var list = counted.Select(x => new StageConversionContributor(x.Row.PropertyId, x.Row.PropertyCode, x.Row.PropertyName, x.Eligible, x.Converted, (decimal)x.Converted / x.Eligible,
            x.Eligible * scope - x.Converted)).ToList();
        var below = list.Where(c => c.ShortfallCases > 0).OrderByDescending(c => c.ShortfallCases).ThenBy(c => c.PropertyCode, StringComparer.Ordinal).ToList();
        return new StageConversionResult(stage, scope, eligible, converted, counted.Count, below, excluded) { Unexplained = Math.Round(list.Sum(c => c.ShortfallCases), 8) };
    }
}
