using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 31).</summary>
public static class TurnParameters
{
    /// <summary>Days each remaining stage is assumed to take.</summary>
    public const int DaysPerStage = 2;
    /// <summary>Equipment at or below this condition, or past its expected life, is on the watch list.</summary>
    public const int WatchCondition = 2;
    /// <summary>How far ahead preventive visits are listed.</summary>
    public const int PreventiveHorizonDays = 60;
    /// <summary>How many years the replacement plan covers.</summary>
    public const int PlanYears = 5;
    /// <summary>Starting value, untuned: the window of equipment repairs a maintenance page sums, in months, and the windows a person may choose (12, 24 or 36).</summary>
    public const int RepairMonths = 24;
    public static readonly IReadOnlyList<int> RepairMonthChoices = [12, 24, 36];
}

/// <summary>Pure rules for the turn board and equipment. A turn moves one stage at a time, in this order.</summary>
public static class TurnRisk
{
    public static readonly IReadOnlyList<string> Stages = ["INSPECT", "REPAIR", "PAINT", "CLEAN", "FURNISH", "SIGN_OFF", "READY"];
    public const string Ready = "READY";
    public const string Late = "LATE";
    public const string AtRisk = "AT_RISK";
    public const string OnTrack = "ON_TRACK";

    public static string? Next(string stage)
    {
        var i = Stages.ToList().IndexOf(stage);
        return i < 0 || i >= Stages.Count - 1 ? null : Stages[i + 1];
    }

    /// <summary>Ready; else late when move-in has passed; else at risk when the remaining stages need more days than are left.</summary>
    public static string Risk(string stage, DateOnly moveIn, DateOnly asOf)
    {
        if (stage == Ready) return Ready;
        var left = moveIn.DayNumber - asOf.DayNumber;
        if (left < 0) return Late;
        var remaining = Stages.Count - 1 - Math.Max(Stages.ToList().IndexOf(stage), 0);
        return remaining * TurnParameters.DaysPerStage > left ? AtRisk : OnTrack;
    }

    /// <summary>Beds due to move in by each date against units ready by that date. Ready is known only up to today.</summary>
    public static IReadOnlyList<ReadyCurvePoint> Curve(IReadOnlyList<(DateOnly MoveIn, DateOnly? ReadyOn)> turns, DateOnly asOf)
    {
        if (turns.Count == 0) return [];
        var readyDates = turns.Where(t => t.ReadyOn is not null).Select(t => t.ReadyOn!.Value).ToList();
        var start = readyDates.Count > 0 && readyDates.Min() < asOf ? readyDates.Min() : asOf;
        var end = turns.Max(t => t.MoveIn);
        if (end < asOf) end = asOf;
        var points = new List<ReadyCurvePoint>();
        for (var d = start; ; d = d.AddDays(3))
        {
            if (d > end) d = end;
            points.Add(new ReadyCurvePoint(d, turns.Count(t => t.MoveIn <= d), d <= asOf ? readyDates.Count(r => r <= d) : null));
            if (d >= end) break;
        }
        return points;
    }

    public static bool Watch(int conditionScore, int installYear, int lifeYears, int asOfYear) => conditionScore <= TurnParameters.WatchCondition || asOfYear - installYear >= lifeYears;

    /// <summary>The year the item reaches its expected life, or this year when it already has.</summary>
    public static int ReplacementYear(int installYear, int lifeYears, int asOfYear) => Math.Max(installYear + lifeYears, asOfYear);
}
