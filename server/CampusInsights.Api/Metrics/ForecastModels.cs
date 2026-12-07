namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the baseline forecasts (FCT-001..003). UNTUNED; listed in docs/kpi-fixtures.md section 23.</summary>
public static class BaselineParameters
{
    /// <summary>Months of horizon a baseline occupancy forecast may ask for.</summary>
    public const int MaxHorizonMonths = 12;

    public const int DefaultHorizonMonths = 6;

    /// <summary>The seasonal baseline compares a month with the same month this many months earlier.</summary>
    public const int SeasonMonths = 12;

    /// <summary>Backtests re-forecast 1..this many months ahead from every past origin that has the history to do it.</summary>
    public const int BacktestHorizons = 6;

    public const string PaceBasis =
        "Pace-ratio baseline: this term's net leased beds at today's milestone, scaled by how much earlier terms grew from the same milestone to term start (sum of their final beds over sum of their beds at the milestone). " +
        "The range runs from the lowest to the highest of the earlier terms' implied results. A baseline, not a fitted model: it assumes this term behaves like the earlier ones.";

    public const string OccupancyBasis =
        "Seasonal baseline with drift: a month is forecast as the same month a year earlier plus the change in occupancy between the latest month and the same month a year before it. " +
        "The range is the largest miss of the same method at that horizon in the past (a backtest). Monthly snapshots, ratio of sums across the properties in scope.";

    public const string Hypothetical = "HYPOTHETICAL: a what-if on a baseline, not a forecast and not a commitment.";
}

/// <summary>One milestone of a term's leasing pace, summed over the properties in scope.</summary>
public sealed record ForecastPacePoint(int DaysBefore, decimal Net, decimal Target);

/// <summary>A term's pace curve for the scope: <see cref="TermStart"/> and the milestones known on the as-of date (all of them for a finished term).</summary>
public sealed record PaceSeries(string YearCode, DateOnly TermStart, IReadOnlyList<ForecastPacePoint> Points);

public sealed record BacktestPoint(string Label, decimal Predicted, decimal Actual);

/// <summary>Weighted absolute percentage error and bias of past predictions: both are ratios of sums, and neither has a value when the actuals sum to 0.</summary>
public sealed record BacktestSummary(IReadOnlyList<BacktestPoint> Points, decimal? Wape, decimal? Bias)
{
    public int Count => Points.Count;

    public static BacktestSummary From(IReadOnlyList<BacktestPoint> points)
    {
        var actual = points.Sum(p => p.Actual);
        return actual == 0m || points.Count == 0
            ? new BacktestSummary(points, null, null)
            : new BacktestSummary(points, points.Sum(p => Math.Abs(p.Predicted - p.Actual)) / actual, points.Sum(p => p.Predicted - p.Actual) / actual);
    }
}

/// <summary>
/// The leasing-pace forecast of net leased beds at term start. <see cref="Low"/> and <see cref="High"/> are absent with fewer than two earlier terms.
/// <see cref="Reason"/> says why there is no forecast (never a 0).
/// </summary>
public sealed record PaceForecast(string YearCode, DateOnly TermStart, int DaysBefore, decimal CurrentNet, decimal Target, decimal? ForecastNet, decimal? Low, decimal? High, decimal? ForecastRate,
    decimal? CurrentRate, int HistoryTerms, UnavailableReason? Reason, BacktestSummary Backtest);

/// <summary>Pace-ratio baseline (FCT-001). Pure: every number comes from the series it is given.</summary>
public static class LeasingPaceForecaster
{
    private sealed record Match(PaceSeries Year, ForecastPacePoint At, ForecastPacePoint Final);

    public static PaceForecast Forecast(PaceSeries current, IReadOnlyList<PaceSeries> history)
    {
        var now = current.Points.OrderBy(p => p.DaysBefore).FirstOrDefault();
        if (now is null)
            return new PaceForecast(current.YearCode, current.TermStart, 0, 0, 0, null, null, null, null, null, 0, UnavailableReason.NoData, BacktestSummary.From([]));

        var matches = Matches(history, now.DaysBefore);
        var backtest = Backtest(matches);
        decimal? currentRate = now.Target > 0 ? now.Net / now.Target : null;

        if (now.DaysBefore == 0)
            return new PaceForecast(current.YearCode, current.TermStart, 0, now.Net, now.Target, now.Net, now.Net, now.Net, currentRate, currentRate, matches.Count, null, backtest);
        if (matches.Count == 0)
            return new PaceForecast(current.YearCode, current.TermStart, now.DaysBefore, now.Net, now.Target, null, null, null, null, currentRate, 0, UnavailableReason.NoData, backtest);

        var forecast = now.Net * matches.Sum(m => m.Final.Net) / matches.Sum(m => m.At.Net);
        decimal? low = null, high = null;
        if (matches.Count >= 2)
        {
            var implied = matches.Select(m => now.Net * m.Final.Net / m.At.Net).ToList();
            low = Math.Min(implied.Min(), forecast);
            high = Math.Max(implied.Max(), forecast);
        }
        decimal? rate = now.Target > 0 ? forecast / now.Target : null;
        return new PaceForecast(current.YearCode, current.TermStart, now.DaysBefore, now.Net, now.Target, forecast, low, high, rate, currentRate, matches.Count, null, backtest);
    }

    /// <summary>Earlier terms with a point at exactly this milestone (never the nearest) and a term-start point, and a positive base to scale from.</summary>
    private static List<Match> Matches(IReadOnlyList<PaceSeries> history, int daysBefore) =>
        history.Select(h => new Match(h, h.Points.FirstOrDefault(p => p.DaysBefore == daysBefore)!, h.Points.FirstOrDefault(p => p.DaysBefore == 0)!))
            .Where(m => m.At is not null && m.Final is not null && m.At.Net > 0)
            .OrderBy(m => m.Year.TermStart).ToList();

    /// <summary>Leave one earlier term out, forecast it from the others at the same milestone, compare with what it did.</summary>
    private static BacktestSummary Backtest(IReadOnlyList<Match> matches)
    {
        var points = new List<BacktestPoint>();
        foreach (var held in matches)
        {
            var others = matches.Where(m => m != held).ToList();
            if (others.Count == 0) continue;
            var predicted = held.At.Net * others.Sum(m => m.Final.Net) / others.Sum(m => m.At.Net);
            points.Add(new BacktestPoint(held.Year.YearCode, predicted, held.Final.Net));
        }
        return BacktestSummary.From(points);
    }
}

/// <summary>One month of operating snapshots, summed over the properties in scope.</summary>
public sealed record OccMonth(DateOnly Month, decimal Occupied, decimal Rentable);

public sealed record OccForecastMonth(DateOnly Month, int Horizon, decimal? Rate, decimal? Low, decimal? High, UnavailableReason? Reason);

public sealed record OccupancyForecast(DateOnly? LatestMonth, decimal? LatestRate, IReadOnlyList<OccForecastMonth> Months, BacktestSummary Backtest);

/// <summary>Seasonal baseline with drift (FCT-002). Months are keyed by their first day. Pure.</summary>
public static class OccupancyForecaster
{
    public static DateOnly MonthOf(DateOnly d) => new(d.Year, d.Month, 1);

    public static OccupancyForecast Forecast(IReadOnlyList<OccMonth> series, int horizonMonths)
    {
        var rates = series.Where(m => m.Rentable > 0).GroupBy(m => MonthOf(m.Month)).ToDictionary(g => g.Key, g => g.Sum(m => m.Occupied) / g.Sum(m => m.Rentable));
        if (rates.Count == 0) return new OccupancyForecast(null, null, [], BacktestSummary.From([]));
        var latest = rates.Keys.Max();
        var backtest = Backtest(rates, latest, out var maxMiss);
        var months = new List<OccForecastMonth>();
        for (var h = 1; h <= horizonMonths; h++)
        {
            var target = latest.AddMonths(h);
            var f = Predict(rates, latest, target);
            if (f is null) { months.Add(new OccForecastMonth(target, h, null, null, null, UnavailableReason.NoData)); continue; }
            decimal? low = null, high = null;
            if (maxMiss.TryGetValue(Math.Min(h, BaselineParameters.BacktestHorizons), out var miss))
            {
                low = Math.Max(0m, f.Value - miss);
                high = Math.Min(1m, f.Value + miss);
            }
            months.Add(new OccForecastMonth(target, h, f, low, high, null));
        }
        return new OccupancyForecast(latest, rates[latest], months, backtest);
    }

    /// <summary>Same month a year earlier plus the latest year-on-year change, held between 0 and 1. No value when a needed month is missing.</summary>
    public static decimal? Predict(IReadOnlyDictionary<DateOnly, decimal> rates, DateOnly origin, DateOnly target)
    {
        var s = BaselineParameters.SeasonMonths;
        if (!rates.TryGetValue(origin, out var now) || !rates.TryGetValue(origin.AddMonths(-s), out var before) || !rates.TryGetValue(target.AddMonths(-s), out var seasonal)) return null;
        return Math.Clamp(seasonal + (now - before), 0m, 1m);
    }

    private static BacktestSummary Backtest(IReadOnlyDictionary<DateOnly, decimal> rates, DateOnly latest, out Dictionary<int, decimal> maxMiss)
    {
        maxMiss = [];
        var points = new List<BacktestPoint>();
        foreach (var origin in rates.Keys.Where(o => o < latest).Order())
            for (var h = 1; h <= BaselineParameters.BacktestHorizons; h++)
            {
                var target = origin.AddMonths(h);
                if (target > latest || !rates.TryGetValue(target, out var actual)) continue;
                if (Predict(rates, origin, target) is not { } predicted) continue;
                points.Add(new BacktestPoint($"{origin:yyyy-MM}+{h}", predicted, actual));
                var miss = Math.Abs(predicted - actual);
                maxMiss[h] = maxMiss.TryGetValue(h, out var m) ? Math.Max(m, miss) : miss;
            }
        return BacktestSummary.From(points);
    }
}
