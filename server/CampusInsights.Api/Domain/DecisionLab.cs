namespace CampusInsights.Api.Domain;

/// <summary>A projected figure as it is asked: which option, what it is, and on what it rests.</summary>
public sealed record FigureDraft(int Option, string? Label, string? Unit, decimal Projected, string? Basis);

/// <summary>One reviewed figure of the chosen option, for calibration. No person is on it.</summary>
public sealed record CalibrationInput(string Kind, decimal Projected, decimal Actual);

public sealed record CalibrationLine(string Kind, int Figures, decimal? MedianDifferencePercent, int WithinTolerance);

/// <summary>
/// The decision lab (industry expansion V7b): figures on each option, and how projected compared with actual by kind of decision, never by person. The constants are starting values, untuned.
/// </summary>
public static class DecisionLab
{
    public static readonly IReadOnlyList<string> Kinds = ["RENT", "CONCESSION", "VENDOR", "STAFFING", "CAPITAL", "OTHER"];
    public static readonly IReadOnlyList<string> Units = ["CURRENCY", "NUMBER", "PERCENT", "DAYS"];

    public const int MaxFiguresPerOption = 4;
    public const int MaxLabel = 60;
    public const int MaxBasis = 200;
    public const decimal MaxValue = 1_000_000_000m;
    public const decimal TolerancePercent = 10;
    /// <summary>A kind with fewer reviewed figures shows its count and no median.</summary>
    public const int MinFigures = 3;

    public static string? Problem(string? kind, IReadOnlyList<FigureDraft> figures, int options)
    {
        if (kind is not null && !Kinds.Contains(kind)) return "Choose a kind of decision from the list.";
        if (figures.Count > 0 && kind is null) return "Choose the kind of decision to give figures.";
        foreach (var f in figures)
        {
            if (f.Option < 1 || f.Option > options) return "A figure belongs to one of the options.";
            if (f.Label?.Trim() is not { Length: > 0 and <= MaxLabel }) return $"Name each figure in at most {MaxLabel} characters.";
            if (f.Unit is null || !Units.Contains(f.Unit)) return "Say what each figure is counted in.";
            if (f.Basis?.Trim() is not { Length: > 0 and <= MaxBasis }) return $"Say what each figure rests on, in at most {MaxBasis} characters.";
            if (Math.Abs(f.Projected) > MaxValue) return "A figure is out of range.";
        }
        return figures.GroupBy(f => f.Option).Any(g => g.Count() > MaxFiguresPerOption) ? $"At most {MaxFiguresPerOption} figures for an option." : null;
    }

    /// <summary>The difference of actual from projected, in percent of the projected. A projection of nothing has no percentage.</summary>
    public static decimal? DifferencePercent(decimal projected, decimal actual) => projected == 0 ? null : (actual - projected) / Math.Abs(projected) * 100;

    public static IReadOnlyList<CalibrationLine> Calibrate(IEnumerable<CalibrationInput> inputs) =>
        inputs.GroupBy(i => i.Kind).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g =>
        {
            var differences = g.Select(i => DifferencePercent(i.Projected, i.Actual)).OfType<decimal>().Order().ToList();
            if (differences.Count < MinFigures) return new CalibrationLine(g.Key, differences.Count, null, 0);
            var middle = differences.Count / 2;
            var median = differences.Count % 2 == 1 ? differences[middle] : (differences[middle - 1] + differences[middle]) / 2;
            return new CalibrationLine(g.Key, differences.Count, Math.Round(median, 1), differences.Count(d => Math.Abs(d) <= TolerancePercent));
        }).ToList();
}
