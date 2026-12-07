using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Services;

/// <summary>Which academic year and term the filter bar starts on. Framework-free so it is unit tested.</summary>
public static class FilterDefaults
{
    /// <summary>The year containing <paramref name="today"/>; else the next one to start; else the most recent one.</summary>
    public static AcademicYear? DefaultYear(IReadOnlyList<AcademicYear> years, DateOnly today)
        => years.FirstOrDefault(y => y.StartDate <= today && today <= y.EndDate)
           ?? years.Where(y => y.StartDate > today).OrderBy(y => y.StartDate).FirstOrDefault()
           ?? years.OrderByDescending(y => y.EndDate).FirstOrDefault();

    /// <summary>The Fall term of the default year whose start is nearest to <paramref name="today"/> (ties by campus name); null when the year has none.</summary>
    public static AcademicTerm? DefaultTerm(IReadOnlyList<AcademicTerm> terms, AcademicYear? year, DateOnly today)
    {
        if (year is null) return null;
        return terms.Where(t => t.AcademicYearId == year.AcademicYearId && t.TermTypeCode == "FALL")
            .OrderBy(t => Math.Abs(t.StartDate.DayNumber - today.DayNumber)).ThenBy(t => t.CampusName, StringComparer.Ordinal)
            .FirstOrDefault();
    }
}
