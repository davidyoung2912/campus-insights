namespace CampusInsights.Api.Domain;

/// <summary>
/// Campus Crew turn crews (CRW5, docs/campus-ecosystem-plan.md section 7). Pure rules for a batch: one crew lead works the units of one building floor at one property through one phase of the turn on one
/// day. A unit in a batch is pending, done or sent back for rework with a fixed reason. Readiness is read from the turn board's own stage (the property moves the stage; a crew never does), so a batch
/// never changes a turn. Only an administrator, dispatcher or supervisor plans a batch; the lead (or a manager) marks its units. Starting values are named constants and untuned.
/// </summary>
public static class CrewBatchRules
{
    public const int Version = 1;

    /// <summary>The most units one batch holds. A starting value, untuned.</summary>
    public const int MaxUnits = 12;
    /// <summary>The most units one lead is given on one day, across batches. A starting value, untuned.</summary>
    public const int LeadDayCapacity = 8;
    /// <summary>How many days ahead a batch can be planned. A starting value, untuned.</summary>
    public const int PlanHorizonDays = 14;
    /// <summary>How many days back finished batches stay on the list. A starting value, untuned.</summary>
    public const int RecentDays = 7;

    public const string Pending = "PENDING", Done = "DONE", Rework = "REWORK";
    public const string Complete = "COMPLETE", HasRework = "REWORK", Late = "LATE", Today = "TODAY", Planned = "PLANNED";
    public const string Ready = "READY", Waiting = "WAITING", Past = "PAST";

    /// <summary>The phases a crew works, in the order of the turn board (the property's own inspection and sign-off stages are not a crew's).</summary>
    public static readonly IReadOnlyList<string> Phases = ["REPAIR", "PAINT", "CLEAN", "FURNISH"];
    public static readonly IReadOnlyList<string> ReworkReasons = ["INCOMPLETE", "QUALITY", "PARTS_DELAY", "NOT_READY", "FAILED_INSPECTION"];
    private static readonly string[] Order = ["INSPECT", "REPAIR", "PAINT", "CLEAN", "FURNISH", "SIGN_OFF", "READY"];

    public static string PhaseTitle(string code) => code switch
    {
        "REPAIR" => "Repair", "PAINT" => "Paint", "CLEAN" => "Clean", "FURNISH" => "Furnish", _ => code,
    };

    public static string StageTitle(string code) => code switch
    {
        "INSPECT" => "Inspection", "REPAIR" => "Repair", "PAINT" => "Paint", "CLEAN" => "Clean", "FURNISH" => "Furnish", "SIGN_OFF" => "Sign-off", "READY" => "Ready", _ => code,
    };

    public static string ReasonTitle(string code) => code switch
    {
        "INCOMPLETE" => "The work is not finished", "QUALITY" => "The work is not to standard", "PARTS_DELAY" => "Waiting for parts",
        "NOT_READY" => "The unit was not ready for this phase", "FAILED_INSPECTION" => "The unit failed its inspection", _ => code,
    };

    public static string UnitStateLabel(string state) => state switch { Done => "Done", Rework => "Sent back for rework", _ => "Pending" };

    public static bool IsPhase(string? code) => code is not null && Phases.Contains(code);
    public static bool IsReason(string? code) => code is not null && ReworkReasons.Contains(code);
    public static bool IsUnitState(string? code) => code is Pending or Done or Rework;

    private static int Index(string stage) => Array.IndexOf(Order, stage);

    /// <summary>The turn stages a unit may be in and still be put in a batch for the phase: the phase's own stage or an earlier one (planning ahead), never a stage the turn has passed.</summary>
    public static IReadOnlyList<string> JoinableStages(string phase) => Order.Where(s => Index(s) >= 0 && Index(s) <= Index(phase) && s != "READY").ToList();

    public static bool CanJoin(string phase, string turnStage) => IsPhase(phase) && JoinableStages(phase).Contains(turnStage);

    /// <summary>Where the unit's turn stands against the batch's phase: Ready (the turn is at this phase), Waiting (an earlier stage is not finished) or Past (the turn has moved on).</summary>
    public static string Readiness(string phase, string turnStage)
    {
        var p = Index(phase);
        var s = Index(turnStage);
        if (p < 0 || s < 0) return Waiting;
        return s == p ? Ready : s < p ? Waiting : Past;
    }

    public static string ReadinessLabel(string readiness, string phase, string turnStage) => readiness switch
    {
        Ready => "Ready for " + PhaseTitle(phase).ToLowerInvariant(),
        Waiting => "Still at " + StageTitle(turnStage).ToLowerInvariant() + ", not ready yet",
        _ => "The turn has moved on to " + StageTitle(turnStage).ToLowerInvariant(),
    };

    /// <summary>Complete when every unit is done; with rework when any unit was sent back; late when the day has passed and units are pending; today; else planned. A batch with no units is planned.</summary>
    public static string State(int total, int done, int rework, DateOnly workDate, DateOnly today)
    {
        if (total > 0 && done == total) return Complete;
        if (rework > 0) return HasRework;
        if (workDate < today) return Late;
        return workDate == today ? Today : Planned;
    }

    public static string StateLabel(string state) => state switch
    {
        Complete => "Complete", HasRework => "Has units sent back", Late => "Past its day", Today => "Today", _ => "Planned",
    };

    /// <summary>Done units over all units, as a whole percentage. No units is 0.</summary>
    public static int ProgressPercent(int total, int done) => total <= 0 ? 0 : (int)Math.Round(100.0 * done / total, MidpointRounding.AwayFromZero);

    /// <summary>Who sees a batch: a manager sees all; a technician sees the batch they lead.</summary>
    public static bool CanSee(string roleCode, bool leadIsYou) => CrewJobRules.IsManager(roleCode) || (roleCode == "TECHNICIAN" && leadIsYou);

    /// <summary>Why this person cannot plan a batch, or null. Needs a manager role, a company and approval that can take work, and an approved property.</summary>
    public static string? PlanBlock(string roleCode, string? vendorBlock, bool propertyApproved)
    {
        if (!CrewJobRules.IsManager(roleCode)) return "Only an administrator, dispatcher or supervisor plans a crew batch.";
        if (vendorBlock is not null) return vendorBlock;
        return propertyApproved ? null : "Your company is not approved for this property.";
    }

    /// <summary>Why this person cannot mark a unit, or null. The lead or a manager, while the company can take work, never a future day's unit as done.</summary>
    public static string? MarkBlock(string roleCode, bool leadIsYou, string? vendorBlock, DateOnly workDate, DateOnly today, string toState)
    {
        if (!CanSee(roleCode, leadIsYou)) return "This batch is not yours.";
        if (vendorBlock is not null) return vendorBlock;
        if (toState == Done && workDate > today) return "A unit cannot be marked done before the day of its batch.";
        return null;
    }

    /// <summary>The checks on a new batch. Returns the problems by field; empty when valid. Every unit must share one building and floor, which the caller checks against the turn board.</summary>
    public static Dictionary<string, string[]> CheckPlan(string? phase, DateOnly? workDate, DateOnly today, int unitCount, bool leadChosen)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsPhase(phase)) errors["phaseCode"] = ["Choose the phase."];
        if (workDate is null) errors["workDate"] = ["Choose the day."];
        else if (workDate < today) errors["workDate"] = ["A batch cannot be planned for a day that has passed."];
        else if (workDate > today.AddDays(PlanHorizonDays)) errors["workDate"] = [$"A batch can be planned at most {PlanHorizonDays} days ahead."];
        if (!leadChosen) errors["leadId"] = ["Choose the crew lead."];
        if (unitCount < 1) errors["turnIds"] = ["Choose at least one unit."];
        else if (unitCount > MaxUnits) errors["turnIds"] = [$"A batch holds at most {MaxUnits} units."];
        return errors;
    }

    /// <summary>Why the lead cannot take this many more units on the day, or null.</summary>
    public static string? LeadCapacityBlock(int alreadyThatDay, int adding) =>
        alreadyThatDay + adding > LeadDayCapacity ? $"A crew lead takes at most {LeadDayCapacity} units a day, and this person already has {alreadyThatDay}." : null;

    /// <summary>The checks on a unit change: a known state and, for rework only, one of the fixed reasons.</summary>
    public static Dictionary<string, string[]> CheckMark(string? state, string? reasonCode)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsUnitState(state)) { errors["status"] = ["Choose done, rework or pending."]; return errors; }
        if (state == Rework) { if (!IsReason(reasonCode)) errors["reasonCode"] = ["Choose the reason."]; }
        else if (reasonCode is not null) errors["reasonCode"] = ["Only a unit sent back for rework has a reason."];
        return errors;
    }
}
