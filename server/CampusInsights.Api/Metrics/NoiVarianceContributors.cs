namespace CampusInsights.Api.Metrics;

/// <summary>
/// Starting values for the NOI-against-budget read (Phase 27 C8d). <b>Untuned</b> (docs/kpi-fixtures.md section 28j): a property whose budget NOI for the month is below this is left out of the
/// comparison, because a percent of a small budget says nothing; the same number is the monitor's floor.
/// </summary>
public static class NoiVarianceDefaults
{
    public const decimal MinimumBudgetNoi = 50000m;
    /// <summary>The most properties and the most bridge steps named as contributors.</summary>
    public const int MaxContributors = 3;
    public const int MaxDrivers = 2;
    public const string Basis = "Net operating income is revenue less concessions less operating expenses, on the approved account mapping, for the last complete month. The bridge steps are account categories and add up to the NOI variance; a property is compared with its own approved budget.";
}

/// <summary>One property's NOI for the month, actual and budget, in the scope's currency. No ledger line and no person.</summary>
public sealed record NoiCase(Guid PropertyId, string PropertyCode, string PropertyName, decimal ActualNoi, decimal BudgetNoi);

/// <summary>
/// One property's part of the NOI shortfall. <c>Shortfall</c> is budget NOI less actual NOI (positive when behind); <c>Percent</c> is that over its own budget NOI; <c>Share</c> is its part of the
/// scope's total shortfall (a ratio of sums). A measured difference from budget, never a cause.
/// </summary>
public sealed record NoiContributor(Guid PropertyId, string PropertyCode, string PropertyName, decimal ActualNoi, decimal BudgetNoi, decimal Shortfall, decimal Percent, decimal Share);

/// <summary>
/// <c>ScopeVariance</c> is actual NOI less budget NOI over every counted property (positive is ahead). <c>Contributors</c> are the counted properties behind their budget, largest shortfall first.
/// <c>Drivers</c> are the bridge's category steps that lowered NOI, largest first. <c>Excluded</c> lists properties whose budget NOI is under the floor (unknown, never zero).
/// </summary>
public sealed record NoiVarianceResult(decimal? ScopeVariance, decimal ScopeBudget, decimal ScopeActual, int Counted, decimal TotalShortfall, IReadOnlyList<NoiContributor> Contributors,
    IReadOnlyList<BridgeStep> Drivers, IReadOnlyList<string> Excluded)
{
    /// <summary>Gains less shortfalls less the scope variance: zero, because every counted property is measured against its own budget and the scope is their sum.</summary>
    public decimal Unexplained { get; init; }
}

/// <summary>Splits the NOI shortfall against budget by property and names the category steps that lowered it. Pure; the bridge itself comes from <see cref="FinanceCalculator.Bridge"/>.</summary>
public static class NoiVarianceCalculator
{
    public static NoiVarianceResult Calculate(IEnumerable<NoiCase> cases, IEnumerable<BridgeStep> steps, decimal minimumBudget = NoiVarianceDefaults.MinimumBudgetNoi)
    {
        var all = cases.ToList();
        var excluded = all.Where(c => c.BudgetNoi < minimumBudget).Select(c => c.PropertyCode).Order(StringComparer.Ordinal).ToList();
        var counted = all.Where(c => c.BudgetNoi >= minimumBudget).ToList();
        var drivers = steps.Where(s => s.NoiImpact < 0m).OrderBy(s => s.NoiImpact).ThenBy(s => s.Label, StringComparer.Ordinal).ToList();
        if (counted.Count == 0) return new NoiVarianceResult(null, 0m, 0m, 0, 0m, [], drivers, excluded);

        decimal budget = counted.Sum(c => c.BudgetNoi), actual = counted.Sum(c => c.ActualNoi);
        var behind = counted.Where(c => c.BudgetNoi - c.ActualNoi > 0m).ToList();
        var total = behind.Sum(c => c.BudgetNoi - c.ActualNoi);
        var gains = counted.Where(c => c.ActualNoi - c.BudgetNoi > 0m).Sum(c => c.ActualNoi - c.BudgetNoi);
        var list = behind.OrderByDescending(c => c.BudgetNoi - c.ActualNoi).ThenBy(c => c.PropertyCode, StringComparer.Ordinal)
            .Select(c => new NoiContributor(c.PropertyId, c.PropertyCode, c.PropertyName, c.ActualNoi, c.BudgetNoi, c.BudgetNoi - c.ActualNoi, (c.BudgetNoi - c.ActualNoi) / c.BudgetNoi, (c.BudgetNoi - c.ActualNoi) / total)).ToList();
        return new NoiVarianceResult(actual - budget, budget, actual, counted.Count, total, list, drivers, excluded) { Unexplained = (actual - budget) - (gains - total) };
    }
}
