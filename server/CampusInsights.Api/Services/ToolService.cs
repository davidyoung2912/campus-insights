using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Services;

/// <summary>The page's scope a tool starts from.</summary>
public sealed record ToolScope(DateOnly AsOf, string TermType, Guid? AcademicYearId, OccupancyFilter Filter);

public sealed record ToolRun(ToolResultData Data, AnalyticsQuality Quality, bool HasValue);

public interface IToolService
{
    Task<ToolRun> RunAsync(long userKey, ToolSpec tool, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<Guid> propertyIds, CancellationToken ct);
}

/// <summary>
/// Runs a calculating tool: reads through the same scoped services as the dashboards, as the signed-in person, and hands the figures to <see cref="ToolCalculators"/>. A tool writes nothing:
/// every dependency here only reads (a test keeps it so). A property outside the person's scope is a 404 that reveals nothing.
/// </summary>
public sealed class ToolService(IForecastStore paceHistory, IForecastService forecasts, ILeasingService leasing, IOccupancyService occupancy, IRenewalService renewals, IScenarioService scenarios,
    IClock clock) : IToolService
{
    public Task<ToolRun> RunAsync(long userKey, ToolSpec tool, ToolScope scope, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyList<Guid> propertyIds, CancellationToken ct) => tool.Code switch
    {
        "pace-target" => PaceTargetAsync(userKey, scope, inputs, ct),
        "net-rent" => NetRentAsync(userKey, scope, inputs, ct),
        "funnel-back" => FunnelBackAsync(userKey, scope, inputs, ct),
        "whatif" => WhatIfAsync(userKey, scope, inputs, ct),
        "compare" => CompareAsync(userKey, scope, propertyIds, ct),
        _ => throw ApiException.NotFound(),
    };

    private static void RequireProperty(ToolScope scope, int inScope)
    {
        if (scope.Filter.PropertyId is not null && inScope == 0) throw ApiException.NotFound();
    }

    private async Task<ToolRun> PaceTargetAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var baseline = await forecasts.PaceAsync(userKey, s.AsOf, s.TermType, s.Filter, ct);
        RequireProperty(s, baseline.Properties.Count);
        var history = await paceHistory.PaceHistoryAsync(userKey, clock.UtcNow, s.AsOf, s.TermType, s.Filter, ct);
        var series = history.Rows.GroupBy(r => (r.YearCode, r.TermStart))
            .Select(g => new PaceSeries(g.Key.YearCode, g.Key.TermStart, g.Select(r => new ForecastPacePoint(r.DaysBefore, r.Net, r.Target)).ToList()))
            .OrderBy(x => x.TermStart).ToList();
        var forecast = baseline.Forecast;
        var current = forecast is null ? null : series.FirstOrDefault(x => x.TermStart == forecast.TermStart);
        var prior = forecast is null ? null : series.LastOrDefault(x => x.TermStart < forecast.TermStart);

        var warnings = baseline.Warnings.ToList();
        if (s.AcademicYearId is { } id)
        {
            var selected = await leasing.ResolveYearAsync(id, s.TermType, s.AsOf, ct) ?? throw ApiException.NotFound();
            if (forecast is not null && selected.AcademicYearCode != forecast.YearCode)
                warnings.Add($"This tool counts down to the next term to start ({forecast.YearCode}), not the {selected.AcademicYearCode} year selected on the page.");
        }
        return new ToolRun(ToolCalculators.PaceTarget(s.AsOf, forecast, current, prior, inputs), baseline.Quality with { Warnings = warnings }, forecast is not null);
    }

    private async Task<ToolRun> NetRentAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var (from, to) = renewals.ResolvePeriod(s.AsOf, null, null);
        var r = await renewals.RentAsync(userKey, s.AsOf, from, to, s.Filter, ct);
        RequireProperty(s, r.PropertiesInScope);
        var data = ToolCalculators.NetRent(r.Metrics.AverageRent, r.Metrics.EffectiveRent, r.Metrics.ConcessionRate, r.CurrencyCode, inputs);
        return new ToolRun(data, new AnalyticsQuality(r.Status, r.Freshness, r.Warnings), r.Metrics.AverageRent.HasValue);
    }

    private async Task<ToolRun> FunnelBackAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var from = s.AsOf.AddDays(-LeasingParameters.DefaultCohortDays);
        var r = await leasing.FunnelAsync(userKey, s.AsOf, from, s.AsOf, s.Filter, ct);
        RequireProperty(s, r.Properties.Count);
        var data = ToolCalculators.FunnelBack(r.Metrics.LeadToApplication, r.Metrics.ApplicationToLease, from, s.AsOf, inputs);
        return new ToolRun(data, r.Quality, r.Metrics.UniqueProspects.HasValue);
    }

    private async Task<ToolRun> WhatIfAsync(long userKey, ToolScope s, IReadOnlyDictionary<string, decimal> inputs, CancellationToken ct)
    {
        var input = new ScenarioInput(inputs.GetValueOrDefault("paceShiftPoints"), inputs.GetValueOrDefault("rentChangePercent"), (int)inputs.GetValueOrDefault("offlineBeds"));
        var r = await scenarios.EvaluateAsync(userKey, s.AsOf, s.TermType, s.Filter, input, ct);
        return new ToolRun(ToolCalculators.WhatIf(r, inputs), r.Quality, true);
    }

    /// <summary>One read per property and service, so each column's status and warnings are its own.</summary>
    private async Task<ToolRun> CompareAsync(long userKey, ToolScope s, IReadOnlyList<Guid> propertyIds, CancellationToken ct)
    {
        var year = await leasing.ResolveYearAsync(s.AcademicYearId, s.TermType, s.AsOf, ct);
        if (s.AcademicYearId is not null && year is null) throw ApiException.NotFound();
        var (from, to) = renewals.ResolvePeriod(s.AsOf, null, null);

        var columns = new List<ToolCalculators.CompareColumn>();
        var parts = new List<AnalyticsQuality>();
        string? currency = null;
        foreach (var id in propertyIds)
        {
            var filter = new OccupancyFilter(null, null, null, id);
            var o = await occupancy.OccupancyAsync(userKey, s.AsOf, filter, ct);
            var property = o.Properties.FirstOrDefault(p => p.PropertyId == id) ?? throw ApiException.NotFound();
            var l = year is null ? null : await leasing.SummaryAsync(userKey, s.AsOf, year, s.TermType, filter, ct);
            var rent = await renewals.RentAsync(userKey, s.AsOf, from, to, filter, ct);

            // Amounts in different currencies are never set side by side as if they were the same money.
            var row = rent.Properties.FirstOrDefault(p => p.Property.PropertyId == id && p.HasData);
            if (row is not null) currency ??= rent.CurrencyCode;
            var sameCurrency = row is not null && rent.CurrencyCode == currency;
            columns.Add(new ToolCalculators.CompareColumn(property.PropertyName, property.Metrics, l?.Metrics, sameCurrency ? row : null));

            var warnings = new List<string>(o.Warnings);
            warnings.AddRange(l?.Quality.Warnings ?? []);
            warnings.AddRange(rent.Warnings);
            if (row is not null && !sameCurrency) warnings.Add($"Rent is in {rent.CurrencyCode}, so it is not shown beside {currency}.");
            parts.Add(new AnalyticsQuality(o.Status, o.Freshness, warnings.Select(w => $"{property.PropertyName}: {w}").ToList()));
            if (l is not null) parts.Add(l.Quality with { Warnings = [] });
            parts.Add(new AnalyticsQuality(rent.Status, rent.Freshness, []));
        }
        return new ToolRun(ToolCalculators.Compare(s.AsOf, year?.AcademicYearCode, currency ?? "USD", columns), DashboardService.Merge(parts), true);
    }
}
