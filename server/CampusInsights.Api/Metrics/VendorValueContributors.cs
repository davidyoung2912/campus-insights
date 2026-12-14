namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the vendor-value read (Phase 27 C8f). <b>Untuned</b> (docs/kpi-fixtures.md section 28l): a vendor with fewer completed work orders than this is left out of the
/// comparison, because a cost or an on-time rate over a handful of jobs says nothing.
/// </summary>
public static class VendorValueDefaults
{
    public const int MinimumCompleted = 10;
    /// <summary>The most vendors named as contributors.</summary>
    public const int MaxContributors = 3;
    public const string Basis = "Cost is the actual cost of completed work orders over the number completed, and on time is the share completed within the priority's target; both for the vendors counted, as ratios of sums. Work orders differ in size and trade, so a dearer vendor may be doing harder work.";
}

/// <summary>One vendor over the period, reduced to totals. No work order, unit or person is carried.</summary>
public sealed record VendorCase(string Code, string Name, string Category, decimal Spend, int Completed, int OnTime);

/// <summary>
/// A vendor whose cost per completed work order is above the scope's and whose on-time share is below it. <c>ExcessSpend</c> is the spend above what the scope's cost would give the same
/// number of work orders; <c>MissedOnTime</c> is the on-time completions the scope's rate would give less the vendor's. Both are measured differences, not causes.
/// </summary>
public sealed record VendorContributor(string Code, string Name, string Category, decimal Spend, int Completed, int OnTime, decimal CostPerWorkOrder, decimal OnTimeRate, decimal ExcessSpend, decimal MissedOnTime);

public sealed record VendorValueResult(decimal? ScopeCostPerWorkOrder, decimal? ScopeOnTime, decimal Spend, int Completed, int Counted, IReadOnlyList<VendorContributor> Contributors, IReadOnlyList<string> Excluded)
{
    /// <summary>Excess spend of every counted vendor added up: zero up to rounding.</summary>
    public decimal Unexplained { get; init; }
}

/// <summary>Finds the vendors that cost more per work order and finish fewer on time than the vendors as a whole. Pure.</summary>
public static class VendorValueCalculator
{
    public static VendorValueResult Calculate(IEnumerable<VendorCase> cases, int minimumCompleted = VendorValueDefaults.MinimumCompleted)
    {
        var all = cases.Where(v => v.Completed > 0).ToList();
        var excluded = all.Where(v => v.Completed < minimumCompleted || v.Spend <= 0m).Select(v => v.Name).Order(StringComparer.Ordinal).ToList();
        var counted = all.Where(v => v.Completed >= minimumCompleted && v.Spend > 0m).ToList();
        if (counted.Count == 0) return new VendorValueResult(null, null, 0m, 0, 0, [], excluded);

        var spend = counted.Sum(v => v.Spend);
        int completed = counted.Sum(v => v.Completed), onTime = counted.Sum(v => v.OnTime);
        var scopeCost = spend / completed;
        var scopeOnTime = (decimal)onTime / completed;
        var list = counted.Select(v => new VendorContributor(v.Code, v.Name, v.Category, v.Spend, v.Completed, v.OnTime, v.Spend / v.Completed, (decimal)v.OnTime / v.Completed,
            v.Spend - v.Completed * scopeCost, v.Completed * scopeOnTime - v.OnTime)).ToList();
        var worse = list.Where(v => v.CostPerWorkOrder > scopeCost && v.OnTimeRate < scopeOnTime).OrderByDescending(v => v.ExcessSpend).ThenBy(v => v.Code, StringComparer.Ordinal).ToList();
        return new VendorValueResult(scopeCost, scopeOnTime, spend, completed, counted.Count, worse, excluded) { Unexplained = Math.Round(list.Sum(v => v.ExcessSpend), 8) };
    }
}
