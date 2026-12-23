using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The review tools for rooms, deposits, accommodations, conduct, opportunities and benchmarks. Accommodations show stage and date only, and conduct shows counts only.</summary>
public static partial class ToolCalculators
{
    public static ToolResultData UnitsNeeded(AssignmentFacts facts, Func<string, string> name)
    {
        var unplaced = facts.Residents.Where(r => r.AssignedDate is null).ToList();
        var rows = unplaced.GroupBy(r => (r.PropertyCode, r.FloorPlanName)).Select(g =>
        {
            var units = facts.Beds.Where(b => b.PropertyCode == g.Key.PropertyCode && b.FloorPlanName == g.Key.FloorPlanName).GroupBy(b => (b.BuildingName, b.UnitCode)).ToList();
            var size = units.Count == 0 ? 0 : units.Max(u => u.Count());
            return (g.Key.PropertyCode, g.Key.FloorPlanName, Unplaced: g.Count(), Free: units.Sum(u => u.Count(b => b.LeaseCode is null)),
                Empty: units.Count(u => u.All(b => b.LeaseCode is null)), Units: size == 0 ? (decimal?)null : Math.Ceiling((decimal)g.Count() / size));
        }).OrderByDescending(r => r.Unplaced - r.Free).ThenByDescending(r => r.Unplaced).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).ThenBy(r => r.FloorPlanName, StringComparer.Ordinal).ToList();
        var shortBy = rows.Sum(r => Math.Max(0, r.Unplaced - r.Free));
        return ReviewResult("units-needed", new Dictionary<string, decimal>(),
            [Fact("unplaced", "Residents to place", "COUNT", unplaced.Count), Fact("short", "With no free bed of their plan", "COUNT", shortBy)],
            "Residents with a signed lease and no bed, by property and floor plan. Units needed is as if each went into an empty unit; part-filled units may take some.",
            unplaced.Count == 0 ? "Everyone has a bed." : shortBy == 0 ? "There is a free bed of the right plan for everyone." : null,
            Rows("By property and plan", ["To place", "Free beds", "Empty units", "Units needed"], rows.Take(ReviewToolParameters.ListLimit).Select(r =>
                new ToolTableRowData($"{r.PropertyCode}-{r.FloorPlanName}", $"{name(r.PropertyCode)}, {r.FloorPlanName}", "COUNT", [r.Unplaced, r.Free, r.Empty, r.Units]))));
    }

    public static ToolResultData WhoFits(AssignmentFacts facts, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var units = facts.Beds.GroupBy(b => (b.PropertyCode, b.BuildingName, b.UnitCode)).Where(g => g.Any(b => b.LeaseCode is null))
            .Select(g => g.OrderBy(b => b.BedCode, StringComparer.Ordinal).ToList()).OrderBy(g => g.All(b => b.LeaseCode is null))
            .ThenBy(g => g[0].PropertyCode, StringComparer.Ordinal).ThenBy(g => g[0].BuildingName, StringComparer.Ordinal).ThenBy(g => g[0].UnitCode, StringComparer.Ordinal).Take(200).ToList();
        // Unit codes repeat between properties. A selected row may name the unit or one of its beds.
        static string Key(List<BedRow> u) => $"{u[0].PropertyCode}/{u[0].UnitCode}";
        var wanted = choices.TryGetValue("reviewRow", out var row) ? units.FirstOrDefault(u => u[0].UnitCode == row || u.Any(b => b.BedCode == row)) : null;
        var (unit, chooser) = Chosen(units, wanted is null ? choices : new Dictionary<string, string> { ["reviewRow"] = Key(wanted) }, "Unit", Key, u => $"{u[0].UnitCode}, {name(u[0].PropertyCode)}");
        static bool Suits(bool? resident, IEnumerable<bool?> others) => resident is null || others.All(o => o is null || o == resident);
        var fits = unit is null ? [] : facts.Residents.Where(r => r.AssignedDate is null && r.PropertyCode == unit[0].PropertyCode && r.FloorPlanName == unit[0].FloorPlanName
            && Suits(r.EarlyRiser, unit.Where(b => b.LeaseCode is not null).Select(b => b.EarlyRiser)) && Suits(r.PrefersQuiet, unit.Where(b => b.LeaseCode is not null).Select(b => b.PrefersQuiet)))
            .OrderBy(r => r.SignedDate).ThenBy(r => r.LeaseCode, StringComparer.Ordinal).ToList();
        return ReviewResult("who-fits", new Dictionary<string, decimal>(),
            [Fact("free", "Free beds in the unit", "COUNT", unit?.Count(b => b.LeaseCode is null)), Fact("fits", "Residents who fit", "COUNT", fits.Count)],
            "Same property and floor plan, and no clash with the early-riser or quiet answers of the people already there. No answer is no clash. Listed by signing date, and nobody is scored.",
            unit is null ? "No unit has a free bed." : fits.Count == 0 ? "Nobody unplaced fits this unit." : null,
            draft: fits.Count == 0 ? null : string.Join("\n", fits.Take(ReviewToolParameters.ListLimit).Select(r => $"- {r.LeaseCode}, signed {Day(r.SignedDate)}")),
            choosers: [chooser]);
    }

    public static ToolResultData StatementPreview(IReadOnlyList<DepositReviewRow> deposits, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var open = deposits.Where(d => d.ReturnedDate is null).OrderBy(d => d.DeadlineDate).ThenBy(d => d.LeaseCode, StringComparer.Ordinal).ToList();
        var (deposit, chooser) = Chosen(open, choices, "Deposit", d => d.LeaseCode, d => $"{d.LeaseCode}, {name(d.PropertyCode)}");
        decimal? back = deposit is null ? null : Math.Max(0m, deposit.HeldAmount - deposit.Deducted);
        int? left = deposit is null ? null : deposit.DeadlineDate.DayNumber - asOf.DayNumber;
        return ReviewResult("statement-preview", new Dictionary<string, decimal>(),
            [Fact("held", "Held", "CURRENCY", deposit?.HeldAmount), Fact("deducted", "Deducted so far", "CURRENCY", deposit?.Deducted), Fact("back", "To return", "CURRENCY", back), Fact("left", "Days to the deadline", "COUNT", left)],
            "The figures on record now. Check the lines and the deadline rule that applies before building the statement. Copy the text; nothing is sent.",
            deposit is null ? "No deposit is waiting to be returned." : left < 0 ? "The deadline has passed." : null,
            draft: deposit is null ? null : $"Deposit statement for lease {deposit.LeaseCode}. Held {Money(deposit.HeldAmount, Usd)}, deductions {Money(deposit.Deducted, Usd)}, to return {Money(back!.Value, Usd)}. Moved out {Day(deposit.MoveOutDate)}; due by {Day(deposit.DeadlineDate)}.",
            choosers: [chooser]);
    }

    public static ToolResultData DeductionMix(IReadOnlyList<DeductionRow> deductions)
    {
        var total = deductions.Sum(d => d.Amount);
        var rows = deductions.OrderByDescending(d => d.Amount).ThenBy(d => d.TypeCode, StringComparer.Ordinal).ToList();
        return ReviewResult("deduction-mix", new Dictionary<string, decimal>(),
            [Fact("total", "Deducted", "CURRENCY", total), Fact("top", "Share of the largest kind", "PERCENT", rows.Count == 0 ? null : Fraction(rows[0].Amount, total))],
            "Deductions on the statements the review reads. It does not judge whether any was fair.",
            rows.Count == 0 ? "Nothing has been deducted." : $"{ReviewCatalog.Words(rows[0].TypeCode)} is the largest.",
            Rows("By kind", ["Amount"], rows.Select(d => new ToolTableRowData(d.TypeCode, $"{ReviewCatalog.Words(d.TypeCode)}, {N0(d.Count)}", "CURRENCY", [d.Amount]))));
    }

    private static string Stage(string code) => code switch { "RECEIVED" => "To acknowledge", "ACKNOWLEDGED" => "To decide", _ => "To carry out" };

    public static ToolResultData AccommodationClock(IReadOnlyList<AccommodationRow> requests, DateOnly asOf)
    {
        var open = requests.Where(r => AccommodationReviews.Waiting(r) is not null).Select(r => (r.RequestCode, Step: AccommodationReviews.Waiting(r)!, Left: AccommodationReviews.Due(r)!.Value.DayNumber - asOf.DayNumber))
            .OrderBy(r => r.Left).ThenBy(r => r.RequestCode, StringComparer.Ordinal).ToList();
        return ReviewResult("accommodation-clock", new Dictionary<string, decimal>(),
            [Fact("open", "Requests open", "COUNT", open.Count), Fact("late", "Past due", "COUNT", open.Count(r => r.Left < 0)), Fact("week", "Due within 7 days", "COUNT", open.Count(r => r.Left is >= 0 and <= 7))],
            "Stage and date only; what was asked for is not read. Due dates follow the review's own rules. A negative figure is days late.",
            open.Count == 0 ? "No request is waiting." : null,
            Rows("Soonest first", ["Days left"], open.Take(ReviewToolParameters.ListLimit).Select(r => new ToolTableRowData(r.RequestCode, $"{r.RequestCode}, {Stage(r.Step).ToLowerInvariant()}", "NUMBER", [r.Left]))));
    }

    public static ToolResultData AccommodationLoad(IReadOnlyList<AccommodationRow> requests, DateOnly asOf)
    {
        var open = requests.Where(r => AccommodationReviews.Waiting(r) is not null).ToList();
        return ReviewResult("accommodation-load", new Dictionary<string, decimal>(),
            [Fact("open", "Requests open", "COUNT", open.Count)],
            "Open requests by the step each is waiting for, with days since the oldest was received. Stage and date only.",
            open.Count == 0 ? "No request is waiting." : null,
            Rows("By step", ["Requests", "Oldest, days"], open.GroupBy(r => AccommodationReviews.Waiting(r)!).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new ToolTableRowData(g.Key, Stage(g.Key), "COUNT", [g.Count(), asOf.DayNumber - g.Min(r => r.ReceivedDate).DayNumber]))));
    }

    public static ToolResultData RepeatRate(IReadOnlyList<ConductCaseRow> cases, Func<string, string> name)
    {
        var rows = cases.GroupBy(c => (c.PropertyCode, c.BuildingName)).Select(g => (g.Key.PropertyCode, g.Key.BuildingName, Cases: g.Count(), Repeats: g.Count(c => c.IsRepeat)))
            .OrderByDescending(r => (decimal)r.Repeats / r.Cases).ThenByDescending(r => r.Cases).ThenBy(r => r.PropertyCode, StringComparer.Ordinal).ThenBy(r => r.BuildingName, StringComparer.Ordinal).ToList();
        return ReviewResult("repeat-rate", new Dictionary<string, decimal>(),
            [Fact("cases", "Cases", "COUNT", cases.Count), Fact("rate", "Repeat share", "PERCENT", Fraction(cases.Count(c => c.IsRepeat), cases.Count), ZeroDenominator)],
            "Coded cases by building, with those marked as repeats. Counts only; a small building can swing widely, and no cause is implied.",
            cases.Count == 0 ? "No case is recorded." : null,
            Rows("By building", ["Cases", "Repeats"], rows.Take(ReviewToolParameters.ListLimit).Select(r => new ToolTableRowData($"{r.PropertyCode}-{r.BuildingName}", $"{r.BuildingName}, {name(r.PropertyCode)}", "COUNT", [r.Cases, r.Repeats]))));
    }

    public static ToolResultData FollowUpWeek(IReadOnlyList<ConductCaseRow> cases, DateOnly asOf, Func<string, string> name)
    {
        var due = cases.Where(c => c.ClosedDate is null && c.FollowUpDueDate <= asOf.AddDays(7)).ToList();
        return ReviewResult("followup-week", new Dictionary<string, decimal>(),
            [Fact("late", "Follow-ups late", "COUNT", due.Count(c => ConductReviews.Overdue(c, asOf))), Fact("week", "Due within 7 days", "COUNT", due.Count(c => !ConductReviews.Overdue(c, asOf)))],
            "Open cases with a follow-up date, counted by building. The cases are on the review.",
            due.Count == 0 ? "No follow-up is due this week." : null,
            Rows("By building", ["Late", "This week"], due.GroupBy(c => (c.PropertyCode, c.BuildingName)).OrderByDescending(g => g.Count(c => ConductReviews.Overdue(c, asOf))).ThenByDescending(g => g.Count())
                .ThenBy(g => g.Key.BuildingName, StringComparer.Ordinal).Select(g => new ToolTableRowData($"{g.Key.PropertyCode}-{g.Key.BuildingName}", $"{g.Key.BuildingName}, {name(g.Key.PropertyCode)}", "COUNT",
                    [g.Count(c => ConductReviews.Overdue(c, asOf)), g.Count(c => !ConductReviews.Overdue(c, asOf))]))));
    }

    private static string Group(OpportunityGroup group) => group switch { OpportunityGroup.Once => "One-off", OpportunityGroup.Monthly => "A month", OpportunityGroup.Estimate => "Estimate", _ => "At risk" };

    public static ToolResultData WorkPlan(IReadOnlyList<Opportunity> found, Func<string, string> name)
    {
        var open = found.Where(f => !f.Raised).ToList();
        var lines = open.GroupBy(f => f.Group).OrderBy(g => g.Key).SelectMany(g => g.OrderByDescending(f => f.Amount).ThenBy(f => f.Subject, StringComparer.Ordinal).Take(3)
            .Select(f => $"- {Group(g.Key)}: {f.What}, {name(f.PropertyCode)}, {Money(f.Amount, Usd)} ({f.Basis.ToLowerInvariant()})")).ToList();
        return ReviewResult("work-plan", new Dictionary<string, decimal>(),
            [Fact("open", "Findings not raised", "COUNT", open.Count), Fact("raised", "Already raised", "COUNT", found.Count - open.Count)],
            "The largest three of each group not yet raised. Groups are not added together, because one lease can appear in more than one. Raise each from its review.",
            open.Count == 0 ? "Every finding has been raised." : null, draft: lines.Count == 0 ? null : string.Join("\n", lines));
    }

    public static ToolResultData FindingsPace(IReadOnlyList<Opportunity> found, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perWeek = Typed(inputs, "perWeek") ?? 10m;
        var open = found.Count(f => !f.Raised);
        return ReviewResult("findings-pace", inputs,
            [Fact("open", "Findings not raised", "COUNT", open), Fact("weeks", "Weeks to clear", "COUNT", DaysFor(open, perWeek))],
            "Findings not yet raised at the pace you set. New findings are not counted.",
            open == 0 ? "Nothing is waiting to be raised." : null, used: [Used("perWeek", perWeek, inputs)]);
    }

    public static ToolResultData PropertyFindings(IReadOnlyList<Opportunity> found, IReadOnlyList<ReviewPropertyRow> properties, IReadOnlyDictionary<string, string> choices, Guid? pageProperty)
    {
        var property = (choices.TryGetValue("property", out var wanted) ? properties.FirstOrDefault(p => p.PropertyId.ToString() == wanted) : null)
            ?? properties.FirstOrDefault(p => p.PropertyId == pageProperty) ?? properties.OrderBy(p => p.PropertyName, StringComparer.Ordinal).FirstOrDefault();
        var chooser = new ToolChooserData("property", "Property", property?.PropertyId.ToString(), properties.OrderBy(p => p.PropertyName, StringComparer.Ordinal).Select(p => new ToolOptionData(p.PropertyId.ToString(), p.PropertyName)).ToList());
        var mine = found.Where(f => f.PropertyCode == property?.PropertyCode).ToList();
        return ReviewResult("property-findings", new Dictionary<string, decimal>(),
            [Fact("findings", "Findings", "COUNT", mine.Count), Fact("open", "Not raised", "COUNT", mine.Count(f => !f.Raised))],
            "The findings on the board for this property, by kind. Amounts are totalled within a kind only.",
            mine.Count == 0 ? "The board has nothing for this property." : null,
            Rows("By kind", ["Amount"], mine.GroupBy(f => (f.Group, f.Kind)).OrderBy(g => g.Key.Group).ThenByDescending(g => g.Sum(f => f.Amount))
                .Select(g => new ToolTableRowData(g.Key.Kind, $"{ReviewCatalog.Words(g.Key.Kind)}, {Group(g.Key.Group).ToLowerInvariant()}, {N0(g.Count())}", "CURRENCY", [g.Sum(f => f.Amount)]))),
            choosers: [chooser]);
    }

    private sealed record Standing(string Code, string Name, string Region, decimal Value, decimal Numerator, decimal Denominator);

    /// <summary>Each property's figure for one month. A property with nothing to divide by has no standing.</summary>
    private static List<Standing> Standings(IEnumerable<BenchmarkRow> rows, DateOnly month) => rows.Where(r => r.MonthStart == month).GroupBy(r => r.PropertyCode)
        .Select(g => (Rows: g.ToList(), Value: BenchmarkReviews.Value(g))).Where(x => x.Value is not null)
        .Select(x => new Standing(x.Rows[0].PropertyCode, x.Rows[0].PropertyName, x.Rows[0].RegionName, x.Value!.Value, x.Rows.Sum(r => r.Numerator), x.Rows.Sum(r => r.Denominator)))
        .OrderByDescending(s => s.Value).ThenBy(s => s.Code, StringComparer.Ordinal).ToList();

    private static (Standing? Item, ToolChooserData Chooser) Stands(IReadOnlyList<Standing> standings, IReadOnlyList<ReviewPropertyRow> properties, IReadOnlyDictionary<string, string> choices, Guid? pageProperty)
    {
        var picked = (choices.TryGetValue("property", out var wanted) ? properties.FirstOrDefault(p => p.PropertyId.ToString() == wanted) : null) ?? properties.FirstOrDefault(p => p.PropertyId == pageProperty);
        var item = standings.FirstOrDefault(s => s.Code == picked?.PropertyCode) ?? (standings.Count > 0 ? standings[0] : null);
        var options = standings.Select(s => (s, Id: properties.FirstOrDefault(p => p.PropertyCode == s.Code)?.PropertyId.ToString())).Where(x => x.Id is not null)
            .OrderBy(x => x.s.Name, StringComparer.Ordinal).Select(x => new ToolOptionData(x.Id!, x.s.Name)).ToList();
        return (item, new ToolChooserData("property", "Property", properties.FirstOrDefault(p => p.PropertyCode == item?.Code)?.PropertyId.ToString(), options));
    }

    private static DateOnly? LatestMonth(IReadOnlyList<BenchmarkRow> rows) => rows.Count == 0 ? null : rows.Max(r => r.MonthStart);

    public static ToolResultData BenchmarkGap(IReadOnlyList<BenchmarkRow> rows, BenchmarkMeasure measure, IReadOnlyList<ReviewPropertyRow> properties, IReadOnlyDictionary<string, string> choices, Guid? pageProperty)
    {
        var standings = LatestMonth(rows) is { } month ? Standings(rows, month) : [];
        var (item, chooser) = Stands(standings, properties, choices, pageProperty);
        var values = standings.Select(s => s.Value).Order().ToList();
        decimal? median = values.Count == 0 ? null : values.Count % 2 == 1 ? values[values.Count / 2] : (values[values.Count / 2 - 1] + values[values.Count / 2]) / 2m;
        // The lowest value of the top quarter, counting from the best.
        decimal? quartile = values.Count == 0 ? null : values[values.Count - (int)Math.Ceiling(values.Count / 4m)];
        return ReviewResult("benchmark-gap", new Dictionary<string, decimal>(),
            [Fact("value", measure.Label, "PERCENT", item?.Value), Fact("median", "Median property", "PERCENT", median), Fact("quartile", "Top quarter starts", "PERCENT", quartile)],
            "The latest month, each property on its own ratio. The median is the middle property, not the portfolio's ratio.",
            item is null || median is null ? "No property has a figure for the latest month." : $"{item.Name} is {N1(Math.Abs(item.Value - median.Value) * 100m)} points {(item.Value >= median ? "above" : "below")} the median.",
            choosers: [chooser]);
    }

    public static ToolResultData RankWhy(IReadOnlyList<BenchmarkRow> rows, BenchmarkMeasure measure, IReadOnlyList<ReviewPropertyRow> properties, IReadOnlyDictionary<string, string> choices, Guid? pageProperty)
    {
        var latest = LatestMonth(rows);
        var now = latest is { } m ? Standings(rows, m) : [];
        var then = latest is { } n ? Standings(rows, n.AddYears(-1)) : [];
        var (item, chooser) = Stands(now, properties, choices, pageProperty);
        var before = then.FirstOrDefault(s => s.Code == item?.Code);
        int? rank = item is null ? null : now.IndexOf(item) + 1, was = before is null ? null : then.IndexOf(before) + 1;
        return ReviewResult("rank-why", new Dictionary<string, decimal>(),
            [Fact("rank", "Rank now", "NUMBER", rank), Fact("was", "Rank a year before", "NUMBER", was), Fact("value", measure.Label, "PERCENT", item?.Value), Fact("before", "A year before", "PERCENT", before?.Value)],
            "The same month a year apart. The table shows the two parts of the ratio; a rank also moves when other properties do, and neither says why.",
            item is null ? "No property has a figure for the latest month." : before is null ? "There is no figure for the same month a year before." : null,
            item is null || before is null ? null : Rows("The parts of the ratio", ["A year before", "Now"],
                [new ToolTableRowData("top", "Top of the ratio", "NUMBER", [before.Numerator, item.Numerator]), new ToolTableRowData("bottom", "Bottom of the ratio", "NUMBER", [before.Denominator, item.Denominator])]),
            choosers: [chooser]);
    }

    public static ToolResultData PeerPick(IReadOnlyList<BenchmarkRow> rows, BenchmarkMeasure measure, IReadOnlyList<ReviewPropertyRow> properties, IReadOnlyDictionary<string, string> choices, Guid? pageProperty)
    {
        var standings = LatestMonth(rows) is { } month ? Standings(rows, month) : [];
        var (item, chooser) = Stands(standings, properties, choices, pageProperty);
        int Beds(string code) => properties.FirstOrDefault(p => p.PropertyCode == code)?.Beds ?? 0;
        var peers = item is null ? [] : standings.Where(s => s.Code != item.Code).OrderBy(s => s.Region == item.Region ? 0 : 1).ThenBy(s => Math.Abs(Beds(s.Code) - Beds(item.Code))).ThenBy(s => s.Code, StringComparer.Ordinal).Take(3).ToList();
        return ReviewResult("peer-pick", new Dictionary<string, decimal>(),
            [Fact("value", measure.Label, "PERCENT", item?.Value), Fact("peers", "Peers' figure together", "PERCENT", GrowthReviews.Ratio(peers.Sum(s => s.Numerator), peers.Sum(s => s.Denominator), 4))],
            "Three others, from the same region first, then closest in beds. The peers' figure is their sums divided, not an average of ratios. Size and region are not everything.",
            item is null ? "No property has a figure for the latest month." : null,
            item is null ? null : Rows($"Beside {item.Name}", [measure.Label], peers.Select(s => new ToolTableRowData(s.Code, $"{s.Name}, {N0(Beds(s.Code))} beds", "PERCENT", [s.Value]))),
            choosers: [chooser]);
    }
}
