using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Metrics;

namespace CampusInsights.Api.Domain.DataScope;

/// <summary>A watched figure: registry codes, member keys and a limit. It is checked for each property on its own, over one whole month.</summary>
public sealed record WatchDef(string Dataset, string Measure, string Direction, decimal Threshold, string? Basis, SpecFilter[] Filters);

/// <summary>"Watch this" (docs/datascope-plan.md, DS9): what may be watched, and the query that checks it.</summary>
public static class WatchRules
{
    public const string Above = "ABOVE";
    public const string Below = "BELOW";
    public const string ByProperty = "PROPERTY";
    /// <summary>No limit is further from zero than this.</summary>
    public const decimal MaxThreshold = 1_000_000_000_000m;

    private static ApiException Bad(string field, string message) => ApiException.Invalid(errors: new Dictionary<string, string[]> { [field] = [message] });

    /// <summary>Checks a request against the registry. A filter on time is dropped: it would stop later months from being read.</summary>
    public static (WatchDef Watch, string Address) Read(AutomationWatch request, DateOnly today)
    {
        if (request.Direction is not (Above or Below)) throw Bad("watch.direction", "Choose above or below.");
        if (request.Threshold is not { } limit || Math.Abs(limit) > MaxThreshold) throw Bad("watch.threshold", "Give the limit as a number.");
        if (SavedRules.Read(request.Address) is null) throw Bad("watch.address", "That is not an analysis that can be watched.");
        var dataset = DataScopeRegistry.Dataset(request.Dataset) ?? throw Bad("watch.dataset", "Unknown dataset.");
        if (dataset.Dimension(ByProperty) is null) throw Bad("watch.dataset", "This dataset cannot be watched by property.");
        var filters = (request.Filters ?? []).Where(f => dataset.Dimension(f?.Dimension ?? "") is not { Kind: DimensionKind.Time }).ToArray();
        var watch = new WatchDef(dataset.Code, request.Measure ?? "", request.Direction, limit, request.Basis, filters);
        var valid = SpecValidator.Validate(Spec(watch, Months(today, 1)[0]), today);
        if (!valid.Measures[0].Comparable && !dataset.Snapshot) throw Bad("watch.measure", "A figure as it stands today cannot be watched month by month.");
        return (watch, request.Address!);
    }

    /// <summary>The first day of each of the latest whole months, newest first.</summary>
    public static IReadOnlyList<DateOnly> Months(DateOnly today, int count)
    {
        var last = FinanceCalculator.LastCompleteMonth(today);
        return Enumerable.Range(0, count).Select(i => FinanceCalculator.FirstOfMonth(last).AddMonths(-i)).ToList();
    }

    public static AnalysisSpec Spec(WatchDef watch, DateOnly month) =>
        new(watch.Dataset, null, [ByProperty], null, [watch.Measure], watch.Filters,
            new SpecPeriod(month, FinanceCalculator.LastOfMonth(month), watch.Basis), null, null, null);

    /// <summary>A figure with no value, hidden or with nothing to divide by, never fires.</summary>
    public static bool Breached(WatchDef watch, decimal? value) =>
        value is { } v && (watch.Direction == Above ? v > watch.Threshold : v < watch.Threshold);

    public static bool Allowed(WatchDef watch, IReadOnlySet<string> have) => Required(watch) is { } needed && needed.All(have.Contains);

    /// <summary>The permissions that reading the figure needs, or null where the registry no longer has it.</summary>
    public static IReadOnlyList<string>? Required(WatchDef watch)
    {
        var dataset = DataScopeRegistry.Dataset(watch.Dataset);
        if (dataset?.Measure(watch.Measure) is not { } measure) return null;
        return measure.Permission is null ? [dataset.Permission] : new[] { dataset.Permission, measure.Permission }.Distinct().ToList();
    }

    /// <summary>"Cost per completed order above 500". It says the limit and never the figure found.</summary>
    public static string Label(WatchDef watch)
    {
        var measure = DataScopeRegistry.Dataset(watch.Dataset)?.Measure(watch.Measure);
        var limit = measure?.Unit == DataScopeRegistry.Percent
            ? (watch.Threshold * 100).ToString("#,0.##", CultureInfo.InvariantCulture) + "%"
            : watch.Threshold.ToString("#,0.##", CultureInfo.InvariantCulture);
        return $"{measure?.Label ?? watch.Measure} {(watch.Direction == Above ? "above" : "below")} {limit}";
    }
}
