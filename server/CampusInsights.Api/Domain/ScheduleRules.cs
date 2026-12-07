namespace CampusInsights.Api.Domain;

/// <summary>
/// When a scheduled report runs. Pure. A schedule fires at <see cref="RunHourLocal"/> (untuned) in its own time zone; a daily one every day, a weekly one every seven days, a monthly one on the
/// same day of the month (the last day when the month is shorter) and a quarterly one every three months. After a pause the schedule runs once and moves to the next future time; it never
/// fires a backlog.
/// </summary>
public static class ScheduleRules
{
    public const int RunHourLocal = 6;
    public static readonly IReadOnlySet<string> Frequencies = new HashSet<string>(["DAILY", "WEEKLY", "MONTHLY", "QUARTERLY"], StringComparer.Ordinal);
    public static readonly IReadOnlySet<string> Deliveries = new HashSet<string>(["IN_APP"], StringComparer.Ordinal);

    public static TimeZoneInfo? Zone(string? id)
    {
        if (string.IsNullOrWhiteSpace(id) || id.Length > 80) return null;
        try { return TimeZoneInfo.FindSystemTimeZoneById(id); }
        catch (Exception e) when (e is TimeZoneNotFoundException or InvalidTimeZoneException) { return null; }
    }

    /// <summary>The first run: the next 06:00 local time after <paramref name="nowUtc"/>.</summary>
    public static DateTime FirstRun(TimeZoneInfo zone, DateTime nowUtc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(nowUtc, zone);
        var candidate = local.Date.AddHours(RunHourLocal);
        if (candidate <= local) candidate = candidate.AddDays(1);
        return ToUtc(zone, candidate);
    }

    /// <summary>The next run after <paramref name="dueUtc"/> that is later than <paramref name="nowUtc"/>.</summary>
    public static DateTime Next(string frequency, TimeZoneInfo zone, DateTime dueUtc, DateTime nowUtc)
    {
        var local = TimeZoneInfo.ConvertTimeFromUtc(dueUtc, zone).Date;
        var anchorDay = local.Day;
        var next = ToUtc(zone, Step(frequency, local, anchorDay).AddHours(RunHourLocal));
        var guard = 0;
        while (next <= nowUtc && guard++ < 1000)
        {
            local = TimeZoneInfo.ConvertTimeFromUtc(next, zone).Date;
            next = ToUtc(zone, Step(frequency, local, anchorDay).AddHours(RunHourLocal));
        }
        return next;
    }

    private static DateTime Step(string frequency, DateTime date, int anchorDay)
    {
        switch (frequency)
        {
            case "DAILY": return date.AddDays(1);
            case "WEEKLY": return date.AddDays(7);
            default:
                var months = frequency == "QUARTERLY" ? 3 : 1;
                var first = new DateTime(date.Year, date.Month, 1).AddMonths(months);
                return new DateTime(first.Year, first.Month, Math.Min(anchorDay, DateTime.DaysInMonth(first.Year, first.Month)));
        }
    }

    private static DateTime ToUtc(TimeZoneInfo zone, DateTime local)
    {
        if (zone.IsInvalidTime(local)) local = local.AddHours(1);
        return TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), zone);
    }
}
