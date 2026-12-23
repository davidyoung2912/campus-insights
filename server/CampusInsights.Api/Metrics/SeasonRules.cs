using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>What the seeded path holds for a property's coming fall on one date.</summary>
public sealed record SeededPace(DateOnly Date, int NetLeased, int Leads, int Applications);

public sealed record SeasonLevers(decimal RentPercent, decimal Concession, int FollowUp, decimal ExtraHours, int Crews = 0)
{
    public static readonly SeasonLevers None = new(0, 0, 1, 0);
}

/// <summary>One property's week: the change against the seeded path, and what it cost.</summary>
public sealed record SeasonWeekResult(int Seeded, int Simulated, int LeaseChange, int LeadChange, int ApplicationChange, decimal ConcessionCost, decimal LeasingCost);

/// <summary>One property's week of work: what arrives, how much can be got through, and the extra costs.</summary>
public sealed record SeasonWork(int WorkOrders, int WorkCapacity, int Turns, int TurnCapacity, decimal Utilities, decimal Insurance, decimal CrewCost)
{
    public static readonly SeasonWork None = new(0, 0, 0, 0, 0, 0, 0);
}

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

    public const int StormFirstWeekOrders = 14;
    public const int StormLaterOrders = 4;
    public const int BaseOrderCapacity = 5;
    public const int HoursPerOrder = 4;
    public const int CrewOrderCapacity = 6;
    public const int TurnsPerWeek = 12;
    public const int BaseTurnCapacity = 7;
    public const int HoursPerTurn = 6;
    public const int CrewTurnCapacity = 5;
    public const decimal CrewWeeklyCost = 900;
    public const decimal WeeklyUtilityRise = 900;
    public const decimal WeeklyInsuranceRise = 600;

    public static SeasonWork Work(string season, SeasonLevers levers, int seed, string propertyCode, int week)
    {
        var noise = 1 + Noise(seed, propertyCode, week) * NoiseRange;
        var crews = levers.Crews == 1;
        var crewCost = crews ? CrewWeeklyCost : 0;
        return season switch
        {
            SeasonCatalog.Storm => new(Round((week == 1 ? StormFirstWeekOrders : StormLaterOrders) * noise),
                BaseOrderCapacity + (int)(levers.ExtraHours / HoursPerOrder) + (crews ? CrewOrderCapacity : 0), 0, 0, 0, 0, crewCost),
            SeasonCatalog.Turns => new(0, 0, Round(TurnsPerWeek * noise),
                BaseTurnCapacity + (int)(levers.ExtraHours / HoursPerTurn) + (crews ? CrewTurnCapacity : 0), 0, 0, crewCost),
            SeasonCatalog.RateShock => SeasonWork.None with { Utilities = Math.Round(WeeklyUtilityRise * (decimal)noise, 2), Insurance = WeeklyInsuranceRise },
            _ => SeasonWork.None,
        };
    }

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
