using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Conduct (E21): coded cases and how they were closed. Single cases are listed only when one property is in view; above that there are counts alone.</summary>
public static class ConductReviews
{
    /// <summary>Starting value, untuned: this many cases in one building in thirty days is a cluster.</summary>
    public const int ClusterCases = 12;

    public static bool Overdue(ConductCaseRow c, DateOnly asOf) => c.ClosedDate is null && c.FollowUpDueDate < asOf;

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static readonly string[] Weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    public static BuiltReview Conduct(ReviewPage page, ConductFacts f)
    {
        var one = page.Properties.Count == 1;
        var clusters = f.Cases.Where(c => DateOnly.FromDateTime(c.OccurredAtUtc) > page.AsOf.AddDays(-30)).GroupBy(c => (c.PropertyCode, c.BuildingName)).Where(g => g.Count() >= ClusterCases).ToList();
        var overdue = f.Cases.Where(c => Overdue(c, page.AsOf)).ToList();

        page.Figure("cases", "Cases in twelve months", "COUNT", f.Cases.Count);
        page.Figure("open", "Not closed", "COUNT", f.Cases.Count(c => c.ClosedDate is null));
        page.Figure("overdue", "Follow-up overdue", "COUNT", overdue.Count);
        page.Figure("repeat", "Repeat share", "PERCENT", GrowthReviews.Ratio(f.Cases.Count(c => c.IsRepeat), f.Cases.Count, 4));
        page.Figure("clusters", "Buildings with a cluster", "COUNT", clusters.Count, $"{ClusterCases} or more in thirty days");

        var types = f.Cases.GroupBy(c => c.TypeCode).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
        page.Chart("PARETO", "Types of case", "No cases recorded.", ReviewPage.Series("types", "Cases", "COUNT", types.Select(t => (Words(t), (decimal?)f.Cases.Count(c => c.TypeCode == t)))));
        var weeks = Enumerable.Range(0, 12).Select(i => page.AsOf.AddDays(-7 * (11 - i) - 6)).ToList();
        page.Chart("HEATMAP", "Cases by building and week", "No cases in the last twelve weeks.",
            [.. f.Cases.GroupBy(c => (c.PropertyCode, c.BuildingName)).OrderByDescending(g => g.Count(c => DateOnly.FromDateTime(c.OccurredAtUtc) >= weeks[0])).ThenBy(g => g.Key.PropertyCode, StringComparer.Ordinal).Take(8)
                .Select(g => ReviewPage.Series($"{g.Key.PropertyCode}-{g.Key.BuildingName}", $"{page.Name(g.Key.PropertyCode)}, {g.Key.BuildingName}", "COUNT",
                    weeks.Select(w => (w.ToString("d MMM", CultureInfo.InvariantCulture), (decimal?)g.Count(c => DateOnly.FromDateTime(c.OccurredAtUtc) >= w && DateOnly.FromDateTime(c.OccurredAtUtc) < w.AddDays(7))))))]);
        var outcomes = f.Cases.Select(c => c.OutcomeCode ?? "OPEN").Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("SANKEY", "From case to notice to outcome", "No cases recorded.",
            [.. outcomes.Select(o => ReviewPage.Series(o, Words(o), "COUNT", new[] { ("Notice sent", true), ("No notice", false) }
                .Select(n => (n.Item1, (decimal?)f.Cases.Count(c => (c.NoticeDate is not null) == n.Item2 && (c.OutcomeCode ?? "OPEN") == o)))))]);
        var quiet = f.Cases.Where(c => c.TypeCode == "QUIET_HOURS").ToList();
        var hours = quiet.Select(c => c.OccurredAtUtc.Hour).Distinct().Order().ToList();
        page.Chart("PUNCHCARD", "Quiet-hours cases by day and hour", "No quiet-hours cases.",
            [.. quiet.Count == 0 ? [] : Weekdays.Select((day, i) => ReviewPage.Series(day, day, "COUNT",
                hours.Select(h => ($"{h:00}:00", (decimal?)quiet.Count(c => ((int)c.OccurredAtUtc.DayOfWeek + 6) % 7 == i && c.OccurredAtUtc.Hour == h)))))]);
        var months = Enumerable.Range(0, 12).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i - 11)).ToList();
        page.Chart("LINE", "Repeat share by month", "No cases recorded.", ReviewPage.Series("repeat", "Repeat share", "PERCENT", f.Cases.Count == 0 ? [] : months.Select(m =>
        {
            var mine = f.Cases.Where(c => c.OccurredAtUtc.Year == m.Year && c.OccurredAtUtc.Month == m.Month).ToList();
            return (m.ToString("MMM yy", CultureInfo.InvariantCulture), GrowthReviews.Ratio(mine.Count(c => c.IsRepeat), mine.Count, 4));
        })));

        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("clusters", "Buildings with a cluster", [("Property", "TEXT"), ("Building", "TEXT"), ("Cases", "COUNT")],
            clusters.OrderByDescending(g => g.Count()).Select(g => new ReviewLine($"{g.Key.PropertyCode}-{g.Key.BuildingName}", [page.Name(g.Key.PropertyCode), g.Key.BuildingName, g.Count()],
                $"Cluster in {g.Key.BuildingName} at {page.Name(g.Key.PropertyCode)}", Property(g.Key.PropertyCode), Actions: ["set-follow-up"])),
            "No building has a cluster.");
        page.List("open", one ? "Open cases, follow-up first" : "Open cases are listed when one property is chosen", [("Case", "TEXT"), ("Building", "TEXT"), ("Type", "TEXT"), ("Happened", "DATE"), ("Follow up by", "DATE")],
            !one ? [] : f.Cases.Where(c => c.ClosedDate is null).OrderBy(c => c.FollowUpDueDate).ThenBy(c => c.CaseCode, StringComparer.Ordinal).Select(c => new ReviewLine(c.CaseCode,
                [c.CaseCode, c.BuildingName, Words(c.TypeCode), DateOnly.FromDateTime(c.OccurredAtUtc), c.FollowUpDueDate], $"{Words(c.TypeCode)} case {c.CaseCode}", Property(c.PropertyCode),
                Actions: c.NoticeDate is null ? ["record-notice", "set-follow-up", "close-case"] : ["set-follow-up", "close-case"])),
            one ? "No case is open." : "Choose a property to see single cases.");
        page.RecordList("work", "Concerns, notices, follow-ups and closures", ["CONDUCT_CONCERN", "CONDUCT_NOTICE", "CONDUCT_FOLLOW_UP", "CONDUCT_CLOSE"], [("By", "DATE", r => r.TargetDate)], "Nothing recorded here.");
        page.Command("log-concern");
        return page.Build("Coded cases by building to the as-of date. No names, no narrative and no health information. A safety matter belongs to Campus Safety, not here.");
    }
}
