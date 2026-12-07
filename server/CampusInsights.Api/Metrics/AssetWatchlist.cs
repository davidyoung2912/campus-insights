namespace CampusInsights.Api.Metrics;

/// <summary>Untuned starting values for the asset watchlist (listed in <c>docs/kpi-fixtures.md</c> section 15).</summary>
public static class AssetParameters
{
    /// <summary>A property is on the watchlist when its NOI is more than this share below budget (0.05 = 5%).</summary>
    public const decimal NoiShortfall = 0.05m;
}

public sealed record WatchlistEntry(FinanceProperty Property, IReadOnlyList<string> Reasons, MetricValue Noi, MetricValue NoiVsBudgetPercent, decimal? NoiVsBudgetAmount);

/// <summary>
/// The asset watchlist rule. Pure: it reads the finance results the service already computed and applies two tests, so no number is recalculated here. A property without data is not judged
/// (it is counted, never treated as on or off the list); a budget variance without a value (no budget) is not a shortfall.
/// </summary>
public static class AssetWatchlist
{
    public const string NoiBelowBudget = "NOI_BELOW_BUDGET";
    public const string NegativeNoi = "NEGATIVE_NOI";

    public static IReadOnlyList<WatchlistEntry> Evaluate(IEnumerable<FinancePropertyResult> properties, decimal shortfall = AssetParameters.NoiShortfall)
    {
        var list = new List<WatchlistEntry>();
        foreach (var p in properties.Where(p => p.HasData))
        {
            var reasons = new List<string>();
            if (p.NoiVsBudget.Percent.Value is { } pct && pct < -shortfall) reasons.Add(NoiBelowBudget);
            if (p.Noi.Value is < 0) reasons.Add(NegativeNoi);
            if (reasons.Count > 0) list.Add(new WatchlistEntry(p.Property, reasons, p.Noi, p.NoiVsBudget.Percent, p.NoiVsBudget.Amount));
        }
        // Worst first: the largest shortfall, properties without a budget comparison last, then by name for a stable order.
        return list.OrderBy(e => e.NoiVsBudgetPercent.Value ?? decimal.MaxValue).ThenBy(e => e.Property.PropertyName, StringComparer.Ordinal).ToList();
    }
}
