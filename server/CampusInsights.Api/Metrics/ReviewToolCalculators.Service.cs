using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Arithmetic of the shared service and control review tools. Work is counted by team and property: nobody is named.</summary>
public static partial class ToolCalculators
{
    /// <summary>The latest month's work of the chosen kind.</summary>
    private static (List<ServiceWorkRow> Rows, ToolChooserData Chooser) ChosenWork(IReadOnlyList<ServiceWorkRow> work, IReadOnlyDictionary<string, string> choices)
    {
        var last = work.Count == 0 ? default : work.Max(w => w.MonthStartDate);
        var month = work.Where(w => w.MonthStartDate == last).ToList();
        var types = month.GroupBy(w => w.WorkTypeCode).OrderByDescending(g => g.Sum(w => w.Volume)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
        var item = (choices.TryGetValue("work", out var wanted) ? types.FirstOrDefault(t => t == wanted) : null) ?? types.FirstOrDefault();
        return (month.Where(w => w.WorkTypeCode == item).ToList(), new ToolChooserData("work", "Work", item, types.Select(t => new ToolOptionData(t, ReviewCatalog.Words(t))).ToList()));
    }

    public static ToolResultData CentralEffect(IReadOnlyList<ServiceWorkRow> work, IReadOnlyDictionary<string, string> choices)
    {
        var (rows, chooser) = ChosenWork(work, choices);
        var site = rows.Where(w => w.PlaceCode == "SITE").ToList();
        var central = rows.Where(w => w.PlaceCode == "CENTRAL").ToList();
        static decimal? Each(IReadOnlyList<ServiceWorkRow> of, Func<ServiceWorkRow, decimal> value)
        {
            var volume = of.Sum(w => w.Volume);
            return volume == 0 ? null : of.Sum(value) / volume;
        }
        var volume = site.Sum(w => w.Volume);
        var hours = Each(site, w => w.ElapsedHours) - Each(central, w => w.ElapsedHours);
        var cost = Each(site, w => w.Cost) - Each(central, w => w.Cost);
        return ReviewResult("central-effect", new Dictionary<string, decimal>(),
            [Fact("volume", "Items done at sites", "COUNT", volume), Fact("hours", "Elapsed hours less, an item", "NUMBER", hours is { } h ? Math.Round(h, 1, MidpointRounding.AwayFromZero) : null),
                Fact("cost", "Cost less a month", "CURRENCY", cost is { } c ? ReviewCents(c * volume) : null)],
            "The latest month, per item at sites less per item centrally, on the site volume. Elapsed hours are waiting and working together, not effort saved. Central figures may not hold with more work.",
            site.Count == 0 || central.Count == 0 ? "This work is not done in both places, so there is nothing to compare." : hours < 0m || cost < 0m ? "A figure below zero means central takes more." : null,
            choosers: [chooser]);
    }

    public static ToolResultData QueueRebalance(IReadOnlyList<TeamQueueRow> queues, IReadOnlyDictionary<string, decimal> inputs)
    {
        var last = queues.Count == 0 ? default : queues.Max(q => q.WeekStartDate);
        var teams = queues.Where(q => q.WeekStartDate == last).GroupBy(q => q.TeamCode).Select(g => (Team: g.Key, Waiting: g.Sum(q => q.WaitingCount)))
            .OrderByDescending(x => x.Waiting).ThenBy(x => x.Team, StringComparer.Ordinal).ToList();
        var two = teams.Count > 1;
        // Half the difference evens the two; more than that only swaps them over.
        var even = two ? (teams[0].Waiting - teams[^1].Waiting) / 2 : 0;
        var move = two ? Math.Min(Typed(inputs, "move") ?? even, teams[0].Waiting) : 0m;
        var after = teams.Select((t, k) => (t.Team, t.Waiting, After: t.Waiting - (two && k == 0 ? move : 0m) + (two && k == teams.Count - 1 ? move : 0m))).ToList();
        return ReviewResult("queue-rebalance", inputs,
            [Fact("longest", "Longest queue now", "COUNT", teams.Count == 0 ? null : teams[0].Waiting), Fact("after", "Longest queue after", "COUNT", after.Count == 0 ? null : after.Max(a => a.After))],
            "The latest week's waiting counts, moving items from the longest to the shortest. Whether that team can do the work is not checked. Nothing moves.",
            !two ? "Two teams with a queue are needed." : null,
            Rows("Now and after", ["Now", "After"], after.Take(ReviewToolParameters.ListLimit).Select(a => new ToolTableRowData(a.Team, ReviewCatalog.Words(a.Team), "COUNT", [a.Waiting, a.After]))),
            used: [Used("move", move, inputs)]);
    }

    public static ToolResultData TargetHitRate(IReadOnlyList<ServiceWorkRow> work, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var (latest, chooser) = ChosenWork(work, choices);
        var type = chooser.Selected;
        var current = latest.Count == 0 ? (decimal?)null : latest.Max(w => w.TargetHours);
        var target = Typed(inputs, "targetHours") ?? current;
        var months = work.Where(w => w.WorkTypeCode == type).GroupBy(w => (w.PropertyCode, w.MonthStartDate)).Where(g => g.Sum(w => w.Volume) > 0)
            .Select(g => (decimal)g.Sum(w => w.ElapsedHours) / g.Sum(w => w.Volume)).ToList();
        int Met(decimal hours) => months.Count(m => m <= hours);
        return ReviewResult("target-hit-rate", inputs,
            [Fact("current", "Current target, hours", "NUMBER", current), Fact("now", "Met it", "PERCENT", current is { } c ? Fraction(Met(c), months.Count) : null),
                Fact("new", "Would have met yours", "PERCENT", target is { } t ? Fraction(Met(t), months.Count) : null)],
            "Each property's average hours in each of the last year's months, against the target. It says what happened, not what a new target would change.",
            months.Count == 0 ? "No work is recorded." : null,
            used: [Used("targetHours", target, inputs)], choosers: [chooser]);
    }

    private static int Rating(ControlRow c) => c.RiskLevel * c.LikelihoodLevel;

    public static ToolResultData SampleSize(IReadOnlyList<ControlRow> controls, IReadOnlyDictionary<string, string> choices)
    {
        var (item, chooser) = Chosen(controls.OrderByDescending(Rating).ThenBy(c => c.ControlCode, StringComparer.Ordinal).ToList(), choices, "Control",
            c => c.ControlCode, c => $"{c.ControlCode} {c.ControlName}");
        int? sample = item is null ? null : Rating(item) >= SiteToolParameters.HighRating ? SiteToolParameters.HighSample
            : Rating(item) >= SiteToolParameters.MiddleRating ? SiteToolParameters.MiddleSample : SiteToolParameters.LowSample;
        decimal? allowed = sample is { } s ? Math.Floor(s * SiteToolParameters.FailShare) : null;
        return ReviewResult("sample-size", new Dictionary<string, decimal>(),
            [Fact("rating", "Rating, risk times likelihood", "COUNT", item is null ? null : Rating(item)), Fact("sample", "Items to test", "COUNT", sample), Fact("allowed", "Exceptions that still pass", "COUNT", allowed)],
            $"A starting rule, not an audit standard: {SiteToolParameters.HighSample} items at a rating of {SiteToolParameters.HighRating} or more, {SiteToolParameters.MiddleSample} from {SiteToolParameters.MiddleRating}, else {SiteToolParameters.LowSample}; up to {N0(SiteToolParameters.FailShare * 100m)}% may fail. Where fewer items exist, test them all.",
            item is null ? "No control is registered." : null, choosers: [chooser]);
    }

    public static ToolResultData UntestedPlan(ControlFacts facts, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perWeek = Typed(inputs, "perWeek") ?? SiteToolParameters.TestsPerWeek;
        var controls = facts.Controls.ToDictionary(c => c.ControlCode, StringComparer.Ordinal);
        var due = facts.Tests.GroupBy(t => (t.ControlCode, t.PropertyCode)).Select(g => (g.Key.ControlCode, g.Key.PropertyCode, Last: g.Max(t => t.TestedDate)))
            .Where(x => x.Last < asOf.AddDays(-ControlReviews.PeriodDays) && controls.ContainsKey(x.ControlCode))
            .OrderByDescending(x => Rating(controls[x.ControlCode])).ThenBy(x => x.Last).ThenBy(x => x.ControlCode, StringComparer.Ordinal).ThenBy(x => x.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("untested-plan", inputs,
            [Fact("due", "Out of period", "COUNT", due.Count), Fact("weeks", "Weeks at this pace", "COUNT", Math.Ceiling(due.Count / perWeek))],
            $"A control at a property last tested more than {ControlReviews.PeriodDays} days ago. One never tested there has no record and is not listed.",
            due.Count == 0 ? "Every tested control is in period." : null,
            Rows("First in the plan", ["Week"], due.Take(ReviewToolParameters.ListLimit).Select((x, k) => new ToolTableRowData($"{x.ControlCode}-{x.PropertyCode}",
                $"{x.ControlCode} {controls[x.ControlCode].ControlName}, {name(x.PropertyCode)}", "COUNT", [Math.Floor(k / perWeek) + 1]))),
            used: [Used("perWeek", perWeek, inputs)]);
    }
}
