namespace CampusInsights.Api.Domain;

/// <summary>
/// How long an owner has to acknowledge (RSP-05). Starting values, untuned: critical 4 working hours counting every day, high 1 working day, medium 3 working days, low none.
/// A working day is 09:00 to 17:00 UTC (untuned); Saturday and Sunday count only for critical. Times are events (clock.UtcNow), not business dates.
/// </summary>
public static class ResponseTargets
{
    public const int DayStartHour = 9;
    public const int DayEndHour = 17;
    public const int CriticalHours = 4;
    public const int HighDays = 1;
    public const int MediumDays = 3;

    private const int HoursPerDay = DayEndHour - DayStartHour;

    /// <summary>When the response is due, or null when the severity has no target.</summary>
    public static DateTime? DueAt(string severityCode, DateTime fromUtc) => severityCode switch
    {
        "CRITICAL" => AddWorkingHours(fromUtc, CriticalHours, everyDay: true),
        "HIGH" => AddWorkingHours(fromUtc, HighDays * HoursPerDay, everyDay: false),
        "MEDIUM" => AddWorkingHours(fromUtc, MediumDays * HoursPerDay, everyDay: false),
        _ => null,
    };

    public static bool IsMissed(DateTime? dueUtc, DateTime? acknowledgedUtc, DateTime nowUtc) => dueUtc is { } due && acknowledgedUtc is null && nowUtc > due;

    public static DateTime AddWorkingHours(DateTime fromUtc, int hours, bool everyDay)
    {
        var at = fromUtc;
        var left = TimeSpan.FromHours(hours);
        while (true)
        {
            var open = at.Date.AddHours(DayStartHour);
            var close = at.Date.AddHours(DayEndHour);
            var working = everyDay || at.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday);
            if (working && at < close)
            {
                if (at < open) at = open;
                if (left <= close - at) return at + left;
                left -= close - at;
            }
            at = DateTime.SpecifyKind(at.Date.AddDays(1), at.Kind);
        }
    }
}
