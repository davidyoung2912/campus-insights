namespace CampusInsights.Api.Metrics;

/// <summary>One past value of one subject: a property, or a property and a cohort or system. <paramref name="Period"/> sorts in time order.</summary>
public sealed record PastValue(string Subject, int Period, double Value);

/// <summary>One thing that is predicted, how it is said, and how wrong it may be before it is withheld. The limits are starting values, untuned.</summary>
public sealed record PredictionKind(string Code, string Title, string Owner, string Permission, string Unit, string Method, double Limit, bool RelativeLimit);

public sealed record PredictedSubject(string Subject, double Value, int HistoryCount);

/// <summary>The record of the method on the past: how many times it was tried and how far off it typically was.</summary>
public sealed record Backtest(int Tests, double? TypicalMiss, double? RelativeMiss, bool Shown, string? WithheldReason);
/// <summary>How far off the tries for one past period were, on average, and as a share of what happened.</summary>
public sealed record PeriodMiss(int Period, double Miss, double? Relative);

/// <summary>
/// Predictions with a track record (industry expansion V7c): the next value of each subject is the mean of its last few, and the same method is run over the past to say how far off it was.
/// A method that was further off than its limit, or has been tried too few times, is withheld. Never about an individual applicant or resident.
/// </summary>
public static class Predictions
{
    public const int Window = 4;
    public const int MinTests = 3;

    public static IReadOnlyList<PredictedSubject> Next(IEnumerable<PastValue> history) =>
        history.GroupBy(h => h.Subject).Select(g =>
        {
            var last = g.OrderBy(h => h.Period).TakeLast(Window).ToList();
            return new PredictedSubject(g.Key, last.Average(h => h.Value), g.Count());
        }).OrderByDescending(p => p.Value).ThenBy(p => p.Subject, StringComparer.Ordinal).ToList();

    /// <summary>The latest past periods a miss history shows. A starting value, untuned.</summary>
    public const int HistoryPeriods = 12;

    /// <summary>The same tries as <see cref="Test"/>, grouped by the period predicted, oldest first.</summary>
    public static IReadOnlyList<PeriodMiss> Misses(IEnumerable<PastValue> history) =>
        history.GroupBy(h => h.Subject).SelectMany(subject =>
        {
            var ordered = subject.OrderBy(h => h.Period).ToList();
            return Enumerable.Range(1, Math.Max(0, ordered.Count - 1)).Select(i =>
            {
                var from = Math.Max(0, i - Window);
                return (ordered[i].Period, Miss: Math.Abs(ordered.GetRange(from, i - from).Average(h => h.Value) - ordered[i].Value), Actual: Math.Abs(ordered[i].Value));
            });
        }).GroupBy(t => t.Period).OrderBy(g => g.Key).TakeLast(HistoryPeriods).Select(g =>
        {
            var miss = g.Average(t => t.Miss);
            var scale = g.Average(t => t.Actual);
            return new PeriodMiss(g.Key, miss, scale > 0 ? miss / scale : null);
        }).ToList();

    public static Backtest Test(IEnumerable<PastValue> history, PredictionKind kind)
    {
        var misses = new List<double>();
        var actuals = new List<double>();
        foreach (var subject in history.GroupBy(h => h.Subject))
        {
            var values = subject.OrderBy(h => h.Period).Select(h => h.Value).ToList();
            // Each past value is predicted from only what came before it.
            for (var i = 1; i < values.Count; i++)
            {
                var from = Math.Max(0, i - Window);
                misses.Add(Math.Abs(values.GetRange(from, i - from).Average() - values[i]));
                actuals.Add(Math.Abs(values[i]));
            }
        }
        if (misses.Count < MinTests) return new Backtest(misses.Count, null, null, false, $"Tried {misses.Count} times on past data; it needs {MinTests}.");
        var miss = misses.Average();
        var scale = actuals.Average();
        double? relative = scale > 0 ? miss / scale : null;
        var within = kind.RelativeLimit ? relative is { } r && r <= kind.Limit : miss <= kind.Limit;
        return new Backtest(misses.Count, miss, relative, within, within ? null : "Tried on past data, it was further off than its limit.");
    }
}

public static class PredictionCatalog
{
    /// <summary>A period in words. A year is a key inside the database, so it is named by how far back it is and the key is never shown.</summary>
    public static string PeriodLabel(string code, int period, int back)
    {
        var culture = System.Globalization.CultureInfo.InvariantCulture;
        return code switch
        {
            Turns => new DateOnly(period / 100, period % 100, 1).ToString("MMM yyyy", culture),
            Equipment => $"Half {period % 10} of {period / 10}",
            Cash => "Week of " + new DateOnly(2020, 1, 1).AddDays(period).ToString("d MMM yyyy", culture),
            _ => back == 0 ? "Latest year" : back == 1 ? "1 year earlier" : $"{back} years earlier",
        };
    }

    public const string Melt = "melt";
    public const string Turns = "turns";
    public const string Equipment = "equipment";
    public const string Renewal = "renewal";
    public const string Cash = "cash";

    public static readonly IReadOnlyList<PredictionKind> All =
    [
        new(Melt, "Signed beds that cancel before fall", "Leasing Operations", "LEASING.READ", "PERCENT", "The mean cancelled share of earlier fall terms at the property.", 0.015, false),
        new(Turns, "Turns that finish late next month", "Facilities", "OPERATIONS.READ", "PERCENT", "The mean late share of the last months with turns.", 0.10, false),
        new(Equipment, "Equipment repairs next half year", "Facilities", "OPERATIONS.READ", "COUNT", "The mean repairs of the last half years, by property and system.", 1.0, false),
        new(Renewal, "Renewal acceptance next fall", "Leasing Operations", "LEASING.READ", "PERCENT", "The mean accepted share of eligible beds in earlier fall terms, by property and cohort.", 0.05, false),
        new(Cash, "Net cash next week", "Finance", "FINANCE.READ", "CURRENCY", "The mean net of the last weeks of the same kind (first of a month, or not).", 0.15, true),
    ];
}
