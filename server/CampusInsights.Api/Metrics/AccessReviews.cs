using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Access and site security (E24): what is broken, when people are locked out, which keys and fobs are still live and whether patrols happened. Nothing tracks movement.</summary>
public static class AccessReviews
{
    /// <summary>Starting value, untuned: days of door and camera uptime shown.</summary>
    public const int DaysShown = 45;

    public static bool Open(SiteFaultRow f) => f.OpenedDate is not null && f.ClosedDate is null;
    /// <summary>A fob still live after its holder moved out.</summary>
    public static bool Live(AccessKeyRow k) => k.KindCode == "FOB" && k.DeactivatedDate is null;
    private static bool OutOn(SiteFaultRow f, DateOnly day) => f.OpenedDate <= day && (f.ClosedDate is null || f.ClosedDate > day);

    private static string Words(string code) => ReviewCatalog.Words(code);
    private static readonly string[] Weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];

    public static BuiltReview Access(ReviewPage page, AccessFacts f)
    {
        var open = f.Faults.Where(Open).ToList();
        var live = f.Keys.Where(Live).ToList();
        var missing = f.Keys.Where(k => k.ReturnedDate is null).ToList();

        page.Figure("faults", "Faults open", "COUNT", open.Count);
        page.Figure("doors", "Entry doors out", "COUNT", open.Count(x => x.KindCode == "DOOR"));
        page.Figure("live", "Fobs live after move-out", "COUNT", live.Count);
        page.Figure("missing", "Keys and fobs not returned", "COUNT", missing.Count);
        page.Figure("patrol", "Patrol hours done, eight weeks", "PERCENT", GrowthReviews.Ratio(f.Patrols.Sum(p => p.DoneHours), f.Patrols.Sum(p => p.PlannedHours), 4));

        var worst = open.GroupBy(x => x.PropertyCode).OrderByDescending(g => g.Count(x => x.KindCode != "LIGHT")).ThenByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).FirstOrDefault()?.Key;
        var site = f.Faults.Where(x => x.PropertyCode == worst).GroupBy(x => x.SpotCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => g.ToList()).ToList();
        var days = Enumerable.Range(0, DaysShown).Select(i => page.AsOf.AddDays(i - DaysShown + 1)).ToList();
        page.Chart("UPTIME", worst is null ? "Doors and cameras, day by day" : $"Doors and cameras: {page.Name(worst)}", "No fault is open.",
            [.. site.Where(g => g[0].KindCode != "LIGHT").Select(g => ReviewPage.Series(g[0].SpotCode, g[0].SpotName, "COUNT",
                days.Select(d => (d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), (decimal?)(g.Any(x => OutOn(x, d)) ? 0 : 2)))))]);
        page.Shape("SITEPLAN", worst is null ? "Faults on the site" : $"Faults on the site: {page.Name(worst)} (schematic)", "No fault is open.", "COUNT",
            site.Select(g => new ChartPoint(g[0].SpotName, g.Any(Open) ? 0 : 2, Px: g[0].PlanX, Py: g[0].PlanY)));
        var hours = f.Lockouts.Select(l => l.OccurredAtUtc.Hour).Distinct().Order().ToList();
        page.Chart("PUNCHCARD", "Lockouts by day and hour", "No lockouts recorded.",
            [.. f.Lockouts.Count == 0 ? [] : Weekdays.Select((day, i) => ReviewPage.Series(day, day, "COUNT",
                hours.Select(h => ($"{h:00}:00", (decimal?)f.Lockouts.Count(l => ((int)l.OccurredAtUtc.DayOfWeek + 6) % 7 == i && l.OccurredAtUtc.Hour == h)))))]);
        var properties = f.Keys.Select(k => k.PropertyCode).Distinct().Order(StringComparer.Ordinal).ToList();
        page.Chart("SLOPE", "Keys and fobs out: two weeks after move-out and now", "No keys due back.",
            ReviewPage.Series("then", "Two weeks after", "COUNT", properties.Select(p => (page.Name(p), (decimal?)f.Keys.Count(k => k.PropertyCode == p && (k.ReturnedDate is null || k.ReturnedDate > k.MoveOutDate.AddDays(14)))))),
            ReviewPage.Series("now", "Now", "COUNT", properties.Select(p => (page.Name(p), (decimal?)missing.Count(k => k.PropertyCode == p)))));
        page.Shape("BULLET", "Patrol hours against plan, eight weeks", "No patrol weeks.", "COUNT",
            f.Patrols.GroupBy(p => p.PropertyCode).OrderBy(g => GrowthReviews.Ratio(g.Sum(p => p.DoneHours), g.Sum(p => p.PlannedHours), 4)).ThenBy(g => g.Key, StringComparer.Ordinal).Take(8)
                .Select(g => new ChartPoint(page.Name(g.Key), g.Sum(p => p.DoneHours), Target: g.Sum(p => p.PlannedHours))));

        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("faults", "Faults open, doors first", [("Place", "TEXT"), ("Property", "TEXT"), ("Kind", "TEXT"), ("Since", "DATE")],
            open.OrderBy(x => x.KindCode == "DOOR" ? 0 : x.KindCode == "CAMERA" ? 1 : 2).ThenBy(x => x.OpenedDate).ThenBy(x => x.FaultCode, StringComparer.Ordinal).Select(x => new ReviewLine(x.FaultCode!,
                [x.SpotName, page.Name(x.PropertyCode), Words(x.KindCode), x.OpenedDate], $"{x.SpotName} at {page.Name(x.PropertyCode)}", Property(x.PropertyCode), Actions: ["raise-fault"])),
            "No fault is open.");
        page.List("fobs", "Fobs still live after move-out", [("Fob", "TEXT"), ("Property", "TEXT"), ("Moved out", "DATE"), ("Returned", "DATE")],
            live.OrderBy(k => k.ReturnedDate is null ? 0 : 1).ThenBy(k => k.MoveOutDate).ThenBy(k => k.KeyCode, StringComparer.Ordinal).Select(k => new ReviewLine(k.KeyCode,
                [k.KeyCode, page.Name(k.PropertyCode), k.MoveOutDate, k.ReturnedDate], $"Fob {k.KeyCode}", Property(k.PropertyCode),
                Actions: k.ReturnedDate is null ? ["deactivate-fob", "charge-replacement"] : ["deactivate-fob"])),
            "Every fob has been deactivated.");
        page.RecordList("asked", "Reported by residents and technicians", ["LOCKOUT_REPORT", "LOST_FOB", "DOOR_REPAIR"], [], "Nothing is waiting.");
        page.RecordList("work", "Fobs, faults and charges", ["FOB_DEACTIVATE", "SITE_FAULT", "KEY_CHARGE"], [("Amount", "CURRENCY", r => r.Amount)], "Nothing recorded here.");
        page.RecordList("patrols", "Patrol cover changes", ["PATROL_CHANGE"], [("Hours a week", "COUNT", r => r.Amount)], "No change has been recorded.");
        page.Command("adjust-patrol");
        return page.Build("Faults, lockouts, keys and patrol hours to the as-of date, on a schematic that is not a map. No record of who went where is held. This is not emergency dispatch.");
    }
}
