using CampusInsights.Api.Contracts;

namespace CampusInsights.Api.Services;

/// <summary>
/// Which academic year and term the filter bar starts on. Framework-free so it is unit tested. The rule matches the leasing API's own default (<c>ILeasingStore.ResolveYearAsync</c>):
/// the term that is coming, because pace and preleasing are future-term measures. A term that has already started has no pace snapshots after its start date, so starting on it
/// would show Stale for most of the year.
/// </summary>
public static class FilterDefaults
{
    /// <summary>The Fall term, among the terms the person can see, that starts soonest after <paramref name="today"/> (ties by campus name); else the latest Fall term to have started; null when there is no Fall term.</summary>
    public static AcademicTerm? DefaultTerm(IReadOnlyList<AcademicTerm> terms, DateOnly today)
    {
        var falls = terms.Where(t => t.TermTypeCode == "FALL" && t.AcademicYearId is not null).ToList();
        return falls.Where(t => t.StartDate > today).OrderBy(t => t.StartDate).ThenBy(t => t.CampusName, StringComparer.Ordinal).FirstOrDefault()
               ?? falls.OrderByDescending(t => t.StartDate).ThenBy(t => t.CampusName, StringComparer.Ordinal).FirstOrDefault();
    }

    /// <summary>The year of the default term. With no default term: the year containing <paramref name="today"/>; else the next one to start; else the most recent one.</summary>
    public static AcademicYear? DefaultYear(IReadOnlyList<AcademicYear> years, AcademicTerm? term, DateOnly today)
        => (term is { AcademicYearId: { } id } ? years.FirstOrDefault(y => y.AcademicYearId == id) : null)
           ?? years.FirstOrDefault(y => y.StartDate <= today && today <= y.EndDate)
           ?? years.Where(y => y.StartDate > today).OrderBy(y => y.StartDate).FirstOrDefault()
           ?? years.OrderByDescending(y => y.EndDate).FirstOrDefault();
}
