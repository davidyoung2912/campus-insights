using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Head office and shared services (E29): where work is done, how long it takes and what comes back. It describes teams and steps, never a person.</summary>
public static class SharedServiceReviews
{
    /// <summary>Starting value, untuned: a type of work with this share handed back is high.</summary>
    public const decimal HighHandBack = 0.08m;
    public static readonly string[] Places = ["SITE", "CENTRAL"];
    private static readonly string[] Steps = ["RECEIVED", "CHECKED", "RETURNED", "APPROVED", "CLOSED"];

    public static decimal? HoursEach(IEnumerable<ServiceWorkRow> rows)
    {
        var list = rows.ToList();
        return GrowthReviews.Ratio(list.Sum(w => w.ElapsedHours), list.Sum(w => w.Volume), 1);
    }

    private static string Words(string code) => ReviewCatalog.Words(code);

    public static BuiltReview SharedService(ReviewPage page, SharedServiceFacts f)
    {
        var last = f.Work.Select(w => w.MonthStartDate).DefaultIfEmpty().Max();
        var month = f.Work.Where(w => w.MonthStartDate == last).ToList();
        var groups = month.GroupBy(w => (w.WorkTypeCode, w.PlaceCode)).Select(g => (g.Key.WorkTypeCode, g.Key.PlaceCode, Hours: HoursEach(g), Target: g.Max(w => w.TargetHours),
            Back: GrowthReviews.Ratio(g.Sum(w => w.HandBacks), g.Sum(w => w.Volume), 4), Volume: g.Sum(w => w.Volume))).ToList();
        var late = groups.Where(g => g.Hours > g.Target).ToList();

        page.Figure("volume", "Pieces of work, latest month", "COUNT", month.Sum(w => w.Volume));
        page.Figure("central", "Done by a central team", "PERCENT", GrowthReviews.Ratio(month.Where(w => w.PlaceCode == "CENTRAL").Sum(w => w.Volume), month.Sum(w => w.Volume), 4));
        page.Figure("back", "Handed back", "PERCENT", GrowthReviews.Ratio(month.Sum(w => w.HandBacks), month.Sum(w => w.Volume), 4));
        page.Figure("late", "Kinds of work past target", "COUNT", late.Count);
        page.Figure("cost", "Cost to serve a bed, latest month", "CURRENCY", GrowthReviews.Ratio(month.Sum(w => w.Cost), f.Beds.Sum(b => b.Beds), 2));

        var types = month.GroupBy(w => w.WorkTypeCode).OrderByDescending(g => g.Sum(w => w.Volume)).Select(g => g.Key).ToList();
        page.Chart("MARIMEKKO", "Work by type and where it is done, latest month", "No work recorded.",
            [.. types.Count == 0 ? [] : Places.Select(p => ReviewPage.Series(p, Words(p), "COUNT", types.Select(t => (Words(t), (decimal?)month.Where(w => w.WorkTypeCode == t && w.PlaceCode == p).Sum(w => w.Volume)))))]);
        page.Shape("PROCESSMAP", "Where work travels, last twelve months", "No steps recorded.", "COUNT",
            Steps.Where(s => f.Steps.Any(x => x.StepCode == s)).Select(s =>
            {
                var mine = f.Steps.Where(x => x.StepCode == s).ToList();
                var links = mine.Where(x => x.NextStepCode is not null).GroupBy(x => x.NextStepCode!).Select(g => new ChartPointLink(g.Key, g.Sum(x => x.Volume))).ToList();
                var volume = mine.Sum(x => x.Volume);
                return new ChartPoint(s, volume, Words(s), Size: (double)(GrowthReviews.Ratio(mine.Sum(x => x.TotalHours), volume, 1) ?? 0), Links: links);
            }));
        page.Shape("BOXPLOT", "Hours in each step, across properties and months", "Too few months.", "COUNT", Steps.Where(s => s != "CLOSED").Select(s =>
        {
            var hours = f.Steps.Where(x => x.StepCode == s && x.Volume > 0).GroupBy(x => (x.PropertyCode, x.MonthStartDate)).Select(g => (int)Math.Round((decimal)g.Sum(x => x.TotalHours) / g.Sum(x => x.Volume))).Order().ToList();
            return hours.Count < ScreeningReviews.BoxMinimum ? null : new ChartPoint(Words(s), (double)ScreeningReviews.Quantile(hours, 0.5m), $"{Words(s)}: {hours.Count} property months",
                Low: hours[0], High: hours[^1], Size: hours.Count, Q1: (double)ScreeningReviews.Quantile(hours, 0.25m), Q3: (double)ScreeningReviews.Quantile(hours, 0.75m));
        }).OfType<ChartPoint>());
        page.Shape("STRIP", "Cost to serve a bed across properties, latest month", "No work recorded.", "CURRENCY",
            f.Beds.Where(b => b.Beds > 0 && month.Any(w => w.PropertyCode == b.PropertyCode))
                .Select(b => new ChartPoint(page.Name(b.PropertyCode), (double)Math.Round(month.Where(w => w.PropertyCode == b.PropertyCode).Sum(w => w.Cost) / b.Beds, 2))));
        var weeks = f.Queues.Select(q => q.WeekStartDate).Distinct().Order().ToList();
        page.Chart("HORIZON", "Waiting work by team, week by week", "No queues recorded.",
            [.. f.Queues.GroupBy(q => q.TeamCode).OrderBy(g => g.Key, StringComparer.Ordinal).Select(g => ReviewPage.Series(g.Key, Words(g.Key), "COUNT",
                weeks.Select(w => (w.ToString("d MMM", CultureInfo.InvariantCulture), (decimal?)g.Where(q => q.WeekStartDate == w).Sum(q => q.WaitingCount)))))]);

        page.List("types", "Kinds of work, latest month", [("Work", "TEXT"), ("Where", "TEXT"), ("Volume", "COUNT"), ("Hours each", "NUMBER"), ("Target", "COUNT"), ("Handed back", "PERCENT")],
            groups.OrderByDescending(g => GrowthReviews.Ratio(g.Hours ?? 0, g.Target, 4)).ThenBy(g => g.WorkTypeCode, StringComparer.Ordinal).Select(g => new ReviewLine($"{g.WorkTypeCode}-{g.PlaceCode}",
                [Words(g.WorkTypeCode), Words(g.PlaceCode), g.Volume, g.Hours, g.Target, g.Back], $"{Words(g.WorkTypeCode)} at {Words(g.PlaceCode).ToLowerInvariant()}", page.Properties.FirstOrDefault()?.PropertyId,
                Actions: g.PlaceCode == "SITE" ? ["move-central", "set-service-target"] : ["set-service-target", "rebalance-queue"])),
            "No work recorded.");
        page.RecordList("changes", "Moves, targets and rebalances", ["CENTRAL_MOVE", "SERVICE_TARGET", "QUEUE_REBALANCE"], [("Hours", "COUNT", r => r.Amount)], "Nothing has been changed here.");
        page.RecordList("trials", "Trials", ["CHANGE_TRIAL"], [("Compare on", "DATE", r => r.TargetDate)], "No trial has been set up.");
        page.Command("start-trial");
        return page.Build("Work, steps and queues for teams to the as-of date; no person is recorded. A high hand-back share is 8 percent or more, an untuned value. Nothing here moves any work.");
    }
}
