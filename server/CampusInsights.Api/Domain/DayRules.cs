namespace CampusInsights.Api.Domain;

/// <summary>
/// The site team's day (collaboration C4, DAY-01..05): the day book, promises to residents, hand-over and recurring checklists. A promise names a unit, never a person. Pure.
/// </summary>
public static class DayRules
{
    public const string Note = "NOTE";
    public const string Promise = "PROMISE";
    public const string Handover = "HANDOVER";

    public const string Daily = "DAILY";
    public const string Weekly = "WEEKLY";

    public static readonly IReadOnlyList<(string Code, string Label)> Types = [(Note, "Note"), (Promise, "Promise to a resident"), (Handover, "End-of-day hand-over")];

    /// <summary>Starting values, untuned.</summary>
    public const int MaxText = 300, MaxUnit = 20, MaxItem = 120, MaxChecklists = 20, MaxDaysAhead = 90;

    public static string? EntryProblem(string? type, string? dutyCode, string? unitCode, string? text, DateOnly due, DateOnly today)
    {
        if (!Types.Any(t => t.Code == type)) return "Choose a note, a promise or a hand-over.";
        if (!ResponsibilityRules.IsDuty(dutyCode)) return "Choose who it is for.";
        if (text?.Trim() is not { Length: > 0 and <= MaxText }) return $"Write up to {MaxText} characters.";
        if (unitCode?.Trim().Length > MaxUnit) return "A unit code is short.";
        if (type == Promise && string.IsNullOrWhiteSpace(unitCode)) return "A promise needs its unit code.";
        if (due < today || due.DayNumber - today.DayNumber > MaxDaysAhead) return $"Choose a date from today to {MaxDaysAhead} days ahead.";
        return null;
    }

    public static string? ChecklistProblem(string? title, string? cadence, string? dutyCode, int current) =>
        title?.Trim() is not { Length: > 0 and <= MaxItem } ? $"Name the check in up to {MaxItem} characters."
        : cadence is not (Daily or Weekly) ? "Choose daily or weekly."
        : !ResponsibilityRules.IsDuty(dutyCode) ? "Choose who does it."
        : current >= MaxChecklists ? $"A property has at most {MaxChecklists} checks."
        : null;

    /// <summary>The day that names a period: the day itself, or the Monday of its week.</summary>
    public static DateOnly PeriodOf(string cadence, DateOnly day) => cadence == Weekly ? day.AddDays(-(((int)day.DayOfWeek + 6) % 7)) : day;

    /// <summary>DAY-05: the last finished period, when it should have been ticked (the check already existed) and was not.</summary>
    public static DateOnly? Missed(string cadence, DateOnly start, DateOnly today, IReadOnlySet<DateOnly> ticked)
    {
        var last = PeriodOf(cadence, today).AddDays(cadence == Weekly ? -7 : -1);
        return last >= PeriodOf(cadence, start) && !ticked.Contains(last) ? last : null;
    }
}
