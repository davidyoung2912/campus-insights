namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the Campus Crew rework read (CRW-004 chart and playbooks). <b>Untuned</b> (docs/kpi-fixtures.md section 54h): a property with fewer reviewed jobs is left out of the comparison; the same number is OPS-006's floor.</summary>
public static class CrewReworkDefaults
{
    public const int MinimumReviewed = 8;
    public const int MaxContributors = 3;
    public const string Basis = "Share of Campus Crew jobs the property has reviewed in the last 90 days that were sent back for rework at least once. Counts only: no company, worker or job is named.";
}

/// <summary>One property's reviewed crew jobs, reduced to counts.</summary>
public sealed record CrewReworkCase(Guid PropertyId, string PropertyCode, string PropertyName, int Reviewed, int Reworked);

/// <summary><c>ExcessReworked</c> is how many more of its reviewed jobs were sent back than the scope's share would give the same number of jobs; a measured difference, not a cause.</summary>
public sealed record CrewReworkContributor(Guid PropertyId, string PropertyCode, string PropertyName, int Reviewed, int Reworked, decimal Share, decimal ExcessReworked);

public sealed record CrewReworkResult(decimal? ScopeShare, int Reviewed, int Reworked, int Counted, IReadOnlyList<CrewReworkContributor> Contributors, IReadOnlyList<string> Excluded);

/// <summary>Splits rework by property against the scope's own ratio of sums. A property under the floor is left out and named as excluded (unknown, never zero). Pure.</summary>
public static class CrewReworkCalculator
{
    public static CrewReworkResult Calculate(IEnumerable<CrewReworkCase> cases, int minimumReviewed = CrewReworkDefaults.MinimumReviewed)
    {
        var all = cases.Where(c => c.Reviewed > 0).ToList();
        var excluded = all.Where(c => c.Reviewed < minimumReviewed).Select(c => c.PropertyCode).Order(StringComparer.Ordinal).ToList();
        var counted = all.Where(c => c.Reviewed >= minimumReviewed).ToList();
        int reviewed = counted.Sum(c => c.Reviewed), reworked = counted.Sum(c => c.Reworked);
        if (counted.Count == 0 || reviewed <= 0) return new CrewReworkResult(null, reviewed, reworked, counted.Count, [], excluded);
        var scope = (decimal)reworked / reviewed;
        var above = counted.Select(c => new CrewReworkContributor(c.PropertyId, c.PropertyCode, c.PropertyName, c.Reviewed, c.Reworked, (decimal)c.Reworked / c.Reviewed, c.Reworked - c.Reviewed * scope))
            .Where(c => c.ExcessReworked > 0).OrderByDescending(c => c.ExcessReworked).ThenBy(c => c.PropertyCode, StringComparer.Ordinal).ToList();
        return new CrewReworkResult(scope, reviewed, reworked, counted.Count, above, excluded);
    }
}
