using CampusInsights.Api.Contracts;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned (docs/tool-fixtures.md).</summary>
public static class OfficeToolParameters
{
    /// <summary>Rows a table lists at most.</summary>
    public const int ListLimit = 20;

    /// <summary>The on-time share the recovery tool starts from.</summary>
    public const decimal SlaTargetPercent = 95m;

    /// <summary>Preventive visits a week the catch-up starts from.</summary>
    public const int VisitsPerWeek = 5;

    /// <summary>Largest vendors counted together.</summary>
    public const int TopVendors = 3;

    /// <summary>Days taken off a step.</summary>
    public const int DaysFaster = 1;

    /// <summary>Leases the spend tool starts from.</summary>
    public const int Leases = 10;

    /// <summary>Calls a day the chase list starts from.</summary>
    public const int Calls = 10;

    /// <summary>Days ahead answers are needed by when none is typed.</summary>
    public const int NeedByDays = 14;

    /// <summary>Days back the review pace is taken over.</summary>
    public const int PaceDays = 28;

    /// <summary>Quarters the capital trend reads.</summary>
    public const int Quarters = 4;
}

/// <summary>One vehicle's position on one date.</summary>
public sealed record CapitalPoint(DateOnly AsOf, decimal? Dpi, decimal? Unfunded);

/// <summary>Arithmetic of the operations, commercial, resident, partner, legal and data desk tools, over what the governed services returned. A figure that cannot be worked out has no value, never 0.</summary>
public static partial class ToolCalculators
{
    private static readonly Dictionary<string, decimal> NoInputs = [];

    private static ToolTableRowData Row(string key, string label, string unit, params decimal?[] values) => new(key, label, unit, values);

    private static string Code(string value) => value.Replace('_', ' ').ToLowerInvariant();

    /// <summary>The option chosen, else the first. A value that is not an option is a 404, whether or not it exists elsewhere.</summary>
    private static (T? Item, ToolChooserData Chooser) Keyed<T>(IReadOnlyList<T> items, IReadOnlyDictionary<string, string> choices, string key, string label, Func<T, string> value, Func<T, string> text) where T : class
    {
        var item = choices.TryGetValue(key, out var wanted) ? items.FirstOrDefault(i => value(i) == wanted) ?? throw ApiException.NotFound() : items.Count > 0 ? items[0] : null;
        return (item, new ToolChooserData(key, label, item is null ? null : value(item), items.Select(i => new ToolOptionData(value(i), text(i))).ToList()));
    }

    // ---- Facilities and maintenance

    public static ToolResultData SlaRecovery(MetricValue sla, IReadOnlyDictionary<string, decimal> inputs)
    {
        var target = (Typed(inputs, "targetPercent") ?? OfficeToolParameters.SlaTargetPercent) / 100m;
        decimal? done = sla.Denominator, onTime = sla.Numerator;
        var ahead = Typed(inputs, "ahead") ?? done;
        decimal? count = done is { } d && onTime is { } n && ahead is > 0m ? Math.Max(0m, Math.Ceiling(target * (d + ahead.Value) - n)) : null;
        decimal? share = count is { } c && ahead is > 0m ? Math.Round(c / ahead.Value, 4) : null;
        return Insight("sla-recovery", inputs,
            [Fact("now", "On time now", "PERCENT", sla.Value), Fact("needed", "Must be on time", "COUNT", count), Fact("share", "As a share of them", "PERCENT", share)],
            "Completed on time over completed in the period, carried forward with the completions ahead. A share over 100% cannot be done in that many.",
            share is null ? "No completed work orders in the period, so there is nothing to carry forward." : share > 1m ? $"The target cannot be reached within {N0(ahead!.Value)} completions." : $"{N0(count!.Value)} of the next {N0(ahead!.Value)} must be on time.",
            used: [new ToolInputValueData("targetPercent", target * 100m, !inputs.ContainsKey("targetPercent")), new ToolInputValueData("ahead", ahead, !inputs.ContainsKey("ahead"))]);
    }

    public static ToolResultData VendorMedian(IReadOnlyList<VendorResult> vendors, IReadOnlyDictionary<string, string> choices)
    {
        var rated = vendors.Where(v => v.Completed > 0 && v.SlaCompliance.Value is not null).ToList();
        var sorted = rated.Select(v => v.SlaCompliance.Value!.Value).Order().ToList();
        decimal? median = sorted.Count == 0 ? null : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2m;
        decimal More(VendorResult v) => Math.Round((median!.Value - v.SlaCompliance.Value!.Value) * v.Completed, 1);
        var below = rated.Where(v => v.SlaCompliance.Value < median).OrderByDescending(More).ThenBy(v => v.VendorCode, StringComparer.Ordinal).ToList();
        var (vendor, chooser) = Keyed(below, choices, "vendor", "Vendor", v => v.VendorCode, v => v.VendorName);
        return Insight("vendor-median", NoInputs,
            [Fact("rate", "On time now", "PERCENT", vendor?.SlaCompliance.Value), Fact("median", "Middle vendor", "PERCENT", median),
                Fact("jobs", "Jobs completed", "COUNT", vendor?.Completed), Fact("more", "More on time at the middle rate", "COUNT", vendor is null ? null : More(vendor))],
            "The vendor's completed jobs at the middle vendor's on-time share. It assumes the work could move and be done at that rate, which the data does not show.",
            median is null ? "No vendor has completed work to compare." : vendor is null ? "No vendor is below the middle one." : $"{vendor.VendorName}: {N1(More(vendor))} more would have been on time.",
            Rows("Below the middle", ["More on time"], below.Take(OfficeToolParameters.ListLimit).Select(v => Row(v.VendorCode, v.VendorName, "COUNT", More(v)))), choosers: [chooser]);
    }

    private static int PriorityRank(string code) => code switch { "CRITICAL" => 0, "HIGH" => 1, "MEDIUM" => 2, "LOW" => 3, _ => 4 };

    public static ToolResultData TriageOrder(MaintenanceData? m, ToolChooserData chooser)
    {
        var queue = (m?.Queue ?? []).OrderBy(w => w.Triaged).ThenBy(w => PriorityRank(w.PriorityCode)).ThenByDescending(w => w.AgeDays).ThenBy(w => w.WorkOrderCode, StringComparer.Ordinal).ToList();
        return Insight("triage-order", NoInputs,
            [Fact("open", "Open work orders", "COUNT", m?.QueueTotal), Fact("untriaged", "Not yet triaged, of those listed", "COUNT", m is null ? null : queue.Count(w => !w.Triaged))],
            "Not yet triaged first, then by priority, then oldest." + (m is { } x && x.QueueTotal > x.Queue.Count ? " Only the part of the queue on the page is ordered." : ""),
            m is null ? "No property is in your view." : queue.Count == 0 ? "No work order is open." : $"Look first at {queue[0].WorkOrderCode}: {Code(queue[0].PriorityCode)}, {N0(queue[0].AgeDays)} days.",
            Rows("Order", ["Days open"], queue.Take(OfficeToolParameters.ListLimit).Select(w => Row(w.WorkOrderId.ToString("D"), $"{w.WorkOrderCode} {w.UnitCode} {Code(w.CategoryCode)}, {Code(w.PriorityCode)}{(w.Triaged ? "" : ", not triaged")}", "DAYS", w.AgeDays))),
            choosers: [chooser]);
    }

    public static ToolResultData PmCatchUp(MaintenanceData? m, IReadOnlyDictionary<string, decimal> inputs, ToolChooserData chooser)
    {
        var pace = Typed(inputs, "perWeek") ?? OfficeToolParameters.VisitsPerWeek;
        var coming = m?.Preventive.Count(p => p.OverdueDays <= 0) ?? 0;
        var arriving = Math.Round(coming * 7m / TurnParameters.PreventiveHorizonDays, 2);
        decimal? weeks = m is null || pace <= arriving ? null : Math.Ceiling(m.PreventiveOverdue / (pace - arriving));
        return Insight("pm-catch-up", inputs,
            [Fact("overdue", "Overdue visits", "COUNT", m?.PreventiveOverdue), Fact("arriving", "Falling due a week", "NUMBER", m is null ? null : arriving), Fact("weeks", "Weeks to clear", "NUMBER", weeks)],
            $"Overdue visits over your pace less what falls due each week, taken from the visits listed for the next {TurnParameters.PreventiveHorizonDays} days.",
            m is null ? "No property is in your view." : weeks is null ? "At this pace the overdue visits do not come down." : weeks == 0m ? "Nothing is overdue." : $"Clear in {N0(weeks.Value)} weeks.",
            used: [new ToolInputValueData("perWeek", pace, !inputs.ContainsKey("perWeek"))], choosers: [chooser]);
    }

    public static ToolResultData ReplaceCap(MaintenanceData? m, IReadOnlyDictionary<string, decimal> inputs, ToolChooserData chooser)
    {
        var last = (m?.AsOfDate.Year ?? 0) + TurnParameters.PlanYears - 1;
        var due = (m?.Equipment ?? []).Where(e => e.ReplacementYear <= last).OrderBy(e => e.ReplacementYear).ThenBy(e => e.ConditionScore).ThenBy(e => e.EquipmentCode, StringComparer.Ordinal).ToList();
        var planned = m?.ReplacementPlan.Where(y => y.Cost > 0m).ToList() ?? [];
        var cap = Typed(inputs, "yearlyCap") ?? (planned.Count == 0 ? null : (decimal?)Math.Round(planned.Average(y => y.Cost), 0));
        var spent = new SortedDictionary<int, (decimal Cost, int Items)>();
        var over = 0;
        var moved = 0;
        if (cap is { } limit)
        {
            foreach (var e in due)
            {
                if (e.ReplacementCost > limit) { over++; continue; }
                var year = Math.Max(e.ReplacementYear, m!.AsOfDate.Year);
                while (spent.GetValueOrDefault(year).Cost + e.ReplacementCost > limit) year++;
                if (year > e.ReplacementYear) moved++;
                var (cost, items) = spent.GetValueOrDefault(year);
                spent[year] = (cost + e.ReplacementCost, items + 1);
            }
        }
        return Insight("replace-cap", inputs,
            [Fact("items", "Items due in the plan", "COUNT", m is null ? null : due.Count), Fact("moved", "Moved later", "COUNT", cap is null ? null : moved),
                Fact("over", "Larger than the cap alone", "COUNT", cap is null ? null : over), Fact("end", "Last year used", "NUMBER", spent.Count == 0 ? null : spent.Keys.Last())],
            "Items in the order of their replacement year, worst condition first, each in the first year with room under the cap. Costs are not raised for moving later.",
            m is null ? "No property is in your view." : cap is null ? "There is no planned cost to start a cap from. Type one." : spent.Count == 0 ? "Nothing fits under this cap." : $"{N0(moved)} items move later; the plan runs to {spent.Keys.Last()}.",
            Rows("By year", ["Cost"], spent.Select(y => Row($"{y.Key}", $"{y.Key}: {y.Value.Items} items", "CURRENCY", y.Value.Cost))),
            [new ToolInputValueData("yearlyCap", cap, !inputs.ContainsKey("yearlyCap"))], [chooser], m?.CurrencyCode);
    }

    // ---- Turns

    public static ToolResultData TurnDaily(TurnBoardData? board, ToolChooserData chooser)
    {
        var open = board?.Items.Where(t => t.StageCode != TurnRisk.Ready).ToList() ?? [];
        var stages = TurnRisk.Stages.Where(s => s != TurnRisk.Ready).ToList();
        var lines = stages.Select((stage, at) =>
        {
            var through = open.Where(t => stages.IndexOf(t.StageCode) <= at).OrderBy(t => t.DaysToMoveIn).ToList();
            var daily = through.Select((t, i) => (i + 1m) / Math.Max(1, t.DaysToMoveIn)).DefaultIfEmpty(0m).Max();
            return (Stage: stage, Units: through.Count, Daily: Math.Ceiling(daily * 10m) / 10m);
        }).Where(x => x.Units > 0).ToList();
        var busiest = lines.OrderByDescending(x => x.Daily).FirstOrDefault();
        return Insight("turn-daily", NoInputs,
            [Fact("open", "Units not ready", "COUNT", board is null ? null : open.Count), Fact("late", "Late", "COUNT", board?.Late), Fact("risk", "At risk", "COUNT", board?.AtRisk)],
            "For each stage, every unit at it or before it has still to pass. The daily figure is the steepest pace any move-in date asks for, counted in calendar days.",
            board is null ? "No property is in your view." : lines.Count == 0 ? "Every unit is ready." : $"{Code(busiest.Stage)} needs the fastest pace: {N1(busiest.Daily)} a day.",
            Rows("By stage", ["Units to pass", "A day"], lines.Select(x => Row(x.Stage, Code(x.Stage), "NUMBER", x.Units, x.Daily))), choosers: [chooser]);
    }

    public static ToolResultData TurnSplit(TurnBoardData? board, ToolChooserData chooser)
    {
        var open = board?.Items.Where(t => t.StageCode != TurnRisk.Ready).ToList() ?? [];
        var vendors = board?.Vendors ?? [];
        var now = vendors.ToDictionary(v => v.VendorCode, v => open.Count(t => t.VendorCode == v.VendorCode));
        var added = vendors.ToDictionary(v => v.VendorCode, _ => 0);
        var loose = open.Where(t => t.VendorCode is null).OrderBy(t => t.MoveInDate).ThenBy(t => t.UnitCode, StringComparer.Ordinal).ToList();
        var lines = new List<string>();
        if (vendors.Count > 0)
        {
            foreach (var t in loose)
            {
                var to = vendors.OrderBy(v => now[v.VendorCode] + added[v.VendorCode]).ThenBy(v => v.VendorCode, StringComparer.Ordinal).First();
                added[to.VendorCode]++;
                lines.Add($"{t.BuildingCode} {t.UnitCode}: {to.VendorName} (move-in {Day(t.MoveInDate)})");
            }
        }
        return Insight("turn-split", NoInputs,
            [Fact("loose", "Units with no vendor", "COUNT", board is null ? null : loose.Count), Fact("vendors", "Vendors", "COUNT", board is null ? null : vendors.Count)],
            "Earliest move-in first, each to the vendor with the fewest open units. Skill and capacity are not held, so check before setting a vendor. Nothing is assigned from here.",
            board is null ? "No property is in your view." : loose.Count == 0 ? "Every open unit has a vendor." : vendors.Count == 0 ? "No vendor is listed for this property." : $"{N0(loose.Count)} units to share.",
            Rows("By vendor", ["Has", "Added", "Then"], vendors.Select(v => Row(v.VendorCode, v.VendorName, "COUNT", now[v.VendorCode], added[v.VendorCode], now[v.VendorCode] + added[v.VendorCode]))),
            choosers: [chooser], draft: lines.Count == 0 ? null : string.Join("\n", lines));
    }

    public static ToolResultData TurnCalls(TurnBoardData? board, ToolChooserData chooser)
    {
        var list = (board?.Items ?? []).Where(t => t.StageCode != TurnRisk.Ready && t.RiskCode is TurnRisk.Late or TurnRisk.AtRisk)
            .OrderBy(t => t.MoveInDate).ThenBy(t => t.RiskCode == TurnRisk.Late ? 0 : 1).ThenBy(t => t.UnitCode, StringComparer.Ordinal).ToList();
        return Insight("turn-calls", NoInputs,
            [Fact("late", "Late", "COUNT", board?.Late), Fact("risk", "At risk", "COUNT", board?.AtRisk)],
            "Units the board marks late or at risk, earliest move-in first. Copy the list; nothing is sent.",
            board is null ? "No property is in your view." : list.Count == 0 ? "No unit is late or at risk." : $"{N0(list.Count)} units to call about.",
            choosers: [chooser], draft: list.Count == 0 ? null : string.Join("\n", list.Select(t =>
                $"{t.BuildingCode} {t.UnitCode}: {Code(t.RiskCode)}, at {Code(t.StageCode)} for {t.DaysInStage} days, move-in {Day(t.MoveInDate)}, {t.VendorName ?? "no vendor"}")));
    }

    // ---- Crew review

    public static ToolResultData VendorQuality(CrewScorecardData? company, DateOnly from, DateOnly to, ToolChooserData chooser)
    {
        static (string Unit, decimal? Value) Shown(CrewMeasureData m) => m.Unit == "percent" ? ("PERCENT", m.Value / 100m) : ("NUMBER", m.Value);
        var facts = new List<ToolFactData> { Fact("jobs", "Jobs offered", "COUNT", company?.Jobs) };
        foreach (var m in company?.Measures ?? []) facts.Add(Fact(m.Code, m.Unit == "percent" ? m.Title : $"{m.Title} ({m.Unit})", Shown(m).Unit, Shown(m).Value));
        var lines = company is null ? [] : company.Measures.Select(m => $"- {m.Title}: {(m.Value is { } v ? $"{N1(v)} {m.Unit} ({m.Numerator} of {m.Denominator})" : "not available")}").ToList();
        return Insight("vendor-quality", NoInputs, [.. facts],
            "The company's crew measures at the properties you may see." + (company is { SmallSample: true } ? " Too few jobs to read much into." : ""),
            company is null ? "No company has crew jobs in your view." : $"{company.CompanyName}: {N0(company.Jobs)} jobs.",
            choosers: [chooser], draft: company is null ? null : string.Join("\n", new[] { $"{company.CompanyName}, {Day(from)} to {Day(to)}: {company.Jobs} jobs." }.Concat(lines)));
    }

    public static ToolResultData ReviewAge(CrewReviewQueueData queue, DateOnly asOf)
    {
        var since = asOf.AddDays(-OfficeToolParameters.PaceDays);
        var decided = queue.Decided.Count(i => i.LastReviewedAtUtc is { } at && DateOnly.FromDateTime(at) > since);
        decimal? perWeek = decided == 0 ? null : Math.Round(decided * 7m / OfficeToolParameters.PaceDays, 1);
        decimal? weeks = perWeek is > 0m ? Math.Ceiling(queue.Awaiting.Count / perWeek.Value) : null;
        return Insight("review-age", NoInputs,
            [Fact("waiting", "Waiting for review", "COUNT", queue.Awaiting.Count), Fact("late", $"Waiting over {queue.LateAfterDays} days", "COUNT", queue.Awaiting.Count(i => i.Late)),
                Fact("oldest", "Oldest", "DAYS", queue.Awaiting.Count == 0 ? null : queue.Awaiting.Max(i => i.DaysWaiting)), Fact("pace", "Decided a week", "NUMBER", perWeek),
                Fact("weeks", "Weeks to clear", "NUMBER", weeks)],
            $"The pace is the decisions of the last {OfficeToolParameters.PaceDays} days that the queue still lists, so it may be low. New jobs are not counted.",
            queue.Awaiting.Count == 0 ? "Nothing is waiting." : weeks is null ? "No recent decision to take a pace from." : $"About {N0(weeks.Value)} weeks at the recent pace.",
            Rows("Waiting, by company", ["Jobs", "Late"], queue.Awaiting.GroupBy(i => i.CompanyName).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Take(OfficeToolParameters.ListLimit).Select(g => Row(g.Key, g.Key, "COUNT", g.Count(), g.Count(i => i.Late)))));
    }

    // ---- Procurement and process

    public static ToolResultData SpendConcentration(IReadOnlyList<VendorResult> vendors, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        var n = (int)(Typed(inputs, "topN") ?? OfficeToolParameters.TopVendors);
        var spend = vendors.Where(v => v.Spend > 0m).OrderByDescending(v => v.Spend).ThenBy(v => v.VendorCode, StringComparer.Ordinal).ToList();
        var total = spend.Sum(v => v.Spend);
        decimal? share = total > 0m ? Math.Round(spend.Take(n).Sum(v => v.Spend) / total, 4) : null;
        var half = 0;
        for (var running = 0m; half < spend.Count && running * 2m < total; half++) running += spend[half].Spend;
        return Insight("spend-concentration", inputs,
            [Fact("total", "Vendor spend", "CURRENCY", total > 0m ? total : null), Fact("share", $"Held by the largest {n}", "PERCENT", share), Fact("half", "Vendors that make up half", "COUNT", total > 0m ? half : null)],
            "Actual cost of completed work orders in the period, by vendor.",
            share is null ? "No vendor spend in the period." : $"The largest {Math.Min(n, spend.Count)} hold {N0(share.Value * 100m)}% of spend.",
            Rows("By vendor", ["Spend"], spend.Take(OfficeToolParameters.ListLimit).Select(v => Row(v.VendorCode, v.VendorName, "CURRENCY", v.Spend))),
            [new ToolInputValueData("topN", n, !inputs.ContainsKey("topN"))], currency: currency);
    }

    public static ToolResultData StepSaved(IReadOnlyList<ProcessView> processes, IReadOnlyDictionary<string, string> choices, IReadOnlyDictionary<string, decimal> inputs)
    {
        var steps = processes.SelectMany(p => p.Steps.Select((s, i) => (Process: p, Step: s, Value: $"{p.Process}.{i}"))).Where(x => x.Step.MedianDays is not null)
            .OrderByDescending(x => x.Step.MedianDays).ThenBy(x => x.Value, StringComparer.Ordinal).ToList();
        var pick = steps.FirstOrDefault();
        if (choices.TryGetValue("step", out var wanted))
        {
            pick = steps.FirstOrDefault(x => x.Value == wanted);
            if (pick.Value is null) throw ApiException.NotFound();
        }
        var chooser = new ToolChooserData("step", "Step", pick.Value, steps.Select(x => new ToolOptionData(x.Value, $"{x.Process.Title}: {x.Step.Step} ({x.Step.Team})")).ToList());
        var days = Typed(inputs, "daysFaster") ?? OfficeToolParameters.DaysFaster;
        decimal? saved = pick.Value is null ? null : Math.Min(days, pick.Step.MedianDays!.Value);
        var whole = pick.Value is null ? null : pick.Process.MedianCaseDays;
        return Insight("step-saved", inputs,
            [Fact("step", "Middle days at the step", "DAYS", pick.Value is null ? null : pick.Step.MedianDays), Fact("case", "Middle days start to end", "DAYS", whole),
                Fact("after", "With the step faster", "DAYS", whole is { } w && saved is { } s ? Math.Max(0m, w - s) : null), Fact("waiting", "Waiting at the step", "COUNT", pick.Value is null ? null : pick.Step.Waiting)],
            "The days taken off the step, taken off the middle case. It holds only if every case passes the step and nothing else changes, so read it as the most it could give.",
            pick.Value is null ? "No step has finished cases to time." : $"Up to {N1(saved!.Value)} days off {pick.Process.Title.ToLowerInvariant()}.",
            used: [new ToolInputValueData("daysFaster", days, !inputs.ContainsKey("daysFaster"))], choosers: [chooser]);
    }

    // ---- Pricing and marketing

    public static ToolResultData RevenueMix(PricingData? sheet, IReadOnlyDictionary<string, decimal> inputs, ToolChooserData chooser)
    {
        var change = Typed(inputs, "changePercent") ?? 0m;
        var priced = sheet?.FloorPlans.Where(p => p.CurrentRate is not null && p.NextRate is not null).ToList() ?? [];
        var lines = priced.Select(p => (Plan: p, Now: p.TotalBeds * p.CurrentRate!.Value, Next: Math.Round(p.TotalBeds * p.NextRate!.Value * (1m + change / 100m), 2))).OrderByDescending(x => x.Next).ToList();
        decimal? now = lines.Count == 0 ? null : lines.Sum(x => x.Now), next = lines.Count == 0 ? null : lines.Sum(x => x.Next);
        var left = (sheet?.FloorPlans.Count ?? 0) - priced.Count;
        return Insight("revenue-mix", inputs,
            [Fact("now", "A month when full, this year", "CURRENCY", now), Fact("next", "Next year", "CURRENCY", next), Fact("change", "Difference", "CURRENCY", next - now)],
            "Beds times the listed rate for each plan, every bed let. It ignores concessions and empty beds." + (left > 0 ? $" {left} plans with a rate missing are left out." : ""),
            now is null ? "No floor plan has both years' rates." : $"Next year's rates give {Money(next!.Value, sheet!.CurrencyCode ?? "")} a month when full.",
            Rows("By plan", ["This year", "Next year"], lines.Take(OfficeToolParameters.ListLimit).Select(x => Row(x.Plan.FloorPlanCode, x.Plan.FloorPlanName, "CURRENCY", x.Now, x.Next))),
            [new ToolInputValueData("changePercent", change, !inputs.ContainsKey("changePercent"))], [chooser], sheet?.CurrencyCode);
    }

    public static ToolResultData ConcessionBurn(PricingData? sheet, DateOnly asOf, ToolChooserData chooser)
    {
        var running = sheet?.Concessions.Where(c => c.StatusCode == "ACTIVE" && c.StartDate <= asOf).ToList() ?? [];
        var lines = running.Select(c =>
        {
            var days = Math.Max(1, asOf.DayNumber - c.StartDate.DayNumber);
            var left = Math.Max(0, c.BedCap - c.BedsUsed);
            DateOnly? cap = c.BedsUsed > 0 && left > 0 ? asOf.AddDays((int)Math.Ceiling(left * (decimal)days / c.BedsUsed)) : null;
            var note = left == 0 ? "cap reached" : cap is not { } d ? "none used yet" : c.EndDate is { } end && end < d ? $"ends {Day(end)} before the cap" : $"cap about {Day(d)}";
            return (Concession: c, Left: left, Cap: cap, Note: note);
        }).OrderBy(x => x.Cap ?? DateOnly.MaxValue).ToList();
        return Insight("concession-burn", NoInputs,
            [Fact("running", "Running concessions", "COUNT", sheet is null ? null : lines.Count), Fact("left", "Beds left across them", "BEDS", sheet is null ? null : lines.Sum(x => x.Left))],
            "Beds used over the days since the start, carried forward at the same rate. Leasing is seasonal, so a date far off is rough.",
            sheet is null ? "No property is in your view." : lines.Count == 0 ? "No concession is running." : $"{lines[0].Concession.ProgramName}: {lines[0].Note}.",
            Rows("By concession", ["Used", "Cap", "Left"], lines.Take(OfficeToolParameters.ListLimit)
                .Select(x => Row(x.Concession.ConcessionId.ToString("D"), $"{x.Concession.ProgramName}: {x.Note}", "BEDS", x.Concession.BedsUsed, x.Concession.BedCap, x.Left))),
            choosers: [chooser]);
    }

    public static ToolResultData SpendForLeases(IReadOnlyList<ChannelResult> channels, string currency, IReadOnlyDictionary<string, decimal> inputs)
    {
        var leases = Typed(inputs, "leases") ?? OfficeToolParameters.Leases;
        var priced = channels.Where(c => c.Metrics.CostPerExecutedLease.Value is > 0m).OrderBy(c => c.Metrics.CostPerExecutedLease.Value).ThenBy(c => c.LeadSourceCode, StringComparer.Ordinal).ToList();
        return Insight("spend-for-leases", inputs,
            [Fact("low", "Least costly channel", "CURRENCY", priced.Count == 0 ? null : Math.Round(priced[0].Metrics.CostPerExecutedLease.Value!.Value * leases, 2)),
                Fact("high", "Most costly channel", "CURRENCY", priced.Count == 0 ? null : Math.Round(priced[^1].Metrics.CostPerExecutedLease.Value!.Value * leases, 2))],
            "Each channel's spend over its signed leases in the period, times the leases wanted. A channel may not give that many at the same cost. Channels with no spend or no lease are left out.",
            priced.Count == 0 ? "No channel has both spend and a lease." : $"{priced[0].LeadSourceName} costs least for {N0(leases)} leases.",
            Rows("By channel", ["A lease", $"For {N0(leases)}"], priced.Take(OfficeToolParameters.ListLimit)
                .Select(c => Row(c.LeadSourceCode, c.LeadSourceName, "CURRENCY", c.Metrics.CostPerExecutedLease.Value, Math.Round(c.Metrics.CostPerExecutedLease.Value!.Value * leases, 2)))),
            [new ToolInputValueData("leases", leases, !inputs.ContainsKey("leases"))], currency: currency);
    }

    // ---- Collections and resident communications

    public static ToolResultData ChaseCalls(ResidentCollectionsData? data, IReadOnlyDictionary<string, decimal> inputs, ToolChooserData chooser)
    {
        var calls = (int)(Typed(inputs, "calls") ?? OfficeToolParameters.Calls);
        var due = data?.Worklist.Where(a => a.PastDue > 0m && !(a.PromiseDate >= data.AsOfDate && !a.PromiseBroken))
            .OrderByDescending(a => a.PromiseBroken).ThenByDescending(a => a.PastDue).ThenByDescending(a => a.OldestDays).ThenBy(a => a.AccountCode, StringComparer.Ordinal).ToList() ?? [];
        var list = due.Take(calls).ToList();
        var total = due.Sum(a => a.PastDue);
        return Insight("chase-calls", inputs,
            [Fact("listed", "Accounts to call", "COUNT", data is null ? null : list.Count), Fact("amount", "Past due among them", "CURRENCY", data is null ? null : list.Sum(a => a.PastDue)),
                Fact("share", "Share of what is open to call", "PERCENT", total > 0m ? Math.Round(list.Sum(a => a.PastDue) / total, 4) : null)],
            "Broken promises first, then the largest amount past due. An account with a promise still to fall due is left out." + (data is { } d && d.WorklistTotal > d.Worklist.Count ? " Only the accounts on the page are ranked." : ""),
            data is null ? "No property is in your view." : list.Count == 0 ? "No account needs a call." : $"Start with {list[0].AccountCode}.",
            Rows("Call order", ["Past due"], list.Take(OfficeToolParameters.ListLimit)
                .Select(a => Row(a.AccountId.ToString("D"), $"{a.AccountCode} {a.UnitCode}, {a.OldestDays} days{(a.PromiseBroken ? ", promise broken" : "")}", "CURRENCY", a.PastDue))),
            [new ToolInputValueData("calls", calls, !inputs.ContainsKey("calls"))], [chooser], data?.CurrencyCode);
    }

    public static ToolResultData BucketsNext(ResidentCollectionsData? data, ToolChooserData chooser)
    {
        var moves = (data?.RollRates ?? []).GroupBy(r => r.FromBucketCode).ToDictionary(g => g.Key, g => g.ToList());
        var codes = (data?.Aging ?? []).Select(a => a.BucketCode).Concat(moves.Values.SelectMany(m => m).Select(r => r.ToBucketCode)).Distinct().ToList();
        var now = (data?.Aging ?? []).ToDictionary(a => a.BucketCode, a => a.Accounts);
        var next = codes.ToDictionary(c => c, _ => 0m);
        var stayed = 0;
        foreach (var (bucket, accounts) in now)
        {
            var seen = moves.GetValueOrDefault(bucket)?.Sum(r => r.Accounts) ?? 0;
            if (seen == 0) { stayed += accounts; next[bucket] += accounts; continue; }
            foreach (var r in moves[bucket]) next[r.ToBucketCode] += accounts * (decimal)r.Accounts / seen;
        }
        var known = moves.Count > 0 && now.Count > 0;
        return Insight("buckets-next", NoInputs,
            [Fact("accounts", "Accounts by age now", "COUNT", now.Count == 0 ? null : now.Values.Sum()), Fact("unmoved", "With no history to move them", "COUNT", known ? stayed : null)],
            "Each age band's accounts shared out as that band's accounts moved last time; a band with no history stays where it is. A projection of counts, not a promise, and it adds no new debt.",
            data is null ? "No property is in your view." : !known ? "There is no roll history to carry forward." : "A projection from the latest month's movement.",
            known ? Rows("By age", ["Now", "A month on"], codes.Select(c => Row(c, Code(c), "NUMBER", now.GetValueOrDefault(c), Math.Round(next[c], 1)))) : null, choosers: [chooser]);
    }

    public static ToolResultData AckChase(ResidentCommsData data)
    {
        var open = data.OldestOpen.Where(i => i.Kind == TouchpointKinds.Acknowledgement).OrderByDescending(i => i.DaysOverdue ?? -1).ThenByDescending(i => i.DaysOpen)
            .ThenBy(i => i.AccountCode, StringComparer.Ordinal).ToList();
        var issued = data.Total.AcknowledgementsIssued;
        return Insight("ack-chase", NoInputs,
            [Fact("open", "Not yet acknowledged", "COUNT", issued == 0 ? null : issued - data.Total.Acknowledged), Fact("rate", "Acknowledged", "PERCENT", data.Total.AcknowledgementRatePercent / 100m),
                Fact("overdue", "Overdue, of the oldest listed", "COUNT", open.Count(i => i.DaysOverdue > 0))],
            "Totals cover every acknowledgement; the list is the oldest open items the page holds. Residents are account and unit codes. Copy the list; nothing is sent.",
            issued == 0 ? "No acknowledgement has been issued." : open.Count == 0 ? "None of the oldest open items is an acknowledgement." : $"Start with {open[0].AccountCode}: {open[0].Title}.",
            Rows("By property", ["Open", "Overdue"], data.ByProperty.Where(l => l.AcknowledgementsIssued > l.Acknowledged).OrderByDescending(l => l.AcknowledgementsIssued - l.Acknowledged)
                .Take(OfficeToolParameters.ListLimit).Select(l => Row(l.PropertyName!, l.PropertyName!, "COUNT", l.AcknowledgementsIssued - l.Acknowledged, open.Count(i => i.PropertyName == l.PropertyName && i.DaysOverdue > 0)))),
            draft: open.Count == 0 ? null : string.Join("\n", open.Take(OfficeToolParameters.ListLimit)
                .Select(i => $"{i.PropertyName} {i.UnitCode} {i.AccountCode}: {i.Title}, open {i.DaysOpen} days{(i.DaysOverdue > 0 ? $", {i.DaysOverdue} overdue" : "")}")));
    }

    public static ToolResultData SendDate(IReadOnlyList<TouchpointTemplate> templates, DateOnly asOf, DateOnly needBy, IReadOnlyDictionary<string, string> choices)
    {
        var dated = templates.Where(t => t.DueDays is not null).OrderBy(t => t.Title, StringComparer.Ordinal).ToList();
        var (template, chooser) = Keyed(dated, choices, "template", "Template", t => t.Code, t => t.Title);
        DateOnly? by = template is null ? null : needBy.AddDays(-template.DueDays!.Value);
        return Insight("send-date", NoInputs,
            [Fact("days", "Days residents get", "DAYS", template?.DueDays), Fact("until", "Days until the send date", "DAYS", by is { } d ? d.DayNumber - asOf.DayNumber : null)],
            "The date answers are needed, less the template's due days, in calendar days.",
            by is not { } b ? "No template has due days." : b < asOf ? $"It should have gone by {Day(b)}; residents would get less than the full time." : $"Send by {Day(b)}.",
            choosers: [chooser]);
    }

    // ---- Partnerships, investor and legal

    private static (AgreementResult? Agreement, ToolChooserData Chooser) Agreement(IReadOnlyList<AgreementResult> list, IReadOnlyDictionary<string, string> choices) =>
        Keyed(list.OrderBy(a => a.Agreement.AgreementCode, StringComparer.Ordinal).ToList(), choices, "agreement", "Agreement", a => a.Agreement.AgreementId.ToString("D"),
            a => $"{a.Agreement.UniversityName}, {a.Agreement.PropertyName}");

    public static ToolResultData AgreementBrief(IReadOnlyList<AgreementResult> list, DateOnly asOf, IReadOnlyDictionary<string, string> choices)
    {
        var (pick, chooser) = Agreement(list, choices);
        var a = pick?.Agreement;
        var next = pick?.Obligations.Where(o => !o.IsComplete).OrderBy(o => o.DueDate).Take(5).ToList() ?? [];
        var draft = a is null ? null : string.Join("\n", new[]
        {
            $"{a.UniversityName}, {a.PropertyName} ({a.AgreementCode}), as of {Day(asOf)}.",
            $"{a.OpenCount} open obligations, {a.OverdueCount} overdue, {a.EvidenceIncompleteCount} without complete evidence.",
        }.Concat(next.Select(o => $"- {o.Name}: due {Day(o.DueDate)}{(o.IsOverdue ? " (overdue)" : "")}")));
        return Insight("agreement-brief", NoInputs,
            [Fact("completion", "Completed of those due", "PERCENT", pick?.Completion.Value), Fact("open", "Open", "COUNT", a?.OpenCount), Fact("overdue", "Overdue", "COUNT", a?.OverdueCount),
                Fact("evidence", "Evidence incomplete", "COUNT", a?.EvidenceIncompleteCount), Fact("ends", "Days to the end date", "DAYS", a?.EffectiveEnd is { } e ? e.DayNumber - asOf.DayNumber : null)],
            "Agreement terms are assumptions for this demonstration. Copy the text; nothing is sent.",
            a is null ? "No agreement is in your view." : $"{a.UniversityName}: {N0(a.OverdueCount)} overdue of {N0(a.OpenCount)} open.", choosers: [chooser], draft: draft);
    }

    public static ToolResultData DeliveryNeeded(IReadOnlyList<AgreementResult> list, DateOnly asOf, IReadOnlyDictionary<string, string> choices)
    {
        var (pick, chooser) = Agreement(list, choices);
        var open = pick?.Obligations.Where(o => !o.IsComplete).OrderBy(o => o.DueDate).ThenBy(o => o.Code, StringComparer.Ordinal).ToList() ?? [];
        return Insight("delivery-needed", NoInputs,
            [Fact("open", "Open commitments", "COUNT", pick is null ? null : open.Count), Fact("overdue", "Overdue", "COUNT", pick is null ? null : open.Count(o => o.IsOverdue))],
            "A commitment is done only when the work and its evidence are both complete or accepted. Days below zero are overdue.",
            pick is null ? "No agreement is in your view." : open.Count == 0 ? "Nothing is open." : $"Next: {open[0].Name}, due {Day(open[0].DueDate)}.",
            Rows("What is needed", ["Days left"], open.Take(OfficeToolParameters.ListLimit)
                .Select(o => Row(o.Code, $"{o.Name}: work {Code(o.StatusCode)}, evidence {Code(o.EvidenceStatusCode)}", "DAYS", o.DueDate.DayNumber - asOf.DayNumber))),
            choosers: [chooser]);
    }

    public static ToolResultData DpiTrend(string? vehicle, string? currency, IReadOnlyList<CapitalPoint> points, ToolChooserData chooser)
    {
        var held = points.Where(p => p.Dpi is not null || p.Unfunded is not null).OrderBy(p => p.AsOf).ToList();
        CapitalPoint? first = held.Count > 1 ? held[0] : null, last = held.Count > 0 ? held[^1] : null;
        string Text(decimal? v) => v is { } x ? x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) : "not available";
        var draft = vehicle is null || first is null ? null
            : $"On {vehicle}: distributions to paid-in was {Text(first.Dpi)} on {Day(first.AsOf)} and {Text(last!.Dpi)} on {Day(last.AsOf)}; unfunded commitment was {(first.Unfunded is { } a ? Money(a, currency ?? "") : "not available")} and is {(last.Unfunded is { } b ? Money(b, currency ?? "") : "not available")}. What accounts for the change?";
        return Insight("dpi-trend", NoInputs,
            [Fact("dpi", "Distributions to paid-in", "NUMBER", last?.Dpi), Fact("dpiThen", "A year or less before", "NUMBER", first?.Dpi), Fact("unfunded", "Unfunded", "CURRENCY", last?.Unfunded),
                Fact("unfundedThen", "Unfunded then", "CURRENCY", first?.Unfunded)],
            "Each quarter end uses the commitment snapshot and distributions on or before it. Edit the question before you send it on the investor page.",
            vehicle is null ? "No ownership vehicle is in your view." : last is null ? "This vehicle has no position." : first is null ? "Only one quarter has a position, so there is no trend." : null,
            Rows("Distributions to paid-in", ["Ratio"], held.Select(p => Row(p.AsOf.ToString("yyyy-MM-dd"), Day(p.AsOf), "NUMBER", p.Dpi))),
            choosers: [chooser], currency: currency, draft: draft);
    }

    public static ToolResultData OwnerLoad(IReadOnlyList<LegalVehicleResult> vehicles, DateOnly asOf)
    {
        var open = vehicles.SelectMany(v => v.Obligations).Where(o => !o.IsComplete).ToList();
        var month = new DateOnly(asOf.Year, asOf.Month, 1);
        int Slot(LegalObligationResult o) => o.IsOverdue ? 0 : o.DueDate < month.AddMonths(1) ? 1 : o.DueDate < month.AddMonths(2) ? 2 : 3;
        var owners = open.GroupBy(o => o.OwnerRoleCode).Select(g => (Owner: g.Key, Counts: Enumerable.Range(0, 4).Select(s => (decimal?)g.Count(o => Slot(o) == s)).ToArray(), Total: g.Count()))
            .OrderByDescending(x => x.Counts[0]).ThenByDescending(x => x.Total).ThenBy(x => x.Owner, StringComparer.Ordinal).ToList();
        return Insight("owner-load", NoInputs,
            [Fact("open", "Open obligations", "COUNT", vehicles.Count == 0 ? null : open.Count), Fact("overdue", "Overdue", "COUNT", vehicles.Count == 0 ? null : open.Count(o => o.IsOverdue))],
            "Open obligations by owning role, never by person. Dates and owners only, and it is not legal advice.",
            vehicles.Count == 0 ? "No ownership vehicle is in your view." : owners.Count == 0 ? "Nothing is open." : $"{Code(owners[0].Owner)} has the most overdue, then open.",
            Rows("By owner", ["Overdue", "This month", "Next month", "Later"], owners.Take(OfficeToolParameters.ListLimit).Select(x => Row(x.Owner, Code(x.Owner), "COUNT", x.Counts))));
    }

    // ---- Data health

    public static ToolResultData FreshnessNext(IReadOnlyList<DatasetRefreshData> datasets, DateTime nowUtc, IReadOnlyList<string> uncertified)
    {
        var expected = datasets.Where(d => d.NextExpectedAtUtc is not null).OrderBy(d => d.NextExpectedAtUtc).ThenBy(d => d.DatasetCode, StringComparer.Ordinal).ToList();
        return Insight("freshness-next", NoInputs,
            [Fact("notCurrent", "Datasets not current", "COUNT", datasets.Count == 0 ? null : datasets.Count(d => d.StatusCode != DataOps.Current)),
                Fact("passed", "Past their expected time", "COUNT", expected.Count == 0 ? null : expected.Count(d => d.NextExpectedAtUtc < nowUtc)),
                Fact("uncertified", "Measures not certified", "COUNT", uncertified.Count)],
            "Days to the next expected refresh; below zero it has passed. Certification is as the code that works out each measure records it.",
            expected.Count == 0 ? "No dataset has an expected refresh time." : $"Next: {expected[0].DatasetCode}, {expected[0].NextExpectedAtUtc:yyyy-MM-dd HH:mm} UTC.",
            Rows("Expected refreshes", ["Days"], expected.Take(OfficeToolParameters.ListLimit)
                .Select(d => Row(d.DatasetCode, $"{d.DatasetCode} ({Code(d.StatusCode)})", "DAYS", Math.Floor((decimal)(d.NextExpectedAtUtc!.Value - nowUtc).TotalDays)))),
            draft: uncertified.Count == 0 ? null : "Measures not certified:\n" + string.Join("\n", uncertified.Select(n => $"- {n}")));
    }

    public static ToolResultData RecoveryOrder(IReadOnlyList<DatasetRefreshData> datasets)
    {
        var broken = datasets.Where(d => d.StatusCode != DataOps.Current)
            .Select(d => (Dataset: d, Screens: IntegrationCatalog.Lineage.Count(l => l.Datasets.Contains(d.DatasetCode))))
            .OrderByDescending(x => x.Screens).ThenBy(x => x.Dataset.LastRefreshAtUtc).ThenBy(x => x.Dataset.DatasetCode, StringComparer.Ordinal).ToList();
        return Insight("recovery-order", NoInputs,
            [Fact("notCurrent", "Datasets not current", "COUNT", datasets.Count == 0 ? null : broken.Count)],
            "Most screens first, from the documented lineage by subject area; on a tie, the one refreshed longest ago.",
            datasets.Count == 0 ? "No dataset is recorded." : broken.Count == 0 ? "Every dataset is current." : $"Recover {broken[0].Dataset.DatasetCode} first.",
            Rows("Order", ["Screens"], broken.Take(OfficeToolParameters.ListLimit).Select(x => Row(x.Dataset.DatasetCode, $"{x.Dataset.DatasetCode} ({Code(x.Dataset.StatusCode)})", "COUNT", x.Screens))));
    }
}
