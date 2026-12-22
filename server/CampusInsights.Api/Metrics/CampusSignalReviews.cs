using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Campus intelligence (E32): what is coming at each campus and how properties are reached. Area counts only; nothing follows a student.</summary>
public static class CampusSignalReviews
{
    /// <summary>Starting values, untuned: a crowd this size is large, a shuttle under this share on time is below level, and events this many days ahead need a plan.</summary>
    public const int LargeCrowd = 15000;
    public const decimal OnTimeLevel = 0.85m;
    public const int PlanAheadDays = 60;
    private static readonly string[] Weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    public static bool Large(CampusEventRow e) => e.ExpectedCrowd >= LargeCrowd;

    /// <summary>Deposits per admission now against the same month a year earlier; positive is better.</summary>
    public static decimal? DepositChange(IReadOnlyList<AdmissionSignalRow> signals, string campus)
    {
        var latest = signals.Where(s => s.CampusName == campus).OrderByDescending(s => s.FallYear).ThenByDescending(s => s.AsOfDate).FirstOrDefault();
        if (latest is null) return null;
        var before = signals.FirstOrDefault(s => s.CampusName == campus && s.FallYear == latest.FallYear - 1 && s.AsOfDate == latest.AsOfDate.AddYears(-1));
        return before is null || latest.Admitted == 0 || before.Admitted == 0 ? null : Math.Round((decimal)latest.Deposited / latest.Admitted - (decimal)before.Deposited / before.Admitted, 4);
    }

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static string Month(DateOnly m) => m.ToString("MMM yy", CultureInfo.InvariantCulture);
    private static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public static BuiltReview CampusSignal(ReviewPage page, CampusSignalFacts f)
    {
        var campuses = f.Access.Select(a => a.CampusName).Distinct().Order(StringComparer.Ordinal).ToList();
        var ahead = f.Events.Where(e => e.EventDate >= page.AsOf && e.EventDate <= page.AsOf.AddDays(PlanAheadDays) && Large(e)).ToList();
        var falling = campuses.Where(c => DepositChange(f.Signals, c) < 0).ToList();
        var recent = f.Shuttles.Where(s => s.ServiceDate > page.AsOf.AddDays(-30)).ToList();
        var below = recent.GroupBy(s => (s.CampusName, s.RouteCode)).Select(g => (g.Key.CampusName, g.Key.RouteCode, OnTime: Math.Round(g.Average(s => s.OnTimeShare), 4))).Where(x => x.OnTime < OnTimeLevel).ToList();

        page.Figure("events", $"Large events in the next {PlanAheadDays} days", "COUNT", ahead.Count);
        page.Figure("rules", "Housing rule changes announced", "COUNT", f.Rules.Count(r => r.EffectiveFallYear >= page.AsOf.Year));
        page.Figure("falling", "Campuses with deposits behind last year", "COUNT", falling.Count);
        page.Figure("shuttles", "Shuttle routes below their level", "COUNT", below.Count);
        page.Figure("walk", "Average walk to campus, minutes", "NUMBER", f.Access.Count == 0 ? null : Math.Round((decimal)f.Access.Average(a => a.WalkMinutes), 1));

        page.Chart("CALENDAR", "Days that shape demand: exams, breaks, orientation and aid", "No dates recorded.", ReviewPage.Series("dates", "Campuses", "COUNT",
            f.Dates.Where(d => d.KindCode != "TERM").SelectMany(d => Enumerable.Range(0, d.ToDate.DayNumber - d.FromDate.DayNumber + 1).Select(i => d.FromDate.AddDays(i)))
                .Where(d => d > page.AsOf.AddMonths(-3) && d <= page.AsOf.AddMonths(9)).GroupBy(d => d).OrderBy(g => g.Key).Select(g => (Iso(g.Key), (decimal?)g.Count()))));
        var fall = f.Signals.Select(s => s.FallYear).DefaultIfEmpty().Max();
        var latest = f.Signals.Where(s => s.FallYear == fall).GroupBy(s => s.CampusName).Select(g => g.OrderByDescending(s => s.AsOfDate).First()).ToList();
        page.Shape("FUNNEL", $"Admitted to deposited to housed, fall {fall}", "No admissions signal.", "COUNT",
            latest.Count == 0 ? [] : [new ChartPoint("Admitted", latest.Sum(s => s.Admitted)), new ChartPoint("Deposited", latest.Sum(s => s.Deposited)), new ChartPoint("Housed", latest.Sum(s => s.Housed))]);
        page.Shape("WATERFALL", "Students free to live off campus after announced rule changes", "No rule change announced.", "COUNT",
            f.Rules.Count == 0 || latest.Count == 0 ? [] : ReviewPage.Bridge(("Deposited", latest.Sum(s => s.Deposited)), f.Rules.OrderByDescending(r => r.StudentsAffected).Select(r => (r.CampusName, (decimal)-r.StudentsAffected)), "Free to live off campus"));
        var years = f.Beds.Select(b => b.FallYear).Distinct().Order().ToList();
        page.Chart("STACKED_AREA", "On-campus and private beds over years", "No bed counts.",
            [.. years.Count == 0 ? [] : new[] { ("On campus", true), ("Private", false) }.Select(s => ReviewPage.Series(s.Item1, s.Item1, "BEDS",
                years.Select(y => ($"{y}", (decimal?)f.Beds.Where(b => b.FallYear == y).Sum(b => s.Item2 ? b.OnCampusBeds : b.PrivateBeds)))))]);
        page.Chart("SCATTER", "Deposit rate beside beds per admission, by campus (association only)", "No signals to compare.", "Deposits per admission", "Beds per admission",
            new ChartSeries("campuses", "Campuses", "PERCENT", latest.Select(s =>
                GrowthReviews.Ratio(s.Deposited, s.Admitted, 4) is { } x && GrowthReviews.Ratio(f.Beds.Where(b => b.CampusName == s.CampusName && b.FallYear == fall - 1).Sum(b => b.PrivateBeds), s.Admitted, 4) is { } y
                    ? new ChartPoint((double)x, (double)y, s.CampusName) : null).OfType<ChartPoint>().ToList(), "PERCENT"));

        var shown = f.Access.GroupBy(a => a.CampusName).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.ToList() ?? [];
        page.Shape("SITEPLAN", shown.Count == 0 ? "Walk time on a campus plan" : $"Walk time to {shown[0].CampusName} (schematic)", "No property in view.", "COUNT",
            shown.Select(a => new ChartPoint(page.Name(a.PropertyCode), a.WalkMinutes <= 10 ? 2 : a.WalkMinutes <= 20 ? 1 : 0, $"{a.WalkMinutes} min walk, {a.RideMinutes} ride", Px: a.PlanX, Py: a.PlanY)));
        var hourList = f.Hours.Select(h => h.HourNumber).Distinct().Order().ToList();
        page.Chart("PUNCHCARD", "Shuttle riders by day and hour, a typical week", "No ridership.",
            [.. f.Hours.Count == 0 ? [] : Weekdays.Select((day, i) => ReviewPage.Series(day, day, "COUNT",
                hourList.Select(h => ($"{h:00}:00", (decimal?)f.Hours.Where(x => x.WeekdayNumber == i && x.HourNumber == h).Sum(x => x.Riders)))))]);
        page.Shape("BUBBLE", "Ride time against rent, by property", "No property in view.", "CURRENCY",
            f.Access.Select(a => new ChartPoint(a.RideMinutes, (double)a.MonthlyRent, page.Name(a.PropertyCode), Size: page.Property(a.PropertyCode)?.Beds ?? 0)));
        var routes = f.Shuttles.Select(s => (s.CampusName, s.RouteCode)).Distinct().OrderBy(x => below.Any(b => b.CampusName == x.CampusName && b.RouteCode == x.RouteCode) ? 0 : 1).ThenBy(x => x.CampusName, StringComparer.Ordinal).ThenBy(x => x.RouteCode, StringComparer.Ordinal).Take(6).ToList();
        page.Chart("UPTIME", "Shuttle on time, day by day (routes below level first)", "No shuttle samples.",
            [.. routes.Select(r => ReviewPage.Series($"{r.CampusName}-{r.RouteCode}", $"{r.CampusName}, {Words(r.RouteCode)}", "COUNT",
                f.Shuttles.Where(s => s.CampusName == r.CampusName && s.RouteCode == r.RouteCode).OrderBy(s => s.ServiceDate).Select(s => (Iso(s.ServiceDate), (decimal?)(s.OnTimeShare < 0.75m ? 0 : s.OnTimeShare < OnTimeLevel ? 1 : 2)))))]);
        page.Shape("BULLET", "Riders against capacity, thirty days", "No ridership.", "COUNT",
            recent.GroupBy(s => (s.CampusName, s.RouteCode)).OrderByDescending(g => GrowthReviews.Ratio(g.Sum(s => s.Riders), g.Sum(s => s.Capacity), 4)).Take(8)
                .Select(g => new ChartPoint($"{g.Key.CampusName}, {Words(g.Key.RouteCode)}", Math.Round(g.Average(s => s.Riders), 0), Target: g.Max(s => s.Capacity))));

        var next = f.Dates.Where(d => d.KindCode == "ORIENTATION" && d.FromDate >= page.AsOf.AddMonths(-6)).Select(d => d.FromDate).DefaultIfEmpty().Min();
        page.Shape("LINE", "Days that shape demand, by month", "No dates recorded.", "COUNT",
            f.Dates.Count == 0 ? [] : Enumerable.Range(-3, 12).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i))
                .Select(m => new ChartPoint(Month(m), f.Events.Where(e => e.EventDate.Year == m.Year && e.EventDate.Month == m.Month).Sum(e => e.ExpectedCrowd))));
        var last = f.Safety.Select(s => s.MonthStartDate).DefaultIfEmpty().Max();
        page.Chart("SLOPE", "Area safety reports: a year ago and now", "No counts.",
            ReviewPage.Series("then", "Earliest month", "COUNT", campuses.Select(c => (c, f.Safety.Where(s => s.CampusName == c).OrderBy(s => s.MonthStartDate).Select(s => (decimal?)s.ReportCount).FirstOrDefault()))),
            ReviewPage.Series("now", "Latest month", "COUNT", campuses.Select(c => (c, f.Safety.Where(s => s.CampusName == c && s.MonthStartDate == last).Select(s => (decimal?)s.ReportCount).FirstOrDefault()))));
        page.Chart("RADAR", "Campus profile (100 is the average campus)", "No campus to compare.",
            [.. latest.OrderBy(s => s.CampusName, StringComparer.Ordinal).Take(3).Select(s => ReviewPage.Series(s.CampusName, s.CampusName, "COUNT",
                [("Admitted", Index(s.Admitted, latest.Average(x => x.Admitted))), ("Deposit rate", Index(GrowthReviews.Ratio(s.Deposited, s.Admitted, 4) ?? 0, latest.Average(x => GrowthReviews.Ratio(x.Deposited, x.Admitted, 4) ?? 0))),
                 ("Housed", Index(s.Housed, latest.Average(x => x.Housed)))]))]);
        page.Chart("GRID", "Event weekends: crowd in thousands by campus and month", "No events.",
            [.. f.Events.Where(e => e.EventDate >= page.AsOf).GroupBy(e => e.CampusName).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ReviewPage.Series(g.Key, g.Key, "COUNT",
                Enumerable.Range(0, 6).Select(i => new DateOnly(page.AsOf.Year, page.AsOf.Month, 1).AddMonths(i)).Select(m => (Month(m), (decimal?)Math.Round(g.Where(e => e.EventDate.Year == m.Year && e.EventDate.Month == m.Month).Sum(e => e.ExpectedCrowd) / 1000m, 0)))))]);
        var months = f.Signals.Where(s => s.FallYear == fall).Select(s => s.AsOfDate).Distinct().Order().ToList();
        var ranks = months.ToDictionary(m => m, m => f.Signals.Where(s => s.FallYear == fall && s.AsOfDate == m).OrderByDescending(s => GrowthReviews.Ratio(s.Deposited, s.Admitted, 4)).ThenBy(s => s.CampusName, StringComparer.Ordinal)
            .Select((s, i) => (s.CampusName, Rank: i + 1)).ToDictionary(x => x.CampusName, x => x.Rank, StringComparer.Ordinal));
        page.Chart("BUMP", "Campus rank on deposit rate", "No admissions signal.",
            [.. campuses.Where(c => latest.Any(s => s.CampusName == c)).Select(c => ReviewPage.Series(c, c, "COUNT", months.Select(m => (Month(m), ranks[m].TryGetValue(c, out var rank) ? (decimal?)rank : null))))]);

        Guid? At(string campus) => f.Access.Where(a => a.CampusName == campus).Select(a => page.Property(a.PropertyCode)?.PropertyId).FirstOrDefault();
        page.List("events", "Large events ahead", [("Event", "TEXT"), ("Campus", "TEXT"), ("On", "DATE"), ("Crowd", "COUNT"), ("Parking", "COUNT"), ("Noise", "COUNT")],
            f.Events.Where(e => e.EventDate >= page.AsOf && Large(e)).OrderBy(e => e.EventDate).ThenBy(e => e.EventCode, StringComparer.Ordinal).Select(e => new ReviewLine(e.EventCode,
                [e.EventName, e.CampusName, e.EventDate, e.ExpectedCrowd, e.ParkingLevel, e.NoiseLevel], $"{e.EventName} at {e.CampusName}", At(e.CampusName),
                Actions: ["plan-event-cover", "hold-works", "brief-property"])),
            "No large event is coming.");
        page.List("rules", "University housing rule changes", [("Campus", "TEXT"), ("Announced", "DATE"), ("From fall", "TEXT"), ("Live on through year", "COUNT"), ("Students", "COUNT")],
            f.Rules.OrderByDescending(r => r.AnnouncedDate).Select(r => new ReviewLine(r.RuleCode,
                [r.CampusName, r.AnnouncedDate, $"{r.EffectiveFallYear}", r.LiveOnThroughYear, r.StudentsAffected], $"Housing rule at {r.CampusName}", At(r.CampusName),
                Actions: ["assess-change", "feed-scenario"], Amount: r.StudentsAffected)),
            "No rule change has been announced.");
        page.List("signals", "Deposits behind last year", [("Campus", "TEXT"), ("Change in deposit rate", "PERCENT")],
            falling.Select(c => new ReviewLine($"signal-{c}", [c, DepositChange(f.Signals, c)], $"Admissions at {c}", At(c), Actions: ["plan-marketing", "log-visit"])),
            "No campus is behind last year.");
        page.List("shuttles", "Shuttle routes below their on-time level", [("Campus", "TEXT"), ("Route", "TEXT"), ("On time", "PERCENT")],
            below.OrderBy(x => x.OnTime).Select(x => new ReviewLine($"{x.CampusName}-{x.RouteCode}", [x.CampusName, Words(x.RouteCode), x.OnTime], $"{Words(x.RouteCode)} shuttle at {x.CampusName}", At(x.CampusName),
                Actions: ["raise-transport", "change-timetable"])),
            "Every route is on level.");
        page.RecordList("plans", "Event plans, holds and briefs", ["EVENT_COVER", "WORKS_HOLD", "PROPERTY_BRIEF", "CAMPUS_EVENT_ADDED"], [("By", "DATE", r => r.TargetDate)], "Nothing planned here.");
        page.RecordList("calls", "Assessments, visits and transport issues", ["RULE_CHANGE_ASSESSMENT", "SCENARIO_FEED", "CAMPUS_MARKETING", "CAMPUS_VISIT", "TRANSPORT_ISSUE", "TIMETABLE_CHANGE"], [], "Nothing recorded here.");
        page.Command("add-event");
        return page.Build("Invented campus dates, counts and service samples. Rank and rate comparisons show an association only. Nothing tracks a student's movement or identity.");
    }

    private static decimal? Index(decimal value, double average) => average == 0 ? null : Math.Round(value / (decimal)average * 100, 0);
    private static decimal? Index(decimal value, decimal average) => average == 0 ? null : Math.Round(value / average * 100, 0);
}
