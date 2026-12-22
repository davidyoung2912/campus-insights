using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Weather, emergencies and business continuity (E13): what each site is exposed to, what an event took out of use and whether plans and drills are current. This is not emergency dispatch.</summary>
public static class EmergencyReviews
{
    /// <summary>Starting values, untuned: a plan is reviewed once a year and a drill held every six months.</summary>
    public const int PlanDays = 365;
    public const int DrillDays = 182;
    public const int WarnDays = 30;

    public static readonly string[] Hazards = ["STORM", "FLOOD", "FIRE", "HEAT", "WINTER", "POWER"];

    /// <summary>Current (2), due within the warning days (1) or out of date, including never done (0).</summary>
    public static int Currency(DateOnly? last, int everyDays, DateOnly asOf)
    {
        if (last is not { } d) return 0;
        var left = d.AddDays(everyDays).DayNumber - asOf.DayNumber;
        return left < 0 ? 0 : left <= WarnDays ? 1 : 2;
    }

    /// <summary>What an owner would pay of a loss before the insurer: the loss up to the deductible.</summary>
    public static decimal Retained(decimal damage, decimal deductible) => Math.Min(damage, deductible);

    public static BuiltReview Emergencies(ReviewPage page, EmergencyFacts f)
    {
        var open = f.Events.Where(e => e.EndDate is null).ToList();
        var year = f.Events.Where(e => e.StartDate > page.AsOf.AddMonths(-12)).ToList();
        var lapsed = f.Plans.Where(p => Currency(p.PlanReviewedDate, PlanDays, page.AsOf) == 0 || Currency(p.LastDrillDate, DrillDays, page.AsOf) == 0).ToList();

        page.Figure("open", "Events still open", "COUNT", open.Count);
        page.Figure("beds", "Beds out of use now", "BEDS", open.Sum(e => e.BedsOutNow));
        page.Figure("damage", "Damage estimated, last twelve months", "CURRENCY", year.Sum(e => e.DamageEstimate));
        page.Figure("retained", "Of it below deductibles", "CURRENCY", year.Sum(e => Retained(e.DamageEstimate, f.Plans.FirstOrDefault(p => p.PropertyCode == e.PropertyCode)?.Deductible ?? 0)));
        page.Figure("lapsed", "Plans or drills out of date", "COUNT", lapsed.Count, "Properties");

        var chosen = (open.Count > 0 ? open : year).OrderByDescending(e => e.DamageEstimate).FirstOrDefault();
        var buildings = chosen is null ? [] : f.Buildings.Where(b => b.PropertyCode == chosen.PropertyCode).OrderBy(b => b.BuildingCode, StringComparer.Ordinal).ToList();
        page.Shape("SITEPLAN", chosen is null ? "Buildings affected" : $"{page.Name(chosen.PropertyCode)}: {ReviewCatalog.Words(chosen.HazardCode).ToLowerInvariant()}, buildings affected", "No event in the last twelve months.", "COUNT",
            buildings.Select((b, i) => new ChartPoint(b.BuildingName, chosen!.AffectedBuildings.Split(',').Contains(b.BuildingCode) ? 0 : 2, Px: 18 + i % 3 * 32, Py: 24 + i / 3 * 34)));

        page.Chart("HEATMAP", "Hazard by property (0 none to 3 high)", "No exposure recorded.",
            [.. f.Exposure.GroupBy(x => x.PropertyCode).OrderByDescending(g => g.Sum(x => x.LevelNumber)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => ReviewPage.Series(g.Key, page.Name(g.Key), "COUNT",
                Hazards.Select(h => (ReviewCatalog.Words(h), (decimal?)(g.FirstOrDefault(x => x.HazardCode == h)?.LevelNumber ?? 0)))))]);

        page.Chart("BUBBLE", "Insured value against deductible", "No continuity plans recorded.", "Insured value", "Deductible",
            new ChartSeries("deductible", "Deductible", "CURRENCY", f.Plans.Select(p => new ChartPoint((double)p.InsuredValue, (double)p.Deductible, Label: page.Name(p.PropertyCode), Size: page.Property(p.PropertyCode)?.Beds)).ToList(), XUnit: "CURRENCY"));

        var longest = f.Events.Where(e => f.Days.Any(d => d.EventCode == e.EventCode)).OrderByDescending(e => e.StartDate).FirstOrDefault();
        page.Chart("AREA", longest is null ? "Beds out of use over an event" : $"Beds out of use: {page.Name(longest.PropertyCode)}", "No event took beds out of use.",
            [.. longest is null ? [] : new[] { ReviewPage.Series("beds", "Beds out", "BEDS", f.Days.Where(d => d.EventCode == longest.EventCode).OrderBy(d => d.Day)
                .Select(d => (d.Day.ToString("d MMM", CultureInfo.InvariantCulture), (decimal?)d.BedsOut))) }]);

        page.Chart("STATUS", "Plan and drill currency", "No continuity plans recorded.",
            [.. f.Plans.OrderBy(p => p.PropertyCode, StringComparer.Ordinal).Select(p => new ChartSeries(p.PropertyCode, page.Name(p.PropertyCode), "COUNT",
                new[] { ("Plan", p.PlanReviewedDate, PlanDays), ("Drill", p.LastDrillDate, DrillDays) }.Select(x =>
                {
                    var state = Currency(x.Item2, x.Item3, page.AsOf);
                    return new ChartPoint(x.Item1, state, Label: state == 2 ? "Current" : state == 1 ? "Due soon" : "Out of date");
                }).ToList()))]);

        var handled = page.Records.Where(r => r.SubjectCode is not null && ReviewStatus.IsLive(r.StatusCode)).Select(r => r.SubjectCode!).ToHashSet(StringComparer.Ordinal);
        Guid? Property(string code) => page.Property(code)?.PropertyId;
        page.List("events", "Events, newest first", [("Property", "TEXT"), ("Hazard", "TEXT"), ("Started", "DATE"), ("Ended", "DATE"), ("Beds out", "COUNT"), ("Damage", "CURRENCY")],
            f.Events.OrderByDescending(e => e.StartDate).ThenBy(e => e.EventCode, StringComparer.Ordinal).Select(e => new ReviewLine(e.EventCode,
                [page.Name(e.PropertyCode), ReviewCatalog.Words(e.HazardCode), e.StartDate, e.EndDate, e.BedsOutNow, e.DamageEstimate], $"{ReviewCatalog.Words(e.HazardCode)} at {page.Name(e.PropertyCode)}",
                Property(e.PropertyCode), Actions: e.EndDate is null || e.StartDate > page.AsOf.AddMonths(-3) ? ["mark-building", "relocate-beds", "open-claim"] : [], Amount: e.DamageEstimate)),
            "No events.");
        page.List("plans", "Plans and drills out of date or due", [("Property", "TEXT"), ("Plan reviewed", "DATE"), ("Last drill", "DATE")],
            f.Plans.Where(p => Currency(p.PlanReviewedDate, PlanDays, page.AsOf) < 2 || Currency(p.LastDrillDate, DrillDays, page.AsOf) < 2).OrderBy(p => p.LastDrillDate).Select(p =>
                new ReviewLine(p.PropertyCode, [page.Name(p.PropertyCode), p.PlanReviewedDate, p.LastDrillDate], $"Continuity at {page.Name(p.PropertyCode)}", Property(p.PropertyCode),
                    Actions: handled.Contains(p.PropertyCode) ? [] : ["record-drill", "review-plan"])),
            "Every plan and drill is current.");
        page.Command("open-incident");
        page.RecordList("incidents", "Incident checklists", ["INCIDENT_ROOM"], [], "None opened.");
        page.RecordList("recorded", "Recorded here", ["BUILDING_AFFECTED", "BED_RELOCATION", "EVENT_CLAIM", "DRILL", "PLAN_REVIEW"], [], "Nothing recorded.");
        return page.Build("Fictional events and exposure to the as-of date. A record here is a note of what staff did; it sends no alert and is not emergency dispatch. In an emergency use the site's emergency procedure and services.");
    }
}
