using CampusInsights.Api.Contracts;
using CampusInsights.Api.Data;
using CampusInsights.Api.Domain;

namespace CampusInsights.Api.Metrics;

/// <summary>The operations, procurement, development and marketing tools (docs/tool-drawer-plan.md, T4): arithmetic and fixed sentences over figures the scoped services returned.</summary>
public static partial class ToolCalculators
{
    private static string Percent(decimal? ratio) => ratio is { } r ? $"{N1(r * 100m)}%" : "not available";
    private static string Plural(int n, string one, string many) => n == 1 ? $"{n} {one}" : $"{N0(n)} {many}";

    public static ToolResultData Backlog(int open, int overdue, int completed, int periodDays, IReadOnlyDictionary<string, decimal> inputs)
    {
        decimal? recent = periodDays > 0 && completed > 0 ? Math.Round(completed * 7m / periodDays, 1) : null;
        var rate = Typed(inputs, "perWeek") ?? recent;
        decimal? Weeks(int n) => rate is > 0m ? Math.Round(n / rate.Value, 1) : null;
        var working = new List<string>
        {
            $"{Plural(completed, "work order was", "work orders were")} completed in the last {periodDays} days{(recent is { } r ? $", {N1(r)} a week" : "")}.",
        };
        if (Weeks(open) is { } w) working.Add($"{N0(open)} open at {N1(rate!.Value)} a week is {N1(w)} weeks.");
        return new ToolResultData("backlog", inputs.Count > 0, null,
            [new ToolInputValueData("perWeek", rate, !inputs.ContainsKey("perWeek"))],
            [
                Fact("weeks-overdue", "Weeks to clear what is overdue", "SCORE", Weeks(overdue), ZeroDenominator),
                Fact("weeks-open", "Weeks to clear all open work", "SCORE", Weeks(open), ZeroDenominator),
                Fact("overdue", "Past target days", "COUNT", overdue),
                Fact("open", "Open work orders", "COUNT", open),
            ],
            null, null, working,
            "Straight-line: the open work divided by a weekly completion rate. It ignores new work arriving, so the real clearing time is longer.",
            rate is not > 0m ? "Nothing was completed recently, so type a weekly rate." : Weeks(open) is { } all ? $"At {N1(rate.Value)} a week, the open work takes {N1(all)} weeks." : null);
    }

    public static ToolResultData TurnCapacity(TurnExposure exposure, MetricValue cycleDays, IReadOnlyDictionary<string, decimal> inputs)
    {
        var crews = (int)(Typed(inputs, "crews") ?? ToolParameters.DefaultCrews);
        var days = Typed(inputs, "daysPerTurn") ?? (cycleDays.Value is { } c && c > 0m ? (decimal?)Math.Round(c, 1) : null);
        var horizon = FacilitiesParameters.ExposureHorizonDays;
        var due = exposure.ExposedTurns;
        int? capacity = days is > 0m ? (int)Math.Floor(crews * horizon / days.Value) : null;
        int? missed = capacity is { } k ? Math.Max(0, due - k) : null;
        decimal? allDays = days is > 0m ? Math.Ceiling(exposure.OpenTurns * days.Value / crews) : null;
        var working = new List<string> { $"{Plural(exposure.OverdueTurns, "turn is", "turns are")} past the ready date and {Plural(exposure.DueSoonTurns, "is", "are")} due in {horizon} days." };
        if (capacity is { } cap) working.Add($"{Plural(crews, "crew", "crews")} at {N1(days!.Value)} days a turn can finish {N0(cap)} in {horizon} days.");
        return new ToolResultData("turns", inputs.Count > 0, null,
            [
                new ToolInputValueData("crews", crews, !inputs.ContainsKey("crews")),
                new ToolInputValueData("daysPerTurn", days, !inputs.ContainsKey("daysPerTurn")),
            ],
            [
                Fact("missed", $"Left unfinished after {horizon} days", "COUNT", missed),
                Fact("capacity", $"Can finish in {horizon} days", "COUNT", capacity),
                Fact("due", "Late or due soon", "COUNT", due),
                Fact("open", "Open turns", "COUNT", exposure.OpenTurns),
                Fact("days-all", "Calendar days to finish every open turn", "COUNT", allDays),
            ],
            null, null, working,
            "Each crew does one turn at a time, every calendar day, starting with the late ones. The data does not say how many crews there are, so type your own.",
            missed is null ? "There is no completed turn to take a duration from, so type the days per turn."
            : missed == 0 ? $"The late and due turns fit within {horizon} days." : $"{Plural(missed.Value, "turn", "turns")} would still be unfinished after {horizon} days.");
    }

    public static ToolResultData VendorSheet(DateOnly from, DateOnly to, string currency, VendorResult? vendor, MetricValue allSla, ToolChooserData chooser, IReadOnlyList<ContractRow>? contracts = null, DateOnly? asOf = null)
    {
        string? draft = null;
        if (vendor is not null)
            draft = string.Join("\n",
                $"{vendor.VendorName} ({vendor.VendorCategoryCode.ToLowerInvariant()}), {Day(from)} to {Day(to)}",
                $"Spend: {Money(vendor.Spend, currency)}, {Percent(vendor.Share.Value)} of vendor spend in view.",
                $"Completed work orders: {N0(vendor.Completed)}.",
                $"Completed within target days: {Percent(vendor.SlaCompliance.Value)}, against {Percent(allSla.Value)} for all vendors.");
        var held = vendor is null ? [] : (contracts ?? []).Where(c => c.VendorName == vendor.VendorName && c.EndDate >= asOf).OrderBy(c => c.EndDate).ToList();
        var lapsed = held.Count(c => c.InsuranceExpiryDate < asOf);
        if (draft is not null && held.Count > 0)
            draft += $"\nContracts: {held.Count}, {Money(held.Sum(c => c.AnnualValue), currency)} a year; the next ends {Day(held[0].EndDate)}." + (lapsed > 0 ? $"\nInsurance certificate lapsed on {lapsed} of them." : "");
        return new ToolResultData("vendor-sheet", false, currency, [],
            [
                Fact("spend", "Spend", "CURRENCY", vendor?.Spend),
                Fact("share", "Share of vendor spend", "PERCENT", vendor?.Share.Value),
                Fact("contracted", "Under contract, a year", "CURRENCY", held.Count == 0 ? null : held.Sum(c => c.AnnualValue)),
                Fact("completed", "Completed work orders", "COUNT", vendor?.Completed),
                Fact("sla", "Within target days", "PERCENT", vendor?.SlaCompliance.Value),
                Fact("sla-all", "All vendors, within target days", "PERCENT", allSla.Value),
            ],
            null, null, [$"Work orders completed {Day(from)} to {Day(to)}."], ExpenseParameters.VendorBasis,
            vendor is null ? "No vendor completed work in this view." : null, draft, [chooser]);
    }

    public static ToolResultData BudgetHeadroom(ProjectResult? project, ToolChooserData chooser, IReadOnlyDictionary<string, decimal> inputs, decimal? contingency = null, decimal approvedChanges = 0m)
    {
        var change = Typed(inputs, "changeAmount") ?? 0m;
        var p = project?.Project;
        decimal? room = p is null ? null : p.ApprovedBudget - p.SpentCost - p.CommittedCost - p.PendingChange;
        var working = new List<string>();
        if (p is not null) working.Add($"Budget {Money(p.ApprovedBudget, p.CurrencyCode)} less spent, committed and pending changes leaves {Money(room!.Value, p.CurrencyCode)}.");
        if (contingency is { } k && p is not null) working.Add($"Contingency {Money(k, p.CurrencyCode)}, with {Money(approvedChanges, p.CurrencyCode)} of change orders approved here.");
        return new ToolResultData("headroom", inputs.Count > 0, p?.CurrencyCode,
            [new ToolInputValueData("changeAmount", change, !inputs.ContainsKey("changeAmount"))],
            [
                Fact("budget", "Approved budget", "CURRENCY", p?.ApprovedBudget),
                Fact("contingency-left", "Contingency left after approved changes", "CURRENCY", contingency - approvedChanges),
                Fact("spent", "Spent", "CURRENCY", p?.SpentCost),
                Fact("committed", "Committed", "CURRENCY", p?.CommittedCost),
                Fact("pending", "Pending changes", "CURRENCY", p?.PendingChange),
            ],
            new ToolComparisonData("Today", "With your change", [Line("room", "Budget left", "CURRENCY", room, room - change)]),
            null, working,
            "Budget left is the approved budget less spent cost, approved commitments and pending change requests. There is no estimate to complete in the data, so the real room can be smaller.",
            p is null ? "No capital project is in your view."
            : room - change < 0m ? $"{p.ProjectName} would be {Money(change - room!.Value, p.CurrencyCode)} over budget." : $"{p.ProjectName} would have {Money(room!.Value - change, p.CurrencyCode)} left.",
            null, [chooser]);
    }

    public static ToolResultData GateReadiness(string? projectName, IReadOnlyList<StageGateData> gates, ToolChooserData chooser)
    {
        var approved = gates.Count(g => g.StatusCode == "APPROVED");
        var next = gates.FirstOrDefault(g => g.StatusCode != "APPROVED");
        var summary = projectName is null ? "No capital project is in your view."
            : next is null ? $"Every stage gate of {projectName} is approved."
            : next.StatusCode switch
            {
                "PENDING" when next.Evidence.Count == 0 => $"{next.GateName} needs at least one piece of evidence before it can be approved.",
                "PENDING" => $"{next.GateName} is waiting for a decision by someone other than {next.RequestedByName ?? "the person who asked"}.",
                "REJECTED" => $"{next.GateName} was rejected: request it again with what was missing.",
                _ => $"{next.GateName} has not been requested yet.",
            };
        var working = gates.Select(g => $"{g.GateName}: {g.StatusCode.Replace('_', ' ').ToLowerInvariant()}, {Plural(g.Evidence.Count, "piece", "pieces")} of evidence.").ToList();
        if (next?.DecisionNote is { Length: > 0 } note) working.Add($"Note on {next.GateName}: {note}");
        return new ToolResultData("gate-check", false, null, [],
            [
                Fact("approved", "Gates approved", "COUNT", projectName is null ? null : approved),
                Fact("left", "Gates still to pass", "COUNT", projectName is null ? null : gates.Count - approved),
                Fact("evidence", "Evidence on the next gate", "COUNT", next?.Evidence.Count),
            ],
            null, null, working,
            "Gates are passed in order. A gate needs evidence, and is approved by someone other than the person who requested it.",
            summary, null, [chooser]);
    }

    /// <summary>One property's figures for a visit. A figure the person's scope does not give is null.</summary>
    public sealed record VisitFigures(string PropertyName, OccupancyMetricSet Occupancy, LeasingMetricSet? Leasing, string? YearCode, int OpenWork, int OverdueWork, TurnExposure Turns);

    public static ToolResultData VisitSheet(DateOnly asOf, VisitFigures? v, IReadOnlyList<string> exceptions, IReadOnlyList<string> actions, ToolChooserData chooser)
    {
        string? draft = null;
        if (v is not null)
        {
            var lines = new List<string>
            {
                $"{v.PropertyName}, visit sheet as of {Day(asOf)}",
                $"Physical occupancy {Percent(v.Occupancy.PhysicalOccupancy.Value)}, leased {Percent(v.Occupancy.LeasedOccupancy.Value)}.",
                v.Leasing is null ? "Leasing: no coming term found." : $"Leasing pace {Percent(v.Leasing.LeasingPace.Value)} for {v.YearCode}.",
                $"Work orders: {N0(v.OpenWork)} open, {N0(v.OverdueWork)} past target days.",
                $"Unit turns: {N0(v.Turns.OpenTurns)} open, {N0(v.Turns.OverdueTurns)} past the ready date.",
                $"Open exceptions ({exceptions.Count}):",
            };
            lines.AddRange(exceptions.Take(ToolParameters.VisitListLimit).Select(e => $"- {e}"));
            lines.Add($"Open actions ({actions.Count}):");
            lines.AddRange(actions.Take(ToolParameters.VisitListLimit).Select(a => $"- {a}"));
            draft = string.Join("\n", lines);
        }
        return new ToolResultData("visit", false, null, [],
            [
                Fact("physical", "Physical occupancy", "PERCENT", v?.Occupancy.PhysicalOccupancy.Value),
                Fact("leased", "Leased occupancy", "PERCENT", v?.Occupancy.LeasedOccupancy.Value),
                Fact("pace", "Leasing pace", "PERCENT", v?.Leasing?.LeasingPace.Value),
                Fact("overdue", "Work orders past target", "COUNT", v?.OverdueWork),
                Fact("late-turns", "Unit turns past ready date", "COUNT", v?.Turns.OverdueTurns),
                Fact("exceptions", "Open exceptions", "COUNT", v is null ? null : exceptions.Count),
                Fact("actions", "Open actions", "COUNT", v is null ? null : actions.Count),
            ],
            null, null, [$"Figures as of {Day(asOf)}; exceptions and actions as they stand now."],
            $"The same figures as the property's own pages, gathered on one sheet. At most {ToolParameters.VisitListLimit} exceptions and actions are listed.",
            v is null ? "No property is in your view." : null, draft, [chooser]);
    }

    /// <summary>A channel can be moved from or to only when it has a cost per executed lease above zero.</summary>
    public static bool Priced(ChannelResult c) => c.Metrics.CostPerExecutedLease.Value is > 0m;

    public static ToolResultData ChannelShift(string currency, ChannelResult? from, ChannelResult? to, IReadOnlyList<ToolChooserData> choosers, IReadOnlyDictionary<string, decimal> inputs)
    {
        var usable = from is not null && to is not null && from.LeadSourceCode != to.LeadSourceCode;
        decimal? spent = from?.Metrics.Spend.Value;
        var typed = Typed(inputs, "amount");
        decimal? amount = usable && spent is { } s ? Math.Min(typed ?? Cents(s * ToolParameters.DefaultShiftShare), s) : null;
        var fromCost = from?.Metrics.CostPerExecutedLease.Value;
        var toCost = to?.Metrics.CostPerExecutedLease.Value;
        decimal? lost = amount is { } a && fromCost is > 0m ? Math.Round(a / fromCost.Value, 1) : null;
        decimal? gained = amount is { } b && toCost is > 0m ? Math.Round(b / toCost.Value, 1) : null;
        decimal? before = usable ? from!.Metrics.Leases + to!.Metrics.Leases : null;

        var working = new List<string>();
        if (usable && amount is { } m)
        {
            if (typed > m) working.Add($"{from!.LeadSourceName} only spent {Money(spent!.Value, currency)}, so that is the most that can move.");
            working.Add($"{Money(m, currency)} out of {from!.LeadSourceName} at {Money(Cents(fromCost!.Value), currency)} a lease gives up {N1(lost!.Value)} leases.");
            working.Add($"The same into {to!.LeadSourceName} at {Money(Cents(toCost!.Value), currency)} a lease adds {N1(gained!.Value)}.");
        }
        return new ToolResultData("channel-shift", true, currency,
            [new ToolInputValueData("amount", amount, typed is null)],
            [
                Fact("from-cost", "Cost per lease, moving from", "CURRENCY", fromCost),
                Fact("to-cost", "Cost per lease, moving to", "CURRENCY", toCost),
            ],
            new ToolComparisonData("Last period", "After the move", [Line("leases", "Leases from these two channels", "SCORE", before, before + gained - lost)]),
            null, working,
            "Straight-line: each channel keeps its past cost per executed lease however much is spent, which real channels do not. " + MarketingParameters.AttributionBasis,
            !usable ? "Two channels with spend and executed leases are needed to move budget between."
            : gained - lost >= 0m ? $"About {N1((gained - lost)!.Value)} more leases at past costs." : $"About {N1((lost - gained)!.Value)} fewer leases at past costs.",
            null, choosers);
    }
}
