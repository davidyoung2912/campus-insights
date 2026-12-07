namespace CampusInsights.Api.Metrics;

/// <summary>Untuned starting values for the forecast measures (listed in <c>docs/kpi-fixtures.md</c> section 13c).</summary>
public static class ForecastParameters
{
    /// <summary>FIN-014 projects the average of this many months, ending at the period end.</summary>
    public const int RunRateMonths = 3;
}

/// <summary>
/// FIN-014 expense run rate and the forecast-quality measures FIN-016, 017 and 018 for one scope and period. The forecast is the latest version, not one frozen at a fixed horizon, so the
/// accuracy it shows is flattering; every answer says so.
/// </summary>
public sealed record FinanceForecastMetrics(MetricValue ExpenseRunRate, MetricValue ForecastAccuracy, MetricValue ForecastBias, MetricValue ActualizedShare, int RunRateMonths,
    int RemainingMonths, int ComparedMonths, int ComparedPropertyMonths);

/// <summary>Pure arithmetic over the lines and months the finance service already holds. A ratio of sums, never an average of property errors.</summary>
public static class FinanceForecastCalculator
{
    private static bool IsFinal(string? status) => status is PeriodStatuses.Closed or PeriodStatuses.Restated;

    public static FinanceForecastMetrics Compute(DateOnly toMonth, IReadOnlyList<FinanceLine> actuals, IReadOnlyList<FinanceLine> forecast, IReadOnlyList<FinanceMonth> months)
    {
        var remaining = 12 - toMonth.Month;
        var finalMonths = months.Where(m => IsFinal(m.StatusCode)).Select(m => m.MonthStart).ToHashSet();

        // Property-months with both an actual and a forecast NOI, in closed months only.
        var actualBy = actuals.GroupBy(l => (l.PropertyId, l.MonthStart)).ToDictionary(g => g.Key, g => FinanceCalculator.Totals(g));
        var forecastBy = forecast.GroupBy(l => (l.PropertyId, l.MonthStart)).ToDictionary(g => g.Key, g => FinanceCalculator.Totals(g));
        decimal absError = 0m, signedError = 0m, absActual = 0m;
        var pairs = 0;
        var comparedMonths = new HashSet<DateOnly>();
        foreach (var (key, a) in actualBy)
        {
            if (!finalMonths.Contains(key.MonthStart) || !a.HasRows || !forecastBy.TryGetValue(key, out var f) || !f.HasRows) continue;
            pairs++;
            comparedMonths.Add(key.MonthStart);
            absError += Math.Abs(a.Noi - f.Noi);
            signedError += f.Noi - a.Noi;
            absActual += Math.Abs(a.Noi);
        }
        var accuracy = pairs == 0 ? MetricValue.Unavailable(MetricRegistry.ForecastAccuracy, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.ForecastAccuracy, absError, absActual);
        var bias = pairs == 0 ? MetricValue.Unavailable(MetricRegistry.ForecastBias, UnavailableReason.NoData) : MetricValue.Ratio(MetricRegistry.ForecastBias, signedError, absActual);

        // Actualized share: of the months that have a forecast, how many have closed actuals.
        var forecastMonths = forecast.GroupBy(l => l.MonthStart).Where(g => FinanceCalculator.Totals(g).HasRows).Select(g => g.Key).ToList();
        var actualized = forecastMonths.Count(m => finalMonths.Contains(m) && actuals.Any(l => l.MonthStart == m && FinanceCalculator.Totals(actuals.Where(x => x.MonthStart == m)).HasRows));
        var share = forecastMonths.Count == 0
            ? MetricValue.Unavailable(MetricRegistry.ActualizedForecastShare, UnavailableReason.NoData)
            : MetricValue.Ratio(MetricRegistry.ActualizedForecastShare, actualized, forecastMonths.Count);

        return new FinanceForecastMetrics(RunRate(toMonth, months), accuracy, bias, share, ForecastParameters.RunRateMonths, remaining, comparedMonths.Count, pairs);
    }

    /// <summary>The average monthly operating expenses of the last <see cref="ForecastParameters.RunRateMonths"/> months ending at <paramref name="toMonth"/>, times the months left in the calendar year.</summary>
    public static MetricValue RunRate(DateOnly toMonth, IReadOnlyList<FinanceMonth> months)
    {
        var count = ForecastParameters.RunRateMonths;
        decimal sum = 0m;
        for (var i = 0; i < count; i++)
        {
            var month = toMonth.AddMonths(-i);
            var found = months.FirstOrDefault(m => m.MonthStart == month);
            if (found?.Expenses is not { } expenses) return MetricValue.Unavailable(MetricRegistry.ExpenseRunRate, UnavailableReason.NoData);
            sum += expenses;
        }
        var remaining = 12 - toMonth.Month;
        return new MetricValue(MetricRegistry.ExpenseRunRate, sum / count * remaining, sum, count);
    }
}
