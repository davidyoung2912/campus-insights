using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Community programmes (E19): what was held, what it cost and how many came. Attendance beside renewal is an association; no cause is claimed.</summary>
public static class ProgrammeReviews
{
    /// <summary>Starting values, untuned: the months people move in, and the fewest attendees an event that cost money is expected to draw.</summary>
    public static readonly int[] MoveInMonths = [8];
    public const int FewAttendees = 15;
    public static readonly string[] Types = ["SOCIAL", "WELCOME", "ACADEMIC", "WELLBEING", "SERVICE"];

    public static bool ThinlyAttended(ProgrammeEventRow e) => e.ActualCost > 0 && e.Attendance < FewAttendees;

    /// <summary>Move-in months already past in the last year with no event at a property.</summary>
    public static IEnumerable<(string PropertyCode, DateOnly Month)> Gaps(IReadOnlyList<ProgrammeEventRow> events, DateOnly asOf)
    {
        var months = Enumerable.Range(0, 12).Select(i => new DateOnly(asOf.Year, asOf.Month, 1).AddMonths(-i)).Where(m => MoveInMonths.Contains(m.Month)).ToList();
        foreach (var property in events.Select(e => e.PropertyCode).Distinct().Order(StringComparer.Ordinal))
            foreach (var m in months)
                if (!events.Any(e => e.PropertyCode == property && e.EventDate.Year == m.Year && e.EventDate.Month == m.Month)) yield return (property, m);
    }

    private static string Words(string code) => ReviewCatalog.Words(code);

    public static BuiltReview Programme(ReviewPage page, ProgrammeFacts f)
    {
        var year = f.Events.Where(e => e.EventDate <= page.AsOf && e.EventDate > page.AsOf.AddYears(-1)).ToList();
        var thin = year.Where(ThinlyAttended).ToList();
        var gaps = Gaps(f.Events, page.AsOf).ToList();
        var properties = year.Select(e => e.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();

        page.Figure("held", "Events held in twelve months", "COUNT", year.Count);
        page.Figure("spend", "Spent", "CURRENCY", year.Sum(e => e.ActualCost ?? 0));
        page.Figure("attendance", "Average attendance", "NUMBER", GrowthReviews.Ratio(year.Sum(e => e.Attendance ?? 0), year.Count, 1));
        page.Figure("thin", $"Cost money, fewer than {FewAttendees} came", "COUNT", thin.Count);
        page.Figure("gaps", "Move-in months with no programme", "COUNT", gaps.Count);

        page.Chart("SCATTER", "Attendance beside renewal, by property (association only)", "No events and renewal answers to compare.", "Average attendance", "Renewal rate",
            new ChartSeries("properties", "Properties", "PERCENT", f.Renewals.Select(r =>
            {
                var mine = year.Where(e => e.PropertyCode == r.PropertyCode).ToList();
                return GrowthReviews.Ratio(mine.Sum(e => e.Attendance ?? 0), mine.Count, 1) is { } x && GrowthReviews.Ratio(r.Accepted, r.Answered, 4) is { } y
                    ? new ChartPoint((double)x, (double)y, page.Name(r.PropertyCode)) : null;
            }).OfType<ChartPoint>().ToList(), "COUNT"));
        page.Chart("CALENDAR", "Events on the year", "No events in the last year.", ReviewPage.Series("events", "Events", "COUNT",
            year.GroupBy(e => e.EventDate).OrderBy(g => g.Key).Select(g => (g.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (decimal?)g.Count()))));
        page.Shape("BULLET", "Spend against budget, by property", "Nothing spent.", "CURRENCY",
            properties.Select(p => new ChartPoint(page.Name(p), (double)year.Where(e => e.PropertyCode == p).Sum(e => e.ActualCost ?? 0), Target: (double)year.Where(e => e.PropertyCode == p).Sum(e => e.PlannedCost))));
        var months = Enumerable.Range(0, 12).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i - 11)).ToList();
        page.Chart("MULTIPLES", "Attendance by programme type", "No events in the last year.",
            [.. year.Count == 0 ? [] : Types.Select(t => ReviewPage.Series(t, Words(t), "COUNT",
                months.Select(m => (m.ToString("MMM yy", CultureInfo.InvariantCulture), (decimal?)year.Where(e => e.TypeCode == t && e.EventDate.Year == m.Year && e.EventDate.Month == m.Month).Sum(e => e.Attendance ?? 0)))))]);
        page.Chart("RADAR", "Programme mix, the three properties holding most events", "No events in the last year.",
            [.. year.GroupBy(e => e.PropertyCode).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Take(3)
                .Select(g => ReviewPage.Series(g.Key, page.Name(g.Key), "COUNT", Types.Select(t => (Words(t), (decimal?)g.Count(e => e.TypeCode == t)))))]);

        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("planned", "Planned, soonest first", [("Property", "TEXT"), ("Type", "TEXT"), ("On", "DATE"), ("Budget", "CURRENCY")],
            f.Events.Where(e => e.EventDate > page.AsOf).OrderBy(e => e.EventDate).ThenBy(e => e.EventCode, StringComparer.Ordinal).Select(e => new ReviewLine(e.EventCode,
                [page.Name(e.PropertyCode), Words(e.TypeCode), e.EventDate, e.PlannedCost], $"{Words(e.TypeCode)} event at {page.Name(e.PropertyCode)}", Property(e.PropertyCode),
                Actions: ["approve-event-budget"], Amount: e.PlannedCost)),
            "Nothing is planned.");
        page.List("thin", "Few came", [("Property", "TEXT"), ("Type", "TEXT"), ("On", "DATE"), ("Spent", "CURRENCY"), ("Came", "COUNT")],
            thin.OrderByDescending(e => e.ActualCost).ThenBy(e => e.EventCode, StringComparer.Ordinal).Select(e => new ReviewLine(e.EventCode,
                [page.Name(e.PropertyCode), Words(e.TypeCode), e.EventDate, e.ActualCost, e.Attendance], $"{Words(e.TypeCode)} programme at {page.Name(e.PropertyCode)}", Property(e.PropertyCode),
                Actions: ["repeat-programme", "retire-programme", "record-attendance"])),
            "Every event that cost money drew a fair turnout.");
        page.List("gaps", "Move-in months with no programme", [("Property", "TEXT"), ("Month", "DATE")],
            gaps.Select(g => new ReviewLine($"{g.PropertyCode}-{g.Month:yyyyMM}", [page.Name(g.PropertyCode), g.Month], $"Move-in programme at {page.Name(g.PropertyCode)}", Property(g.PropertyCode))),
            "Every property had a programme in its move-in month.");
        page.RecordList("plans", "Events planned here", ["EVENT_PLAN", "EVENT_BUDGET"], [("Budget", "CURRENCY", r => r.Amount)], "None planned here.");
        page.RecordList("calls", "Repeat, retire and counts", ["PROGRAMME_CALL", "ATTENDANCE_RECORD"], [], "None recorded.");
        page.Command("plan-event");
        return page.Build("Events held and planned as of the date. Attendance beside renewal shows an association only, not a cause. Events a resident sees are planned in Campus Living.");
    }
}
