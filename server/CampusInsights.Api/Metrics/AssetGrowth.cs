namespace CampusInsights.Api.Metrics;

/// <summary>AST-001 for one scope: the growth, and how many properties were in the same-store cohort and how many were left out because they have no NOI in both periods.</summary>
public sealed record NoiGrowthResult(MetricValue Growth, int SameStoreProperties, int LeftOutProperties);

/// <summary>
/// AST-001 NOI growth, pure. The cohort is the properties with a NOI in both the current period and the same months a year earlier (same-store); growth is the ratio of sums over that
/// cohort, <c>(sum current NOI - sum prior NOI) / ABS(sum prior NOI)</c>, never an average of property growth rates. Not adjusted for ownership share or acquisitions.
/// </summary>
public static class AssetGrowth
{
    /// <summary>
    /// Each property's own same-store growth, the same ratio as the portfolio's. Only a property with actual lines in as many months of both periods is compared, so a building
    /// that opened part way through the earlier one is left out; so is one whose earlier NOI was not above zero.
    /// </summary>
    public static IReadOnlyDictionary<Guid, decimal> ByProperty(FinanceResult current, FinanceResult prior)
    {
        var months = (prior.PropertyAccounts ?? []).ToDictionary(p => p.Property.PropertyId, p => p.Months);
        var complete = (current.PropertyAccounts ?? []).Where(p => p.Months > 0 && months.GetValueOrDefault(p.Property.PropertyId) == p.Months).Select(p => p.Property.PropertyId).ToHashSet();
        var before = prior.Properties.Where(p => p.HasData && p.Noi.Value > 0m).ToDictionary(p => p.Property.PropertyId, p => p.Noi.Value!.Value);
        return current.Properties.Where(p => p.HasData && p.Noi.HasValue && complete.Contains(p.Property.PropertyId) && before.ContainsKey(p.Property.PropertyId))
            .ToDictionary(p => p.Property.PropertyId, p => (p.Noi.Value!.Value - before[p.Property.PropertyId]) / before[p.Property.PropertyId]);
    }

    public static NoiGrowthResult NoiGrowth(IEnumerable<FinancePropertyResult> current, IEnumerable<FinancePropertyResult> prior)
    {
        var now = current.Where(p => p.HasData && p.Noi.HasValue).ToDictionary(p => p.Property.PropertyId, p => p.Noi.Value!.Value);
        var before = prior.Where(p => p.HasData && p.Noi.HasValue).ToDictionary(p => p.Property.PropertyId, p => p.Noi.Value!.Value);
        var cohort = now.Keys.Where(before.ContainsKey).ToList();
        var leftOut = now.Keys.Union(before.Keys).Count() - cohort.Count;
        if (cohort.Count == 0) return new NoiGrowthResult(MetricValue.Unavailable(MetricRegistry.NoiGrowth, UnavailableReason.NoData), 0, leftOut);
        var currentSum = cohort.Sum(id => now[id]);
        var priorSum = cohort.Sum(id => before[id]);
        return new NoiGrowthResult(MetricValue.Ratio(MetricRegistry.NoiGrowth, currentSum - priorSum, Math.Abs(priorSum)), cohort.Count, leftOut);
    }
}
