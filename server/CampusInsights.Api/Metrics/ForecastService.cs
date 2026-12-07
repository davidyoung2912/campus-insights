using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

public sealed record PaceForecastResult(string TermTypeCode, PaceForecast? Forecast, IReadOnlyList<ScopedProperty> Properties, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public sealed record OccupancyForecastResult(OccupancyForecast Forecast, int HorizonMonths, IReadOnlyList<ScopedProperty> Properties, MetricStatus Status, DataFreshness Freshness, IReadOnlyList<string> Warnings)
{
    public AnalyticsQuality Quality => new(Status, Freshness, Warnings);
}

public interface IForecastService
{
    Task<PaceForecastResult> PaceAsync(long userKey, DateOnly asOf, string termTypeCode, OccupancyFilter filter, CancellationToken ct);

    Task<OccupancyForecastResult> OccupancyAsync(long userKey, DateOnly asOf, int horizonMonths, OccupancyFilter filter, CancellationToken ct);
}

/// <summary>
/// Baseline forecasts for the caller's scope. The arithmetic is in <see cref="LeasingPaceForecaster"/> and <see cref="OccupancyForecaster"/>; this class chooses which term is "current",
/// reads the history through the scope join and says what the result is (a baseline, until a version of it is published).
/// </summary>
public sealed class ForecastService(IForecastStore store, IReferenceStore reference, IClock clock) : IForecastService
{
    /// <summary>Years of operating snapshots read for the occupancy baseline.</summary>
    public const int OccupancyHistoryYears = 5;

    public async Task<PaceForecastResult> PaceAsync(long userKey, DateOnly asOf, string termTypeCode, OccupancyFilter filter, CancellationToken ct)
    {
        var history = await store.PaceHistoryAsync(userKey, clock.UtcNow, asOf, termTypeCode, filter, ct);
        var freshness = await reference.FreshnessAsync("LEASING", ct);
        var series = history.Rows.GroupBy(r => (r.YearCode, r.TermStart))
            .Select(g => new PaceSeries(g.Key.YearCode, g.Key.TermStart, g.Select(r => new ForecastPacePoint(r.DaysBefore, r.Net, r.Target)).ToList()))
            .OrderBy(s => s.TermStart).ToList();
        var current = series.FirstOrDefault(s => s.TermStart > asOf);
        var warnings = new List<string> { BaselineParameters.PaceBasis };
        PaceForecast? forecast = null;
        if (current is null) warnings.Add("No upcoming term has a pace snapshot on or before the as-of date, so there is nothing to forecast.");
        else
        {
            var earlier = series.Where(s => s.TermStart <= asOf).ToList();
            forecast = LeasingPaceForecaster.Forecast(current, earlier);
            if (forecast.HistoryTerms < 2) warnings.Add("Fewer than two earlier terms have this milestone, so there is no range.");
            if (forecast.Backtest.Count == 0) warnings.Add("There is not enough history to backtest this baseline.");
        }
        var inScope = history.Properties.Count;
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.Illustrative, freshness.Status, inScope, forecast?.ForecastNet is null ? 0 : inScope, 0));
        return new PaceForecastResult(termTypeCode, forecast, history.Properties, status, freshness, warnings);
    }

    public async Task<OccupancyForecastResult> OccupancyAsync(long userKey, DateOnly asOf, int horizonMonths, OccupancyFilter filter, CancellationToken ct)
    {
        if (horizonMonths < 1 || horizonMonths > BaselineParameters.MaxHorizonMonths) throw ApiException.Invalid($"horizonMonths must be 1 to {BaselineParameters.MaxHorizonMonths}.");
        var history = await store.OccupancyHistoryAsync(userKey, clock.UtcNow, asOf, OccupancyHistoryYears, filter, ct);
        var freshness = await reference.FreshnessAsync("LEASING", ct);
        var forecast = OccupancyForecaster.Forecast(history.Rows.Select(r => new OccMonth(r.Month, r.Occupied, r.Rentable)).ToList(), horizonMonths);
        var warnings = new List<string> { BaselineParameters.OccupancyBasis };
        var missing = forecast.Months.Count(m => m.Rate is null);
        if (forecast.LatestMonth is null) warnings.Add("There are no operating snapshots in scope on or before the as-of date.");
        else if (missing > 0) warnings.Add($"{missing} of {forecast.Months.Count} months have no forecast: the same month a year earlier is not in the history.");
        if (forecast.Backtest.Count == 0 && forecast.LatestMonth is not null) warnings.Add("There is not enough history to backtest this baseline.");
        var inScope = history.Properties.Count;
        var status = MetricStatusResolver.Resolve(new MetricStatusInput(MetricRegistry.Illustrative, freshness.Status, inScope, forecast.LatestMonth is null ? 0 : inScope, 0));
        return new OccupancyForecastResult(forecast, horizonMonths, history.Properties, status, freshness, warnings);
    }
}
