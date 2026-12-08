namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/kpi-fixtures.md section 29).</summary>
public static class SellOutParameters
{
    /// <summary>A floor plan counts as sold out at this share of its beds, in percent.</summary>
    public const decimal SoldOutPercent = 95m;
    /// <summary>Fewer beds than this signed at the same point last cycle is too little to project from.</summary>
    public const int MinComparableBeds = 5;
}

public sealed record SigningDay(int DaysBeforeStart, int Beds);

/// <summary>Where this cycle ends up if it keeps its present lead or lag over last cycle and follows last cycle's timing. A projection, never a promise.</summary>
public sealed record SellOutProjection(DateOnly? Date, decimal? FillPercent)
{
    public static readonly SellOutProjection None = new(null, null);

    public static SellOutProjection Project(int totalBeds, int signedBeds, DateOnly today, DateOnly? termStart, IReadOnlyList<SigningDay> lastCycle)
    {
        if (totalBeds <= 0 || termStart is not { } start || start < today) return None;
        var daysLeft = start.DayNumber - today.DayNumber;
        var samePoint = lastCycle.Where(d => d.DaysBeforeStart >= daysLeft).Sum(d => d.Beds);
        if (samePoint < SellOutParameters.MinComparableBeds) return None;
        var ratio = (decimal)signedBeds / samePoint;
        var fill = Math.Min(100m, Math.Round(100m * ratio * lastCycle.Sum(d => d.Beds) / totalBeds, 1, MidpointRounding.AwayFromZero));
        var needed = totalBeds * SellOutParameters.SoldOutPercent / 100m;
        if (signedBeds >= needed) return new(today, fill);
        var running = samePoint;
        foreach (var day in lastCycle.Where(d => d.DaysBeforeStart < daysLeft).OrderByDescending(d => d.DaysBeforeStart))
        {
            running += day.Beds;
            if (ratio * running >= needed) return new(start.AddDays(-Math.Max(day.DaysBeforeStart, 0)), fill);
        }
        return new(null, fill);
    }
}
