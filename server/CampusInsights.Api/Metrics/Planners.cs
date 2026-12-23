using System.Globalization;

namespace CampusInsights.Api.Metrics;

/// <summary>Starting values, untuned: what a planner assumes until a person enters something else.</summary>
public static class PlannerDefaults
{
    public const int Crews = 3;
    public const int ArrivalsPerStaffPerHour = 6;
    public const int JobsPerDay = 8;
    public const int CapitalBudget = 2_000_000;
    /// <summary>Quotes within this share of the lowest price are settled by the vendor's completed jobs.</summary>
    public const decimal CloseQuote = 0.05m;
}

/// <summary>One proposed line. The key names the record it is about, by a code or public id, never an internal key.</summary>
public sealed record PlanLineProposal(string Key, IReadOnlyList<string> Cells);

/// <summary>Something the planner could not satisfy, and why.</summary>
public sealed record PlanUnmet(string Label, string Reason);

/// <summary>A proposal. It states its goal and constraints and what it could not satisfy; nothing is applied until a person accepts.</summary>
public sealed record PlanProposal(string Goal, IReadOnlyList<string> Constraints, IReadOnlyList<string> Columns, IReadOnlyList<PlanLineProposal> Lines, IReadOnlyList<PlanUnmet> Unmet);

public sealed record TurnInput(string UnitCode, string Stage, DateOnly MoveInDate);
public sealed record SlotInput(DateTime Start, int Capacity, int Booked);
public sealed record JobInput(string Code, string Building, string Priority, DateOnly Opened, bool OnHold, string Summary);
public sealed record CapitalInput(string Id, string Title, decimal Cost, decimal Benefit, string Reason, DateOnly? NeededBy);
public sealed record QuoteInput(string WorkOrderCode, string Summary, string VendorName, decimal Amount, int LeadDays, DateOnly ValidUntil, DateOnly? InsuranceExpires, int CompletedJobs);

/// <summary>The planners (industry expansion V6c). Framework-free and pure: the same inputs give the same proposal.</summary>
public static class Planners
{
    private static string Day(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.InvariantCulture);
    private static string Number(int n) => n.ToString(CultureInfo.InvariantCulture);
    private static string Money(decimal n) => "$" + n.ToString("N0", CultureInfo.InvariantCulture);

    public static int PriorityRank(string priority) => priority switch { "CRITICAL" => 0, "HIGH" => 1, "MEDIUM" => 2, _ => 3 };

    /// <summary>Earliest move-in first; each unit goes to the crew that is free soonest and takes its remaining stages at the assumed days each.</summary>
    public static PlanProposal Turns(IReadOnlyList<TurnInput> units, int crews, DateOnly today)
    {
        var free = Enumerable.Repeat(today, crews).ToArray();
        var lines = new List<PlanLineProposal>();
        var unmet = new List<PlanUnmet>();
        foreach (var u in units.Where(u => u.Stage != TurnRisk.Ready).OrderBy(u => u.MoveInDate).ThenByDescending(u => TurnRisk.Stages.ToList().IndexOf(u.Stage)).ThenBy(u => u.UnitCode, StringComparer.Ordinal))
        {
            var stage = TurnRisk.Stages.ToList().IndexOf(u.Stage);
            if (stage < 0) continue;
            var days = (TurnRisk.Stages.Count - 1 - stage) * TurnParameters.DaysPerStage;
            var crew = Array.IndexOf(free, free.Min());
            var start = free[crew];
            var finish = start.AddDays(days);
            free[crew] = finish;
            lines.Add(new(u.UnitCode, [u.UnitCode, $"Crew {crew + 1}", Day(start), Day(finish), Day(u.MoveInDate)]));
            if (finish > u.MoveInDate) unmet.Add(new($"Unit {u.UnitCode}", $"Finishes {finish.DayNumber - u.MoveInDate.DayNumber} days after move-in"));
        }
        return new("Every unit ready by its move-in date",
            [$"{Number(crews)} crews", $"{Number(TurnParameters.DaysPerStage)} days a remaining stage (assumed)", "Earliest move-in first"],
            ["Unit", "Crew", "Start", "Ready", "Move-in"], lines, unmet);
    }

    public static int StaffNeeded(int booked, int perStaff) => booked <= 0 ? 0 : (booked + perStaff - 1) / perStaff;

    /// <summary>Desk staff for each arrival slot of one day, and the slots booked over what the desk can take.</summary>
    public static PlanProposal MoveDay(IReadOnlyList<SlotInput> slots, int perStaff)
    {
        var lines = new List<PlanLineProposal>();
        var unmet = new List<PlanUnmet>();
        foreach (var s in slots.OrderBy(s => s.Start))
        {
            var at = s.Start.ToString("d MMM HH:mm", CultureInfo.InvariantCulture);
            lines.Add(new(at, [at, Number(s.Booked), Number(s.Capacity), Number(StaffNeeded(s.Booked, perStaff))]));
            if (s.Booked > s.Capacity) unmet.Add(new(at, $"{s.Booked - s.Capacity} more bookings than the desk can take; move them to a quieter slot"));
        }
        return new("A desk that keeps up with arrivals", [$"{Number(perStaff)} arrivals a person an hour (assumed)", "Slot capacity as booked", "Unit readiness is not checked here"],
            ["Slot", "Booked", "Capacity", "Staff"], lines, unmet);
    }

    /// <summary>Open work orders by building: the building with the most urgent job first, then by priority and age within it. Jobs on hold are left out and named.</summary>
    public static PlanProposal Technician(IReadOnlyList<JobInput> jobs, int perDay, DateOnly today)
    {
        var ready = jobs.Where(j => !j.OnHold).ToList();
        var ordered = ready.GroupBy(j => j.Building)
            .OrderBy(g => g.Min(j => PriorityRank(j.Priority))).ThenBy(g => g.Min(j => j.Opened)).ThenBy(g => g.Key, StringComparer.Ordinal)
            .SelectMany(g => g.OrderBy(j => PriorityRank(j.Priority)).ThenBy(j => j.Opened).ThenBy(j => j.Code, StringComparer.Ordinal)).ToList();
        var lines = ordered.Select((j, i) => new PlanLineProposal(j.Code,
            [Number(i + 1), Number(i / perDay + 1), j.Code, j.Summary, j.Building, ReviewWords(j.Priority), Number(Math.Max(0, today.DayNumber - j.Opened.DayNumber))])).ToList();
        var unmet = jobs.Where(j => j.OnHold).OrderBy(j => j.Code, StringComparer.Ordinal).Select(j => new PlanUnmet(j.Code, "On hold, waiting for parts or access")).ToList();
        return new("Urgent work first with the fewest moves between buildings", [$"{Number(perDay)} jobs a day (assumed)", "Priority, then age", "One building at a time"],
            ["Order", "Day", "Work order", "Summary", "Building", "Priority", "Days open"], lines, unmet);
    }

    private static string ReviewWords(string code) => code.Length == 0 ? code : code[..1] + code[1..].ToLowerInvariant();

    /// <summary>Life safety first, then annual benefit for each dollar of cost, taking each request that still fits the budget.</summary>
    public static PlanProposal Capital(IReadOnlyList<CapitalInput> requests, decimal budget, string? headroom)
    {
        var lines = new List<PlanLineProposal>();
        var unmet = new List<PlanUnmet>();
        var left = budget;
        foreach (var r in requests.OrderBy(r => r.Reason == "LIFE_SAFETY" ? 0 : 1).ThenByDescending(r => r.Cost == 0 ? 0 : r.Benefit / r.Cost).ThenBy(r => r.NeededBy ?? DateOnly.MaxValue).ThenBy(r => r.Title, StringComparer.Ordinal))
        {
            if (r.Cost > left)
            {
                unmet.Add(new(r.Title, r.Reason == "LIFE_SAFETY" ? $"A life safety request of {Money(r.Cost)} does not fit; it needs a decision" : $"{Money(r.Cost)} does not fit the {Money(left)} left"));
                continue;
            }
            left -= r.Cost;
            lines.Add(new(r.Id, [Number(lines.Count + 1), r.Title, Money(r.Cost), Money(r.Benefit), ReviewWords(r.Reason.Replace('_', ' ')), Money(left)]));
        }
        List<string> constraints = [$"Budget {Money(budget)} (entered)", "Life safety first, then benefit for each dollar"];
        constraints.Add(headroom is null ? "Covenant headroom not available to you" : $"Thinnest covenant headroom {headroom}");
        return new("The most from the budget with safety first", constraints, ["Priority", "Request", "Cost", "Annual benefit", "Reason", "Budget left"], lines, unmet);
    }

    /// <summary>
    /// For each work order the lowest quote that is still open from a vendor whose insurance has not lapsed; quotes within a few percent of the lowest are settled by completed jobs.
    /// </summary>
    public static PlanProposal Vendors(IReadOnlyList<QuoteInput> quotes, DateOnly today)
    {
        var lines = new List<PlanLineProposal>();
        var unmet = new List<PlanUnmet>();
        foreach (var order in quotes.GroupBy(q => q.WorkOrderCode).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var eligible = order.Where(q => q.ValidUntil >= today && (q.InsuranceExpires is null || q.InsuranceExpires >= today)).ToList();
            if (eligible.Count == 0)
            {
                unmet.Add(new(order.Key, "No quote is both open and from a vendor with current insurance"));
                continue;
            }
            var lowest = eligible.Min(q => q.Amount);
            var best = eligible.Where(q => q.Amount <= lowest * (1 + PlannerDefaults.CloseQuote)).OrderByDescending(q => q.CompletedJobs).ThenBy(q => q.Amount).ThenBy(q => q.VendorName, StringComparer.Ordinal).First();
            lines.Add(new(order.Key, [order.Key, best.Summary, best.VendorName, Money(best.Amount), Number(best.LeadDays), Number(best.CompletedJobs),
                best.InsuranceExpires is { } d ? Day(d) : "Not on file", Number(order.Count())]));
        }
        return new("A fair price from a vendor who may do the work",
            ["Open quotes only", "Insurance not lapsed", $"Within {(PlannerDefaults.CloseQuote * 100).ToString("0", CultureInfo.InvariantCulture)}% of the lowest, the vendor with more completed jobs"],
            ["Work order", "Summary", "Vendor", "Quote", "Days to start", "Jobs done", "Insured until", "Quotes"], lines, unmet);
    }
}
