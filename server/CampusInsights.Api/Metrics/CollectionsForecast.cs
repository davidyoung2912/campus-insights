using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Untuned starting values for the collections forecast (listed in <c>docs/kpi-fixtures.md</c> section 26).</summary>
public static class CollectionsParameters
{
    /// <summary>Closed months of cash history read.</summary>
    public const int HistoryMonths = 6;
    /// <summary>Months averaged for the baseline and for each backtest step.</summary>
    public const int WindowMonths = 3;
    /// <summary>The fewest history months with any cash applied before a forecast is given.</summary>
    public const int MinMonthsWithData = 3;
    public const int DefaultHorizon = 3;
    public const int MaxHorizon = 6;
}

public sealed record CollectionsPoint(DateOnly Month, decimal Net, bool HasData);
public sealed record CollectionsForecastMonth(DateOnly Month, decimal Amount);
public sealed record CollectionsBacktest(DateOnly Month, decimal Predicted, decimal Actual);

/// <summary>The forecast of one scope: a flat trailing average of net cash received, its backtest, and the receivables context. A value is null when it cannot be computed honestly.</summary>
public sealed record CollectionsForecastResult(DateOnly AsOf, string CurrencyCode, IReadOnlyList<CollectionsPoint> History, decimal? BaselineMonthly, IReadOnlyList<CollectionsForecastMonth> Forecast,
    IReadOnlyList<CollectionsBacktest> Backtests, decimal? Wape, decimal OpenReceivables, decimal PastDueReceivables, decimal? PastDueShare, int PropertiesInScope, int PropertiesWithData,
    MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings, string MetricDefinitionVersion)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

/// <summary>
/// Pure collections arithmetic. The baseline is the average of net received (receipts less reversals) over the last <see cref="CollectionsParameters.WindowMonths"/> closed months, a ratio of sums over
/// months; a month with no application counts as nothing received. The backtest predicts each earlier month from the window before it, and the error is WAPE, the sum of absolute errors over the sum of actuals.
/// Fewer than <see cref="CollectionsParameters.MinMonthsWithData"/> months with cash gives no forecast.
/// </summary>
public static class CollectionsCalculator
{
    public static IReadOnlyList<CollectionsPoint> History(DateOnly lastClosedMonth, IReadOnlyList<CashApplicationRow> rows)
    {
        var points = new List<CollectionsPoint>();
        for (var i = CollectionsParameters.HistoryMonths - 1; i >= 0; i--)
        {
            var m = lastClosedMonth.AddMonths(-i);
            var t = CashApplicationCalculator.Totals(rows.Where(r => r.MonthStart == m));
            points.Add(new CollectionsPoint(m, t.NetReceived, t.Entries > 0));
        }
        return points;
    }

    private static decimal Mean(IEnumerable<CollectionsPoint> window) => window.Sum(p => p.Net) / CollectionsParameters.WindowMonths;

    public static decimal? Baseline(IReadOnlyList<CollectionsPoint> history)
    {
        if (history.Count(p => p.HasData) < CollectionsParameters.MinMonthsWithData || history.Count < CollectionsParameters.WindowMonths) return null;
        return Mean(history.TakeLast(CollectionsParameters.WindowMonths));
    }

    public static IReadOnlyList<CollectionsForecastMonth> Project(DateOnly lastClosedMonth, decimal? baseline, int horizon) =>
        baseline is not { } b ? [] : Enumerable.Range(1, horizon).Select(i => new CollectionsForecastMonth(lastClosedMonth.AddMonths(i), Math.Round(b, 2))).ToList();

    public static IReadOnlyList<CollectionsBacktest> Backtest(IReadOnlyList<CollectionsPoint> history)
    {
        var list = new List<CollectionsBacktest>();
        for (var i = CollectionsParameters.WindowMonths; i < history.Count; i++)
            list.Add(new CollectionsBacktest(history[i].Month, Math.Round(Mean(history.Skip(i - CollectionsParameters.WindowMonths).Take(CollectionsParameters.WindowMonths)), 2), history[i].Net));
        return list;
    }

    public static decimal? Wape(IReadOnlyList<CollectionsBacktest> backtests)
    {
        var actual = backtests.Sum(b => Math.Abs(b.Actual));
        return backtests.Count == 0 || actual == 0 ? null : Math.Round(backtests.Sum(b => Math.Abs(b.Predicted - b.Actual)) / actual, 4);
    }

    /// <summary>Past due as a share of open receivables (a ratio of sums); no open balance gives no value.</summary>
    public static decimal? PastDueShare(decimal open, decimal pastDue) => open == 0 ? null : Math.Round(pastDue / open, 4);

    public static int ClampHorizon(int? requested) => requested is null ? CollectionsParameters.DefaultHorizon
        : requested is < 1 or > CollectionsParameters.MaxHorizon ? throw ApiException.Invalid($"horizon must be between 1 and {CollectionsParameters.MaxHorizon} months.") : requested.Value;
}

public interface ICollectionsForecastService
{
    Task<CollectionsForecastResult> ForecastAsync(long userKey, DateOnly asOf, int horizon, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>Reads closed-month cash through the scoped store and the latest receivables, then qualifies the result like the other finance reads. One currency per answer; nothing is converted.</summary>
public sealed class CollectionsForecastService(ICashApplicationStore cash, IFinanceStore finance, IReferenceStore reference, IClock clock) : ICollectionsForecastService
{
    private const string Dataset = "FINANCIAL_ACTUALS";

    public async Task<CollectionsForecastResult> ForecastAsync(long userKey, DateOnly asOf, int horizon, OccupancyFilter filter, CancellationToken ct)
    {
        var lastClosed = new DateOnly(asOf.Year, asOf.Month, 1).AddMonths(-1);
        var from = lastClosed.AddMonths(-(CollectionsParameters.HistoryMonths - 1));
        var facts = await cash.CashAsync(userKey, clock.UtcNow, from, lastClosed, filter, ct);
        var receivables = await finance.ReceivablesAsync(userKey, clock.UtcNow, asOf, filter, ct);
        var freshness = await reference.FreshnessAsync(Dataset, ct);

        var currency = facts.Rows.GroupBy(r => r.CurrencyCode).OrderByDescending(g => g.Sum(r => r.Entries)).Select(g => g.Key).FirstOrDefault()
            ?? receivables.Rows.Select(r => r.CurrencyCode).FirstOrDefault() ?? "USD";
        var rows = facts.Rows.Where(r => r.CurrencyCode == currency).ToList();
        var ar = receivables.Rows.Where(r => r.CurrencyCode == currency).ToList();
        var open = ar.Sum(r => r.OpenBalance);
        var pastDue = ar.Sum(r => r.PastDueBalance);

        var history = CollectionsCalculator.History(lastClosed, rows);
        var baseline = CollectionsCalculator.Baseline(history);
        var backtests = CollectionsCalculator.Backtest(history);
        var inScope = facts.Properties.Count;
        var withData = rows.Select(r => r.PropertyId).Distinct().Count();

        var warnings = new List<string>
        {
            "The forecast is the average net cash received over the last three closed months, held flat. It does not model seasonality, move-ins or the aging of receivables.",
            "History is cash as posted. The ledger has no approval flag, so no entry is excluded.",
        };
        if (rows.Count < facts.Rows.Count) warnings.Add($"{facts.Rows.Count - rows.Count} cash application sums in a currency other than {currency} are not included; nothing is converted.");
        if (baseline is null) warnings.Add($"Fewer than {CollectionsParameters.MinMonthsWithData} of the last {CollectionsParameters.HistoryMonths} closed months have any cash applied, so there is no forecast.");
        if (withData < inScope) warnings.Add($"{inScope - withData} of {inScope} properties have no cash applied in the history and are not in the figures.");
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.SyntheticCertified, freshness.Status, inScope, withData, 0));
        return new CollectionsForecastResult(asOf, currency, history, baseline, CollectionsCalculator.Project(lastClosed, baseline, horizon), backtests, CollectionsCalculator.Wape(backtests), open, pastDue,
            CollectionsCalculator.PastDueShare(open, pastDue), inScope, withData, status, freshness, warnings, MetricRegistry.Version);
    }
}
