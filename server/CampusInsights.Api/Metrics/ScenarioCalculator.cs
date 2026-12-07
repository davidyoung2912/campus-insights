namespace CampusInsights.Api.Metrics;

/// <summary>Limits and starting values of the scenario workbench. UNTUNED; listed in docs/kpi-fixtures.md section 23.</summary>
public static class ScenarioParameters
{
    /// <summary>The largest move of the term-start leased rate, in percentage points, either way.</summary>
    public const decimal MaxShiftPoints = 25m;

    public const decimal MaxRentChangePercent = 20m;

    /// <summary>Months of contractual rent a leased bed earns over the term (the seeded leases run 10 months).</summary>
    public const int TermMonths = 10;

    public const int MaxNameLength = 120;

    public const string Basis =
        "A what-if on the leasing pace baseline: leased beds move by the stated points of the target, capped by the beds you take offline; rent moves by the stated percent on the scope's average contractual rent; " +
        "revenue is leased beds x monthly rent x the term's months. Nothing else changes (no cancellations, no concessions, no timing), and nothing here is stored as a forecast.";
}

public sealed record ScenarioInput(decimal PaceShiftPoints, decimal RentChangePercent, int OfflineBeds);

public sealed record ScenarioBase(decimal ForecastBeds, decimal TargetBeds, decimal? MonthlyRent);

public sealed record ScenarioLine(string Key, string Label, string Unit, decimal? Base, decimal? Scenario)
{
    public decimal? Delta => Base.HasValue && Scenario.HasValue ? Scenario - Base : null;
}

/// <summary>Pure what-if arithmetic on a baseline (E16 scenario workbench). Revenue has no value when there is no rent to scale, never 0.</summary>
public static class ScenarioCalculator
{
    /// <summary>The problem with the inputs, or null.</summary>
    public static string? Problem(ScenarioInput i, decimal targetBeds)
    {
        if (Math.Abs(i.PaceShiftPoints) > ScenarioParameters.MaxShiftPoints) return $"The pace shift must be between -{ScenarioParameters.MaxShiftPoints} and {ScenarioParameters.MaxShiftPoints} points.";
        if (Math.Abs(i.RentChangePercent) > ScenarioParameters.MaxRentChangePercent) return $"The rent change must be between -{ScenarioParameters.MaxRentChangePercent}% and {ScenarioParameters.MaxRentChangePercent}%.";
        if (i.OfflineBeds < 0 || i.OfflineBeds > targetBeds) return "Offline beds must be between 0 and the target beds.";
        return null;
    }

    public static IReadOnlyList<ScenarioLine> Run(ScenarioBase b, ScenarioInput i)
    {
        var capacity = Math.Max(0m, b.TargetBeds - i.OfflineBeds);
        var scenarioBeds = Math.Clamp(b.ForecastBeds + i.PaceShiftPoints / 100m * b.TargetBeds, 0m, capacity);
        decimal? Rate(decimal beds) => b.TargetBeds > 0 ? beds / b.TargetBeds : null;
        decimal? baseRevenue = b.MonthlyRent is { } r ? b.ForecastBeds * r * ScenarioParameters.TermMonths : null;
        decimal? scenarioRevenue = b.MonthlyRent is { } r2 ? scenarioBeds * r2 * (1m + i.RentChangePercent / 100m) * ScenarioParameters.TermMonths : null;
        return
        [
            new ScenarioLine("leased-beds", "Net leased beds at term start", "BEDS", b.ForecastBeds, scenarioBeds),
            new ScenarioLine("leased-rate", "Share of target beds leased", "PERCENT", Rate(b.ForecastBeds), Rate(scenarioBeds)),
            new ScenarioLine("term-revenue", "Contractual rent over the term", "CURRENCY", baseRevenue, scenarioRevenue),
        ];
    }
}
