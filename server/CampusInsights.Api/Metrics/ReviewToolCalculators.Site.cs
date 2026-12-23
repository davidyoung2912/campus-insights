using System.Globalization;
using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values for the TE3 building tools, all untuned (docs/tool-fixtures.md).</summary>
public static class SiteToolParameters
{
    public const decimal VisitsPerDay = 4m;
    public const int CreditDays = 30;
    public const int PatrolWeeks = 4;
    public const decimal TestsPerWeek = 5m;
    /// <summary>Sample sizes by rating (risk times likelihood, 1 to 9) and the share of a sample that may fail.</summary>
    public const int HighRating = 6, MiddleRating = 3, HighSample = 40, MiddleSample = 25, LowSample = 15;
    public const decimal FailShare = 0.05m;
}

/// <summary>Arithmetic of the utility, energy, condition, network and access review tools. Nothing is billed, ordered or sent.</summary>
public static partial class ToolCalculators
{
    private static decimal ReviewCents(decimal v) => Math.Round(v, 2, MidpointRounding.AwayFromZero);

    /// <summary>The last complete month before the as-of date.</summary>
    private static DateOnly LastMonth(DateOnly asOf) => new DateOnly(asOf.Year, asOf.Month, 1).AddMonths(-1);

    private static (string? Utility, ToolChooserData Chooser) ChosenUtility(IReadOnlyList<UtilityRow> readings, IReadOnlyDictionary<string, string> choices)
    {
        var utilities = readings.GroupBy(r => r.UtilityCode).OrderByDescending(g => g.Sum(r => r.Cost)).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => g.Key).ToList();
        var item = (choices.TryGetValue("utility", out var wanted) ? utilities.FirstOrDefault(u => u == wanted) : null) ?? utilities.FirstOrDefault();
        return (item, new ToolChooserData("utility", "Utility", item, utilities.Select(u => new ToolOptionData(u, ReviewCatalog.Words(u))).ToList()));
    }

    public static ToolResultData UtilityBridge(UtilityFacts facts, DateOnly asOf, IReadOnlyDictionary<string, string> choices)
    {
        var (utility, chooser) = ChosenUtility(facts.Readings, choices);
        var last = LastMonth(asOf);
        var from = last.AddMonths(-11);
        var now = facts.Readings.Where(r => r.UtilityCode == utility && r.MonthStartDate >= from && r.MonthStartDate <= last).ToList();
        var then = facts.Readings.Where(r => r.UtilityCode == utility && r.MonthStartDate >= from.AddMonths(-12) && r.MonthStartDate <= last.AddMonths(-12)).ToList();
        int Beds(DateOnly start) => facts.Occupied.Where(o => o.MonthStartDate >= start && o.MonthStartDate < start.AddMonths(12)).Sum(o => o.OccupiedBeds);
        var bridge = SupplyReviews.CostBridge(then.Sum(r => r.Cost), then.Sum(r => r.Consumption), Beds(from.AddMonths(-12)), now.Sum(r => r.Cost), now.Sum(r => r.Consumption), Beds(from));
        return ReviewResult("utility-bridge", new Dictionary<string, decimal>(),
            [Fact("then", "Cost, year before", "CURRENCY", then.Count == 0 ? null : then.Sum(r => r.Cost)), Fact("now", "Cost, last 12 months", "CURRENCY", now.Count == 0 ? null : now.Sum(r => r.Cost))],
            "The review's own bridge: price at last year's use per unit, occupancy by occupied beds, and use for the rest. No weather adjustment, and it names no cause.",
            bridge is null ? "Two years of readings and occupancy are needed." : null,
            Rows("What changed the cost", ["Amount"], bridge is not { } b ? [] :
            [
                new ToolTableRowData("price", "Price", "CURRENCY", [ReviewCents(b.Price)]), new ToolTableRowData("occupancy", "Occupancy", "CURRENCY", [ReviewCents(b.Occupancy)]),
                new ToolTableRowData("use", "Use", "CURRENCY", [ReviewCents(b.Use)]),
            ]), choosers: [chooser]);
    }

    public static ToolResultData OverageSplit(IReadOnlyList<OverageRow> overage, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var (item, chooser) = Chosen(overage.OrderByDescending(o => o.MonthStartDate).ThenByDescending(o => o.OverageAmount).ToList(), choices, "Overage",
            o => o.OverageCode, o => $"{ReviewCatalog.Words(o.UtilityCode)}, {o.BuildingCode} {name(o.PropertyCode)}, {o.MonthStartDate.ToString("MMM yy", CultureInfo.InvariantCulture)}");
        decimal? each = item is null || item.AccountCount <= 0 ? null : ReviewCents(item.OverageAmount / item.AccountCount);
        return ReviewResult("overage-split", new Dictionary<string, decimal>(),
            [Fact("amount", "Overage", "CURRENCY", item?.OverageAmount), Fact("accounts", "Accounts", "COUNT", item?.AccountCount), Fact("each", "Each account", "CURRENCY", each)],
            "Divided equally, rounded to the cent, so the parts may differ from the total by a few cents. Billing is proposed on the review and needs approval; no charge is posted.",
            item is null ? "No overage is recorded." : null, choosers: [chooser]);
    }

    public static ToolResultData TariffTrial(UtilityFacts facts, DateOnly asOf, IReadOnlyDictionary<string, decimal> inputs, IReadOnlyDictionary<string, string> choices)
    {
        var (utility, chooser) = ChosenUtility(facts.Readings, choices);
        var last = LastMonth(asOf);
        var year = facts.Readings.Where(r => r.UtilityCode == utility && r.MonthStartDate > last.AddMonths(-12) && r.MonthStartDate <= last).ToList();
        decimal? cost = year.Count == 0 ? null : year.Sum(r => r.Cost);
        var change = Typed(inputs, "changePercent");
        var tariff = facts.Tariffs.Where(t => t.UtilityCode == utility && t.EffectiveFromDate <= asOf).OrderByDescending(t => t.EffectiveFromDate).FirstOrDefault();
        decimal? extra = cost is { } c && change is { } p ? ReviewCents(c * p / 100m) : null;
        return ReviewResult("tariff-trial", inputs,
            [Fact("cost", "Cost, last 12 months", "CURRENCY", cost), Fact("extra", "Change a year", "CURRENCY", extra), Fact("new", "A year at the new rate", "CURRENCY", cost + extra),
                Fact("low", "Current low rate", "NUMBER", tariff?.LowRate), Fact("high", "Current high rate", "NUMBER", tariff?.HighRate)],
            "The last twelve whole months' cost moved by your percentage, at the same use. Fixed charges are not split out.",
            change is null ? "Type a rate change." : null, choosers: [chooser]);
    }

    private static List<EnergyYearRow> LatestEnergy(IReadOnlyList<EnergyYearRow> years) => years.Count == 0 ? [] : years.Where(y => y.CalendarYear == years.Max(x => x.CalendarYear)).ToList();

    public static ToolResultData EnergyPayback(EnergyFacts facts, Func<string, string> name)
    {
        var latest = LatestEnergy(facts.Years).ToDictionary(y => y.PropertyCode, StringComparer.Ordinal);
        var rows = facts.Projects.Where(p => latest.ContainsKey(p.PropertyCode)).Select(p =>
        {
            var y = latest[p.PropertyCode];
            var before = EnergyReviews.Penalty(EnergyReviews.Intensity(y.EnergyKbtu, y.FloorAreaSqFt), y.LimitIntensity, y.FloorAreaSqFt);
            var after = EnergyReviews.Penalty(EnergyReviews.Intensity(y.EnergyKbtu * (1 - p.SavingShare), y.FloorAreaSqFt), y.LimitIntensity, y.FloorAreaSqFt);
            return (Project: p, Avoided: before - after, Years: before > after ? Math.Round(p.Cost / (before - after), 1, MidpointRounding.AwayFromZero) : (decimal?)null);
        }).OrderBy(x => x.Years ?? decimal.MaxValue).ThenBy(x => x.Project.ProjectCode, StringComparer.Ordinal).ToList();
        return ReviewResult("energy-payback", new Dictionary<string, decimal>(),
            [Fact("projects", "Projects proposed", "COUNT", rows.Count), Fact("pay", "That avoid a penalty", "COUNT", rows.Count(x => x.Years is not null))],
            "Cost over the estimated penalty avoided a year, on the latest whole year. Savings on the energy bill are not counted, so real payback may be sooner.",
            rows.Count == 0 ? "No project is proposed." : null,
            Rows("Quickest first", ["Years", "Avoided a year", "Cost"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Project.ProjectCode,
                $"{name(x.Project.PropertyCode)}: {x.Project.Title}", "NUMBER", [x.Years, x.Avoided, x.Project.Cost]))));
    }

    public static ToolResultData IntensityCut(IReadOnlyList<EnergyYearRow> years, Func<string, string> name)
    {
        var rows = LatestEnergy(years).Where(y => y.LimitIntensity is not null).Select(y => (Year: y, Intensity: EnergyReviews.Intensity(y.EnergyKbtu, y.FloorAreaSqFt)))
            .Where(x => x.Intensity > 0m).Select(x => (x.Year, x.Intensity, Cut: Math.Max(0m, Math.Round((x.Intensity!.Value - x.Year.LimitIntensity!.Value) / x.Intensity.Value, 4, MidpointRounding.AwayFromZero))))
            .OrderByDescending(x => x.Cut).ThenBy(x => x.Year.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("intensity-cut", new Dictionary<string, decimal>(),
            [Fact("over", "Properties over their limit", "COUNT", rows.Count(x => x.Cut > 0m)), Fact("largest", "Largest cut needed", "PERCENT", rows.Count == 0 ? null : rows[0].Cut)],
            "Share of the latest whole year's energy that would have to go to meet each limit, at the same floor area. The year a limit starts is shown.",
            rows.Count == 0 ? "No property has a limit." : null,
            Rows("Cut needed", ["Cut"], rows.Where(x => x.Cut > 0m).Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Year.PropertyCode,
                $"{name(x.Year.PropertyCode)}, from {x.Year.LimitFromYear}", "PERCENT", [x.Cut]))));
    }

    public static ToolResultData RepeatUnits(IReadOnlyList<UnitIssueRow> issues, DateOnly asOf, Func<string, string> name)
    {
        var rows = issues.Where(i => i.ReportedDate > asOf.AddMonths(-12)).GroupBy(i => (i.PropertyCode, i.UnitCode, i.IssueCode)).Where(g => g.Count() >= ConditionReviews.RepeatReports)
            .Select(g => (g.Key, Count: g.Count(), Open: g.Count(i => i.ClearedDate is null)))
            .OrderByDescending(x => x.Open).ThenByDescending(x => x.Count).ThenBy(x => x.Key.UnitCode, StringComparer.Ordinal).ToList();
        return ReviewResult("repeat-units", new Dictionary<string, decimal>(),
            [Fact("units", "Units with a repeat", "COUNT", rows.Select(x => (x.Key.PropertyCode, x.Key.UnitCode)).Distinct().Count()), Fact("open", "Repeats still open", "COUNT", rows.Count(x => x.Open > 0))],
            $"The same problem reported {ConditionReviews.RepeatReports} or more times in the last year. A repeat is a reason to inspect, not proof a treatment failed. Holding a unit is done on the review.",
            rows.Count == 0 ? "No unit has a repeat report." : null,
            Rows("Reports and still open", ["Reports", "Open"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.Key.UnitCode}-{x.Key.IssueCode}",
                $"{ReviewCatalog.Words(x.Key.IssueCode)} in {x.Key.UnitCode}, {name(x.Key.PropertyCode)}", "COUNT", [x.Count, x.Open]))));
    }

    public static ToolResultData TreatmentDays(IReadOnlyList<UnitIssueRow> issues, IReadOnlyDictionary<string, decimal> inputs)
    {
        var perDay = Typed(inputs, "perDay") ?? SiteToolParameters.VisitsPerDay;
        var open = issues.Where(i => i.ClearedDate is null).ToList();
        return ReviewResult("treatment-days", inputs,
            [Fact("open", "Open reports", "COUNT", open.Count), Fact("days", "Working days", "COUNT", Math.Ceiling(open.Count / perDay))],
            "One visit for each open report. Follow-up visits and new reports are not counted.",
            open.Count == 0 ? "No report is open." : null,
            Rows("Open by problem", ["Reports"], open.GroupBy(i => i.IssueCode).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => new ToolTableRowData(g.Key, ReviewCatalog.Words(g.Key), "COUNT", [g.Count()]))),
            used: [Used("perDay", perDay, inputs)]);
    }

    public static ToolResultData ReplaceOrder(IReadOnlyList<UnitConditionRow> units, Func<string, string> name)
    {
        var rows = units.Where(u => u.ConditionCode == "POOR").GroupBy(u => (u.PropertyCode, u.BuildingName))
            .Select(g => (g.Key, Units: g.Count(), Cost: g.Sum(u => u.ReplacementCost), Oldest: g.Min(u => u.InstalledDate)))
            .OrderByDescending(x => x.Units).ThenBy(x => x.Oldest).ThenBy(x => x.Key.PropertyCode, StringComparer.Ordinal).ThenBy(x => x.Key.BuildingName, StringComparer.Ordinal).ToList();
        return ReviewResult("replace-order", new Dictionary<string, decimal>(),
            [Fact("units", "Units in poor condition", "COUNT", rows.Sum(x => x.Units)), Fact("cost", "To replace them", "CURRENCY", rows.Sum(x => x.Cost))],
            "Poor furniture by building, most units first, then oldest. The cost is the recorded replacement cost. An order is placed on the review.",
            rows.Count == 0 ? "No unit is in poor condition." : null,
            Rows("Buildings in order", ["Units", "Cost"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData($"{x.Key.PropertyCode}-{x.Key.BuildingName}",
                $"{x.Key.BuildingName}, {name(x.Key.PropertyCode)}", "COUNT", [x.Units, x.Cost]))));
    }

    /// <summary>Each property's uptime by day over the last thirty, the average of its buildings.</summary>
    private static List<(NetworkServiceRow Service, List<decimal> Days)> RecentUptime(NetworkFacts f, DateOnly asOf) =>
        f.Services.OrderBy(s => s.PropertyCode, StringComparer.Ordinal).Select(s => (Service: s, Days: f.Days
            .Where(d => d.PropertyCode == s.PropertyCode && d.ServiceDate > asOf.AddDays(-SiteToolParameters.CreditDays) && d.ServiceDate <= asOf)
            .GroupBy(d => d.ServiceDate).OrderBy(g => g.Key).Select(g => g.Average(d => d.UptimeShare)).ToList())).Where(x => x.Days.Count > 0).ToList();

    /// <summary>Days on which any building of the property was below the contract, as the review and the opportunity board count them.</summary>
    private static int DaysBelow(NetworkFacts f, NetworkServiceRow s, DateOnly asOf) =>
        f.Days.Where(d => d.PropertyCode == s.PropertyCode && d.ServiceDate > asOf.AddDays(-SiteToolParameters.CreditDays) && d.UptimeShare < s.UptimeTarget).Select(d => d.ServiceDate).Distinct().Count();

    public static ToolResultData ServiceCredit(NetworkFacts facts, DateOnly asOf, Func<string, string> name)
    {
        var rows = facts.Services.Select(s => (Service: s, Days: DaysBelow(facts, s, asOf))).Where(x => x.Days > 0)
            .OrderByDescending(x => x.Days * x.Service.CreditPerDay).ThenBy(x => x.Service.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("service-credit", new Dictionary<string, decimal>(),
            [Fact("days", "Property days below", "COUNT", rows.Sum(x => x.Days)), Fact("credit", "Credit the contract figure allows", "CURRENCY", rows.Sum(x => x.Days * x.Service.CreditPerDay))],
            "Days in the last thirty below the uptime promised, at the credit a day. It is not money received; a claim is made on the review and the provider answers it.",
            rows.Count == 0 ? "No property was below its target." : null,
            Rows("By property", ["Days", "Credit"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Service.PropertyCode,
                $"{name(x.Service.PropertyCode)}, {x.Service.ProviderName}", "COUNT", [x.Days, x.Days * x.Service.CreditPerDay]))));
    }

    public static ToolResultData UptimeRecovery(NetworkFacts facts, DateOnly asOf, Func<string, string> name)
    {
        // Each full day from now takes the place of the oldest day in the window.
        static int Needed(List<decimal> days, decimal target)
        {
            var sum = days.Sum();
            for (var k = 0; k < days.Count; k++)
            {
                if (sum / days.Count >= target) return k;
                sum += 1m - days[k];
            }
            return days.Count;
        }
        var rows = RecentUptime(facts, asOf).Select(x => (x.Service, Average: x.Days.Average(), Needed: Needed(x.Days, x.Service.UptimeTarget))).Where(x => x.Needed > 0)
            .OrderByDescending(x => x.Needed).ThenBy(x => x.Service.PropertyCode, StringComparer.Ordinal).ToList();
        return ReviewResult("uptime-recovery", new Dictionary<string, decimal>(),
            [Fact("below", "Properties below target", "COUNT", rows.Count), Fact("longest", "Most days to recover", "COUNT", rows.Count == 0 ? 0 : rows[0].Needed)],
            "Days at full uptime from now until the thirty day average reaches the target, the average of each property's buildings. A best case, not a forecast.",
            rows.Count == 0 ? "Every property's average meets its target." : null,
            Rows("Full days needed", ["Days"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Service.PropertyCode, name(x.Service.PropertyCode), "COUNT", [x.Needed]))));
    }

    public static ToolResultData NetworkNotice(NetworkFacts facts, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, string> choices)
    {
        var services = facts.Services.OrderByDescending(s => DaysBelow(facts, s, asOf)).ThenBy(s => s.PropertyCode, StringComparer.Ordinal).ToList();
        var (item, chooser) = Chosen(services, choices, "Property", s => s.PropertyCode, s => name(s.PropertyCode));
        var below = item is null ? 0 : DaysBelow(facts, item, asOf);
        var open = item is null ? 0 : facts.Tickets.Count(t => t.PropertyCode == item.PropertyCode && t.ClosedDate is null);
        return ReviewResult("network-notice", new Dictionary<string, decimal>(),
            [Fact("days", "Days below target, last 30", "COUNT", item is null ? null : below), Fact("tickets", "Open tickets", "COUNT", item is null ? null : open)],
            "Edit before you use it. Copy. Nothing is sent. It gives no cause and no time for a repair.",
            item is null ? "No internet service is recorded." : null,
            draft: item is null ? null : $"Internet at {name(item.PropertyCode)}: service was below the level we expect on {N0(below)} of the last {SiteToolParameters.CreditDays} days. "
                + "We are following this up with the provider. If you are still having trouble, please report it with your building and the time it happened.",
            choosers: [chooser]);
    }

    public static ToolResultData KeyCharges(IReadOnlyList<AccessKeyRow> keys, IReadOnlyList<ReviewRecordRow> records, DateOnly asOf, Func<string, string> name, IReadOnlyDictionary<string, decimal> inputs)
    {
        var asked = records.Where(r => r.KindCode == "KEY_CHARGE" && r.StatusCode != ReviewStatus.Rejected).Select(r => r.SubjectCode).ToHashSet(StringComparer.Ordinal);
        var missing = keys.Where(k => k.ReturnedDate is null && k.MoveOutDate < asOf && !asked.Contains(k.KeyCode)).ToList();
        var rate = Typed(inputs, "perKey");
        return ReviewResult("key-charges", inputs,
            [Fact("keys", "Not returned and not asked for", "COUNT", missing.Count), Fact("total", "At your charge", "CURRENCY", rate is { } r ? missing.Count * r : null)],
            "Keys and fobs not returned after move-out with no charge already asked. Each charge is asked for on the review and needs approval.",
            missing.Count == 0 ? "No key is waiting." : rate is null ? "Type a charge." : null,
            Rows("By property", ["Keys"], missing.GroupBy(k => k.PropertyCode).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Take(ReviewToolParameters.ListLimit)
                .Select(g => new ToolTableRowData(g.Key, name(g.Key), "COUNT", [g.Count()]))));
    }

    public static ToolResultData PatrolShort(IReadOnlyList<PatrolWeekRow> patrols, DateOnly asOf, Func<string, string> name)
    {
        var weeks = patrols.Where(p => p.WeekStartDate <= asOf).Select(p => p.WeekStartDate).Distinct().OrderDescending().Take(SiteToolParameters.PatrolWeeks).ToHashSet();
        var recent = patrols.Where(p => weeks.Contains(p.WeekStartDate)).ToList();
        var rows = recent.GroupBy(p => p.PropertyCode).Select(g => (Code: g.Key, Short: g.Sum(p => Math.Max(0, p.PlannedHours - p.DoneHours))))
            .Where(x => x.Short > 0).OrderByDescending(x => x.Short).ThenBy(x => x.Code, StringComparer.Ordinal).ToList();
        return ReviewResult("patrol-short", new Dictionary<string, decimal>(),
            [Fact("short", "Hours short", "HOURS", rows.Sum(x => x.Short)), Fact("done", "Done, share of planned", "PERCENT", Fraction(recent.Sum(p => p.DoneHours), recent.Sum(p => p.PlannedHours)))],
            "The last four weeks recorded. Extra hours in one week are not set against a short one. This is not emergency dispatch.",
            recent.Count == 0 ? "No patrol week is recorded." : rows.Count == 0 ? "Every planned hour was done." : null,
            Rows("Short by property", ["Hours"], rows.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Code, name(x.Code), "HOURS", [x.Short]))));
    }

    public static ToolResultData DoorAgeing(IReadOnlyList<SiteFaultRow> faults, DateOnly asOf, Func<string, string> name)
    {
        var open = faults.Where(AccessReviews.Open).Select(x => (Fault: x, Days: asOf.DayNumber - x.OpenedDate!.Value.DayNumber))
            .OrderByDescending(x => x.Days).ThenBy(x => x.Fault.FaultCode, StringComparer.Ordinal).ToList();
        return ReviewResult("door-ageing", new Dictionary<string, decimal>(),
            [Fact("open", "Open faults", "COUNT", open.Count), Fact("doors", "Of them doors", "COUNT", open.Count(x => x.Fault.KindCode == "DOOR")), Fact("oldest", "Oldest, days", "COUNT", open.Count == 0 ? null : open[0].Days)],
            "Calendar days since each open fault was recorded. This is not emergency dispatch: an unsafe door is reported by phone.",
            open.Count == 0 ? "No fault is open." : null,
            Rows("Oldest first", ["Days"], open.Take(ReviewToolParameters.ListLimit).Select(x => new ToolTableRowData(x.Fault.FaultCode!,
                $"{x.Fault.SpotName}, {name(x.Fault.PropertyCode)}", "COUNT", [x.Days]))));
    }
}
