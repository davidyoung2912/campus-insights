using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>What the seeded path holds for a property's coming fall on one date.</summary>
public sealed record SeededPace(DateOnly Date, int NetLeased, int Leads, int Applications);

public sealed record SeasonLevers(decimal RentPercent, decimal Concession, int FollowUp, decimal ExtraHours)
{
    public static readonly SeasonLevers None = new(0, 0, 1, 0);
}

/// <summary>One property's week: the change against the seeded path, and what it cost.</summary>
public sealed record SeasonWeekResult(int Seeded, int Simulated, int LeaseChange, int LeadChange, int ApplicationChange, decimal ConcessionCost, decimal LeasingCost);

/// <summary>
/// The published rules of the living simulation (industry expansion V7a): pure and fixed by the season's seed, so the same choices give the same season. They show how the rules
/// behave, never what a real market would do. Every constant is a starting value and untuned.
/// </summary>
public static class SeasonRules
{
    public const double LeasesPerRentPoint = 0.04;
    public const double LiftPerHundredConcession = 0.04;
    public const double SlowFollowUp = 0.90;
    public const double FastFollowUp = 1.06;
    public const double LiftPerExtraHour = 0.005;
    public const double NoiseRange = 0.10;
    public const decimal FastFollowUpHours = 10;
    public const decimal HourlyCost = 28;

    /// <summary>The seeded value on a date, interpolated between the snapshots either side of it.</summary>
    public static (double Net, double Leads, double Applications) At(IReadOnlyList<SeededPace> history, DateOnly date)
    {
        if (history.Count == 0) return (0, 0, 0);
        var before = history.LastOrDefault(h => h.Date <= date) ?? history[0];
        var after = history.FirstOrDefault(h => h.Date > date) ?? before;
        var span = after.Date.DayNumber - before.Date.DayNumber;
        var t = span <= 0 ? 0 : Math.Clamp((date.DayNumber - before.Date.DayNumber) / (double)span, 0, 1);
        double Mix(int a, int b) => a + (b - a) * t;
        return (Mix(before.NetLeased, after.NetLeased), Mix(before.Leads, after.Leads), Mix(before.Applications, after.Applications));
    }

    /// <summary>A number in [-1, 1] fixed by the seed, the property and the week. Not GetHashCode, which differs between processes.</summary>
    public static double Noise(int seed, string propertyCode, int week)
    {
        var hash = 2166136261u;
        foreach (var c in $"{seed}|{propertyCode}|{week}") hash = unchecked((hash ^ c) * 16777619u);
        return hash % 2001 / 1000.0 - 1;
    }

    public static SeasonWeekResult Week(IReadOnlyList<SeededPace> history, DateOnly from, DateOnly to, SeasonLevers levers, int shockPercent, int seed, string propertyCode, int week)
    {
        var a = At(history, from);
        var b = At(history, to);
        var seeded = Math.Max(0, b.Net - a.Net);
        var demand = (1 - shockPercent / 100.0) * (1 - (double)levers.RentPercent * LeasesPerRentPoint);
        var follow = levers.FollowUp switch { 0 => SlowFollowUp, 2 => FastFollowUp, _ => 1.0 };
        var effort = (1 + (double)levers.Concession / 100 * LiftPerHundredConcession) * follow * (1 + (double)levers.ExtraHours * LiftPerExtraHour);
        var multiplier = Math.Max(0, demand * effort * (1 + Noise(seed, propertyCode, week) * NoiseRange));

        var seededWhole = Round(seeded);
        var simulated = Round(seeded * multiplier);
        var demandChange = demand - 1;
        var hours = levers.ExtraHours + (levers.FollowUp == 2 ? FastFollowUpHours : 0);
        return new SeasonWeekResult(seededWhole, simulated, simulated - seededWhole,
            Round(Math.Max(0, b.Leads - a.Leads) * demandChange), Round(Math.Max(0, b.Applications - a.Applications) * demandChange),
            simulated * levers.Concession, hours * HourlyCost);
    }

    private static int Round(double value) => (int)Math.Round(value, MidpointRounding.AwayFromZero);
}
